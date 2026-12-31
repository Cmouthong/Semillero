using UnityEngine;
using System.IO.Ports;
using System.Threading;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System;
using System.Globalization;
using System.IO;
using System.Text;
using Stopwatch = System.Diagnostics.Stopwatch;

[System.Serializable]
public class IMUData
{
    public string mac, id;
    public int c;
    public float ax, ay, az, gx, gy, gz, mx, my, mz;
    public float qx, qy, qz, qw;
    public float temp;
    [NonSerialized] internal bool muestraCruda;
    [NonSerialized] internal Quaternion? orientacionFija;
    [NonSerialized] internal Quaternion? orientacionEnEjesDelSensor;
    [NonSerialized] internal Quaternion? telemetriaSinMapa;
}

public class Conexion : MonoBehaviour
{
    [Header("Configuración del Puerto COM")]
    public string portName = "COM2";
    private const int BAUD_RATE = 1000000;

    [Header("Configuración de Sensores")]
    public SensorConfig configuracionSensores;
    internal bool UsaMontajeFijo { private get; set; }

    [Header("Mapeo de Ejes del Cuaternión ICM-20948 (Mano Derecha a Izquierda)")]
    [Tooltip("Asignación para el eje X (opciones: x, -x, y, -y, z, -z, w, -w)")]
    public string mapX = "x";
    [Tooltip("Asignación para el eje Y")]
    public string mapY = "y";
    [Tooltip("Asignación para el eje Z")]
    public string mapZ = "z";
    [Tooltip("Asignación para el eje W")]
    public string mapW = "w";

    private static float GetMappedAxis(Quaternion q, string eje)
    {
        return eje?.Trim().ToLowerInvariant() switch
        {
            "x" => q.x, "-x" => -q.x,
            "y" => q.y, "-y" => -q.y,
            "z" => q.z, "-z" => -q.z,
            "w" => q.w, "-w" => -q.w,
            _ => 0f
        };
    }

    private float GetMappedSensorValue(float x, float y, float z, string mapStr)
    {
        if (string.IsNullOrEmpty(mapStr)) return 0f;
        string clean = mapStr.Trim().ToLower();
        switch (clean)
        {
            case "x": return x;
            case "-x": return -x;
            case "y": return y;
            case "-y": return -y;
            case "z": return z;
            case "-z": return -z;
            default: return 0f;
        }
    }

    internal enum EstadoPuerto { SinSeleccion, Abriendo, NoDisponible, Ocupado, NoAbierto, Abierto }

    private sealed class LecturaSerie
    {
        public readonly ConcurrentQueue<(string Texto, long Llegada)> lineas =
            new ConcurrentQueue<(string Texto, long Llegada)>();
        public Thread hilo;
        public volatile bool detener;
        public volatile EstadoPuerto estado = EstadoPuerto.Abriendo;
        public EstadoPuerto estadoPublicado = EstadoPuerto.Abriendo;
        public string error;
        public int epoca;
    }

    // Un cambio de escena puede crear otra instancia antes de que termine Dispose.
    private static readonly ConcurrentDictionary<string, LecturaSerie> puertosEnUso =
        new ConcurrentDictionary<string, LecturaSerie>(StringComparer.OrdinalIgnoreCase);
    private LecturaSerie lectura;
    private bool aperturaPendiente;
    private float ultimaTramaValida = float.NegativeInfinity;
    private float lastParseErrorTime = 0f;

    [Serializable]
    internal struct DescartesPlayer
    {
        public long lineasExcedidas, fragmentosAlCerrar;
        public long lineasPorSaturacion, lineasPorReinicio, lineasAlCerrar;
        public long rechazosDecodificador, rechazosCuaternion, excepcionesProcesamiento;

        internal DescartesPlayer Desde(DescartesPlayer inicio) => new DescartesPlayer
        {
            lineasExcedidas = lineasExcedidas - inicio.lineasExcedidas,
            fragmentosAlCerrar = fragmentosAlCerrar - inicio.fragmentosAlCerrar,
            lineasPorSaturacion = lineasPorSaturacion - inicio.lineasPorSaturacion,
            lineasPorReinicio = lineasPorReinicio - inicio.lineasPorReinicio,
            lineasAlCerrar = lineasAlCerrar - inicio.lineasAlCerrar,
            rechazosDecodificador = rechazosDecodificador - inicio.rechazosDecodificador,
            rechazosCuaternion = rechazosCuaternion - inicio.rechazosCuaternion,
            excepcionesProcesamiento = excepcionesProcesamiento - inicio.excepcionesProcesamiento
        };
    }

    // Vive en Conexion, no en cada intento de apertura. Solo el hilo de Unity escribe los contadores del parser.
    private readonly object bloqueoContadoresSerie = new object();
    private DescartesPlayer descartes;
    internal event Action<string> TramaAceptada;
    // Una entrega del decodificador, incluso si el procesamiento de pose no prospera.
    internal event Action<string, string, uint?, long> TramaDecodificada;
    private long llegadaLinea;
    private int epocaSerie;
    private RegistroLecturaToma registroToma;
    internal int EpocaSerie => lectura?.epoca ?? 0;

