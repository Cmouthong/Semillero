using UnityEngine;
using System.IO;
using System.Collections.Generic;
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
    internal PerfilEjercicio PerfilToma { get; set; }
    private string idPerfil, nombrePerfil;
    public string RutaSesionGuardada { get; private set; }
    internal bool SesionGuardadaComparable => RutaSesionGuardada != null && columnasAngulosActivas.Count > 0;
    internal const string ListaParaGrabar = "Lista para grabar";
    public string EstadoGrabacion { get; private set; } = ListaParaGrabar;
    public bool Guardando => guardado != null;
    public bool PuedeReintentarGuardado => !estaGrabando && !Guardando && toma != null;
    public bool Ocupado => estaGrabando || Guardando;
    private const string PrefijoCsv = "SesionMoCap_";
    private float tiempoInicioGrabacion = 0f;
    private double ultimoFotograma;
    private string timestampSesionActual = "";
    private string motivoInterrupcion;
    private float instanteRecorte;
    private ControladorHuesosMoCap avatar;
    
    private TomaCsv toma;
    private Task<(string Ruta, string ErrorDiagnostico)> guardado;
    private Conexion conexionObservada;
    private string puertoObservado;
    private (long Instante, Conexion.DescartesPlayer Descartes) inicioObservacion;
    private const string SufijoDiagnostico = ".diagnostico.json";

    [Serializable]
    private struct SensorDiagnostico
    {
        public string slot, mac;
        public long tramasAceptadas;
    }

    [Serializable]
    private struct DiagnosticoToma
    {
        public int versionEsquema;
        public string csv, versionSinco, versionUnity, puertoAlInicio, motivoCorte, alcance;
        public double duracionObservadaSegundos;
        public int filasPublicadas, filasRecortadas;
        public Conexion.DescartesPlayer descartesPlayer;
        public SensorDiagnostico[] sensores;
    }

    private DiagnosticoToma diagnosticoToma;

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
        DesvincularObservacion();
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
        public long tramasAceptadas;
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

    internal bool TieneOrientacionVigente(HumanBodyBones hueso, string clave, ControladorHuesosMoCap controlador)
    {
        if (configuracionSensores?.sensores == null || controlador == null) return false;
        foreach (var slot in configuracionSensores.sensores)
        {
            string mac = ObtenerMacDelSensor(slot, hueso, clave);
            if (mac != null && TryLeerSensor(mac, out IMUData datos) &&
                controlador.PuedeAplicarOrientacion(hueso, mac, datos))
                return true;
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
            sistemaConexion.TryObtenerLecturaReciente(mac, ContinuidadToma.MaxEdadMuestra, out datos);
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
        
        columnasAngulosActivas.Clear();
        var plan = EsquemaAngulos.Planificar((huesosConSenal, animator), TieneSenal, ExisteHueso);
        foreach (var columna in plan)
            columnasAngulosActivas.Add(new ColumnaAngulo { nombre = columna.Nombre, calcular = FuncionAngulo(columna.Columna) });

        // Generar la cabecera dinámica desde el contrato de sesión.
        var nombresAngulos = new List<string>(columnasAngulosActivas.Count);
        foreach (var ang in columnasAngulosActivas) nombresAngulos.Add(ang.nombre);
        var nombresSensores = new List<string>(sensoresGrabados.Count);
        foreach (var sensor in sensoresGrabados) nombresSensores.Add(sensor.nombre);
        string cabecera = EsquemaSesion.Cabecera(nombresAngulos, nombresSensores, SinCargaExterna);

        toma = new TomaCsv(columnasAngulosActivas.Count + sensoresGrabados.Count * 3, cabecera, SinCargaExterna);
        idPerfil = PerfilToma == null ? "" : PerfilToma.name;
        nombrePerfil = PerfilToma == null ? "" : PerfilToma.Nombre;

        conexionObservada = sistemaConexion;
        puertoObservado = conexionObservada.portName;
        inicioObservacion = conexionObservada.MarcarDiagnostico();
        conexionObservada.TramaAceptada += ContarTramaAceptada;
        tiempoInicioGrabacion = Time.time;
        ultimoFotograma = Time.realtimeSinceStartupAsDouble;
        estaGrabando = true;
        EstadoGrabacion = $"Grabando · {sensoresGrabados.Count} sensores\n{ResumenAngulos()}";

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

    private static readonly Func<(HashSet<HumanBodyBones> senal, Animator avatar), HuesoEsquema, bool> TieneSenal =
        (contexto, hueso) => contexto.senal.Contains(HuesoDeEsquema(hueso));
    private static readonly Func<(HashSet<HumanBodyBones> senal, Animator avatar), HuesoEsquema, bool> ExisteHueso =
        (contexto, hueso) => contexto.avatar.GetBoneTransform(HuesoDeEsquema(hueso)) != null;

    internal int ContarAngulosPosibles(HashSet<HumanBodyBones> huesosConSenal) =>
        animator != null && animator.isHuman ? EsquemaAngulos.Contar((huesosConSenal, animator), TieneSenal, ExisteHueso) : 0;

    private static HumanBodyBones HuesoDeEsquema(HuesoEsquema hueso)
    {
        switch (hueso)
        {
            case HuesoEsquema.Pelvis: return HumanBodyBones.Hips;
            case HuesoEsquema.Espalda: return HumanBodyBones.Spine;
            case HuesoEsquema.MusloIzquierdo: return HumanBodyBones.LeftUpperLeg;
            case HuesoEsquema.PiernaIzquierda: return HumanBodyBones.LeftLowerLeg;
            case HuesoEsquema.PieIzquierdo: return HumanBodyBones.LeftFoot;
            case HuesoEsquema.DedosIzquierdos: return HumanBodyBones.LeftToes;
            case HuesoEsquema.MusloDerecho: return HumanBodyBones.RightUpperLeg;
            case HuesoEsquema.PiernaDerecha: return HumanBodyBones.RightLowerLeg;
            case HuesoEsquema.PieDerecho: return HumanBodyBones.RightFoot;
            case HuesoEsquema.DedosDerechos: return HumanBodyBones.RightToes;
            case HuesoEsquema.BrazoIzquierdo: return HumanBodyBones.LeftUpperArm;
            case HuesoEsquema.AntebrazoIzquierdo: return HumanBodyBones.LeftLowerArm;
            case HuesoEsquema.ManoIzquierda: return HumanBodyBones.LeftHand;
            case HuesoEsquema.BrazoDerecho: return HumanBodyBones.RightUpperArm;
            case HuesoEsquema.AntebrazoDerecho: return HumanBodyBones.RightLowerArm;
            case HuesoEsquema.ManoDerecha: return HumanBodyBones.RightHand;
            default: throw new ArgumentOutOfRangeException(nameof(hueso));
        }
    }

    private Func<float> FuncionAngulo(ColumnaAngular columna)
    {
        const HumanBodyBones pelvis = HumanBodyBones.Hips, espalda = HumanBodyBones.Spine;
        switch (columna)
        {
            case ColumnaAngular.CaderaPromedio:
                return () => (CalcularAnguloCadera(espalda, pelvis, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg) +
                    CalcularAnguloCadera(espalda, pelvis, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg)) / 2f;
            case ColumnaAngular.CaderaIzquierda:
                return () => CalcularAnguloCadera(espalda, pelvis, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg);
            case ColumnaAngular.CaderaDerecha:
                return () => CalcularAnguloCadera(espalda, pelvis, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg);
            case ColumnaAngular.RodillaIzquierda:
                return () => CalcularAnguloRodilla(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            case ColumnaAngular.TobilloIzquierda:
                return () => CalcularAnguloTobillo(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes);
            case ColumnaAngular.RodillaDerecha:
                return () => CalcularAnguloRodilla(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
            case ColumnaAngular.TobilloDerecha:
                return () => CalcularAnguloTobillo(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes);
            case ColumnaAngular.HombroIzquierda:
                return () => CalcularAnguloHombro(espalda, pelvis, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm);
            case ColumnaAngular.CodoIzquierda:
                return () => CalcularAnguloCodo(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            case ColumnaAngular.HombroDerecha:
                return () => CalcularAnguloHombro(espalda, pelvis, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm);
            case ColumnaAngular.CodoDerecha:
                return () => CalcularAnguloCodo(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            default:
                throw new ArgumentOutOfRangeException(nameof(columna));
        }
    }

    public void DetenerGrabacion()
    {
        if (!estaGrabando) return;

        RevisarSenalDeLaToma();
        var finObservacion = conexionObservada.MarcarDiagnostico();
        DesvincularObservacion();
        int filasAntesDelCorte = toma.Filas;
        // Quitar también las filas escritas mientras la última muestra aún contaba como reciente.
        if (motivoInterrupcion != null) toma.Recortar(instanteRecorte);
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

        var sensores = new SensorDiagnostico[sensoresGrabados.Count];
        for (int i = 0; i < sensores.Length; i++)
        {
            var sensor = sensoresGrabados[i];
            sensores[i] = new SensorDiagnostico
                { slot = sensor.nombre, mac = sensor.mac, tramasAceptadas = sensor.tramasAceptadas };
        }
        diagnosticoToma = new DiagnosticoToma
        {
            versionEsquema = ContratoSesion.VersionDiagnostico,
            versionSinco = Application.version,
            versionUnity = Application.unityVersion,
            puertoAlInicio = puertoObservado,
            duracionObservadaSegundos = (finObservacion.Instante - inicioObservacion.Instante) /
                (double)System.Diagnostics.Stopwatch.Frequency,
            motivoCorte = motivoInterrupcion ?? "Normal",
            filasPublicadas = toma.Filas,
            filasRecortadas = filasAntesDelCorte - toma.Filas,
            sensores = sensores,
            descartesPlayer = finObservacion.Descartes.Desde(inicioObservacion.Descartes),
            alcance = "Ventana del Player hasta detener o decidir el corte. Las tramas aceptadas no son filas del CSV. " +
                "Los descartes del Player son globales de la conexión durante la ventana (sin avisos conocidos del firmware); " +
                "no miden pérdidas de radio, firmware, USB ni driver. Las filas recortadas son del grabador."
        };
        IniciarGuardado();
    }

    private void ContarTramaAceptada(string mac)
    {
        foreach (var sensor in sensoresGrabados)
            if (sensor.mac == mac) sensor.tramasAceptadas++;
    }

    private void DesvincularObservacion()
    {
        if (ReferenceEquals(conexionObservada, null)) return;
        conexionObservada.TramaAceptada -= ContarTramaAceptada;
        conexionObservada = null;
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
        DiagnosticoToma diagnostico = diagnosticoToma;
        string registros = RutasMoCap.Registros;
        string videos = RutasMoCap.Videos;
        string id = timestampSesionActual;
        EstadoGrabacion = "Guardando CSV…";
        if (textoBotonGrabacion != null) textoBotonGrabacion.text = EstadoGrabacion;
        guardado = Task.Run(() =>
        {
            string ruta = PublicarCsv(pendiente, registros, videos, id);
            HistorialSesiones.Registrar(registros, ruta, idPerfil, nombrePerfil, Debug.LogWarning);
            try
            {
                PublicarDiagnostico(diagnostico, ruta);
                return (ruta, (string)null);
            }
            catch (Exception ex)
            {
                return (ruta, ex.Message);
            }
        });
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
                if (Existe(video) || Existe(ruta) || Existe(Path.ChangeExtension(ruta, SufijoDiagnostico)))
                    continue;
                try
                {
                    File.Move(temporal, ruta);
                    return ruta;
                }
                catch (IOException) when (Existe(ruta))
                {
                    // Otra toma publicó ese nombre después de nuestra comprobación.
                }
            }
        }
        catch
        {
            EliminarTemporal(temporal);
            throw;
        }
    }

    private static bool Existe(string ruta) => File.Exists(ruta) || Directory.Exists(ruta);

    private static void PublicarDiagnostico(DiagnosticoToma diagnostico, string rutaCsv)
    {
        string destino = Path.ChangeExtension(rutaCsv, SufijoDiagnostico);
        string temporal = Path.Combine(Path.GetDirectoryName(rutaCsv), $".diagnostico-{Guid.NewGuid():N}.tmp");
        var archivo = new FileStream(temporal, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (archivo)
            using (var salida = new StreamWriter(archivo))
            {
                var publicado = diagnostico;
                publicado.csv = Path.GetFileName(rutaCsv);
                salida.WriteLine(JsonUtility.ToJson(publicado, true));
            }

            // El CSV ya se publicó. Un destino ocupado entre ambos moves se conserva intacto.
            File.Move(temporal, destino);
        }
        catch
        {
            EliminarTemporal(temporal);
            throw;
        }
    }

    private static void EliminarTemporal(string temporal)
    {
        try { File.Delete(temporal); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void Update()
    {
        if (guardado?.IsCompleted == true) CompletarGuardado();
    }

    private void CompletarGuardado()
    {
        var tarea = guardado;
        guardado = null;
        string ruta;
        string errorDiagnostico;
        try
        {
            (ruta, errorDiagnostico) = tarea.GetAwaiter().GetResult();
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
        if (errorDiagnostico != null)
        {
            EstadoGrabacion += "\nNo se pudo guardar el diagnóstico.";
            Debug.LogWarning($"[CSV] No se pudo guardar el diagnóstico de {Path.GetFileName(ruta)}: {errorDiagnostico}");
        }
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

        DetenerGrabacion();
        Debug.LogWarning($"[CSV] Grabación detenida. {motivoInterrupcion}.");
    }

    private bool RevisarSenalDeLaToma()
    {
        if (motivoInterrupcion != null) return false;

        // Unity fecha la telemetría al procesarla. Una pausa del Editor puede
        // dejar un hueco en la pose aunque el receptor haya seguido enviando.
        var continuidad = new ContinuidadToma(Time.realtimeSinceStartupAsDouble, ultimoFotograma);
        if (continuidad.HayPausa)
        {
            foreach (var sensor in sensoresGrabados)
                continuidad.RegistrarUltimaMuestraEnPausa(sensor.ultimaMuestra);
        }
        else
        {
            foreach (var sensor in sensoresGrabados)
            {
                bool conSenal = TryLeerSensor(sensor.mac, out IMUData datos);
                float instante = conSenal ? sistemaConexion.UltimaVezVisto[sensor.mac] : sensor.ultimaMuestra;
                bool sinOrientacion = conSenal && sensor.huesoMedido != HumanBodyBones.LastBone &&
                    (avatar == null || !avatar.PuedeAplicarOrientacion(sensor.huesoMedido, sensor.mac, datos));
                if (!continuidad.RevisarSensor(sensor.nombre, sensor.ultimaMuestra, conSenal, instante, sinOrientacion))
                    continue;

                sensor.datos = datos;
                sensor.ultimaMuestra = instante;
            }
        }

        var (continuar, motivo, corte) = continuidad.ObtenerDecision();
        if (continuar) return true;

        motivoInterrupcion = motivo;
        instanteRecorte = corte;
        return false;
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
