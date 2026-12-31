using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System;
using System.Globalization;
using System.Threading.Tasks;
using Stopwatch = System.Diagnostics.Stopwatch;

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
    internal bool SesionGuardadaComparable => RutaSesionGuardada != null && angulosMedidos > 0;
    internal const string ListaParaGrabar = "Lista para grabar";
    public string EstadoGrabacion { get; private set; } = ListaParaGrabar;
    public bool Guardando => guardado != null;
    public bool PuedeReintentarGuardado => !estaGrabando && !Guardando && toma != null;
    public bool Ocupado => estaGrabando || Guardando;
    private const string PrefijoCsv = "SesionMoCap_";
    private double ultimoFotograma;
    private string timestampSesionActual = "";
    private string avisoGuardado;
    private int angulosMedidos, angulosMostrados;
    private double avisoRecuperacionHasta;
    private ulong faltantesAnteriores = ulong.MaxValue;
    private ulong recuperacionMostrada;
    private ulong cortesRecuperadosPendientes, cortesRecuperadosMostrados;
    private ControladorHuesosMoCap avatar;
    
    private TomaCsv toma;
    private Task<(string Ruta, string ErrorDiagnostico)> guardado;
    private Conexion conexionObservada;
    private string puertoObservado;
    private (long Instante, Conexion.DescartesPlayer Descartes) inicioObservacion;
    private const string SufijoDiagnostico = ".diagnostico.json";
    internal const string SufijoContinuidad = ".continuidad.tsv";
    private RegistroLecturaToma registroToma;
    private int ordenPose;
    private readonly List<(double Inicio, double Fin)> pausas = new List<(double, double)>();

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
    
    private sealed class ColumnaAngulo
    {
        public string nombre;
        public System.Func<float> calcular;
        public int huesosRequeridos;
        public int ultimaFila;
    }
    private sealed class SensorGrabado
    {
        public string mac, nombre;
        public HumanBodyBones huesoMedido;
        public int mascaraHueso, indice, ultimaPose, ultimoEuler;
        public long ultimaTrama;
        public int epocaTrama;
        public double llegadaPose;
        public IMUData poseVigente;
        public readonly ContinuidadToma continuidad = new ContinuidadToma();
        public long tramasAceptadas;
    }

    private readonly List<ColumnaAngulo> columnasAngulosActivas = new List<ColumnaAngulo>();
    private readonly List<SensorGrabado> sensoresGrabados = new List<SensorGrabado>();
    private readonly Dictionary<string, SensorGrabado> sensoresPorMac = new Dictionary<string, SensorGrabado>();
    private SensorGrabado tramaActual;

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
        avisoGuardado = null;
        angulosMedidos = angulosMostrados = 0;

        if (animator == null || !animator.isHuman)
        {
            EstadoGrabacion = "No se pudo iniciar la grabación";
            UnityEngine.Debug.LogError("<color=red>[CSV]</color> No se encontró un Animator Humanoid para extraer los huesos.");
            return;
        }

        sensoresGrabados.Clear();
        sensoresPorMac.Clear();
        registroToma = null;
        ordenPose = 0;
        pausas.Clear();
        avatar = animator.GetComponent<ControladorHuesosMoCap>();
        var huesosAsignados = new HashSet<HumanBodyBones>();
        if (configuracionSensores?.sensores != null)
        {
            foreach (var slot in configuracionSensores.sensores)
            {
                string mac = MacConfigurada(slot);
                if (mac == null || sensoresPorMac.ContainsKey(mac)) continue;
                var hueso = slot.HuesoAsociado == HumanBodyBones.LastBone
                    ? ControladorHuesosMoCap.MapearNombreAHueso(slot.Nombre) : slot.HuesoAsociado;
                var sensor = new SensorGrabado
                {
                    mac = mac, nombre = string.IsNullOrWhiteSpace(slot.Nombre) ? mac : slot.Nombre,
                    huesoMedido = hueso, indice = sensoresGrabados.Count
                };
                sensoresGrabados.Add(sensor);
                sensoresPorMac.Add(mac, sensor);
                huesosAsignados.Add(hueso);
                for (int i = 0; i <= (int)HuesoEsquema.ManoDerecha; i++)
                    if (hueso == HuesoDeEsquema((HuesoEsquema)i)) sensor.mascaraHueso |= 1 << i;
            }
        }

        if (sensoresGrabados.Count == 0 || sistemaConexion == null)
        {
            EstadoGrabacion = "Asigna al menos un sensor para grabar.";
            Debug.LogWarning("[CSV] No se inició la grabación: falta una asignación o la conexión.");
            return;
        }

