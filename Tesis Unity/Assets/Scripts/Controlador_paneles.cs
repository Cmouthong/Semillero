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
    [SerializeField] private Button plantillaBoton;
    [SerializeField] private Button botonReiniciar;

    private GameObject panelPrevioActivo;
    private TMP_Text estadoSesion;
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
        if (configuracion != null && grabador != null && navegacion != null && plantillaBoton != null)
            CrearResumenSesion();
    }

    private void CrearResumenSesion()
    {
        string ejercicio = configuracion.PerfilAplicado?.Nombre ?? "Configuración manual";
        if (grabador.SinCargaExterna) ejercicio += " · Sin carga externa";

        var preparacion = CrearEtiqueta(panelBienvenida.transform, "Paso Preparación", Color.black, 30f);
        preparacion.fontStyle = FontStyles.Bold;
        preparacion.text = $"1. Preparación  |  {ejercicio}";
        Colocar(preparacion.rectTransform, new Vector2(0.5f, 1f), 0f, -23f, 1400f, 38f);

        var tarjeta = new GameObject("Resumen de sesión", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        tarjeta.rectTransform.SetParent(panelCapturaDatos.transform, false);
        tarjeta.color = new Color32(21, 33, 49, 246);
        tarjeta.raycastTarget = false;
        Colocar(tarjeta.rectTransform, new Vector2(1f, 0.5f), -279f, -90f, 476f, 254f);

        var captura = CrearEtiqueta(tarjeta.transform, "Paso Captura", Color.white, 27f);
        captura.fontStyle = FontStyles.Bold;
        captura.text = $"2. Captura\n{ejercicio}";
        Colocar(captura.rectTransform, new Vector2(0.5f, 1f), 0f, -48f, 440f, 72f);

        estadoSesion = CrearEtiqueta(tarjeta.transform, "Estado de guardado", new Color32(216, 230, 241, 255), 22f);
        Colocar(estadoSesion.rectTransform, new Vector2(0.5f, 1f), 0f, -132f, 440f, 90f);

        botonComparar = Instantiate(plantillaBoton, tarjeta.transform);
        botonComparar.name = "Comparar esta sesión";
        var etiqueta = botonComparar.GetComponentInChildren<TMP_Text>();
        etiqueta.text = botonComparar.name;
        etiqueta.fontSize = 28f;
        etiqueta.enableAutoSizing = false;
        etiqueta.raycastTarget = false;
        botonComparar.image.color = new Color32(11, 105, 132, 255);
        var colores = botonComparar.colors;
        colores.highlightedColor = new Color32(182, 233, 250, 255);
        colores.selectedColor = new Color32(122, 207, 238, 255);
        botonComparar.colors = colores;
        Colocar((RectTransform)botonComparar.transform, new Vector2(0.5f, 1f), 0f, -212f, 440f, 56f);
        botonComparar.onClick.AddListener(CompararSesionGuardada);
        botonComparar.gameObject.SetActive(false);
    }

    private static TMP_Text CrearEtiqueta(Transform padre, string nombre, Color color, float tamano)
    {
        var texto = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        texto.rectTransform.SetParent(padre, false);
        texto.color = color;
        texto.fontSizeMax = tamano;
        texto.fontSizeMin = 17f;
        texto.enableAutoSizing = true;
        texto.alignment = TextAlignmentOptions.Center;
        texto.overflowMode = TextOverflowModes.Ellipsis;
        texto.raycastTarget = false;
        return texto;
    }

    private static void Colocar(RectTransform rect, Vector2 ancla, float x, float y, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = ancla;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(ancho, alto);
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
        estadoSesion.text = estado;

        bool mostrar = disponible && !CapturaOcupada && !saliendo;
        if (botonComparar.gameObject.activeSelf == mostrar) return;

        botonComparar.gameObject.SetActive(mostrar);
        var eventos = EventSystem.current;
        if (eventos == null) return;
        var foco = eventos.currentSelectedGameObject;
        if (!mostrar && foco == botonComparar.gameObject)
            eventos.SetSelectedGameObject(null);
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
                gestorConfig.GenerarVistaConfiguracion();
            }
        }
    }

    /// <summary>
    /// Oculta el PanelDeCambioEjes y restaura el panel de fondo previo
    /// </summary>
    public void CerrarPanelCambioEjes()
    {
        if (panelDeCambioEjes != null)
        {
            panelDeCambioEjes.SetActive(false);
        }

        // Restaurar el panel que estaba activo antes
        if (panelPrevioActivo != null)
        {
            panelPrevioActivo.SetActive(true);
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
