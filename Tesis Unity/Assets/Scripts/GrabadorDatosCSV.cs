using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Globalization;
using System.Threading.Tasks;

/// <summary>
/// Graba ángulos articulares del avatar y rotaciones de los sensores configurados.
/// </summary>
[DefaultExecutionOrder(50)] // Grabar después de actualizar la pose del avatar en LateUpdate.
public class GrabadorDatosCSV : MonoBehaviour
{
    [Header("Referencias Biomecánicas")]
    [Tooltip("El Animator del modelo 3D (el Avatar) para leer sus huesos")]
    public Animator animator;
    
    [Tooltip("Texto del botón para indicar si está grabando (Opcional)")]
    public TMPro.TextMeshProUGUI textoBotonGrabacion;

    [Header("Configuración del Traje (Dinámica)")]
    [Tooltip("La configuración de sensores del traje para detectar MACs asignadas")]
    public SensorConfig configuracionSensores;

    [Tooltip("El script de conexión para leer el estado del traje en tiempo real")]
    public Conexion sistemaConexion;

    [Header("Estado de Grabación")]
    public bool estaGrabando = false;
    public bool SinCargaExterna { get; set; }
    public string RutaSesionGuardada { get; private set; }
    internal bool SesionGuardadaComparable => RutaSesionGuardada != null && columnasAngulosActivas.Count > 0;
    public string EstadoGrabacion { get; private set; } = "Lista para grabar";
    public bool Guardando => guardado != null;
    public bool PuedeReintentarGuardado => !estaGrabando && !Guardando && toma != null;
    public bool Ocupado => estaGrabando || Guardando;
    private const string PrefijoCsv = "SesionMoCap_";
    private const float MaxEdadMuestra = 0.25f;
    private float tiempoInicioGrabacion = 0f;
    private double ultimoFotograma;
    private string timestampSesionActual = "";
    private string motivoInterrupcion;
    private ControladorHuesosMoCap avatar;
    
    private TomaCsv toma;
    private Task<string> guardado;

    // Solo datos administrados: se llena en Captura y el worker la lee una vez detenida.
    private sealed class TomaCsv
    {
        private const int FilasPorBloque = 256;
        private readonly List<float[]> bloques = new List<float[]>();
        private readonly int ancho;
        private readonly string cabecera;
        private readonly bool sinCarga;

        public int Filas { get; private set; }

        public TomaCsv(int valores, string cabecera, bool sinCarga)
        {
            ancho = 2 + valores; // Instante absoluto para el recorte, tiempo relativo para el CSV.
            this.cabecera = cabecera;
            this.sinCarga = sinCarga;
        }

        public float[] AgregarFila(out int offset)
        {
            int bloque = Filas / FilasPorBloque;
            if (bloque == bloques.Count) bloques.Add(new float[FilasPorBloque * ancho]);
            offset = (Filas % FilasPorBloque) * ancho;
            Filas++;
            return bloques[bloque];
        }

        public void Recortar(float corte)
        {
            while (Filas > 0)
            {
                int ultima = Filas - 1;
                if (bloques[ultima / FilasPorBloque][(ultima % FilasPorBloque) * ancho] <= corte) break;
                Filas--;
            }
        }

        public void Escribir(StreamWriter salida)
        {
            salida.WriteLine(cabecera);
            for (int i = 0; i < Filas; i++)
            {
                float[] bloque = bloques[i / FilasPorBloque];
                int offset = (i % FilasPorBloque) * ancho;
                salida.Write(bloque[offset + 1].ToString("F3", CultureInfo.InvariantCulture));
                for (int j = 2; j < ancho; j++)
                {
                    salida.Write(',');
                    salida.Write(bloque[offset + j].ToString("F2", CultureInfo.InvariantCulture));
                }
                if (sinCarga) salida.Write(",1");
                salida.WriteLine();
            }
        }
    }

    private void Awake() => Application.wantsToQuit += PuedeCerrarAplicacion;