#if !SINCO_DISTRIBUCION
        if (GrabadorVideoMoCap.Instancia == null)
        {
            gameObject.AddComponent<GrabadorVideoMoCap>();
        }
#endif
        
        columnasAngulosActivas.Clear();
        var plan = EsquemaAngulos.Planificar((huesosAsignados, animator), TieneSenal, ExisteHueso);
        foreach (var columna in plan)
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = columna.Nombre, calcular = FuncionAngulo(columna.Columna),
                huesosRequeridos = columna.HuesosRequeridos
            });

        // Generar la cabecera dinámica desde el contrato de sesión.
        var nombresAngulos = new List<string>(columnasAngulosActivas.Count);
        foreach (var ang in columnasAngulosActivas) nombresAngulos.Add(ang.nombre);
        var nombresSensores = new List<string>(sensoresGrabados.Count);
        foreach (var sensor in sensoresGrabados) nombresSensores.Add(sensor.nombre);
        string cabecera = EsquemaSesion.Cabecera(nombresAngulos, nombresSensores, SinCargaExterna);

        toma = new TomaCsv(columnasAngulosActivas.Count + sensoresGrabados.Count * 3, cabecera, SinCargaExterna,
            true, Guid.NewGuid().ToString("N"));
        RegistrarFilaVacia(0);
        idPerfil = PerfilToma == null ? "" : PerfilToma.name;
        nombrePerfil = PerfilToma == null ? "" : PerfilToma.Nombre;

        conexionObservada = sistemaConexion;
        puertoObservado = conexionObservada.portName;
        inicioObservacion = conexionObservada.AbrirRegistroToma();
        conexionObservada.TramaDecodificada += RegistrarTrama;
        conexionObservada.TramaAceptada += ContarTramaAceptada;
        ultimoFotograma = 0;
        faltantesAnteriores = ulong.MaxValue;
        recuperacionMostrada = 0;
        cortesRecuperadosPendientes = cortesRecuperadosMostrados = 0;
        avisoRecuperacionHasta = 0;
        estaGrabando = true;
        MostrarContinuidad(0);

        timestampSesionActual = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff", CultureInfo.InvariantCulture);

        // Iniciar simultáneamente la grabación de video del modelo 3D
        if (GrabadorVideoMoCap.Instancia != null)
        {
            GrabadorVideoMoCap.Instancia.IniciarGrabacionVideo(timestampSesionActual);
        }

        if (textoBotonGrabacion != null) textoBotonGrabacion.text = "Detener Grabación";
        UnityEngine.Debug.Log($"<color=red>● [CSV & VIDEO]</color> Grabación INICIADA ({columnasAngulosActivas.Count} articulaciones y {sensoresGrabados.Count} sensores asignados)...");
    }

    private string ResumenAngulos() => angulosMedidos == 0 ? "Solo telemetría" :
        angulosMedidos == 1 ? "1 ángulo" : $"{angulosMedidos} ángulos";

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

        var finObservacion = conexionObservada.CerrarRegistroToma();
        registroToma = finObservacion.Registro;
        double fin = SegundosToma(registroToma.Fin);
        RegistrarPausa(fin);
        DesvincularObservacion();
        estaGrabando = false;
        if (textoBotonGrabacion != null) textoBotonGrabacion.text = "Iniciar Grabación";
        UnityEngine.Debug.Log("<color=yellow>■ [CSV & VIDEO]</color> Grabación DETENIDA.");

        if (GrabadorVideoMoCap.Instancia != null)
            GrabadorVideoMoCap.Instancia.DetenerCapturaVideo();

        if (registroToma.Lineas.Count == 0)
        {
            TerminarSinMuestras();
            return;
        }
        if (fin > ultimoFotograma) RegistrarFilaVacia(fin);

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
            duracionObservadaSegundos = fin,
            motivoCorte = "Normal",
            filasPublicadas = toma.Filas,
            filasRecortadas = 0,
            sensores = sensores,
            descartesPlayer = finObservacion.Descartes.Desde(inicioObservacion.Descartes),
            alcance = "Ventana del Player hasta detener. Las tramas aceptadas para pose no son filas del CSV. " +
                "Los descartes del Player son globales de la conexión durante la ventana (sin avisos conocidos del firmware); " +
                "no miden pérdidas de radio, firmware, USB ni driver."
        };
        IniciarGuardado();
    }

    private double SegundosToma(long ticks) => (ticks - inicioObservacion.Instante) / (double)Stopwatch.Frequency;

    private void RegistrarTrama(string mac, string texto, uint? timestamp, long ticks)
    {
        tramaActual = null;
        if (ticks < inicioObservacion.Instante || !sensoresPorMac.TryGetValue(mac, out var sensor)) return;
        double llegada = SegundosToma(ticks);
        int epoca = conexionObservada.EpocaSerie;
        ulong mascara = 1UL << sensor.indice;
        if (sensor.ultimaTrama != 0 && sensor.epocaTrama == epoca &&
            (faltantesAnteriores & mascara) == 0 && !sensor.continuidad.TieneSenal(llegada) &&
            conexionObservada.HuboCorteModulo(sensor.ultimaTrama, ticks, epoca,
                linea => DecodificarAsignada(linea, out _) == sensor))
            cortesRecuperadosPendientes |= mascara;
        if (sensor.continuidad.Recibir(llegada, timestamp, epoca)) sensor.ultimaPose = 0;
        sensor.ultimaTrama = ticks;
        sensor.epocaTrama = epoca;
        tramaActual = sensor;
    }

    private void ContarTramaAceptada(string mac)
    {
        if (tramaActual == null || tramaActual.mac != mac) return;
        tramaActual.tramasAceptadas++;
        tramaActual.ultimaPose = ++ordenPose;
        tramaActual.llegadaPose = tramaActual.continuidad.UltimaLlegada;
        tramaActual = null;
    }

    private void DesvincularObservacion()
    {
        if (ReferenceEquals(conexionObservada, null)) return;
        conexionObservada.TramaDecodificada -= RegistrarTrama;
        conexionObservada.TramaAceptada -= ContarTramaAceptada;
        if (estaGrabando && registroToma == null) conexionObservada.CerrarRegistroToma();
        conexionObservada = null;
        tramaActual = null;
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
        registroToma = null;
        if (GrabadorVideoMoCap.Instancia != null)
            GrabadorVideoMoCap.Instancia.FinalizarVideo($"{timestampSesionActual}_solo-video_{Guid.NewGuid():N}");
    }

    private void TerminarSinMuestras()
    {
        DescartarToma();
        EstadoGrabacion = "Sin muestras. No se guardó un CSV.";
        Debug.LogWarning("[CSV] No se creó un CSV: no hay muestras.");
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
            if (ruta == null) return ((string)null, (string)null);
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

    private string PublicarCsv(TomaCsv pendiente, string registros, string videos, string id)
    {
        Directory.CreateDirectory(registros);
        string temporal = Path.Combine(registros, $".sesion-{Guid.NewGuid():N}.tmp");
        string temporalContinuidad = Path.Combine(registros, $".continuidad-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var salida = AbrirTemporal(temporal))
                pendiente.Escribir(salida);
            using (var salida = AbrirTemporal(temporalContinuidad))
                if (!EscribirContinuidad(salida, pendiente.IdContinuidad)) return null;

            for (int sufijo = 0; ; sufijo++)
            {
                string candidato = sufijo == 0 ? id : $"{id}_{sufijo.ToString(CultureInfo.InvariantCulture)}";
                string video = Path.Combine(videos, $"MoCap_Video_{candidato}.mp4");
                string ruta = Path.Combine(registros, $"{PrefijoCsv}{candidato}.csv");
                string continuidad = Path.ChangeExtension(ruta, $"{pendiente.IdContinuidad}{SufijoContinuidad}");
                if (Existe(video) || Existe(ruta) || Existe(continuidad) ||
                    Existe(Path.ChangeExtension(ruta, SufijoDiagnostico)))
                    continue;

                FileStream reservado;
                try
                {
                    reservado = new FileStream(continuidad, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                }
                catch (IOException) when (Existe(continuidad))
                {
                    continue;
                }

                try
                {
                    using (reservado)
                    using (var fuente = File.OpenRead(temporalContinuidad))
                        fuente.CopyTo(reservado);
                    // Solo este CSV contiene el ID que vincula ese compañero. Si
                    // un escritor externo ocupa el nombre, su CSV no lo referencia.
                    File.Move(temporal, ruta);
                    return ruta;
                }
                catch (IOException) when (Existe(ruta))
                {
                    if (!EliminarTemporal(continuidad))
                        Debug.LogWarning($"[CSV] No se pudo retirar la continuidad huérfana {Path.GetFileName(continuidad)}.");
                }
                catch
                {
                    EliminarTemporal(continuidad);
                    throw;
                }
            }
        }
        finally
        {
            EliminarTemporal(temporal);
            EliminarTemporal(temporalContinuidad);
        }
    }

    private static StreamWriter AbrirTemporal(string ruta) =>
        new StreamWriter(new FileStream(ruta, FileMode.CreateNew, FileAccess.Write, FileShare.None));

    private bool EscribirContinuidad(TextWriter salida, string id)
    {
        salida.WriteLine("version\ttipo\tslot\tmac\tinicio(s)\tfin(s)\treceptor(ms)\ttrama\treceptorFin(ms)\tmotivo\tidContinuidad");
        var estados = new Dictionary<string, ContinuidadToma>();
        foreach (var sensor in sensoresGrabados)
        {
            estados.Add(sensor.mac, new ContinuidadToma());
            EscribirEvento(salida, id, "modulo", sensor);
        }
        bool hayTramas = false;
        foreach (var linea in registroToma.Lineas)
        {
            var sensor = DecodificarAsignada(linea.Texto, out uint? timestamp);
            if (sensor == null) continue;
            double llegada = SegundosToma(linea.Llegada);
            estados[sensor.mac].Recibir(llegada, timestamp, linea.Epoca);
            EscribirEvento(salida, id, "trama", sensor, llegada, null, timestamp, linea.Texto);
            hayTramas = true;
        }
        if (!hayTramas) return false;
        foreach (var omitida in registroToma.OmitidasPose)
        {
            var sensor = DecodificarAsignada(omitida.Texto, out uint? timestamp);
            if (sensor != null)
                EscribirEvento(salida, id, "omitida_pose", sensor, SegundosToma(omitida.Llegada),
                    timestamp: timestamp, motivo: omitida.Motivo);
        }
        foreach (var pausa in pausas)
            EscribirEvento(salida, id, "pausa_proceso", null, pausa.Inicio, pausa.Fin);
        foreach (var tramo in registroToma.SinLectura)
            EscribirEvento(salida, id, "sin_lectura", null, SegundosToma(tramo.Inicio), SegundosToma(tramo.Fin));
        bool conHuecos = pausas.Count != 0 || registroToma.SinLectura.Count != 0;
        foreach (var sensor in sensoresGrabados)
        {
            var estado = estados[sensor.mac];
            estado.Cerrar(SegundosToma(registroToma.Fin));
            foreach (var corte in estado.CortesReceptor)
                EscribirEvento(salida, id, "corte_receptor", sensor, corte.Inicio, corte.Fin,
                    corte.ReceptorInicio, timestampFin: corte.ReceptorFin);
            conHuecos |= estado.CortesReceptor.Count != 0;
            foreach (var hueco in estado.Huecos)
            {
                conHuecos |= hueco.Fin - hueco.Inicio >= ContinuidadToma.MaxEdadMuestra;
                double inicio = hueco.Inicio;
                foreach (var tramo in registroToma.SinLectura)
                {
                    double desde = SegundosToma(tramo.Inicio), hasta = SegundosToma(tramo.Fin);
                    if (hasta <= inicio) continue;
                    if (desde >= hueco.Fin) break;
                    if (desde > inicio) EscribirEvento(salida, id, "sin_tramas", sensor, inicio, desde);
                    EscribirEvento(salida, id, "sin_observacion", sensor, Math.Max(inicio, desde), Math.Min(hasta, hueco.Fin));
                    inicio = Math.Min(hasta, hueco.Fin);
                }
                if (inicio < hueco.Fin)
                    EscribirEvento(salida, id, "sin_tramas", sensor, inicio, hueco.Fin);
            }
        }
        avisoGuardado = conHuecos ? "La toma conserva huecos o pausas registrados." : null;
        return true;
    }

    private SensorGrabado DecodificarAsignada(string texto, out uint? timestamp)
    {
        timestamp = null;
        try
        {
            var datos = DecodificadorTelemetria.Decodificar(texto, out timestamp);
            return datos != null && sensoresPorMac.TryGetValue(datos.mac, out var sensor) ? sensor : null;
        }
        catch (Exception ex) when (ex is FormatException || ex is OverflowException || ex is ArgumentException)
        {
            return null; // Mismo rechazo de entrada que en la ruta de pose.
        }
    }

    private static void EscribirEvento(TextWriter salida, string id, string tipo, SensorGrabado sensor,
        double? inicio = null, double? fin = null, uint? timestamp = null, string linea = null,
        uint? timestampFin = null, string motivo = null)
    {
        string Campo(string valor) => valor == null ? "" : "\"" + valor.Replace("\"", "\"\"") + "\"";
        salida.Write("1\t");
        salida.Write(tipo);
        salida.Write('\t');
        salida.Write(Campo(sensor?.nombre));
        salida.Write('\t');
        salida.Write(sensor?.mac);
        salida.Write('\t');
        salida.Write(inicio?.ToString("F6", CultureInfo.InvariantCulture));
        salida.Write('\t');
        salida.Write(fin?.ToString("F6", CultureInfo.InvariantCulture));
        salida.Write('\t');
        salida.Write(timestamp?.ToString(CultureInfo.InvariantCulture));
        salida.Write('\t');
        salida.Write(Campo(linea));
        salida.Write('\t');
        salida.Write(timestampFin?.ToString(CultureInfo.InvariantCulture));
        salida.Write('\t');
        salida.Write(motivo);
        salida.Write('\t');
        salida.WriteLine(id);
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

    private static bool EliminarTemporal(string temporal)
    {
        try { File.Delete(temporal); return true; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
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

        if (ruta == null)
        {
            TerminarSinMuestras();
            return;
        }
        RutaSesionGuardada = ruta;
        toma = null;
        registroToma = null;
        EstadoGrabacion = $"Sesión guardada · {ResumenAngulos()}";
        if (avisoGuardado != null) EstadoGrabacion += "\n" + avisoGuardado;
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

        double ahora = SegundosToma(Stopwatch.GetTimestamp());
        RegistrarPausa(ahora);
        RegistrarFrame(ahora);
        MostrarContinuidad(ahora);
        ultimoFotograma = ahora;
    }

    private void RegistrarPausa(double ahora)
    {
        if (ahora - ultimoFotograma < ContinuidadToma.MaxEdadMuestra) return;
        pausas.Add((ultimoFotograma, ahora));
        RegistrarFilaVacia((ultimoFotograma + ahora) / 2);
    }

    private void MostrarContinuidad(double ahora)
    {
        ulong todos = (1UL << sensoresGrabados.Count) - 1;
        ulong faltantes = 0;
        foreach (var sensor in sensoresGrabados)
            if (!sensor.continuidad.TieneSenal(ahora)) faltantes |= 1UL << sensor.indice;

        ulong recuperados = faltantesAnteriores & todos & ~faltantes;
        if ((recuperados | cortesRecuperadosPendientes) != 0) avisoRecuperacionHasta = ahora + 3;
        ulong mostrarRecuperados = ahora < avisoRecuperacionHasta
            ? (recuperacionMostrada | recuperados) & ~faltantes : 0;
        ulong mostrarCortes = ahora < avisoRecuperacionHasta
            ? (cortesRecuperadosMostrados | cortesRecuperadosPendientes) & ~faltantes : 0;
        cortesRecuperadosPendientes = 0;
        if (faltantes == faltantesAnteriores && mostrarRecuperados == recuperacionMostrada &&
            mostrarCortes == cortesRecuperadosMostrados && angulosMostrados == angulosMedidos) return;

        faltantesAnteriores = faltantes;
        recuperacionMostrada = mostrarRecuperados;
        cortesRecuperadosMostrados = mostrarCortes;
        angulosMostrados = angulosMedidos;
        EstadoGrabacion = $"Grabando · {ResumenAngulos()}";
        if (faltantes != 0)
        {
            EstadoGrabacion += faltantes == todos ? "\nSin señal: todos los módulos" :
                $"\nSeñal parcial: {Nombres(faltantes)}";
        }
        if (mostrarRecuperados != 0)
            EstadoGrabacion += mostrarRecuperados == todos ? "\nSeñal recuperada: todos" :
                $"\nSeñal recuperada: {Nombres(mostrarRecuperados)}";
        if (mostrarCortes != 0)
            EstadoGrabacion += $"\nCorte detectado y recuperado: {Nombres(mostrarCortes)}";
    }

    private string Nombres(ulong mascara)
    {
        var nombres = new List<string>();
        foreach (var sensor in sensoresGrabados)
            if ((mascara & (1UL << sensor.indice)) != 0) nombres.Add(sensor.nombre);
        return string.Join(", ", nombres);
    }

    private (float[] Fila, int Columna) RegistrarFilaVacia(double tiempo)
    {
        float[] fila = toma.AgregarFila(out int inicio);
        fila[inicio + 1] = (float)tiempo;
        int columna = inicio + 2;
        for (int i = 0; i < columnasAngulosActivas.Count + sensoresGrabados.Count * 3; i++)
            fila[columna + i] = float.NaN;
        return (fila, columna);
    }

    private void RegistrarFrame(double ahora)
    {
        var (fila, columna) = RegistrarFilaVacia(ahora);
        int huesosVigentes = 0;
        foreach (var sensor in sensoresGrabados)
        {
            sensor.poseVigente = null;
            if (sensor.ultimaPose == 0 || ahora - sensor.llegadaPose >= ContinuidadToma.MaxEdadMuestra ||
                !TryLeerSensor(sensor.mac, out var datos)) continue;
            sensor.poseVigente = datos;
            if (avatar != null && avatar.PuedeAplicarOrientacion(sensor.huesoMedido, sensor.mac, datos))
                huesosVigentes |= sensor.mascaraHueso;
        }

        foreach (var ang in columnasAngulosActivas)
        {
            int nuevos = 0;
            foreach (var sensor in sensoresGrabados)
                if (sensor.poseVigente != null && sensor.ultimaPose > ang.ultimaFila)
                    nuevos |= sensor.mascaraHueso;
            if ((huesosVigentes & nuevos & ang.huesosRequeridos) == ang.huesosRequeridos)
            {
                float valor = ang.calcular();
                if (float.IsFinite(valor))
                {
                    fila[columna] = valor;
                    if (ang.ultimaFila == 0) angulosMedidos++;
                    ang.ultimaFila = ordenPose;
                }
            }
            columna++;
        }

        foreach (var sensor in sensoresGrabados)
        {
            if (sensor.poseVigente is IMUData datos && sensor.ultimaPose > sensor.ultimoEuler)
            {
                Vector3 euler = new Quaternion(datos.qx, datos.qy, datos.qz, datos.qw).eulerAngles;
                fila[columna] = euler.x;
                fila[columna + 1] = euler.y;
                fila[columna + 2] = euler.z;
                sensor.ultimoEuler = sensor.ultimaPose;
            }
            columna += 3;
        }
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
