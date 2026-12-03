using UnityEngine;
using TMPro;

public class Mostrar_dato : MonoBehaviour
{
    [Header("Conexión Automática")]
    private Conexion scriptConexion; 

    [Header("Identificación de este Panel")]
    public string MAC_Asignada; // Se asigna automáticamente desde el Gestor

    [Header("Referencias UI")]
    public TMP_Text tituloTexto; // Ej: [Muslo Derecho] - MAC
    public TMP_Text datosTexto;  // Ej: Acel: X:0, Y:0...

    // Caché para evitar reconstrucciones innecesarias del Canvas y TextMeshPro a 60 FPS
    private float proximoRefrescoUI = 0f;
    private const float IntervaloRefrescoUI = 0.10f; // 10 Hz para lectura fluida sin saturar CPU/Canvas
    private string macCacheada = "";
    private string nombreSensorCacheado = "Desconocido";
    private int ultimoEstadoConexion = -1; // -1: no inicializado, 0: desconectado, 1: conectado
    private string ultimoTituloAsignado = "";

    void Start()
    {
        scriptConexion = FindAnyObjectByType<Conexion>();
        // Escalonar el primer refresco entre tarjetas para no actualizar las 13 en el mismo fotograma
        proximoRefrescoUI = Time.unscaledTime + Random.Range(0f, IntervaloRefrescoUI);
    }

    void Update()
    {
        if (Time.unscaledTime < proximoRefrescoUI) return;
        proximoRefrescoUI = Time.unscaledTime + IntervaloRefrescoUI;

        if (scriptConexion == null || string.IsNullOrEmpty(MAC_Asignada)) return;

        if (macCacheada != MAC_Asignada)
        {
            macCacheada = MAC_Asignada.Trim().ToUpper();
            nombreSensorCacheado = "Desconocido";
            if (scriptConexion.configuracionSensores != null)
            {
                var slot = scriptConexion.configuracionSensores.ObtenerSensorPorMac(macCacheada);
                if (slot != null) nombreSensorCacheado = slot.Nombre;
            }
            ultimoEstadoConexion = -1;
        }
        else if (nombreSensorCacheado == "Desconocido" && scriptConexion.configuracionSensores != null)
        {
            var slot = scriptConexion.configuracionSensores.ObtenerSensorPorMac(macCacheada);
            if (slot != null) nombreSensorCacheado = slot.Nombre;
        }

        // Verificar estado de conexión
        bool estaConectado = false;
        IMUData data = null;

        if (scriptConexion.SensoresActivos.TryGetValue(macCacheada, out data))
        {
            float ultimaVez = scriptConexion.UltimaVezVisto[macCacheada];
            float tiempoInactivo = Time.time - ultimaVez;
            estaConectado = data != null && tiempoInactivo < 1.0f; // Timeout de 1 segundo
        }

        int estadoActual = estaConectado ? 1 : 0;

        // Actualizar UI del Título únicamente cuando cambia el título o el estado de conexión
        if (tituloTexto != null)
        {
            string nuevoTitulo = $"[{nombreSensorCacheado}] - {macCacheada}";
            if (nuevoTitulo != ultimoTituloAsignado)
            {
                ultimoTituloAsignado = nuevoTitulo;
                tituloTexto.text = nuevoTitulo;
            }
            if (estadoActual != ultimoEstadoConexion)
            {
                tituloTexto.color = estaConectado ? new Color(0.02f, 0.12f, 0.45f, 1f) : Color.red;
            }
        }

        // Actualizar UI de Datos (cuando está desconectado solo se asigna una vez para no ensuciar el Canvas cada frame)
        if (datosTexto != null)
        {
            if (estaConectado && data != null)
            {
                string infoTemp = "N/A";
                if (data.temp > 0f)
                {
                    infoTemp = $"{data.temp:F1} °C";
                    if (scriptConexion.filtrosMadgwick != null &&
                        scriptConexion.filtrosMadgwick.TryGetValue(macCacheada, out MadgwickAHRS f) &&
                        f != null)
                    {
                        float deltaT = data.temp - f.TemperaturaReferencia;
                        if (Mathf.Abs(deltaT) >= 4.0f)
                        {
                            infoTemp += $" <color=#051F73>(Δ{deltaT:+0.0;-0.0}°C)</color>";
                        }
                    }
                }

                datosTexto.text = $"<b>CUATERNIONES:</b>\n" +
                                  $"QW: {data.qw:F3}\n" +
                                  $"QX: {data.qx:F3}\n" +
                                  $"QY: {data.qy:F3}\n" +
                                  $"QZ: {data.qz:F3}\n" +
                                  $"<b>TEMP:</b> {infoTemp}";
            }
            else if (ultimoEstadoConexion != 0)
            {
                datosTexto.text = "<color=red><i>SENSOR FUERA DE LÍNEA</i></color>";
            }
        }

        ultimoEstadoConexion = estadoActual;
    }
}