    internal (long Instante, DescartesPlayer Descartes) MarcarDiagnostico()
    {
        lock (bloqueoContadoresSerie)
            return (System.Diagnostics.Stopwatch.GetTimestamp(), descartes);
    }

    internal (long Instante, DescartesPlayer Descartes) AbrirRegistroToma()
    {
        lock (bloqueoContadoresSerie)
        {
            long inicio = Stopwatch.GetTimestamp();
            registroToma = new RegistroLecturaToma(inicio, Stopwatch.Frequency);
            return (inicio, descartes);
        }
    }

    internal (RegistroLecturaToma Registro, DescartesPlayer Descartes) CerrarRegistroToma()
    {
        lock (bloqueoContadoresSerie)
        {
            var registro = registroToma;
            if (registro != null)
            {
                long fin = Stopwatch.GetTimestamp();
                if (lectura != null)
                    foreach (var linea in lectura.lineas)
                        registro.OmitirPose(linea.Texto, linea.Llegada, "pendiente_al_detener");
                registro.Cerrar(fin);
                registroToma = null;
            }
            return (registro, descartes);
        }
    }

    internal bool HuboCorteModulo(long desde, long hasta, int epoca, Predicate<string> esTramaDelModulo)
    {
        lock (bloqueoContadoresSerie)
            return registroToma?.HuboCorteModulo(desde, hasta, epoca, esTramaDelModulo) == true;
    }

    internal EstadoPuerto Estado
    {
        get
        {
            if (string.IsNullOrEmpty(portName)) return EstadoPuerto.SinSeleccion;
            if (aperturaPendiente) return EstadoPuerto.Abriendo;
            return lectura == null || lectura.detener ? EstadoPuerto.NoAbierto : lectura.estado;
        }
    }
    internal bool HayTramasRecientes => Time.time - ultimaTramaValida < SegundosSensorEnLinea;

    [Header("Configuración Fusión Madgwick Local")]
    [Tooltip("Ganancia beta para el filtro de fusión inercial local (0.013 = 1% óptimo anti-deriva)")]
    public float betaFiltro = 0.013f;

    [Header("Sensibilidad y Zona Muerta")]
    [Tooltip("Sensibilidad de movimiento del sistema (1 a 100%)")]
    public float sensibilidadGlobal = 50f;
    [Tooltip("Umbral fino de ruido electrónico en inclinación (deg/s)")]
    public float gyroDeadzoneGlobal = 1.0f;

    [System.NonSerialized] public Dictionary<string, MadgwickAHRS> filtrosMadgwick = new Dictionary<string, MadgwickAHRS>();
    private sealed class EstadoMontaje
    {
        public MadgwickAHRS filtro;
        public double ultimaMuestra = double.NegativeInfinity;
        public readonly Queue<(double tiempo, Vector3 gyro, Vector3 gravedad)> quietud =
            new Queue<(double tiempo, Vector3 gyro, Vector3 gravedad)>();
    }

    private const double VentanaQuietud = 0.65;
    private const double MaximoIntervaloMuestra = 0.15;
    private const float MaximoGiroMedio = 0.35f;
    private const float MaximoGiroRms = 1.25f;
    private const float MaximoPicoGiro = 3f;
    private const float MinimaSimilitudGravedad = 0.9998f; // ≈1,1°
    // Centrar Captura exige estabilidad del operador; H-005 guarda un montaje persistente.
    private const float MaximoGiroMedioCaptura = 0.75f;
    private const float MaximoGiroRmsCaptura = 3f;
    private const float MaximoPicoGiroCaptura = 6f;
    private const float MinimaSimilitudGravedadCaptura = 0.999390827f; // cos(2°)
    private readonly Dictionary<string, EstadoMontaje> estadosMontaje = new Dictionary<string, EstadoMontaje>();
    internal int SesionOrientacion { get; private set; }
    private Dictionary<string, float> ultimoTiempoTrama = new Dictionary<string, float>();
    private readonly Dictionary<string, EstadoIntervaloMuestra> estadosIntervalo = new Dictionary<string, EstadoIntervaloMuestra>();

    [System.NonSerialized] public Dictionary<string, IMUData> SensoresActivos = new Dictionary<string, IMUData>();
    [System.NonSerialized] public Dictionary<string, float> UltimaVezVisto = new Dictionary<string, float>();
    public const float SegundosSensorEnLinea = 1f;

    public bool TryObtenerLecturaReciente(string mac, float maxAntiguedad, out IMUData datos)
    {
        datos = null;
        return Estado == EstadoPuerto.Abierto && SensoresActivos.TryGetValue(mac, out datos) && datos != null &&
            UltimaVezVisto.TryGetValue(mac, out float ultimaVez) &&
            Time.time - ultimaVez < maxAntiguedad;
    }