    private bool PuedeCerrarAplicacion()
    {
        if (estaGrabando) DetenerGrabacion();
        return !Guardando;
    }

    private void OnApplicationQuit()
    {
        if (Guardando) CompletarGuardado();
        // Si el usuario cierra después de un fallo, conservar el vídeo por separado.
        if (PuedeReintentarGuardado) DescartarCsvPendiente();
    }

    private void OnDestroy()
    {
        Application.wantsToQuit -= PuedeCerrarAplicacion;
        // El Editor puede detener Play sin consultar wantsToQuit.
        if (Guardando) CompletarGuardado();
    }
    
    void Start()
    {
        if (animator == null) animator = GetComponent<Animator>();
    }
    
    /// <summary>
    /// Alterna entre Iniciar y Detener la grabación de datos y gestiona el guardado automático.
    /// </summary>
    public void ToggleGrabacion()
    {
        if (estaGrabando)
        {
            DetenerGrabacion();
        }
        else if (PuedeReintentarGuardado)
        {
            GuardarDatosEnCSV();
        }
        else
        {
            IniciarGrabacion();
        }
    }
    
    private struct ColumnaAngulo
    {
        public string nombre;
        public System.Func<float> calcular;
    }
    private sealed class SensorGrabado
    {
        public string mac, nombre;
        public HumanBodyBones huesoMedido;
        public IMUData datos;
        public float ultimaMuestra;
    }

    private readonly List<ColumnaAngulo> columnasAngulosActivas = new List<ColumnaAngulo>();
    private readonly List<SensorGrabado> sensoresGrabados = new List<SensorGrabado>();

    public bool TieneSensorActivoYTransmitiendo(HumanBodyBones bone, string palabraClave)
    {
        if (configuracionSensores?.sensores == null || sistemaConexion == null) return false;

        foreach (var slot in configuracionSensores.sensores)
        {
            string mac = ObtenerMacDelSensor(slot, bone, palabraClave);
            if (mac != null && sistemaConexion.TryObtenerLecturaReciente(mac, 5f, out _))
            {
                return true;
            }
        }
        return false;
    }

    private static string ObtenerMacDelSensor(SensorSlot slot, HumanBodyBones bone, string palabraClave)
    {
        string mac = MacConfigurada(slot);
        if (mac == null) return null;

        bool coincide = slot.HuesoAsociado == bone ||
            (slot.HuesoAsociado == HumanBodyBones.LastBone &&
             !string.IsNullOrEmpty(slot.Nombre) &&
             slot.Nombre.IndexOf(palabraClave, System.StringComparison.OrdinalIgnoreCase) >= 0);
        return coincide ? mac : null;
    }

    internal static string MacConfigurada(SensorSlot slot)
    {
        string mac = slot?.MacAddress?.Trim().ToUpperInvariant();
        return string.IsNullOrEmpty(mac) || mac.Contains("INGRESE") || mac.Contains("MAC") ? null : mac;
    }

    private bool TryLeerSensor(string mac, out IMUData datos)
    {
        datos = null;
        return sistemaConexion != null && sistemaConexion.isActiveAndEnabled &&
            sistemaConexion.TryObtenerLecturaReciente(mac, MaxEdadMuestra, out datos);
    }

