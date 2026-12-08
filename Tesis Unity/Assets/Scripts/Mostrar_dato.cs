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
    internal bool PresentacionCompacta { get; set; }

    void Start()
    {
        // Busca automáticamente el script Conexion en la escena
        scriptConexion = FindAnyObjectByType<Conexion>();
    }

    void Update()
    {
        if (scriptConexion == null || string.IsNullOrEmpty(MAC_Asignada)) return;

        string macLimpia = MAC_Asignada.Trim().ToUpper();

        // 1. Mostrar el nombre SIEMPRE (incluso si no ha recibido datos ni está en el diccionario)
        string nombreSensor = "Desconocido";
        int numeroSensor = 0;
        if (scriptConexion.configuracionSensores != null)
        {
            var slot = scriptConexion.configuracionSensores.ObtenerSensorPorMac(macLimpia);
            if (slot != null) nombreSensor = slot.Nombre;
            numeroSensor = scriptConexion.configuracionSensores.ObtenerNumeroSensor(macLimpia);
        }

        // 2. Verificar estado de conexión
        bool estaConectado = scriptConexion.TryObtenerLecturaReciente(
            macLimpia, Conexion.SegundosSensorEnLinea, out IMUData data);

        // 3. Actualizar UI del Título (Se ejecuta SIEMPRE para evitar el "New Text")
        if (tituloTexto != null)
        {
            string etiqueta = numeroSensor > 0 ? $"#{numeroSensor} · {nombreSensor}" : nombreSensor;
            tituloTexto.text = PresentacionCompacta ? $"{etiqueta}\n{macLimpia}" : $"[{etiqueta}] - {macLimpia}";
            tituloTexto.color = PresentacionCompacta
                ? (estaConectado ? VistaCapturaMoCap.Accion : VistaCapturaMoCap.Texto)
                : (estaConectado ? new Color(0.2f, 0.8f, 0.2f) : Color.red);
        }

        // 4. Actualizar UI de Datos (Solo muestra cuaterniones y MAC de forma simplificada)
        if (datosTexto != null)
        {
            if (estaConectado && data != null)
            {
                string infoTemp = "N/A";
                if (data.temp > 0f)
                {
                    infoTemp = $"{data.temp:F1} °C";
                    MadgwickAHRS f = null;
                    if (scriptConexion.filtrosMadgwick != null && scriptConexion.filtrosMadgwick.TryGetValue(macLimpia, out f) && f != null)
                    {
                        float deltaT = data.temp - f.TemperaturaReferencia;
                        if (Mathf.Abs(deltaT) >= 4.0f)
                        {
                            infoTemp += PresentacionCompacta
                                ? $" <color=#FF8A78>(Δ{deltaT:+0.0;-0.0}°C)</color>"
                                : $" <color=yellow>(Δ{deltaT:+0.0;-0.0}°C)</color>";
                        }
                    }
                }

                datosTexto.text = PresentacionCompacta
                    ? $"En línea\nQW {data.qw:F1}  QX {data.qx:F1}\nQY {data.qy:F1}  QZ {data.qz:F1}\nTemp. {infoTemp}"
                    : $"<b>CUATERNIONES:</b>\n" +
                                  $"QW: {data.qw:F1}\n" +
                                  $"QX: {data.qx:F1}\n" +
                                  $"QY: {data.qy:F1}\n" +
                                  $"QZ: {data.qz:F1}\n" +
                                  $"<b>TEMP:</b> {infoTemp}";
            }
            else
            {
                // Si no está en el diccionario o pasó el timeout
                datosTexto.text = PresentacionCompacta ? "<color=#FF8A78>Sin señal</color>"
                    : "<color=red><i>SENSOR FUERA DE LÍNEA</i></color>";
            }
        }
    }
}