    [Header("Detección de Hardware en Vivo")]
    public List<string> macsDetectadasEnVivo = new List<string>();
    public event System.Action<string> OnNuevaMacDetectada;

    public void CambiarSensibilidadMadgwick(float nuevoBeta)
    {
        betaFiltro = Mathf.Clamp(nuevoBeta, 0.01f, 0.50f);
        foreach (var filtro in filtrosMadgwick.Values)
        {
            if (filtro != null)
            {
                filtro.Beta = betaFiltro;
            }
        }
        foreach (var estado in estadosMontaje.Values) estado.filtro.Beta = betaFiltro;
        Debug.Log($"<color=cyan>[MADGWICK SENSIBILIDAD]</color> Beta ajustado a: {betaFiltro:F3}");
    }

    public void CambiarSensibilidad(float nuevaSensibilidad)
    {
        sensibilidadGlobal = Mathf.Clamp(nuevaSensibilidad, 1f, 100f);

        // Notificar directamente al controlador cinemático para ICM-20948
        ControladorHuesosMoCap mocap = FindAnyObjectByType<ControladorHuesosMoCap>();
        if (mocap != null)
        {
            mocap.sensibilidadFiltro = sensibilidadGlobal;
        }

        // Zona muerta fina para inclinación vertical y abducción lateral.
        // mientras YawDeadzone = 30.0 deg/s bloquea cualquier deriva horizontal hacia la derecha/izquierda.
        gyroDeadzoneGlobal = Mathf.Lerp(2.0f, 0.5f, sensibilidadGlobal / 100f);
        float yawDeadzone = Mathf.Max(30.0f, 30.0f + (50.0f - sensibilidadGlobal) * 0.1f);
        foreach (var filtro in filtrosMadgwick.Values)
        {
            if (filtro != null)
            {
                filtro.GyroDeadzone = gyroDeadzoneGlobal;
                filtro.YawDeadzone = yawDeadzone;
            }
        }
        Debug.Log($"<color=cyan>[SENSIBILIDAD ICM-20948]</color> Sensibilidad: {sensibilidadGlobal:F0}%, Deadzone Tilt: {gyroDeadzoneGlobal:F2} deg/s, Corte Deriva Yaw: {yawDeadzone:F1} deg/s");
    }

    public void CambiarZonaMuertaGiroscopio(float valorSensibilidad)
    {
        CambiarSensibilidad(valorSensibilidad);
    }

    /// <summary>
    /// Captura instantánea de lecturas estáticas de giroscopio para fijar el bias cero y la temperatura de referencia.
    /// Mantiene la orientación convergida a la gravedad para que la T-Pose capture el offset real.
    /// </summary>
    public void CalibrarOffsetsGiroscopio()
    {
        int calibrados = 0;
        foreach (var pair in SensoresActivos)
        {
            if (pair.Value != null && filtrosMadgwick.TryGetValue(pair.Key, out MadgwickAHRS filtro))
            {
                filtro.StartCalibration();
                calibrados++;
            }
        }
        Debug.Log($"<color=cyan>[CALIBRACIÓN]</color> Iniciando calibración de sesgo de giroscopio de 150 muestras para {calibrados} sensores.");
    }

    private void RegistrarMacDetectada(string mac)
    {
        if (string.IsNullOrEmpty(mac)) return;
        string macUpper = mac.Trim().ToUpper();
        if (!macsDetectadasEnVivo.Contains(macUpper))
        {
            macsDetectadasEnVivo.Add(macUpper);
            OnNuevaMacDetectada?.Invoke(macUpper);
        }
    }

    void Awake()
    {
        // Limitar tasa de refresco a 60 FPS and desactivar VSync para rendimiento óptimo
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        Application.runInBackground = true; // Mantener ejecución en segundo plano activa
    }

    void OnEnable()
    {
        Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US");

        ReiniciarRecepcion();
        CambiarSensibilidad(sensibilidadGlobal);
        ReintentarPuerto(portName);
    }

    internal void ReiniciarRecepcion()
    {
        SesionOrientacion++;
        SensoresActivos.Clear();
        UltimaVezVisto.Clear();
        filtrosMadgwick.Clear();
        estadosMontaje.Clear();
        ultimoTiempoTrama.Clear();
        estadosIntervalo.Clear();
        ultimaTramaValida = float.NegativeInfinity;
        if (lectura != null)
        {
            lock (bloqueoContadoresSerie)
                while (lectura.lineas.TryDequeue(out var linea))
                {
                    descartes.lineasPorReinicio++;
                    registroToma?.OmitirPose(linea.Texto, linea.Llegada, "reinicio");
                }
        }

        if (configuracionSensores != null)
        {
            foreach (var slot in configuracionSensores.sensores)
            {
                if (string.IsNullOrEmpty(slot.MacAddress)) continue;
                string macLimpia = slot.MacAddress.Trim().ToUpper();
                if (!SensoresActivos.ContainsKey(macLimpia))
                {
                    SensoresActivos.Add(macLimpia, null); 
                    UltimaVezVisto.Add(macLimpia, 0f);
                }
            }
        }
    }