    public void IniciarGrabacion()
    {
        if (Ocupado || PuedeReintentarGuardado ||
            (GrabadorVideoMoCap.Instancia != null && GrabadorVideoMoCap.Instancia.Ocupado)) return;

        RutaSesionGuardada = null;
        motivoInterrupcion = null;

        if (animator == null || !animator.isHuman)
        {
            EstadoGrabacion = "No se pudo iniciar la grabación";
            UnityEngine.Debug.LogError("<color=red>[CSV]</color> No se encontró un Animator Humanoid para extraer los huesos.");
            return;
        }

        sensoresGrabados.Clear();
        avatar = animator.GetComponent<ControladorHuesosMoCap>();
        var huesosConSenal = new HashSet<HumanBodyBones>();
        if (configuracionSensores?.sensores != null)
        {
            foreach (var slot in configuracionSensores.sensores)
            {
                string mac = MacConfigurada(slot);
                if (mac == null) continue;
                var hueso = slot.HuesoAsociado == HumanBodyBones.LastBone
                    ? ControladorHuesosMoCap.MapearNombreAHueso(slot.Nombre) : slot.HuesoAsociado;
                if (!TryLeerSensor(mac, out IMUData datos)) continue;
                bool mueveHueso = avatar != null && avatar.PuedeAplicarOrientacion(hueso, mac, datos);
                sensoresGrabados.Add(new SensorGrabado
                {
                    mac = mac, nombre = string.IsNullOrWhiteSpace(slot.Nombre) ? mac : slot.Nombre,
                    huesoMedido = mueveHueso ? hueso : HumanBodyBones.LastBone,
                    datos = datos, ultimaMuestra = sistemaConexion.UltimaVezVisto[mac]
                });
                if (mueveHueso) huesosConSenal.Add(hueso);
            }
        }

        if (sensoresGrabados.Count == 0)
        {
            EstadoGrabacion = "Sin señal de sensores asignados. Reintenta.";
            if (textoBotonGrabacion != null) textoBotonGrabacion.text = "Sin señal · Reintentar";
            Debug.LogWarning("[CSV] No se inició la grabación: ningún sensor asignado está transmitiendo.");
            return;
        }

#if !SINCO_DISTRIBUCION
        if (GrabadorVideoMoCap.Instancia == null)
        {
            gameObject.AddComponent<GrabadorVideoMoCap>();
        }
#endif
        
        ConfigurarColumnas(huesosConSenal);
        estaGrabando = true;
        EstadoGrabacion = $"Grabando · {sensoresGrabados.Count} sensores\n{ResumenAngulos()}";
        tiempoInicioGrabacion = Time.time;
        ultimoFotograma = Time.realtimeSinceStartupAsDouble;

        // Generar la cabecera dinámica.
        System.Text.StringBuilder sbCabecera = new System.Text.StringBuilder("Tiempo(s)");
        foreach (var ang in columnasAngulosActivas)
        {
            sbCabecera.Append(",");
            sbCabecera.Append(ang.nombre);
        }
        foreach (var sensor in sensoresGrabados)
        {
            string nombreSensor = sensor.nombre.Trim().Replace(" ", "_").Replace(",", "");
            sbCabecera.Append($",{nombreSensor}_EulerX(deg),{nombreSensor}_EulerY(deg),{nombreSensor}_EulerZ(deg)");
        }
        if (SinCargaExterna) sbCabecera.Append(",SinCargaExterna");

        toma = new TomaCsv(columnasAngulosActivas.Count + sensoresGrabados.Count * 3, sbCabecera.ToString(), SinCargaExterna);
        
        timestampSesionActual = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff", CultureInfo.InvariantCulture);

        // Iniciar simultáneamente la grabación de video del modelo 3D
        if (GrabadorVideoMoCap.Instancia != null)
        {
            GrabadorVideoMoCap.Instancia.IniciarGrabacionVideo(timestampSesionActual);
        }

        if (textoBotonGrabacion != null) textoBotonGrabacion.text = "Detener Grabación";
        UnityEngine.Debug.Log($"<color=red>● [CSV & VIDEO]</color> Grabación INICIADA ({columnasAngulosActivas.Count} articulaciones y {sensoresGrabados.Count} sensores asignados)...");
    }

    private string ResumenAngulos() => columnasAngulosActivas.Count == 0 ? "Solo telemetría" :
        columnasAngulosActivas.Count == 1 ? "1 ángulo" : $"{columnasAngulosActivas.Count} ángulos";

