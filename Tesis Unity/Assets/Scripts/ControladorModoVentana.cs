using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Controlador global para alternar entre Pantalla Completa y Modo Ventana.
/// Soporta:
/// 1. Atajo de teclado universal F11 (y Alt + Enter).
/// 2. Ventana redimensionable y persistencia de configuración en PlayerPrefs.
/// 3. Control uGUI colocado por cada vista en su propia zona de acciones.
/// </summary>
public class ControladorModoVentana : MonoBehaviour
{
    private static ControladorModoVentana _instancia;
    public static ControladorModoVentana Instancia => _instancia;

    [Header("Configuración de Modo Ventana")]
    [Tooltip("Ancho predeterminado de la ventana en píxeles")]
    public int anchoVentana = 1280;

    [Tooltip("Alto predeterminado de la ventana en píxeles")]
    public int altoVentana = 720;

    internal const string EtiquetaModo = "Modo de pantalla (F11)";

    private const string PREF_KEY_VENTANA = "MoCap_ModoVentana";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InicializarAutomaticamente()
    {
        if (_instancia == null)
        {
            GameObject go = new GameObject("ControladorModoVentana_Global");
            go.AddComponent<ControladorModoVentana>();
            DontDestroyOnLoad(go);
        }
    }

    void Awake()
    {
        if (_instancia == null)
        {
            _instancia = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        // Cargar preferencia guardada
        bool esModoVentana = PlayerPrefs.GetInt(PREF_KEY_VENTANA, 0) == 1;
        if (esModoVentana)
        {
            PonerModoVentana(anchoVentana, altoVentana);
        }
    }

    void Update()
    {
        bool alternar = false;

#if ENABLE_INPUT_SYSTEM
        try
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.f11Key.wasPressedThisFrame)
                {
                    alternar = true;
                }
                if ((kb.leftAltKey.isPressed || kb.rightAltKey.isPressed) && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                {
                    alternar = true;
                }
            }
        }
        catch { }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        try
        {
            if (Input.GetKeyDown(KeyCode.F11))
            {
                alternar = true;
            }
            if ((Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) && Input.GetKeyDown(KeyCode.Return))
            {
                alternar = true;
            }
        }
        catch { }
#endif

        if (alternar)
        {
            Alternar();
        }
    }

    /// <summary>
    /// Alterna entre pantalla completa y modo ventana guardando la preferencia.
    /// </summary>
    public static void Alternar()
    {
        if (_instancia != null)
        {
            _instancia.AlternarInstancia();
        }
        else
        {
            bool ventanaActual = !Screen.fullScreen || Screen.fullScreenMode == FullScreenMode.Windowed;
            if (ventanaActual)
            {
                Resolution res = Screen.currentResolution;
                Screen.SetResolution(res.width, res.height, FullScreenMode.FullScreenWindow);
                PlayerPrefs.SetInt(PREF_KEY_VENTANA, 0);
            }
            else
            {
                int w = Mathf.Min(1600, Screen.currentResolution.width - 80);
                int h = Mathf.Min(900, Screen.currentResolution.height - 80);
                Screen.SetResolution(w, h, FullScreenMode.Windowed);
                PlayerPrefs.SetInt(PREF_KEY_VENTANA, 1);
            }
            PlayerPrefs.Save();
        }
    }

    public void AlternarInstancia()
    {
        bool estaEnVentana = !Screen.fullScreen || Screen.fullScreenMode == FullScreenMode.Windowed;

        if (estaEnVentana)
        {
            PonerPantallaCompleta();
        }
        else
        {
            PonerModoVentana(anchoVentana, altoVentana);
        }
    }

    public void PonerModoVentana(int ancho = 1600, int alto = 900)
    {
        anchoVentana = Mathf.Min(ancho, Screen.currentResolution.width - 80);
        altoVentana = Mathf.Min(alto, Screen.currentResolution.height - 80);
        if (anchoVentana <= 800) anchoVentana = 1280;
        if (altoVentana <= 600) altoVentana = 720;

        Screen.SetResolution(anchoVentana, altoVentana, FullScreenMode.Windowed);
        PlayerPrefs.SetInt(PREF_KEY_VENTANA, 1);
        PlayerPrefs.Save();
        Debug.Log($"<color=cyan>[VENTANA]</color> Modo Ventana activado: {anchoVentana}x{altoVentana}");
    }

    public void PonerPantallaCompleta()
    {
        Resolution res = Screen.currentResolution;
        Screen.SetResolution(res.width, res.height, FullScreenMode.FullScreenWindow);
        PlayerPrefs.SetInt(PREF_KEY_VENTANA, 0);
        PlayerPrefs.Save();
        Debug.Log($"<color=cyan>[VENTANA]</color> Pantalla Completa activada: {res.width}x{res.height}");
    }

    internal static Button CrearBoton(RectTransform padre, TMP_FontAsset fuente)
    {
        var boton = new GameObject("Modo de pantalla", typeof(RectTransform), typeof(Image), typeof(Button))
            .GetComponent<Button>();
        var rect = (RectTransform)boton.transform;
        rect.SetParent(padre, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.right;
        rect.sizeDelta = new Vector2(176f, 34f);
        rect.anchoredPosition = new Vector2(-8f, 24f);
        boton.targetGraphic = boton.GetComponent<Image>();
        boton.image.color = VistaCapturaMoCap.Superficie;
        boton.navigation = new Navigation { mode = Navigation.Mode.None };
        boton.onClick.AddListener(Alternar);

        var etiqueta = new GameObject("Etiqueta", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        etiqueta.rectTransform.SetParent(rect, false);
        etiqueta.rectTransform.anchorMin = Vector2.zero;
        etiqueta.rectTransform.anchorMax = Vector2.one;
        etiqueta.rectTransform.offsetMin = new Vector2(4f, 0f);
        etiqueta.rectTransform.offsetMax = new Vector2(-4f, 0f);
        etiqueta.font = fuente;
        etiqueta.fontSize = 14f;
        etiqueta.text = EtiquetaModo;
        etiqueta.color = VistaCapturaMoCap.Texto;
        etiqueta.alignment = TextAlignmentOptions.Center;
        etiqueta.raycastTarget = false;
        FocoCapturaMoCap.Instalar(boton);
        return boton;
    }
}