    internal void ReintentarPuerto(string puerto)
    {
        if (lectura != null) lectura.detener = true;
        InvalidarLecturas();
        portName = puerto;
        aperturaPendiente = isActiveAndEnabled && !string.IsNullOrEmpty(puerto);
    }

    internal void AsegurarPuerto(string puerto)
    {
        if (!isActiveAndEnabled)
        {
            portName = puerto;
            enabled = true;
        }
        else if (portName != puerto || (Estado != EstadoPuerto.Abierto && Estado != EstadoPuerto.Abriendo))
        {
            ReintentarPuerto(puerto);
        }
    }

#if UNITY_EDITOR || SINCO_PRUEBA_SERIE
    internal delegate Func<string> AperturaSerie(string puerto, out Action cerrar);
    private static Func<string[]> enumerarPuertosDePrueba;
    private static AperturaSerie abrirPuertoDePrueba;

    // El banco registra ambas operaciones antes de cargar las escenas de ensayo.
    internal static void SustituirPuertoSerieParaPruebas(Func<string[]> enumerar, AperturaSerie abrir)
    {
        enumerarPuertosDePrueba = enumerar;
        abrirPuertoDePrueba = abrir;
    }
#endif

    internal static string[] ObtenerPuertosSerie()
    {
#if UNITY_EDITOR || SINCO_PRUEBA_SERIE
        if (enumerarPuertosDePrueba != null) return enumerarPuertosDePrueba();
#endif
        return SerialPort.GetPortNames();
    }

    // El hilo es dueño del puerto desde que lo abre hasta que lo libera.
    private static Func<string> AbrirPuertoSerie(string puerto, out Action cerrar)
    {
#if UNITY_EDITOR || SINCO_PRUEBA_SERIE
        if (abrirPuertoDePrueba != null) return abrirPuertoDePrueba(puerto, out cerrar);
#endif
        var serial = new SerialPort(puerto, BAUD_RATE);
        cerrar = serial.Dispose;
        serial.ReadTimeout = 50;
        serial.ReadBufferSize = 8192;
        serial.DtrEnable = false;
        serial.RtsEnable = false;
        serial.Open();
        serial.DiscardInBuffer();

        // ReadExisting puede fallar en Windows con el receptor CP210x.
        // El protocolo es ASCII y el hilo reconstruye las líneas entre bloques.
        var buffer = new byte[2048];
        return () =>
        {
            int disponibles = Math.Min(serial.BytesToRead, buffer.Length);
            if (disponibles <= 0) return string.Empty;

            try
            {
                int leidos = serial.Read(buffer, 0, disponibles);
                return Encoding.ASCII.GetString(buffer, 0, leidos);
            }
            catch (TimeoutException)
            {
                return string.Empty;
            }
        };
    }

    private static bool EsAvisoFirmware(ReadOnlySpan<char> linea)
    {
        linea = linea.Trim();
        if (linea.IsEmpty || linea[0] == '{') return false;
        return linea.StartsWith("[STATS]".AsSpan(), StringComparison.Ordinal) ||
            linea.SequenceEqual("[OK]".AsSpan()) ||
            linea.StartsWith("[OK] Esperando ".AsSpan(), StringComparison.Ordinal) ||
            linea.StartsWith("[ERROR] Fallo al inicializar ESP-NOW".AsSpan(), StringComparison.Ordinal) ||
            linea.StartsWith("[ERROR] ESP-NOW fallo".AsSpan(), StringComparison.Ordinal) ||
            linea.StartsWith("[!] Tama".AsSpan(), StringComparison.Ordinal) ||
            linea.StartsWith("--- RECEPTOR".AsSpan(), StringComparison.Ordinal) ||
            linea.StartsWith("------------------------".AsSpan(), StringComparison.Ordinal) ||
            linea.StartsWith("MAC del Receptor:".AsSpan(), StringComparison.Ordinal) ||
            linea.StartsWith("MAC propia:".AsSpan(), StringComparison.Ordinal) ||
            linea.StartsWith("Canal:".AsSpan(), StringComparison.Ordinal) ||
            linea.StartsWith("Canal WiFi/ESP-NOW fijado:".AsSpan(), StringComparison.Ordinal);
    }

