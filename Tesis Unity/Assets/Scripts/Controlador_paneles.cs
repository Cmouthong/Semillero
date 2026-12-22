using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Controlador_paneles : MonoBehaviour
{
    [Header("Paneles a controlar")]
    [Tooltip("El panel de configuración inicial (Bienvenida)")]
    public GameObject panelBienvenida;

    [Tooltip("El panel de visualización de datos de sensores (Captura)")]
    public GameObject panelCapturaDatos;

    [Tooltip("El panel para cambiar los ejes de los sensores (PanelDeCambioEjes)")]
    public GameObject panelDeCambioEjes;

    [Header("Referencias Sistema")]
    [Tooltip("Referencia al script de conexión serie para apagarlo al reiniciar")]
    public Conexion sistemaConexion;

    [Header("Sesión guardada")]
    [SerializeField] private GestorConfiguracionInicial configuracion;
    [SerializeField] private GrabadorDatosCSV grabador;
    [SerializeField] private GestorMenuPrincipal navegacion;
    [SerializeField] private Button botonReiniciar;
    [SerializeField] private VistaCapturaMoCap vista;
    internal VistaCapturaMoCap Vista => vista;

    private GameObject panelPrevioActivo;
    private Button botonComparar;
    private bool saliendo;
    private const float IntervaloComprobacionCsv = 0.5f;
    private string rutaComprobada;
    private bool csvDisponible;
    private float siguienteComprobacionCsv;
    private bool capturaEstabaOcupada;
    private (string mensaje, string ruta, bool finalizandoVideo)? estadoMostrado;
    private string textoEstado;
    private ControladorHuesosMoCap avatar;
    private bool calibracionSolicitada;

    private bool VideoOcupado
    {
        get
        {
            var video = GrabadorVideoMoCap.Instancia;
            return video != null && video.Ocupado;
        }
    }
    internal bool CapturaOcupada => (grabador != null && grabador.Ocupado) || VideoOcupado;
    private bool PuedeReiniciar(bool ocupada) => !ocupada && !(grabador != null && grabador.PuedeReintentarGuardado);

    void Start()
    {
        // Al iniciar la escena, siempre mostramos la configuración y ocultamos la captura y el panel de ejes
        if (panelBienvenida != null) panelBienvenida.SetActive(true);
        if (panelCapturaDatos != null) panelCapturaDatos.SetActive(false);
        if (panelDeCambioEjes != null) panelDeCambioEjes.SetActive(false);
        if (Vista == null) return;
        avatar = FindAnyObjectByType<ControladorHuesosMoCap>();
        if (avatar != null) avatar.SolicitarCalibracionDesdeUI = SolicitarCalibracion;
        Vista.Construir(this, configuracion, grabador, botonReiniciar);
        botonComparar = Vista.Comparar;
        botonComparar.onClick.AddListener(CompararSesionGuardada);
        Vista.FocoPreparacion.Select();
    }

    private void LateUpdate()
    {
        if (calibracionSolicitada)
        {
            calibracionSolicitada = false;
            if (PuedeCalibrar())
                Vista.MostrarResultadoMontaje(avatar != null ? avatar.CalibrarMontaje() : null);
        }
        bool videoOcupado = VideoOcupado;
        bool ocupada = (grabador != null && grabador.Ocupado) || videoOcupado;
        if (botonReiniciar != null) botonReiniciar.interactable = PuedeReiniciar(ocupada);
        if (Vista != null && panelBienvenida.activeInHierarchy) Vista.MostrarPreparacion();
        if (botonComparar == null || !panelCapturaDatos.activeInHierarchy)
        {
            rutaComprobada = null;
            return;
        }

        string ruta = grabador.RutaSesionGuardada;
        if (ruta == null || grabador.estaGrabando)
            rutaComprobada = null;
        else if (ruta != rutaComprobada || (capturaEstabaOcupada && !ocupada) || Time.unscaledTime >= siguienteComprobacionCsv)
            ComprobarCsv(ruta);
        capturaEstabaOcupada = ocupada;

        bool disponible = rutaComprobada != null && csvDisponible;
        string mensaje = rutaComprobada != null && !disponible
            ? "El CSV de esta sesión ya no está disponible." : grabador.EstadoGrabacion;
        var estado = (mensaje, ruta: disponible ? ruta : null, finalizandoVideo: videoOcupado && !grabador.estaGrabando);
        if (estadoMostrado != estado)
        {
            estadoMostrado = estado;
            textoEstado = estado.mensaje;
            if (estado.ruta != null) textoEstado += "\n" + Path.GetFileName(estado.ruta);
            if (estado.finalizandoVideo) textoEstado += "\nFinalizando vídeo…";
        }
        bool mostrar = disponible && grabador.SesionGuardadaComparable && !ocupada && !saliendo;
        Vista.MostrarCaptura(ocupada, videoOcupado, textoEstado, disponible, mostrar);
        if (botonComparar.gameObject.activeSelf == mostrar) return;

        botonComparar.gameObject.SetActive(mostrar);
        var eventos = EventSystem.current;
        if (eventos == null) return;
        var foco = eventos.currentSelectedGameObject;
        if (!mostrar && foco == botonComparar.gameObject)
            Vista.FocoCaptura.Select();
        if (mostrar && (foco == null || foco == grabador.textoBotonGrabacion?.GetComponentInParent<Button>()?.gameObject))
            botonComparar.Select();
    }

    private bool PuedeCalibrar()
    {
        if (!isActiveAndEnabled || !panelCapturaDatos.activeInHierarchy || CapturaOcupada || saliendo)
            return false;
        var foco = EventSystem.current?.currentSelectedGameObject;
        return foco == null || (foco.GetComponentInParent<TMP_InputField>() == null &&
            foco.GetComponentInParent<InputField>() == null);
    }

    internal void SolicitarCalibracion()
    {
        if (PuedeCalibrar()) calibracionSolicitada = true;
    }

    private void OnDisable() => calibracionSolicitada = false;

    private bool ComprobarCsv(string ruta)
    {
        rutaComprobada = ruta;
        csvDisponible = File.Exists(ruta);
        siguienteComprobacionCsv = Time.unscaledTime + IntervaloComprobacionCsv;
        return csvDisponible;
    }

    private void CompararSesionGuardada()
    {
        if (saliendo || CapturaOcupada || !botonComparar.isActiveAndEnabled || !botonComparar.IsInteractable()) return;
        string ruta = grabador.RutaSesionGuardada;
        if (ruta == null || !grabador.SesionGuardadaComparable || !ComprobarCsv(ruta)) return;

        saliendo = true;
        calibracionSolicitada = false;
        botonComparar.interactable = false;
        navegacion.AbrirComparacion(ruta, configuracion.PerfilAplicado);
    }

    public void ActivarSensores()
    {
        CerrarPanelCambioEjes();
        if (panelBienvenida != null) panelBienvenida.SetActive(false);
        if (panelCapturaDatos != null) panelCapturaDatos.SetActive(true);

        GestorUI_MoCap gestorUI = FindAnyObjectByType<GestorUI_MoCap>();
        if (gestorUI != null)
        {
            gestorUI.GenerarPaneles();
        }
        Vista?.FocoCaptura.Select();
    }

    /// <summary>
    /// Alterna la visibilidad del PanelDeCambioEjes (abrir / cerrar) apagando el panel de fondo
    /// </summary>
    public void TogglePanelCambioEjes()
    {
        if (panelDeCambioEjes == null)
        {
            panelDeCambioEjes = GameObject.Find("PanelDeCambioEjes");
        }

        if (panelDeCambioEjes != null)
        {
            if (!panelDeCambioEjes.activeSelf)
            {
                AbrirPanelCambioEjes();
            }
            else
            {
                CerrarPanelCambioEjes();
            }
        }
    }

    /// <summary>
    /// Muestra el PanelDeCambioEjes y oculta el panel de fondo activo para evitar solapamientos
    /// </summary>
    public void AbrirPanelCambioEjes()
    {
        if (CapturaOcupada || saliendo) return;

        if (panelDeCambioEjes == null)
        {
            panelDeCambioEjes = GameObject.Find("PanelDeCambioEjes");
        }
        if (panelDeCambioEjes == null || panelDeCambioEjes.activeSelf) return;

        calibracionSolicitada = false;
        Vista?.CerrarDetalleSensor(false);

        // Guardar cuál panel estaba activo de fondo antes de abrir los ejes
        if (panelCapturaDatos != null && panelCapturaDatos.activeSelf)
        {
            panelPrevioActivo = panelCapturaDatos;
            panelCapturaDatos.SetActive(false);
        }
        else if (panelBienvenida != null && panelBienvenida.activeSelf)
        {
            panelPrevioActivo = panelBienvenida;
            panelBienvenida.SetActive(false);
        }

        panelDeCambioEjes.SetActive(true);
        configuracion?.AbrirBorradorEjes();
        Vista?.FocoEjes.Select();
    }

    /// <summary>
    /// Oculta el PanelDeCambioEjes y restaura el panel de fondo previo
    /// </summary>
    public void CerrarPanelCambioEjes()
    {
        if (panelDeCambioEjes == null || !panelDeCambioEjes.activeSelf) return;
        configuracion?.DescartarBorradorEjes();
        panelDeCambioEjes.SetActive(false);

        // Restaurar el panel que estaba activo antes
        if (panelPrevioActivo != null)
        {
            panelPrevioActivo.SetActive(true);
            Vista?.VolverAEjes(panelPrevioActivo == panelCapturaDatos).Select();
            panelPrevioActivo = null;
        }
        else
        {
            // Fallback por defecto si no había registro
            if (panelCapturaDatos != null) panelCapturaDatos.SetActive(true);
        }

    }

    /// <summary>
    /// Reinicia la escena completa para asegurar una limpieza total de datos y hilos.
    /// </summary>
    public void RegresarAConfiguracion()
    {
        if (!PuedeReiniciar(CapturaOcupada) || saliendo) return;
        saliendo = true;
        calibracionSolicitada = false;

        // 1. Cerrar la conexión serie de forma segura antes de salir
        if (sistemaConexion != null)
        {
            sistemaConexion.CerrarPuerto();
        }

        // 2. Recargar la escena actual de forma limpia
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
