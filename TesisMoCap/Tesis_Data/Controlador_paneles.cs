using UnityEngine;
using UnityEngine.SceneManagement;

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

    private GameObject panelPrevioActivo;

    void Start()
    {
        // Al iniciar la escena, siempre mostramos la configuración y ocultamos la captura y el panel de ejes
        if (panelBienvenida != null) panelBienvenida.SetActive(true);
        if (panelCapturaDatos != null) panelCapturaDatos.SetActive(false);
        if (panelDeCambioEjes != null) panelDeCambioEjes.SetActive(false);
    }

    public void ActivarSensores()
    {
        if (panelBienvenida != null) panelBienvenida.SetActive(false);
        if (panelCapturaDatos != null) panelCapturaDatos.SetActive(true);
        if (panelDeCambioEjes != null) panelDeCambioEjes.SetActive(false);

        GestorUI_MoCap gestorUI = FindFirstObjectByType<GestorUI_MoCap>();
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

            GestorConfiguracionInicial gestorConfig = FindFirstObjectByType<GestorConfiguracionInicial>();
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

        GestorUI_MoCap gestorUI = FindFirstObjectByType<GestorUI_MoCap>();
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
        // 1. Cerrar la conexión serie de forma segura antes de salir
        if (sistemaConexion != null)
        {
            sistemaConexion.CerrarPuerto();
        }

        // 2. Recargar la escena actual de forma limpia
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}