    private void LeerSerie(string puerto, LecturaSerie sesion)
    {
        Action cerrar = null;
        EstadoPuerto fallo = EstadoPuerto.NoAbierto;
        string pendiente = "";
        bool descartarHastaSalto = false;
        try
        {
            if (sesion.detener) return;
            var leer = AbrirPuertoSerie(puerto, out cerrar);
            if (sesion.detener) return;
            sesion.estado = EstadoPuerto.Abierto;
            while (!sesion.detener)
            {
                lock (bloqueoContadoresSerie)
                {
                    // Leer y fechar dentro de la misma sección que inicia/cierra
                    // la toma: no se puede cerrar entre la lectura y su admisión.
                    string chunk = leer();
                    long llegada = Stopwatch.GetTimestamp();
                    registroToma?.Sondear(llegada);
                    if (!string.IsNullOrEmpty(chunk))
                    {
                        var lineas = (pendiente + chunk).Split('\n');
                        for (int i = 0; i < lineas.Length - 1; i++)
                        {
                            var contenido = lineas[i].AsSpan().Trim();
                            if (!descartarHastaSalto && !contenido.IsEmpty && !EsAvisoFirmware(contenido))
                            {
                                if (lineas[i].Length <= 10000)
                                {
                                    sesion.lineas.Enqueue((lineas[i], llegada));
                                    registroToma?.Registrar(lineas[i], llegada, sesion.epoca);
                                }
                                else
                                    descartes.lineasExcedidas++;
                            }
                            descartarHastaSalto = false;
                        }
                        pendiente = lineas[lineas.Length - 1];
                        if (pendiente.Length > 10000)
                        {
                            if (!descartarHastaSalto && !EsAvisoFirmware(pendiente.AsSpan()))
                                descartes.lineasExcedidas++;
                            pendiente = "";
                            descartarHastaSalto = true;
                        }
                        // Si Unity queda en pausa, conserva las tramas más nuevas y acota la cola.
                        if (sesion.lineas.Count > 150)
                            while (sesion.lineas.Count > 50 && sesion.lineas.TryDequeue(out var omitida))
                            {
                                descartes.lineasPorSaturacion++;
                                registroToma?.OmitirPose(omitida.Texto, omitida.Llegada, "saturacion");
                            }
                    }
                }
                Thread.Sleep(1);
            }
        }
        catch (Exception ex)
        {
            if (sesion.estado == EstadoPuerto.Abriendo)
            {
                // Acceso denegado por sí solo no demuestra que otro programa tenga el puerto.
                if (ex.HResult == unchecked((int)0x80070020)) fallo = EstadoPuerto.Ocupado;
                else if (ex is FileNotFoundException || ex.HResult == unchecked((int)0x80070002))
                    fallo = EstadoPuerto.NoDisponible;
            }
            sesion.error = ex.Message;
        }
        finally
        {
            sesion.estado = fallo;
            lock (bloqueoContadoresSerie)
            {
                while (sesion.lineas.TryDequeue(out var linea))
                {
                    descartes.lineasAlCerrar++;
                    registroToma?.OmitirPose(linea.Texto, linea.Llegada, "cierre");
                }
                if (!descartarHastaSalto && !pendiente.AsSpan().Trim().IsEmpty && !EsAvisoFirmware(pendiente.AsSpan()))
                    descartes.fragmentosAlCerrar++;
            }
            try { cerrar?.Invoke(); }
            catch (Exception ex)
            {
                sesion.error = ex.Message;
            }
            finally
            {
                puertosEnUso.TryRemove(puerto, out _);
            }
        }
    }

    void Update()
    {
        if (aperturaPendiente && lectura?.hilo?.IsAlive != true && !puertosEnUso.ContainsKey(portName))
        {
            var sesion = new LecturaSerie { epoca = ++epocaSerie };
            string puerto = portName;
            if (puertosEnUso.TryAdd(puerto, sesion))
            {
                aperturaPendiente = false;
                lectura = sesion;
                try
                {
                    sesion.hilo = new Thread(() => LeerSerie(puerto, sesion)) { IsBackground = true };
                    sesion.hilo.Start();
                }
                catch (Exception ex)
                {
                    sesion.error = ex.Message;
                    sesion.estado = EstadoPuerto.NoAbierto;
                    sesion.hilo = null;
                    puertosEnUso.TryRemove(puerto, out _);
                }
            }
        }

        PublicarEstadoSerie();
        if (Estado != EstadoPuerto.Abierto)
        {
            if (!float.IsNegativeInfinity(ultimaTramaValida)) InvalidarLecturas();
            return;
        }

        var cola = lectura.lineas;
        for (int i = 0; i < 50 && Estado == EstadoPuerto.Abierto && cola.TryDequeue(out var linea); i++)
        {
            llegadaLinea = linea.Llegada;
            try { ProcessData(linea.Texto); }
            finally { llegadaLinea = 0; }
        }

        if (Estado != EstadoPuerto.Abierto) InvalidarLecturas();
    }

