using UnityEngine;
using System.IO.Ports;
using System.Threading;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System;
using System.Globalization;

[System.Serializable]
public class IMUData
{
    public string mac, id;
    public int c;
    public float ax, ay, az, gx, gy, gz, mx, my, mz;
    public float qx, qy, qz, qw;
    public float temp;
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

    private SerialPort serialPort;
    private Thread readThread;
    private bool isRunning = false;
    
    private ConcurrentQueue<string> messageQueue = new ConcurrentQueue<string>();
    
    private float lastMessageTime = 0f;
    private float nextNoDataLogTime = 0f;
    private float lastParseErrorTime = 0f;

    [Header("Configuración Fusión Madgwick Local")]
    [Tooltip("Ganancia beta para el filtro de fusión inercial local (0.013 = 1% óptimo anti-deriva)")]
    public float betaFiltro = 0.013f;

    [Header("Sensibilidad y Zona Muerta")]
    [Tooltip("Sensibilidad de movimiento del sistema (1 a 100%)")]
    public float sensibilidadGlobal = 50f;
    [Tooltip("Umbral fino de ruido electrónico en inclinación (deg/s)")]
    public float gyroDeadzoneGlobal = 1.0f;

    [System.NonSerialized] public Dictionary<string, MadgwickAHRS> filtrosMadgwick = new Dictionary<string, MadgwickAHRS>();
    private Dictionary<string, float> ultimoTiempoTrama = new Dictionary<string, float>();
    private Dictionary<string, float> ultimoTimestampSensor = new Dictionary<string, float>();
    private Dictionary<string, int> contadorPaquetes = new Dictionary<string, int>();
    private Dictionary<string, float> tiempoInicioCalculo = new Dictionary<string, float>();
    private Dictionary<string, float> dtEstimadoSensor = new Dictionary<string, float>();

    [System.NonSerialized] public Dictionary<string, IMUData> SensoresActivos = new Dictionary<string, IMUData>();
    [System.NonSerialized] public Dictionary<string, float> UltimaVezVisto = new Dictionary<string, float>();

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

        // Zona muerta fina para inclinación vertical (pedaleo y abducción lateral fluidos)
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

        SensoresActivos.Clear();
        UltimaVezVisto.Clear();
        filtrosMadgwick.Clear();
        ultimoTiempoTrama.Clear();
        ultimoTimestampSensor.Clear();
        contadorPaquetes.Clear();
        tiempoInicioCalculo.Clear();
        dtEstimadoSensor.Clear();
        while (messageQueue.TryDequeue(out _)) { }
        bufferLectura = "";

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

