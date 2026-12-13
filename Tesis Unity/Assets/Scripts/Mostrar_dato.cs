using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
    internal VistaCapturaMoCap vista;
    internal Button botonDetalles;

    internal struct LecturaDetalle
    {
        public string titulo;
        public string estado;
        public string mac;
        public string cuaterniones;
        public string temperatura;
    }

    void Start()
    {
        // Busca automáticamente el script Conexion en la escena
        scriptConexion = FindAnyObjectByType<Conexion>();
    }

    void Update()
    {
        ActualizarLectura();
    }

    internal void ActualizarLectura()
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

        // 2. Verificar estado de conexión con la misma regla de frescura de siempre.
        bool estaConectado = scriptConexion.TryObtenerLecturaReciente(
            macLimpia, Conexion.SegundosSensorEnLinea, out IMUData data);
        string titulo = EstadoSegmentoMoCap.Titulo(numeroSensor, nombreSensor);

        // 3. Actualizar UI del Título (Se ejecuta SIEMPRE para evitar el "New Text")
        if (tituloTexto != null)
        {
            tituloTexto.text = PresentacionCompacta ? titulo : $"[{titulo}] - {macLimpia}";
            tituloTexto.color = PresentacionCompacta
                ? VistaCapturaMoCap.Texto
                : (estaConectado ? new Color(0.2f, 0.8f, 0.2f) : Color.red);
        }

        string estado = null;
        if (PresentacionCompacta)
        {
            estado = EstadoSegmentoMoCap.DescribirEstado(estaConectado,
                estaConectado || (scriptConexion.SensoresActivos.TryGetValue(macLimpia, out IMUData anterior) &&
                    anterior != null));
            datosTexto.text = estado;
            datosTexto.color = estaConectado ? VistaCapturaMoCap.Accion : VistaCapturaMoCap.Alerta;
            if (vista == null || !vista.MuestraDetalleDe(this)) return;
        }

        // Solo se formatean datos técnicos para la hoja abierta o el panel legado.
        float? referencia = null;
        if (scriptConexion.filtrosMadgwick != null &&
            scriptConexion.filtrosMadgwick.TryGetValue(macLimpia, out MadgwickAHRS filtro) && filtro != null)
            referencia = filtro.TemperaturaReferencia;
        bool conDatos = estaConectado && data != null;
        if (PresentacionCompacta)
        {
            vista.ActualizarDetalleSensor(new LecturaDetalle
            {
                titulo = titulo,
                estado = estado,
                mac = macLimpia,
                cuaterniones = conDatos
                    ? EstadoSegmentoMoCap.DescribirCuaterniones(data.qw, data.qx, data.qy, data.qz)
                    : "Cuaterniones sin datos",
                temperatura = EstadoSegmentoMoCap.DescribirTemperatura(conDatos ? data.temp : 0f,
                    referencia, out _)
            });
            return;
        }

        if (datosTexto != null)
        {
            if (conDatos)
            {
                string infoTemp = "N/A";
                if (data.temp > 0f)
                {
                    infoTemp = $"{data.temp:F1} °C";
                    if (referencia.HasValue)
                    {
                        float deltaT = data.temp - referencia.Value;
                        if (Mathf.Abs(deltaT) >= 4.0f)
                            infoTemp += $" <color=yellow>(Δ{deltaT:+0.0;-0.0}°C)</color>";
                    }
                }

                datosTexto.text = $"<b>CUATERNIONES:</b>\n" +
                                  $"QW: {data.qw:F1}\n" +
                                  $"QX: {data.qx:F1}\n" +
                                  $"QY: {data.qy:F1}\n" +
                                  $"QZ: {data.qz:F1}\n" +
                                  $"<b>TEMP:</b> {infoTemp}";
            }
            else
            {
                // Si no está en el diccionario o pasó el timeout
                datosTexto.text = "<color=red><i>SENSOR FUERA DE LÍNEA</i></color>";
            }
        }

    }
}