    private void PublicarEstadoSerie()
    {
        if (aperturaPendiente || lectura == null || lectura.detener) return;
        EstadoPuerto estado = lectura.estado;
        if (estado == lectura.estadoPublicado) return;
        lectura.estadoPublicado = estado;
        if (estado == EstadoPuerto.Abierto)
            Debug.Log($"[SISTEMA CONEXION] Conectado exitosamente en {portName} a {BAUD_RATE} baudios.");
        else if (lectura.error != null)
            Debug.LogWarning($"[SERIAL] {portName}: {lectura.error}");
    }

    public static bool EsMacFormatoValido(string mac) => DecodificadorTelemetria.EsMacFormatoValido(mac);

    private void ActualizarOrientacionFija(IMUData datos, float dt)
    {
        if (!EsMacFormatoValido(datos.mac)) return;
        estadosMontaje.TryGetValue(datos.mac, out EstadoMontaje estado);
        float aceleracion2 = datos.ax * datos.ax + datos.ay * datos.ay + datos.az * datos.az;
        if (!float.IsFinite(aceleracion2) || aceleracion2 < 0.00000001f ||
            !float.IsFinite(datos.gx) || !float.IsFinite(datos.gy) || !float.IsFinite(datos.gz) ||
            !float.IsFinite(dt))
        {
            estado?.quietud.Clear();
            return;
        }

        if (estado == null)
        {
            estado = new EstadoMontaje { filtro = new MadgwickAHRS(betaFiltro, preservarYawRelativo: true) };
            estadosMontaje.Add(datos.mac, estado);
        }

        MadgwickAHRS filtro = estado.filtro;
        filtro.Update6DoF(datos.gx, datos.gy, datos.gz, datos.ax, datos.ay, datos.az, dt);
        if (filtro.TieneReferenciaGravedad)
        {
            datos.orientacionEnEjesDelSensor = new Quaternion(filtro.QuaternionX, filtro.QuaternionY,
                filtro.QuaternionZ, filtro.QuaternionW);
            // Ejes polares (X,Y,Z) de Madgwick -> (X,Z,Y) de Unity (Z arriba -> Y arriba).
            // Al cambiar de mano, la parte vectorial del cuaternión se transforma como pseudovector.
            datos.orientacionFija = new Quaternion(-filtro.QuaternionX, -filtro.QuaternionZ,
                -filtro.QuaternionY, filtro.QuaternionW);
        }

        double ahora = Time.realtimeSinceStartupAsDouble;
        float magnitud = Mathf.Sqrt(aceleracion2);
        float gravedad = magnitud > 100f ? 1000f : magnitud > 4f ? 9.81f : 1f;
        Vector3 accelUnity = new Vector3(datos.ax, datos.az, datos.ay) / magnitud;
        Vector3 giro = new Vector3(datos.gx, datos.gy, datos.gz);
        float maximoPico = UsaMontajeFijo ? MaximoPicoGiroCaptura : MaximoPicoGiro;
        if (ahora - estado.ultimaMuestra > MaximoIntervaloMuestra) estado.quietud.Clear();
        estado.ultimaMuestra = ahora;
        if (datos.orientacionFija is Quaternion fija &&
            giro.sqrMagnitude <= maximoPico * maximoPico &&
            Mathf.Abs(magnitud - gravedad) <= 0.08f * gravedad &&
            Vector3.Dot(fija * accelUnity, Vector3.up) >= 0.9986f) // ≈ 3° respecto a la gravedad del filtro
        {
            while (estado.quietud.Count > 0 &&
                ahora - estado.quietud.Peek().tiempo > VentanaQuietud + MaximoIntervaloMuestra)
                estado.quietud.Dequeue();

            estado.quietud.Enqueue((ahora, giro, accelUnity));
        }
        else
        {
            estado.quietud.Clear();
        }
    }

    internal bool HayQuietudParaMontaje(string mac)
    {
        if (!estadosMontaje.TryGetValue(mac, out EstadoMontaje estado) || estado.quietud.Count == 0 ||
            Time.realtimeSinceStartupAsDouble - estado.ultimaMuestra > MaximoIntervaloMuestra ||
            estado.ultimaMuestra - estado.quietud.Peek().tiempo < VentanaQuietud) return false;

        // El promedio vectorial detecta giro coherente; el RMS impide que mucha agitación se cancele.
        Vector3 gravedadInicial = estado.quietud.Peek().gravedad;
        float minimaSimilitud = UsaMontajeFijo ? MinimaSimilitudGravedadCaptura : MinimaSimilitudGravedad;
        float maximoGiroMedio = UsaMontajeFijo ? MaximoGiroMedioCaptura : MaximoGiroMedio;
        float maximoGiroRms = UsaMontajeFijo ? MaximoGiroRmsCaptura : MaximoGiroRms;
        Vector3 sumaGiro = Vector3.zero;
        float sumaCuadrados = 0f;
        foreach (var muestra in estado.quietud)
        {
            if (Vector3.Dot(muestra.gravedad, gravedadInicial) < minimaSimilitud) return false;
            sumaGiro += muestra.gyro;
            sumaCuadrados += muestra.gyro.sqrMagnitude;
        }
        int total = estado.quietud.Count;
        return sumaGiro.sqrMagnitude <= maximoGiroMedio * maximoGiroMedio * total * total &&
            sumaCuadrados <= maximoGiroRms * maximoGiroRms * total;
    }