    private void ConfigurarColumnas(HashSet<HumanBodyBones> huesosConSenal)
    {
        columnasAngulosActivas.Clear();

        bool HaySenal(HumanBodyBones a, HumanBodyBones b) => huesosConSenal.Contains(a) && huesosConSenal.Contains(b);
        bool Existe(HumanBodyBones hueso) => animator.GetBoneTransform(hueso) != null;
        void Agregar(string nombre, System.Func<float> calcular) =>
            columnasAngulosActivas.Add(new ColumnaAngulo { nombre = nombre + "(deg)", calcular = calcular });

        const HumanBodyBones pelvis = HumanBodyBones.Hips, espalda = HumanBodyBones.Spine;
        bool caderaIzq = HaySenal(pelvis, HumanBodyBones.LeftUpperLeg) && Existe(espalda) && Existe(HumanBodyBones.LeftLowerLeg);
        bool caderaDer = HaySenal(pelvis, HumanBodyBones.RightUpperLeg) && Existe(espalda) && Existe(HumanBodyBones.RightLowerLeg);
        float CaderaIzq() => CalcularAnguloCadera(espalda, pelvis, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg);
        float CaderaDer() => CalcularAnguloCadera(espalda, pelvis, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg);
        if (caderaIzq && caderaDer) Agregar("Cadera", () => (CaderaIzq() + CaderaDer()) / 2f);
        else if (caderaIzq) Agregar("Cadera_Izq", CaderaIzq);
        else if (caderaDer) Agregar("Cadera_Der", CaderaDer);

        AgregarPierna("Izq", HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes);
        AgregarPierna("Der", HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes);
        AgregarBrazo("Izq", HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
        AgregarBrazo("Der", HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);

        void AgregarPierna(string lado, HumanBodyBones muslo, HumanBodyBones pierna, HumanBodyBones pie, HumanBodyBones dedos)
        {
            if (HaySenal(muslo, pierna) && Existe(pie))
                Agregar("Rodilla_" + lado, () => CalcularAnguloRodilla(muslo, pierna, pie));
            if (HaySenal(pierna, pie))
                Agregar("Tobillo_" + lado, () => CalcularAnguloTobillo(pierna, pie, dedos));
        }

        void AgregarBrazo(string lado, HumanBodyBones brazo, HumanBodyBones antebrazo, HumanBodyBones mano)
        {
            // El vector torso de esta métrica va de Hips a Spine y lo orienta la pelvis.
            if (HaySenal(pelvis, brazo) && Existe(espalda) && Existe(antebrazo))
                Agregar("Hombro_" + lado, () => CalcularAnguloHombro(espalda, pelvis, brazo, antebrazo));
            if (HaySenal(brazo, antebrazo) && Existe(mano))
                Agregar("Codo_" + lado, () => CalcularAnguloCodo(brazo, antebrazo, mano));
        }
    }

    public void DetenerGrabacion()
    {
        if (!estaGrabando) return;

        RevisarSenalDeLaToma();
        estaGrabando = false;
        if (textoBotonGrabacion != null) textoBotonGrabacion.text = "Iniciar Grabación";
        UnityEngine.Debug.Log("<color=yellow>■ [CSV & VIDEO]</color> Grabación DETENIDA.");

        if (GrabadorVideoMoCap.Instancia != null)
            GrabadorVideoMoCap.Instancia.DetenerCapturaVideo();

        if (toma.Filas == 0)
        {
            DescartarToma();
            EstadoGrabacion = motivoInterrupcion == null ? "Sin muestras. No se guardó un CSV." :
                $"Sin muestras para guardar.\n{motivoInterrupcion}";
            Debug.LogWarning("[CSV] No se creó un CSV: no hay muestras.");
            return;
        }

        IniciarGuardado();
    }
    
    /// <summary>
    /// Escribe los datos que están en memoria al disco duro de manera pública.
    /// </summary>
    public void GuardarDatosEnCSV()
    {
        if (estaGrabando)
        {
            DetenerGrabacion();
        }
        else if (PuedeReintentarGuardado)
        {
            IniciarGuardado();
        }
    }

    public void DescartarCsvPendiente()
    {
        if (!PuedeReintentarGuardado) return;
        DescartarToma();
        EstadoGrabacion = "CSV descartado. Lista para grabar.";
    }

    private void DescartarToma()
    {
        toma = null;
        if (GrabadorVideoMoCap.Instancia != null)
            GrabadorVideoMoCap.Instancia.FinalizarVideo($"{timestampSesionActual}_solo-video_{Guid.NewGuid():N}");
    }

    private void IniciarGuardado()
    {
        TomaCsv pendiente = toma;
        string registros = RutasMoCap.Registros;
        string videos = RutasMoCap.Videos;
        string id = timestampSesionActual;
        EstadoGrabacion = "Guardando CSV…";
        if (textoBotonGrabacion != null) textoBotonGrabacion.text = EstadoGrabacion;
        guardado = Task.Run(() => PublicarCsv(pendiente, registros, videos, id));
    }

    private static string PublicarCsv(TomaCsv pendiente, string registros, string videos, string id)
    {
        Directory.CreateDirectory(registros);
        string temporal = Path.Combine(registros, $".sesion-{Guid.NewGuid():N}.tmp");
        var archivo = new FileStream(temporal, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (archivo)
            using (var salida = new StreamWriter(archivo))
                pendiente.Escribir(salida);

            for (int sufijo = 0; ; sufijo++)
            {
                string candidato = sufijo == 0 ? id : $"{id}_{sufijo.ToString(CultureInfo.InvariantCulture)}";
                string video = Path.Combine(videos, $"MoCap_Video_{candidato}.mp4");
                string ruta = Path.Combine(registros, $"{PrefijoCsv}{candidato}.csv");
                if (File.Exists(video) || Directory.Exists(video) || File.Exists(ruta) || Directory.Exists(ruta))
                    continue;
                try
                {
                    File.Move(temporal, ruta);
                    return ruta;
                }
                catch (IOException) when (File.Exists(ruta) || Directory.Exists(ruta))
                {
                    // Otra toma publicó ese nombre después de nuestra comprobación.
                }
            }
        }
        catch
        {
            try { File.Delete(temporal); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            throw;
        }
    }

    private void Update()
    {
        if (guardado?.IsCompleted == true) CompletarGuardado();
    }

    private void CompletarGuardado()
    {
        Task<string> tarea = guardado;
        guardado = null;
        string ruta;
        try
        {
            ruta = tarea.GetAwaiter().GetResult();
        }
        catch (Exception e)
        {
            EstadoGrabacion = "No se pudo guardar el CSV en disco.";
            if (textoBotonGrabacion != null) textoBotonGrabacion.text = "Reintentar CSV";
            Debug.LogError($"[CSV] {EstadoGrabacion} {e.Message}");
            return;
        }

        RutaSesionGuardada = ruta;
        toma = null;
        EstadoGrabacion = motivoInterrupcion == null ? $"Sesión guardada · {ResumenAngulos()}" :
            $"Tramo guardado · {ResumenAngulos()}\n{motivoInterrupcion}";
        if (textoBotonGrabacion != null) textoBotonGrabacion.text = "Iniciar Grabación";
        Debug.Log($"[OK] [CSV] Sesión guardada: {ruta}");
        if (GrabadorVideoMoCap.Instancia != null)
            GrabadorVideoMoCap.Instancia.FinalizarVideo(Path.GetFileNameWithoutExtension(ruta).Substring(PrefijoCsv.Length));
    }
    
    private void LateUpdate()
    {
        if (!estaGrabando) return;

        if (RevisarSenalDeLaToma())
        {
            RegistrarFrame();
            return;
        }

        Debug.LogWarning($"[CSV] Grabación detenida. {motivoInterrupcion}.");
        DetenerGrabacion();
    }

    private bool RevisarSenalDeLaToma()
    {
        if (motivoInterrupcion != null) return false;

        // Unity fecha la telemetría al procesarla. Una pausa del Editor puede
        // dejar un hueco en la pose aunque el receptor haya seguido enviando.
        if (Time.realtimeSinceStartupAsDouble - ultimoFotograma >= MaxEdadMuestra)
        {
            motivoInterrupcion = "Pausa en la captura";
            RecortarTramo(sensoresGrabados.Min(sensor => sensor.ultimaMuestra));
            return false;
        }

        int perdidos = 0;
        string primero = null;
        float corte = float.PositiveInfinity;
        foreach (var sensor in sensoresGrabados)
        {
            bool conSenal = TryLeerSensor(sensor.mac, out IMUData datos);
            float instante = conSenal ? sistemaConexion.UltimaVezVisto[sensor.mac] : sensor.ultimaMuestra;
            bool brecha = conSenal && instante - sensor.ultimaMuestra >= MaxEdadMuestra;
            bool sinOrientacion = conSenal && sensor.huesoMedido != HumanBodyBones.LastBone &&
                (avatar == null || !avatar.PuedeAplicarOrientacion(sensor.huesoMedido, sensor.mac, datos));
            if (conSenal && !brecha && !sinOrientacion)
            {
                sensor.datos = datos;
                sensor.ultimaMuestra = instante;
                continue;
            }

            perdidos++;
            if (sensor.ultimaMuestra < corte)
            {
                corte = sensor.ultimaMuestra;
                string razon = sinOrientacion && !brecha ? "Sin orientación" : "Falta";
                primero = $"{razon}: {sensor.nombre}";
            }
        }
        if (perdidos == 0) return true;

        motivoInterrupcion = perdidos == 1 ? primero : $"{primero} y {perdidos - 1} más";
        RecortarTramo(corte);
        return false;
    }

    private void RecortarTramo(float corte)
    {
        // Quitar también la cola escrita mientras la última muestra aún contaba como reciente.
        toma.Recortar(corte);
    }

    private void RegistrarFrame()
    {
        float instante = Time.time;
        float[] fila = toma.AgregarFila(out int columna);
        fila[columna++] = instante;
        fila[columna++] = instante - tiempoInicioGrabacion;

        // Agregar únicamente los ángulos de articulaciones con sensores activos.
        foreach (var ang in columnasAngulosActivas)
            fila[columna++] = ang.calcular();

        // La validación de la toma garantiza que todos tienen una muestra reciente.
        foreach (var sensor in sensoresGrabados)
        {
            IMUData datos = sensor.datos;
            Vector3 euler = new Quaternion(datos.qx, datos.qy, datos.qz, datos.qw).eulerAngles;
            fila[columna++] = euler.x;
            fila[columna++] = euler.y;
            fila[columna++] = euler.z;
        }

        ultimoFotograma = Time.realtimeSinceStartupAsDouble;
    }
    
    // --- MÉTODOS DE CÁLCULO GEOMÉTRICO TRIDIMENSIONAL VECTORIAL ---

    /// <summary>
    /// Calcula la flexión de rodilla midiendo el ángulo entre el vector del muslo y el vector de la pierna.
    /// </summary>
    private float CalcularAnguloRodilla(HumanBodyBones huesoMuslo, HumanBodyBones huesoPierna, HumanBodyBones huesoPie)
    {
        Transform tMuslo = animator.GetBoneTransform(huesoMuslo);
        Transform tPierna = animator.GetBoneTransform(huesoPierna);
        Transform tPie = animator.GetBoneTransform(huesoPie);
        
        if (tMuslo == null || tPierna == null || tPie == null) return 0f;
        
        // Vectores de dirección en el espacio 3D
        Vector3 vectorMuslo = tPierna.position - tMuslo.position; // De la articulación de cadera a rodilla
        Vector3 vectorPierna = tPie.position - tPierna.position;  // De la rodilla al tobillo
        
        // El ángulo entre vectores consecutivos se acerca a 0° en extensión.
        return Vector3.Angle(vectorMuslo, vectorPierna);
    }
    
    /// <summary>
    /// Calcula la flexión de cadera (ángulo entre abdomen y pierna superior).
    /// </summary>
    private float CalcularAnguloCadera(HumanBodyBones espalda, HumanBodyBones cadera, HumanBodyBones muslo, HumanBodyBones rodilla)
    {
        Transform tEspalda = animator.GetBoneTransform(espalda);
        Transform tCadera = animator.GetBoneTransform(cadera);
        Transform tMuslo = animator.GetBoneTransform(muslo);
        Transform tRodilla = animator.GetBoneTransform(rodilla);
        
        if (tEspalda == null || tCadera == null || tMuslo == null || tRodilla == null) return 0f;
        
        Vector3 vectorTorso = tCadera.position - tEspalda.position; // Vector que baja a lo largo del abdomen
        Vector3 vectorMuslo = tRodilla.position - tMuslo.position;  // Vector a lo largo del muslo
        
        return Vector3.Angle(vectorTorso, vectorMuslo);
    }

    /// <summary>
    /// Calcula el ángulo de tobillo (flexión entre la espinilla y el pie).
    /// </summary>
    private float CalcularAnguloTobillo(HumanBodyBones pierna, HumanBodyBones pie, HumanBodyBones dedos)
    {
        Transform tPierna = animator.GetBoneTransform(pierna);
        Transform tPie = animator.GetBoneTransform(pie);
        Transform tDedos = animator.GetBoneTransform(dedos);
        
        if (tPierna == null || tPie == null) return 0f;
        
        Vector3 segmentoTibia = tPie.position - tPierna.position; // Vector que baja de la rodilla al tobillo
        
        Vector3 segmentoPie;
        if (tDedos != null)
        {
            segmentoPie = tDedos.position - tPie.position; // Vector del tobillo a la punta del pie
        }
        else
        {
            // Fallback: Si no tiene dedos configurados, usamos la dirección de avance local del pie
            segmentoPie = tPie.forward;
        }
        
        // Ángulo interno del tobillo (típicamente entre 90 y 110 grados en reposo)
        return Vector3.Angle(segmentoTibia, segmentoPie);
    }

    /// <summary>
    /// Calculates the elbow angle (flexion between the upper arm and lower arm).
    /// </summary>
    private float CalcularAnguloCodo(HumanBodyBones upperArm, HumanBodyBones lowerArm, HumanBodyBones hand)
    {
        Transform tUpperArm = animator.GetBoneTransform(upperArm);
        Transform tLowerArm = animator.GetBoneTransform(lowerArm);
        Transform tHand = animator.GetBoneTransform(hand);
        
        if (tUpperArm == null || tLowerArm == null || tHand == null) return 0f;
        
        Vector3 vectorUpperArm = tLowerArm.position - tUpperArm.position;
        Vector3 vectorLowerArm = tHand.position - tLowerArm.position;
        
        return Vector3.Angle(vectorUpperArm, vectorLowerArm);
    }

    /// <summary>
    /// Calculates the shoulder angle (abduction/flexion relative to the spine vertical).
    /// </summary>
    private float CalcularAnguloHombro(HumanBodyBones spine, HumanBodyBones hips, HumanBodyBones upperArm, HumanBodyBones lowerArm)
    {
        Transform tSpine = animator.GetBoneTransform(spine);
        Transform tHips = animator.GetBoneTransform(hips);
        Transform tUpperArm = animator.GetBoneTransform(upperArm);
        Transform tLowerArm = animator.GetBoneTransform(lowerArm);
        
        if (tSpine == null || tHips == null || tUpperArm == null || tLowerArm == null) return 0f;
        
        Vector3 vectorTorso = tSpine.position - tHips.position; // Torso vertical
        Vector3 vectorArm = tLowerArm.position - tUpperArm.position; // Brazo
        
        return Vector3.Angle(vectorTorso, vectorArm);
    }
}

internal static class RutasMoCap
{
    private static string CarpetaApp => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    public static string Auxiliares => Path.Combine(CarpetaApp, "codigos python");

    private static string Datos
    {
        get
        {
#if SINCO_DISTRIBUCION && !UNITY_EDITOR
            return Application.persistentDataPath;
#else
            return CarpetaApp;
#endif
        }
    }

    public static string Registros => Path.Combine(Datos, "Registros_MoCap");
    public static string Videos => Path.Combine(Datos, "Videos");
}
