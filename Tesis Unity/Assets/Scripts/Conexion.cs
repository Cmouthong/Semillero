using UnityEngine;
using System.IO.Ports;
using System.Threading;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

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
}

public class Conexion : MonoBehaviour
{
    [Header("Configuración del Puerto COM")]
    public string portName = "COM2";
    private const int BAUD_RATE = 1000000;

    [Header("Configuración de Sensores")]
    public SensorConfig configuracionSensores;

    [Header("Mapeo de Ejes del Cuaternión ICM-20948 (Mano Derecha a Izquierda)")]
    [Tooltip("Asignación para el eje X (opciones: x, -x, y, -y, z, -z, w, -w)")]
    public string mapX = "x";
    [Tooltip("Asignación para el eje Y")]
    public string mapY = "y";
    [Tooltip("Asignación para el eje Z")]
    public string mapZ = "z";
    [Tooltip("Asignación para el eje W")]
    public string mapW = "w";

    private float GetMappedAxis(float qw, float qx, float qy, float qz, string mapStr)
    {
        if (string.IsNullOrEmpty(mapStr)) return 0f;
        
        string cleanMap = mapStr.Trim().ToLower();
        bool isNeg = cleanMap.StartsWith("-");
        string axis = isNeg ? cleanMap.Substring(1) : cleanMap;
        
        float val = 0f;
        if (axis == "x") val = qx;
        else if (axis == "y") val = qy;
        else if (axis == "z") val = qz;
        else if (axis == "w") val = qw;
        
        return isNeg ? -val : val;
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
        public readonly ConcurrentQueue<string> lineas = new ConcurrentQueue<string>();
        public Thread hilo;
        public volatile bool detener;
        public volatile EstadoPuerto estado = EstadoPuerto.Abriendo;
        public EstadoPuerto estadoPublicado = EstadoPuerto.Abriendo;
        public string error;
    }

    // Un cambio de escena puede crear otra instancia antes de que termine Dispose.
    private static readonly ConcurrentDictionary<string, LecturaSerie> puertosEnUso =
        new ConcurrentDictionary<string, LecturaSerie>(StringComparer.OrdinalIgnoreCase);
    private LecturaSerie lectura;
    private bool aperturaPendiente;
    private float ultimaTramaValida = float.NegativeInfinity;
    private float lastParseErrorTime = 0f;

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
    private readonly Dictionary<string, EstadoMontaje> estadosMontaje = new Dictionary<string, EstadoMontaje>();
    internal int SesionOrientacion { get; private set; }
    private Dictionary<string, float> ultimoTiempoTrama = new Dictionary<string, float>();
    private Dictionary<string, float> ultimoTimestampSensor = new Dictionary<string, float>();
    private Dictionary<string, int> contadorPaquetes = new Dictionary<string, int>();
    private Dictionary<string, float> tiempoInicioCalculo = new Dictionary<string, float>();
    private Dictionary<string, float> dtEstimadoSensor = new Dictionary<string, float>();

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
        ultimoTimestampSensor.Clear();
        contadorPaquetes.Clear();
        tiempoInicioCalculo.Clear();
        dtEstimadoSensor.Clear();
        ultimaTramaValida = float.NegativeInfinity;
        if (lectura != null)
            while (lectura.lineas.TryDequeue(out _)) { }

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

    internal static string[] ObtenerPuertosSerie() => SerialPort.GetPortNames();