    private void FusionarLecturaCruda(IMUData datos, uint? timestamp)
    {
        string mac = datos.mac;
        if (!filtrosMadgwick.TryGetValue(mac, out MadgwickAHRS filtro))
        {
            filtro = new MadgwickAHRS(betaFiltro);
            filtro.YawDeadzone = Mathf.Max(30.0f, 30.0f + (50.0f - sensibilidadGlobal) * 0.1f);
            filtrosMadgwick.Add(mac, filtro);
        }
        filtro.GyroDeadzone = gyroDeadzoneGlobal;

        float dt = CalcularIntervaloMuestra(mac, timestamp);
        if (datos.temp > 0f) filtro.UpdateTemperature(datos.temp);
        filtro.Update6DoF(datos.gx, datos.gy, datos.gz, datos.ax, datos.ay, datos.az, dt);
        ActualizarOrientacionFija(datos, dt);

        datos.qw = filtro.QuaternionW;
        datos.qx = filtro.QuaternionX;
        datos.qy = filtro.QuaternionY;
        datos.qz = filtro.QuaternionZ;
    }

    private float CalcularIntervaloMuestra(string mac, uint? timestamp)
    {
        estadosIntervalo.TryGetValue(mac, out EstadoIntervaloMuestra estado);
        float intervalo = PoliticaIntervaloMuestra.Calcular(timestamp, Time.realtimeSinceStartup, ref estado);
        estadosIntervalo[mac] = estado;
        return intervalo;
    }

    private static Quaternion MapearCuaternion(Quaternion q, string x, string y, string z, string w) =>
        new Quaternion(-GetMappedAxis(q, x), -GetMappedAxis(q, y),
            GetMappedAxis(q, z), GetMappedAxis(q, w));

    internal static Quaternion AplicarMapaFijo(Quaternion giro, SensorSlot segmento) =>
        MapearCuaternion(giro,
            EjeDeMontaje(segmento.mapaFijoX, segmento.mapX, SensorSlot.EjeXPredeterminado),
            EjeDeMontaje(segmento.mapaFijoY, segmento.mapY, SensorSlot.EjeYPredeterminado),
            EjeDeMontaje(segmento.mapaFijoZ, segmento.mapZ, SensorSlot.EjeZPredeterminado),
            EjeDeMontaje(null, segmento.mapW, SensorSlot.EjeWPredeterminado));

    private static string EjeDeMontaje(string ejeFijo, string ejeCatalogo, string ejePredeterminado)
    {
        if (!string.IsNullOrEmpty(ejeFijo)) return ejeFijo;
        return string.IsNullOrEmpty(ejeCatalogo) ? ejePredeterminado : ejeCatalogo;
    }

    private static int ComponenteDelEje(string eje) => eje?.Trim().ToLowerInvariant() switch
    {
        "x" or "-x" => 1,
        "y" or "-y" => 2,
        "z" or "-z" => 4,
        "w" or "-w" => 8,
        _ => 0
    };

    private Quaternion MapearCuaternionDeTelemetria(Quaternion q, SensorSlot slot)
    {
        string x = slot == null ? mapX : slot.mapX;
        string y = slot == null ? mapY : slot.mapY;
        string z = slot == null ? mapZ : slot.mapZ;
        string w = slot == null ? mapW : slot.mapW;
        int todosLosEjes = 1 | 2 | 4 | 8;
        if (UsaMontajeFijo && (ComponenteDelEje(x) | ComponenteDelEje(y) |
            ComponenteDelEje(z) | ComponenteDelEje(w)) != todosLosEjes)
        {
            return MapearCuaternion(q, SensorSlot.EjeXPredeterminado, SensorSlot.EjeYPredeterminado,
                SensorSlot.EjeZPredeterminado, SensorSlot.EjeWPredeterminado);
        }
        return MapearCuaternion(q, x, y, z, w);
    }