        CambiarSensibilidad(sensibilidadGlobal);
        lastMessageTime = Time.time;
        ConnectToPort();
    }

    void ConnectToPort()
    {
        try
        {
            if (serialPort != null)
            {
                if (serialPort.IsOpen) serialPort.Close();
                serialPort.Dispose();
            }

            bool conectado = false;

            // 1. Probar el puerto COM especificado
            if (!string.IsNullOrEmpty(portName))
            {
                try
                {
                    serialPort = new SerialPort(portName, BAUD_RATE);
                    serialPort.ReadTimeout = 50; 
                    serialPort.ReadBufferSize = 8192;
                    serialPort.DtrEnable = false;
                    serialPort.RtsEnable = false;
                    serialPort.Open();
                    serialPort.DiscardInBuffer(); 
                    conectado = true;
                }
                catch { conectado = false; }
            }

            // 2. Si falla el puerto por defecto, autodetectar puertos COM de Windows (ej. COM8)
            if (!conectado)
            {
                string[] puertosDisponibles = SerialPort.GetPortNames();
                foreach (string p in puertosDisponibles)
                {
                    try
                    {
                        serialPort = new SerialPort(p, BAUD_RATE);
                        serialPort.ReadTimeout = 50; 
                        serialPort.ReadBufferSize = 8192;
                        serialPort.DtrEnable = false;
                        serialPort.RtsEnable = false;
                        serialPort.Open();
                        serialPort.DiscardInBuffer(); 
                        portName = p;
                        conectado = true;
                        Debug.Log($"<color=green>[SISTEMA CONEXION]</color> Puerto autodetectado exitosamente en: <b>{portName}</b>");
                        break;
                    }
                    catch { continue; }
                }
            }

            if (conectado && serialPort != null && serialPort.IsOpen)
            {
                isRunning = true;
                readThread = new Thread(ReadSerialData);
                readThread.IsBackground = true;
                readThread.Start();
                Debug.Log($"<color=green>[SISTEMA CONEXION]</color> Conectado exitosamente en {portName} a {BAUD_RATE} baudios.");
            }
            else
            {
                Debug.LogWarning($"<color=orange>[SISTEMA CONEXION]</color> Esperando conexión física de hardware serie...");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"<color=red>[ERROR SERIAL]</color> Excepción al conectar puerto: {e.Message}");
        }
    }

    private string bufferLectura = "";

    void ReadSerialData()
    {
        while (isRunning && serialPort != null && serialPort.IsOpen)
        {
            try
            {
                if (serialPort.BytesToRead > 0)
                {
                    string chunk = serialPort.ReadExisting();
                    if (string.IsNullOrEmpty(chunk)) continue;

                    bufferLectura += chunk;

                    if (bufferLectura.Length > 10000) bufferLectura = ""; 

                    if (bufferLectura.Contains("\n"))
                    {
                        string[] lineas = bufferLectura.Split('\n');
                        
                        for (int i = 0; i < lineas.Length - 1; i++)
                        {
                            string m = lineas[i].Trim();
                            if (!string.IsNullOrEmpty(m)) messageQueue.Enqueue(m);
                        }
                        
                        bufferLectura = lineas[lineas.Length - 1];
                    }
                }
            }
            catch (Exception) 
            { 
            }
            Thread.Sleep(1);
        }
    }

    void Update()
    {
        bool llegoAlgoFrame = false;
        int count = 0;
        int maxPacketsPerFrame = 50; // Evitar congelamiento si el hilo de lectura recibe datos más rápido de lo que Unity los procesa

        // Si la cola se congestiona (ej: al perder foco), purgarla para evitar lag y "locuras"
        if (messageQueue.Count > 150)
        {
            while (messageQueue.Count > 50)
            {
                messageQueue.TryDequeue(out _);
            }
        }

        while (count < maxPacketsPerFrame && messageQueue.TryDequeue(out string message))
        {
            count++;
            llegoAlgoFrame = true;
            lastMessageTime = Time.time;
            
            ProcessData(message);
        }

        if (isRunning && !llegoAlgoFrame)
        {
            if (Time.time - lastMessageTime > 2.0f && Time.time > nextNoDataLogTime)
            {
                Debug.Log($"<color=orange>[SISTEMA]</color> Puerto abierto ({portName}) pero sin datos entrantes. Verifica la conexion del ESP32 y que el puerto sea el correcto.");
                nextNoDataLogTime = Time.time + 1.5f;
            }
        }
    }

    public static bool EsMacFormatoValido(string mac)
    {
        if (string.IsNullOrEmpty(mac)) return false;
        string clean = mac.Trim();
        if (clean.Length != 17) return false;
        if (clean[2] != ':' || clean[5] != ':' || clean[8] != ':' || clean[11] != ':' || clean[14] != ':')
            return false;
        return true;
    }

    void ProcessData(string rawData)
    {
        try 
        {
            string cleanData = rawData.Replace("\r", "").Trim();
            if (string.IsNullOrEmpty(cleanData)) return;

            // Limpiar prefijos basura como [OK]{...} o cualquier texto antes de las llaves
            int openBrace = cleanData.IndexOf('{');
            int closeBrace = cleanData.LastIndexOf('}');
            if (openBrace >= 0 && closeBrace > openBrace)
            {
                cleanData = cleanData.Substring(openBrace, closeBrace - openBrace + 1);
            }

            IMUData sensorData = null;

            // Formato A: Datos en JSON (contiene llaves y comillas)
            if (cleanData.StartsWith("{") && cleanData.EndsWith("}") && cleanData.Contains("\""))
            {
                sensorData = JsonUtility.FromJson<IMUData>(cleanData);
                if (sensorData != null && !string.IsNullOrEmpty(sensorData.mac))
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
            // Formato B: Datos planos delimitados por comas (con o sin llaves, ej: "{MAC,ax,ay,az...}" o "MAC,Timestamp,ax,ay,az...")
            else
            {
                string content = cleanData;
                if (content.StartsWith("{") && content.EndsWith("}"))
                {
                    content = content.Substring(1, content.Length - 2);
                }

                string[] parts = content.Split(',');
                if (parts.Length >= 5)
                {
                    // Caso B.1: Trama de 5 elementos {MAC, qw, qx, qy, qz} (Cuaternión procesado previamente)
                    if (parts.Length == 5)
                    {
                        sensorData = new IMUData();
                        sensorData.mac = parts[0].Trim().ToUpper();
                        float qwRaw = float.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
                        float qxRaw = float.Parse(parts[2].Trim(), CultureInfo.InvariantCulture);
                        float qyRaw = float.Parse(parts[3].Trim(), CultureInfo.InvariantCulture);
                        float qzRaw = float.Parse(parts[4].Trim(), CultureInfo.InvariantCulture);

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
                    // Caso B.2: Trama de datos crudos (7 o más elementos)
                    else if (parts.Length >= 7)
                    {
                        // Detectar si la trama incluye el Timestamp en la segunda posición (Nuevo formato de 12 campos: MAC,ts,ax,ay,az,gx,gy,gz,mx,my,mz,t)
                        bool hasTimestamp = false;
                        if (parts.Length >= 12)
                        {
                            hasTimestamp = true;
                        }
                        else if (parts.Length == 11)
                        {
                            if (!parts[1].Contains(".") && long.TryParse(parts[1].Trim(), out long tsVal) && tsVal >= 0)
                            {
                                hasTimestamp = true;
                            }
                        }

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
                            // parts[1] contiene el timestamp de hardware en milisegundos
                            if (float.TryParse(parts[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out float currentSensorTS))
                            {
                                if (ultimoTimestampSensor.ContainsKey(macUpper))
                                {
                                    float deltaMs = currentSensorTS - ultimoTimestampSensor[macUpper];
                                    if (deltaMs == 0f)
                                    {
                                        dt = 0.004f; // Dos paquetes en el mismo tick de millis()
                                    }
                                    else
                                    {
                                        dt = deltaMs / 1000.0f;
                                        // Protección ante reinicios, saltos por paquetes descartados o desbordamiento de millis()
                                        if (dt < 0f || dt > 0.15f)
                                        {
                                            dt = 0.016667f;
                                        }
                                        else
                                        {
                                            dt = Mathf.Clamp(dt, 0.003f, 0.035f);
                                        }
                                    }
                                    ultimoTimestampSensor[macUpper] = currentSensorTS;
                                }
                                else
                                {
                                    ultimoTimestampSensor.Add(macUpper, currentSensorTS);
                                    dt = 0.016667f;
                                }
                            }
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
            
            if (sensorData == null || string.IsNullOrEmpty(sensorData.mac) || !EsMacFormatoValido(sensorData.mac)) return;

            // Garantizar siempre hemisferio canónico positivo (QW >= 0) tras el mapeo de ejes
            if (sensorData.qw < 0f)
            {
                sensorData.qw = -sensorData.qw;
                sensorData.qx = -sensorData.qx;
                sensorData.qy = -sensorData.qy;
                sensorData.qz = -sensorData.qz;
            }

            string macRecibida = sensorData.mac.Trim().ToUpper();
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



    public void CerrarPuerto()
    {
        isRunning = false;
        
        if (readThread != null && readThread.IsAlive) 
        {
            readThread.Join(200);
        }

        if (serialPort != null && serialPort.IsOpen)
        {
            serialPort.Close();
            Debug.Log("<color=yellow>[SERIAL]</color> Puerto cerrado correctamente.");
        }
    }

    void OnApplicationQuit() 
    {
        CerrarPuerto();
    }

    void OnDisable()
    {
        CerrarPuerto();
    }

    void OnDestroy()
    {
        CerrarPuerto();
    }
}