    // El hilo es dueño del puerto desde que lo abre hasta que lo libera.
    private static Func<string> AbrirPuertoSerie(string puerto, out Action cerrar)
    {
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

    private static void LeerSerie(string puerto, LecturaSerie sesion)
    {
        Action cerrar = null;
        EstadoPuerto fallo = EstadoPuerto.NoAbierto;
        try
        {
            if (sesion.detener) return;
            var leer = AbrirPuertoSerie(puerto, out cerrar);
            if (sesion.detener) return;
            sesion.estado = EstadoPuerto.Abierto;
            string pendiente = "";
            bool descartarHastaSalto = false;
            while (!sesion.detener)
            {
                string chunk = leer();
                if (!string.IsNullOrEmpty(chunk))
                {
                    var lineas = (pendiente + chunk).Split('\n');
                    for (int i = 0; i < lineas.Length - 1; i++)
                    {
                        if (!descartarHastaSalto && lineas[i].Length > 0 && lineas[i].Length <= 10000)
                            sesion.lineas.Enqueue(lineas[i]);
                        descartarHastaSalto = false;
                    }
                    pendiente = lineas[lineas.Length - 1];
                    if (pendiente.Length > 10000)
                    {
                        pendiente = "";
                        descartarHastaSalto = true;
                    }
                    // Si Unity queda en pausa, conserva las tramas más nuevas y acota la cola.
                    if (sesion.lineas.Count > 150)
                        while (sesion.lineas.Count > 50 && sesion.lineas.TryDequeue(out _)) { }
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
            while (sesion.lineas.TryDequeue(out _)) { }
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
            var sesion = new LecturaSerie();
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
        for (int i = 0; i < 50 && Estado == EstadoPuerto.Abierto && cola.TryDequeue(out string linea); i++)
            ProcessData(linea);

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

    public static bool EsMacFormatoValido(string mac)
    {
        if (string.IsNullOrEmpty(mac)) return false;
        string clean = mac.Trim();
        if (clean.Length != 17) return false;
        if (clean[2] != ':' || clean[5] != ':' || clean[8] != ':' || clean[11] != ':' || clean[14] != ':')
            return false;
        for (int i = 0; i < clean.Length; i++)
            if (i % 3 != 2 && !Uri.IsHexDigit(clean[i])) return false;
        return true;
    }

    private void ActualizarOrientacionFija(IMUData datos, float dt)
    {
        datos.muestraCruda = true;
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
        if (ahora - estado.ultimaMuestra > MaximoIntervaloMuestra) estado.quietud.Clear();
        estado.ultimaMuestra = ahora;
        if (datos.orientacionFija is Quaternion fija &&
            giro.sqrMagnitude <= MaximoPicoGiro * MaximoPicoGiro &&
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
        Vector3 sumaGiro = Vector3.zero;
        float sumaCuadrados = 0f;
        foreach (var muestra in estado.quietud)
        {
            if (Vector3.Dot(muestra.gravedad, gravedadInicial) < 0.9998f) return false; // ≈ 1.1°
            sumaGiro += muestra.gyro;
            sumaCuadrados += muestra.gyro.sqrMagnitude;
        }
        int total = estado.quietud.Count;
        return sumaGiro.sqrMagnitude <= MaximoGiroMedio * MaximoGiroMedio * total * total &&
            sumaCuadrados <= MaximoGiroRms * MaximoGiroRms * total;
    }

    private const string EspacioJson = @"[ \t\r\n]*";
    private const string CadenaJson = @"""(?:[^""\\\x00-\x1F]|\\(?:[""\\/bfnrt]|u[0-9A-Fa-f]{4}))*""";
    private const string NumeroJson = @"-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?";
    private static readonly Regex CampoJson = new Regex(
        $@"\G{EspacioJson}(?<clave>{CadenaJson}){EspacioJson}:{EspacioJson}(?<valor>{CadenaJson}|{NumeroJson}){EspacioJson}");
    private const NumberStyles EstiloNumero = NumberStyles.Float;

    private static bool ValidarCamposJson(string trama, out HashSet<string> campos)
    {
        campos = new HashSet<string>(StringComparer.Ordinal);
        int posicion = 1;
        // JsonUtility acepta campos desconocidos, repetidos y sintaxis permisiva. Valida primero
        // cada miembro del objeto plano de telemetría según la gramática de JSON.
        while (posicion < trama.Length - 1)
        {
            Match campo = CampoJson.Match(trama, posicion);
            if (!campo.Success) return false;
            string claveCitada = campo.Groups["clave"].Value;
            string clave = Regex.Unescape(claveCitada.Substring(1, claveCitada.Length - 2));
            string valor = campo.Groups["valor"].Value;
            if (!campos.Add(clave)) return false;
            switch (clave)
            {
                case "mac":
                case "id":
                    if (valor[0] != '"') return false;
                    break;
                case "c":
                    if (!int.TryParse(valor, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _))
                        return false;
                    break;
                case "qw": case "qx": case "qy": case "qz":
                case "ax": case "ay": case "az": case "gx": case "gy": case "gz":
                case "mx": case "my": case "mz": case "temp":
                    if (!float.TryParse(valor, EstiloNumero, CultureInfo.InvariantCulture, out float numero) ||
                        !float.IsFinite(numero)) return false;
                    break;
                default: return false;
            }

            posicion += campo.Length;
            if (posicion == trama.Length - 1) return campos.Contains("mac");
            if (trama[posicion++] != ',') return false;
        }
        return false;
    }

    void ProcessData(string rawData)
    {
        try 
        {
            string cleanData = rawData.Trim(' ', '\t', '\r');
            if (string.IsNullOrEmpty(cleanData) || cleanData.IndexOf('\0') >= 0) return;

            // El receptor histórico imprimía [OK] junto al comienzo de una trama.
            if (cleanData.StartsWith("[OK]{", StringComparison.Ordinal))
                cleanData = cleanData.Substring(4);
            bool entreLlaves = cleanData[0] == '{' && cleanData[cleanData.Length - 1] == '}';

            IMUData sensorData = null;

            // Formato A: Datos en JSON (contiene llaves y comillas)
            if (entreLlaves && cleanData.Contains("\""))
            {
                if (!ValidarCamposJson(cleanData, out var campos)) return;
                sensorData = JsonUtility.FromJson<IMUData>(cleanData);
                if (sensorData != null && EsMacFormatoValido(sensorData.mac))
                {
                    string macUpper = sensorData.mac.Trim().ToUpper();
                    sensorData.mac = macUpper;

                    // Si la trama JSON ya trae cuaterniones (ej: grabaciones antiguas o simuladores)
                    if (sensorData.qw != 0f || sensorData.qx != 0f || sensorData.qy != 0f || sensorData.qz != 0f)
                    {
                        float qwRaw = sensorData.qw;
                        float qxRaw = sensorData.qx;
                        float qyRaw = sensorData.qy;
                        float qzRaw = sensorData.qz;
                        if (!SonComponentesFinitos(qwRaw, qxRaw, qyRaw, qzRaw)) return;

                        string mX = mapX, mY = mapY, mZ = mapZ, mW = mapW;
                        if (configuracionSensores != null)
                        {
                            var slot = configuracionSensores.ObtenerSensorPorMac(macUpper);
                            if (slot != null)
                            {
                                mX = slot.mapX; mY = slot.mapY; mZ = slot.mapZ; mW = slot.mapW;
                            }
                        }

                        float mqx = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mX);
                        float mqy = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mY);
                        float mqz = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mZ);
                        float mqw = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mW);

                        sensorData.qw = mqw;
                        sensorData.qx = -mqx;
                        sensorData.qy = -mqy;
                        sensorData.qz = mqz;
                    }
                    else // Si es un JSON con datos crudos
                    {
                        if (!campos.Contains("ax") || !campos.Contains("ay") || !campos.Contains("az") ||
                            !campos.Contains("gx") || !campos.Contains("gy") || !campos.Contains("gz")) return;
                        int camposMag = (campos.Contains("mx") ? 1 : 0) + (campos.Contains("my") ? 1 : 0) +
                            (campos.Contains("mz") ? 1 : 0);
                        if (camposMag != 0 && camposMag != 3) return;
                        if (!filtrosMadgwick.ContainsKey(macUpper))
                        {
                            var nuevoFiltro = new MadgwickAHRS(betaFiltro);
                            nuevoFiltro.GyroDeadzone = gyroDeadzoneGlobal;
                            nuevoFiltro.YawDeadzone = Mathf.Max(30.0f, 30.0f + (50.0f - sensibilidadGlobal) * 0.1f);
                            filtrosMadgwick.Add(macUpper, nuevoFiltro);
                        }
                        MadgwickAHRS filtro = filtrosMadgwick[macUpper];
                        filtro.GyroDeadzone = gyroDeadzoneGlobal;

                        // Estimar dinámicamente el dt basado en la llegada real de datos en Unity
                        float dt = 0.016667f;
                        float now = Time.realtimeSinceStartup;
                        if (!tiempoInicioCalculo.ContainsKey(macUpper))
                        {
                            tiempoInicioCalculo[macUpper] = now;
                            contadorPaquetes[macUpper] = 0;
                            dtEstimadoSensor[macUpper] = 0.016667f;
                        }
                        contadorPaquetes[macUpper]++;
                        float duration = now - tiempoInicioCalculo[macUpper];
                        if (duration >= 1.0f)
                        {
                            float dtCalculado = duration / contadorPaquetes[macUpper];
                            dtEstimadoSensor[macUpper] = Mathf.Clamp(dtCalculado, 0.002f, 0.1f);
                            contadorPaquetes[macUpper] = 0;
                            tiempoInicioCalculo[macUpper] = now;
                        }
                        dt = dtEstimadoSensor[macUpper];

                        if (sensorData.temp > 0f) filtro.UpdateTemperature(sensorData.temp);
                        filtro.Update6DoF(sensorData.gx, sensorData.gy, sensorData.gz, sensorData.ax, sensorData.ay, sensorData.az, dt);
                        ActualizarOrientacionFija(sensorData, dt);

                        float qwRaw = filtro.QuaternionW;
                        float qxRaw = filtro.QuaternionX;
                        float qyRaw = filtro.QuaternionY;
                        float qzRaw = filtro.QuaternionZ;

                        string mX = mapX, mY = mapY, mZ = mapZ, mW = mapW;
                        if (configuracionSensores != null)
                        {
                            var slot = configuracionSensores.ObtenerSensorPorMac(macUpper);
                            if (slot != null)
                            {
                                mX = slot.mapX; mY = slot.mapY; mZ = slot.mapZ; mW = slot.mapW;
                            }
                        }

                        float mqx = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mX);
                        float mqy = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mY);
                        float mqz = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mZ);
                        float mqw = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mW);

                        sensorData.qw = mqw;
                        sensorData.qx = -mqx;
                        sensorData.qy = -mqy;
                        sensorData.qz = mqz;
                    }
                }
                else return;
            }
            // Formato B: Datos planos delimitados por comas (con o sin llaves, ej: "{MAC,ax,ay,az...}" o "MAC,Timestamp,ax,ay,az...")
            else
            {
                string content = cleanData;
                if (entreLlaves)
                {
                    content = content.Substring(1, content.Length - 2);
                }

                string[] parts = content.Split(',');
                if (parts.Length == 5 || parts.Length == 7 || parts.Length == 10 || parts.Length == 11 || parts.Length == 12)
                {
                    if (!EsMacFormatoValido(parts[0])) return;
                    // Caso B.1: Trama de 5 elementos {MAC, qw, qx, qy, qz} (Cuaternión procesado previamente)
                    if (parts.Length == 5)
                    {
                        sensorData = new IMUData();
                        sensorData.mac = parts[0].Trim().ToUpper();
                        float qwRaw = float.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
                        float qxRaw = float.Parse(parts[2].Trim(), CultureInfo.InvariantCulture);
                        float qyRaw = float.Parse(parts[3].Trim(), CultureInfo.InvariantCulture);
                        float qzRaw = float.Parse(parts[4].Trim(), CultureInfo.InvariantCulture);
                        if (!SonComponentesFinitos(qwRaw, qxRaw, qyRaw, qzRaw)) return;

                        string mX = mapX, mY = mapY, mZ = mapZ, mW = mapW;
                        if (configuracionSensores != null)
                        {
                            var slot = configuracionSensores.ObtenerSensorPorMac(sensorData.mac);
                            if (slot != null)
                            {
                                mX = slot.mapX; mY = slot.mapY; mZ = slot.mapZ; mW = slot.mapW;
                            }
                        }

                        float mqx = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mX);
                        float mqy = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mY);
                        float mqz = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mZ);
                        float mqw = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mW);

                        sensorData.qw = mqw;
                        sensorData.qx = -mqx;
                        sensorData.qy = -mqy;
                        sensorData.qz = mqz;
                    }
                    // Caso B.2: IMU mínima, MPU9250 o ICM-20948 con/sin temperatura.
                    else
                    {
                        // En 11 campos, el protocolo heredado distingue el timestamp entero
                        // de la aceleración inicial decimal del formato sin timestamp.
                        bool timestampValido = uint.TryParse(parts[1].Trim(), NumberStyles.None,
                            CultureInfo.InvariantCulture, out uint timestamp);
                        if (parts.Length == 12 && !timestampValido) return;
                        bool hasTimestamp = parts.Length >= 11 && timestampValido;

                        int offset = hasTimestamp ? 1 : 0;

                        sensorData = new IMUData();
                        sensorData.mac = parts[0].Trim().ToUpper();

                        // Parsear acelerómetro y giroscopio usando el offset calculado
                        sensorData.ax = float.Parse(parts[1 + offset].Trim(), CultureInfo.InvariantCulture);
                        sensorData.ay = float.Parse(parts[2 + offset].Trim(), CultureInfo.InvariantCulture);
                        sensorData.az = float.Parse(parts[3 + offset].Trim(), CultureInfo.InvariantCulture);

                        // Si es la trama original del MPU9250 (10 elementos, sin temperatura), viene en rad/s, por lo que convertimos a deg/s
                        bool esRadianes = (parts.Length == 10);
                        float gyroScale = esRadianes ? Mathf.Rad2Deg : 1.0f;

                        sensorData.gx = float.Parse(parts[4 + offset].Trim(), CultureInfo.InvariantCulture) * gyroScale;
                        sensorData.gy = float.Parse(parts[5 + offset].Trim(), CultureInfo.InvariantCulture) * gyroScale;
                        sensorData.gz = float.Parse(parts[6 + offset].Trim(), CultureInfo.InvariantCulture) * gyroScale;

                        // Magnetómetro
                        if (parts.Length >= 10 + offset)
                        {
                            sensorData.mx = float.Parse(parts[7 + offset].Trim(), CultureInfo.InvariantCulture);
                            sensorData.my = float.Parse(parts[8 + offset].Trim(), CultureInfo.InvariantCulture);
                            sensorData.mz = float.Parse(parts[9 + offset].Trim(), CultureInfo.InvariantCulture);
                        }

                        // Temperatura del chip (parámetro 11 o 12)
                        if (parts.Length >= 11 + offset)
                        {
                            sensorData.temp = float.Parse(parts[10 + offset].Trim(), CultureInfo.InvariantCulture);
                        }

                        if (!TieneLecturaCrudaFinita(sensorData)) return;

                        // --- FUSIÓN INERCIAL LOCAL 6 DoF EN UNITY ---
                        string macUpper = sensorData.mac;

                        if (!filtrosMadgwick.ContainsKey(macUpper))
                        {
                            var nuevoFiltro = new MadgwickAHRS(betaFiltro);
                            nuevoFiltro.GyroDeadzone = gyroDeadzoneGlobal;
                            nuevoFiltro.YawDeadzone = Mathf.Max(30.0f, 30.0f + (50.0f - sensibilidadGlobal) * 0.1f);
                            filtrosMadgwick.Add(macUpper, nuevoFiltro);
                        }
                        MadgwickAHRS filtro = filtrosMadgwick[macUpper];
                        filtro.GyroDeadzone = gyroDeadzoneGlobal;

                        // Diferencial de tiempo (dt) real usando el timestamp de hardware del sensor para evitar colisiones de Update en Unity
                        float dt = 0.016667f; // 60 Hz por defecto
                        if (hasTimestamp)
                        {
                            float currentSensorTS = timestamp;
                            if (ultimoTimestampSensor.TryGetValue(macUpper, out float anterior))
                            {
                                float deltaMs = currentSensorTS - anterior;
                                if (deltaMs == 0f)
                                    dt = 0.004f; // Dos paquetes en el mismo tick de millis()
                                else if (deltaMs > 0f && deltaMs <= 150f)
                                    dt = Mathf.Clamp(deltaMs / 1000f, 0.003f, 0.035f);
                            }
                            ultimoTimestampSensor[macUpper] = currentSensorTS;
                        }
                        else
                        {
                            // Estimar dinámicamente el dt basado en la llegada real de datos en Unity
                            float now = Time.realtimeSinceStartup;
                            if (!tiempoInicioCalculo.ContainsKey(macUpper))
                            {
                                tiempoInicioCalculo[macUpper] = now;
                                contadorPaquetes[macUpper] = 0;
                                dtEstimadoSensor[macUpper] = 0.016667f;
                            }
                            contadorPaquetes[macUpper]++;
                            float duration = now - tiempoInicioCalculo[macUpper];
                            if (duration >= 1.0f)
                            {
                                float dtCalculado = duration / contadorPaquetes[macUpper];
                                dtEstimadoSensor[macUpper] = Mathf.Clamp(dtCalculado, 0.002f, 0.1f);
                                contadorPaquetes[macUpper] = 0;
                                tiempoInicioCalculo[macUpper] = now;
                            }
                            dt = dtEstimadoSensor[macUpper];
                        }

                        // Ejecutar filtro Madgwick 6-DoF con seguimiento térmico sobre los ejes raw (para estabilidad matemática de las ecuaciones)
                        if (sensorData.temp > 0f) filtro.UpdateTemperature(sensorData.temp);
                        filtro.Update6DoF(sensorData.gx, sensorData.gy, sensorData.gz, sensorData.ax, sensorData.ay, sensorData.az, dt);
                        ActualizarOrientacionFija(sensorData, dt);

                        float qwRaw = filtro.QuaternionW;
                        float qxRaw = filtro.QuaternionX;
                        float qyRaw = filtro.QuaternionY;
                        float qzRaw = filtro.QuaternionZ;

                        string mX = mapX, mY = mapY, mZ = mapZ, mW = mapW;
                        if (configuracionSensores != null)
                        {
                            var slot = configuracionSensores.ObtenerSensorPorMac(macUpper);
                            if (slot != null)
                            {
                                mX = slot.mapX; mY = slot.mapY; mZ = slot.mapZ; mW = slot.mapW;
                            }
                        }

                        float mqx = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mX);
                        float mqy = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mY);
                        float mqz = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mZ);
                        float mqw = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mW);

                        sensorData.qw = mqw;
                        sensorData.qx = -mqx;
                        sensorData.qy = -mqy;
                        sensorData.qz = mqz;
                    }
                }
            }
            
            if (sensorData == null || !TieneLecturaCrudaFinita(sensorData)) return;
            float norma = sensorData.qw * sensorData.qw + sensorData.qx * sensorData.qx +
                sensorData.qy * sensorData.qy + sensorData.qz * sensorData.qz;
            if (!float.IsFinite(norma) || norma <= 0f) return;

            // Garantizar siempre hemisferio canónico positivo (QW >= 0) tras el mapeo de ejes
            if (sensorData.qw < 0f)
            {
                sensorData.qw = -sensorData.qw;
                sensorData.qx = -sensorData.qx;
                sensorData.qy = -sensorData.qy;
                sensorData.qz = -sensorData.qz;
            }

            string macRecibida = sensorData.mac.Trim().ToUpper();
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
        }
        catch (Exception ex)
        {
            if (Time.time - lastParseErrorTime > 5f)
            {
                Debug.LogWarning($"<color=orange>[PARSE]</color> Error procesando dato: {ex.Message}");
                lastParseErrorTime = Time.time;
            }
        }
    }
    private static bool TieneLecturaCrudaFinita(IMUData datos) =>
        float.IsFinite(datos.ax) && float.IsFinite(datos.ay) && float.IsFinite(datos.az) &&
        float.IsFinite(datos.gx) && float.IsFinite(datos.gy) && float.IsFinite(datos.gz) &&
        float.IsFinite(datos.mx) && float.IsFinite(datos.my) && float.IsFinite(datos.mz) &&
        float.IsFinite(datos.temp);

    private static bool SonComponentesFinitos(float a, float b, float c, float d) =>
        float.IsFinite(a) && float.IsFinite(b) && float.IsFinite(c) && float.IsFinite(d);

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