    internal void ActualizarMapaDeTelemetria(SensorSlot slot)
    {
        if (!UsaMontajeFijo) return;
        string mac = slot.MacAddress?.Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(mac) && SensoresActivos.TryGetValue(mac, out var datos) &&
            datos?.telemetriaSinMapa is Quaternion q && configuracionSensores.ObtenerSensorPorMac(mac) == slot)
        {
            GuardarCuaternionDeTelemetria(datos, MapearCuaternionDeTelemetria(q, slot));
        }
    }

    private void MapearTelemetria(IMUData datos)
    {
        var slot = configuracionSensores != null ? configuracionSensores.ObtenerSensorPorMac(datos.mac) : null;
        var q = new Quaternion(datos.qx, datos.qy, datos.qz, datos.qw);
        if (!datos.muestraCruda) datos.orientacionEnEjesDelSensor = q;
        if (UsaMontajeFijo) datos.telemetriaSinMapa = q;
        GuardarCuaternionDeTelemetria(datos, MapearCuaternionDeTelemetria(q, slot));
    }

    private static void GuardarCuaternionDeTelemetria(IMUData datos, Quaternion telemetria)
    {
        float signo = telemetria.w < 0f ? -1f : 1f;
        datos.qx = signo * telemetria.x;
        datos.qy = signo * telemetria.y;
        datos.qz = signo * telemetria.z;
        datos.qw = signo * telemetria.w;
    }

    void ProcessData(string rawData)
    {
        try
        {
            long llegada = llegadaLinea != 0 ? llegadaLinea : Stopwatch.GetTimestamp();
#if UNITY_EDITOR
            // Los bancos de pose también inyectan líneas directamente, sin transporte.
            if (llegadaLinea == 0)
                lock (bloqueoContadoresSerie)
                    registroToma?.Registrar(rawData, llegada, EpocaSerie);
#endif
            IMUData sensorData = DecodificadorTelemetria.Decodificar(rawData, out uint? timestamp);
            if (sensorData == null)
            {
                descartes.rechazosDecodificador++;
                return;
            }
            TramaDecodificada?.Invoke(sensorData.mac, rawData, timestamp, llegada);
            if (sensorData.muestraCruda) FusionarLecturaCruda(sensorData, timestamp);
            MapearTelemetria(sensorData);
            float norma = sensorData.qw * sensorData.qw + sensorData.qx * sensorData.qx +
                sensorData.qy * sensorData.qy + sensorData.qz * sensorData.qz;
            if (!float.IsFinite(norma) || norma <= 0f)
            {
                descartes.rechazosCuaternion++;
                return;
            }

            string macRecibida = sensorData.mac;
            if (!sensorData.muestraCruda && estadosMontaje.TryGetValue(macRecibida, out EstadoMontaje estado))
                estado.quietud.Clear();
            RegistrarMacDetectada(macRecibida);

            if (!SensoresActivos.ContainsKey(macRecibida))
            {
                SensoresActivos.Add(macRecibida, sensorData);
                UltimaVezVisto.Add(macRecibida, Time.time);
                Debug.Log($"<color=yellow>[NUEVO SENSOR DETECTADO]</color> MAC: {macRecibida}");
            }
            else
            {
                IMUData existData = SensoresActivos[macRecibida];
                if (existData == null)
                {
                    SensoresActivos[macRecibida] = sensorData;
                }
                else
                {
                    existData.qw = sensorData.qw;
                    existData.qx = sensorData.qx;
                    existData.qy = sensorData.qy;
                    existData.qz = sensorData.qz;
                    existData.muestraCruda = sensorData.muestraCruda;
                    existData.orientacionFija = sensorData.orientacionFija;
                    existData.orientacionEnEjesDelSensor = sensorData.orientacionEnEjesDelSensor;
                    existData.telemetriaSinMapa = sensorData.telemetriaSinMapa;
                    // Persistir lecturas de telemetría y datos crudos para grabación CSV
                    existData.ax = sensorData.ax;
                    existData.ay = sensorData.ay;
                    existData.az = sensorData.az;
                    existData.gx = sensorData.gx;
                    existData.gy = sensorData.gy;
                    existData.gz = sensorData.gz;
                    existData.mx = sensorData.mx;
                    existData.my = sensorData.my;
                    existData.mz = sensorData.mz;
                    existData.temp = sensorData.temp;
                }
                UltimaVezVisto[macRecibida] = Time.time;
            }
            ultimaTramaValida = Time.time;
            TramaAceptada?.Invoke(macRecibida);
        }
        catch (Exception ex)
        {
            descartes.excepcionesProcesamiento++;
            if (Time.time - lastParseErrorTime > 5f)
            {
                Debug.LogWarning($"<color=orange>[PARSE]</color> Error procesando dato: {ex.Message}");
                lastParseErrorTime = Time.time;
            }
        }
    }
    private void InvalidarLecturas()
    {
        ultimaTramaValida = float.NegativeInfinity;
        foreach (var mac in SensoresActivos.Keys) UltimaVezVisto[mac] = float.NegativeInfinity;
        foreach (var estado in estadosMontaje.Values) estado.quietud.Clear();
    }

    public void CerrarPuerto()
    {
        aperturaPendiente = false;
        if (lectura != null) lectura.detener = true;
        InvalidarLecturas();
    }

    void OnApplicationQuit()
    {
        CerrarPuerto();
    }

    void OnDisable()
    {
        CerrarPuerto();
    }
}
