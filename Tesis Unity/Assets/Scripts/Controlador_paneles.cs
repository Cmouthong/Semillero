using System.IO;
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
    private string archivoNoDisponible;

    private bool VideoOcupado => GrabadorVideoMoCap.Instancia != null && GrabadorVideoMoCap.Instancia.Ocupado;
    private bool CapturaOcupada => (grabador != null && grabador.estaGrabando) || VideoOcupado;

    void Start()
    {
        // Al iniciar la escena, siempre mostramos la configuración y ocultamos la captura y el panel de ejes
        if (panelBienvenida != null) panelBienvenida.SetActive(true);
        if (panelCapturaDatos != null) panelCapturaDatos.SetActive(false);
        if (panelDeCambioEjes != null) panelDeCambioEjes.SetActive(false);
        if (Vista == null) return;
        Vista.Construir(this, configuracion, grabador, botonReiniciar);
        botonComparar = Vista.Comparar;
        botonComparar.onClick.AddListener(CompararSesionGuardada);
        Vista.FocoPreparacion.Select();
    }

    private void LateUpdate()
    {
        if (botonReiniciar != null) botonReiniciar.interactable = !CapturaOcupada;
        if (botonComparar == null || !panelCapturaDatos.activeInHierarchy) return;

        string ruta = grabador.RutaSesionGuardada;
        bool disponible = ruta != null && ruta != archivoNoDisponible;
        string estado = archivoNoDisponible != null && ruta == archivoNoDisponible
            ? "El CSV de esta sesión ya no está disponible."
            : grabador.EstadoGrabacion;
        if (disponible) estado += "\n" + Path.GetFileName(ruta);
        if (VideoOcupado && !grabador.estaGrabando) estado += "\nFinalizando vídeo…";
        Vista.MostrarCaptura(CapturaOcupada, VideoOcupado, estado, disponible);

        bool mostrar = disponible && !CapturaOcupada && !saliendo;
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

    private void CompararSesionGuardada()
    {
        if (saliendo || CapturaOcupada || !botonComparar.isActiveAndEnabled || !botonComparar.IsInteractable()) return;
        string ruta = grabador.RutaSesionGuardada;
        if (ruta == null) return;
        if (!File.Exists(ruta))
        {
            archivoNoDisponible = ruta;
            return;
        }

        saliendo = true;
        botonComparar.interactable = false;
        navegacion.AbrirComparacion(ruta, configuracion.PerfilAplicado);
    }

    public void ActivarSensores()
    {
        if (panelBienvenida != null) panelBienvenida.SetActive(false);
        if (panelCapturaDatos != null) panelCapturaDatos.SetActive(true);
        if (panelDeCambioEjes != null) panelDeCambioEjes.SetActive(false);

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

        if (panelDeCambioEjes != null)
        {
            panelDeCambioEjes.SetActive(true);

            GestorConfiguracionInicial gestorConfig = FindAnyObjectByType<GestorConfiguracionInicial>();
            if (gestorConfig != null)
            {
                gestorConfig.GenerarVistaConfiguracion(regenerarMac: false);
            }
            Vista?.FocoEjes.Select();
        }
    }

    /// <summary>
    /// Oculta el PanelDeCambioEjes y restaura el panel de fondo previo
    /// </summary>
    public void CerrarPanelCambioEjes()
    {
        if (panelDeCambioEjes == null || !panelDeCambioEjes.activeSelf) return;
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

        GestorUI_MoCap gestorUI = FindAnyObjectByType<GestorUI_MoCap>();
        if (gestorUI != null)
        {
            gestorUI.GenerarPaneles();
        }
    }

    /// <summary>
    /// Reinicia la escena completa para asegurar una limpieza total de datos y hilos.
    /// </summary>
    public void RegresarAConfiguracion()
    {
        if (CapturaOcupada || saliendo) return;

        // 1. Cerrar la conexión serie de forma segura antes de salir
        if (sistemaConexion != null)
        {
            sistemaConexion.CerrarPuerto();
        }

        // 2. Recargar la escena actual de forma limpia
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
