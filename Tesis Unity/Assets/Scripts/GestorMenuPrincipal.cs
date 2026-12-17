using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class GestorMenuPrincipal : MonoBehaviour
{
    [Header("Nombres de las Escenas")]
    [Tooltip("El nombre de la escena del Menú Principal")]
    public string escenaMenuPrincipal = "MenuPrincipal";

    [Tooltip("El nombre exacto de la escena donde está el MoCap actualmente")]
    public string escenaTomarDatos = "EscenaCapturaMoCap"; 
    
    [Tooltip("El nombre de la escena para comparación")]
    public string escenaComparacion = "EscenaComparacion";
    
    [Header("Perfil de ejercicio")]
    [SerializeField] private RectTransform contenedorSelectorPerfil;
    [SerializeField] private SensorConfig configuracionSensores;
    [SerializeField] private TMP_FontAsset fuenteTitulos;
    [SerializeField] private TMP_FontAsset fuenteTexto;
    [SerializeField] private Button prepararCaptura;
    [SerializeField] private Button compararArchivos;
    [SerializeField] private Button salir;

    private static readonly Color Tinta = new Color32(16, 29, 43, 255);
    private static readonly Color Superficie = new Color32(32, 52, 71, 255);
    private static readonly Color Texto = new Color32(241, 246, 250, 255);
    private static readonly Color Secundario = new Color32(169, 186, 200, 255);
    private static readonly Color Cian = new Color32(101, 216, 241, 255);
    private readonly List<PerfilEjercicio> perfiles = new List<PerfilEjercicio> { null };
    private GameObject focoAnterior;
    private Selectable[] ordenTab;

    void Awake()
    {
        // Limitar la tasa de cuadros a 60 FPS y desactivar VSync para optimizar el rendimiento y evitar sobrecalentamiento
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }

    private void Start()
    {
        if (contenedorSelectorPerfil == null) return;

        var disponibles = ConfigurarEscenaEjercicio.CargarCatalogo();
        Array.Sort(disponibles, (a, b) =>
        {
            int familia = string.Compare(a.Familia, b.Familia, StringComparison.CurrentCulture);
            return familia != 0 ? familia : string.Compare(a.Nombre, b.Nombre, StringComparison.CurrentCulture);
        });
        var opciones = new List<string> { "Configuración manual" };
        foreach (var perfil in disponibles)
        {
            if (!perfil.TryValidarReferencia(out string error) ||
                !perfil.TryResolverSlots(configuracionSensores, out _, out error))
            {
                Debug.LogWarning($"[MoCap Perfil] {error}");
                continue;
            }
            perfiles.Add(perfil);
            opciones.Add($"{perfil.Familia} · {perfil.Nombre}");
        }

        var titulo = CrearTexto("Ejercicio seleccionado", fuenteTitulos, Texto, 52f, 28f, 111f, 94f);
        var familia = CrearTexto("Familia del ejercicio", fuenteTexto, Secundario, 18f, 15f, 49f, 28f);
        var selectorPerfil = CrearSelector("Selector de perfil de ejercicio", opciones, 4f, 200f);
        // El encabezado muestra la selección; el control cerrado indica qué acción ofrece.
        selectorPerfil.captionText.text = "Cambiar perfil de ejercicio";
        selectorPerfil.captionText = null;
        var selectorCarga = CrearSelector("Carga externa de sesión",
            new List<string> { "Carga externa: sin indicar", "Sin carga externa" }, -60f, 104f);
        var ayudaCarga = CrearTexto("Ayuda de carga", fuenteTexto, Secundario, 17f, 16f, -96f, 23f);
        ayudaCarga.text = "Mismo gesto sin peso añadido. Solo para esta sesión.";
        var probar = CrearBoton("Probar sin sensores", AbrirDemostracion);
        var identidad = (RectTransform)contenedorSelectorPerfil.Find("Identidad de la aplicación");
        identidad.sizeDelta = new Vector2(318f, 36f);
        identidad.anchoredPosition = new Vector2(-101f, 191f);
        var historial = CrearBoton("Historial", AbrirHistorial);
        UbicarAccion(historial, 120f, 104f, 191f);
        var ayudaDemo = CrearTexto("Ayuda de demostración", fuenteTexto, Secundario, 17f, 16f, 0f, 27f);
        ayudaDemo.text = "La demo abre dos CSV de banca.";
        ayudaDemo.rectTransform.sizeDelta = new Vector2(334f, 27f);
        prepararCaptura.GetComponentInChildren<TMP_Text>().fontSize = 18f;
        var etiquetaComparar = compararArchivos.GetComponentInChildren<TMP_Text>();
        etiquetaComparar.fontSize = 17f;
        etiquetaComparar.textWrappingMode = TextWrappingModes.NoWrap;
        MarcarFoco(prepararCaptura, Cian, Texto);
        MarcarFoco(compararArchivos, Superficie, Cian);
        MarcarFoco(salir, Tinta, Cian);
        var modoPantalla = ControladorModoVentana.CrearBoton(contenedorSelectorPerfil, fuenteTexto);
        ((RectTransform)modoPantalla.transform).anchoredPosition = new Vector2(0f, 14f);
        ordenTab = new Selectable[] { selectorPerfil, selectorCarga, prepararCaptura, compararArchivos, probar, historial, modoPantalla, salir };

        int indiceGuardado = perfiles.IndexOf(ConfigurarEscenaEjercicio.LeerSeleccion());
        if (indiceGuardado < 0)
        {
            ConfigurarEscenaEjercicio.GuardarSeleccion(null);
            indiceGuardado = 0;
        }

        void MostrarPerfil(PerfilEjercicio perfil)
        {
            titulo.text = perfil?.Nombre ?? "Configuración manual";
            familia.text = perfil == null ? "Usa tu propia configuración de sensores." : $"Familia: {perfil.Familia}";
            bool admiteCarga = perfil != null && perfil.AdmiteSinCargaExterna;
            selectorCarga.gameObject.SetActive(admiteCarga);
            ayudaCarga.gameObject.SetActive(admiteCarga);
            selectorCarga.SetValueWithoutNotify(ConfigurarEscenaEjercicio.SinCargaExterna(perfil) ? 1 : 0);

            float yAcciones = admiteCarga ? -134f : -80f;
            UbicarAccion(prepararCaptura, -173f, 174f, yAcciones);
            UbicarAccion(compararArchivos, 0f, 164f, yAcciones);
            UbicarAccion(probar, 174f, 172f, yAcciones);
            ayudaDemo.rectTransform.anchoredPosition = new Vector2(-93f, yAcciones - 37f);
            Selectable ultimoSelector = admiteCarga ? selectorCarga : selectorPerfil;
            Navegacion(selectorPerfil, arriba: salir, abajo: admiteCarga ? selectorCarga : prepararCaptura);
            Navegacion(selectorCarga, arriba: selectorPerfil, abajo: prepararCaptura);
            Navegacion(prepararCaptura, arriba: ultimoSelector, derecha: compararArchivos, abajo: compararArchivos);
            Navegacion(compararArchivos, arriba: ultimoSelector, izquierda: prepararCaptura, derecha: probar, abajo: salir);
            Navegacion(probar, arriba: ultimoSelector, izquierda: compararArchivos, abajo: salir);
            Navegacion(salir, abajo: selectorPerfil, arriba: compararArchivos, izquierda: historial);
            Navegacion(historial, abajo: selectorPerfil, derecha: salir);
        }

        selectorPerfil.SetValueWithoutNotify(indiceGuardado);
        MostrarPerfil(perfiles[indiceGuardado]);
        selectorPerfil.onValueChanged.AddListener(indice =>
        {
            ConfigurarEscenaEjercicio.GuardarSeleccion(perfiles[indice]);
            MostrarPerfil(perfiles[indice]);
        });
        selectorCarga.onValueChanged.AddListener(indice => ConfigurarEscenaEjercicio.CambiarCarga(indice == 1));
        selectorPerfil.Select();
    }

    private Button CrearBoton(string nombre, UnityEngine.Events.UnityAction accion)
    {
        var boton = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
        boton.gameObject.layer = contenedorSelectorPerfil.gameObject.layer;
        boton.transform.SetParent(AreaActiva, false);
        boton.targetGraphic = boton.GetComponent<Image>();
        MarcarFoco(boton, Superficie, Cian);
        var etiqueta = CrearTexto("Etiqueta de " + nombre, fuenteTexto, Texto, 18f, 16f, 0f, 48f);
        etiqueta.rectTransform.SetParent(boton.transform, false);
        etiqueta.rectTransform.anchorMin = Vector2.zero;
        etiqueta.rectTransform.anchorMax = Vector2.one;
        etiqueta.rectTransform.offsetMin = new Vector2(5f, 0f);
        etiqueta.rectTransform.offsetMax = new Vector2(-5f, 0f);
        etiqueta.alignment = TextAlignmentOptions.Center;
        etiqueta.textWrappingMode = TextWrappingModes.NoWrap;
        etiqueta.text = nombre;
        if (accion != null) boton.onClick.AddListener(accion);
        return boton;
    }

    private static void UbicarAccion(Button boton, float x, float ancho, float y)
    {
        var rect = (RectTransform)boton.transform;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(ancho, 44f);
    }

    private TMP_Text CrearTexto(string nombre, TMP_FontAsset fuente, Color color, float tamano, float minimo,
        float y, float alto)
    {
        var texto = new GameObject(nombre, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        texto.gameObject.layer = contenedorSelectorPerfil.gameObject.layer;
        texto.rectTransform.SetParent(AreaActiva, false);
        texto.rectTransform.anchoredPosition = new Vector2(0f, y);
        texto.rectTransform.sizeDelta = new Vector2(contenedorSelectorPerfil.rect.width, alto);
        EstiloTexto(texto, fuente, color, tamano, minimo);
        return texto;
    }

    private static void EstiloTexto(TMP_Text texto, TMP_FontAsset fuente, Color color, float tamano, float minimo)
    {
        texto.font = fuente;
        texto.color = color;
        texto.alignment = TextAlignmentOptions.MidlineLeft;
        texto.raycastTarget = false;
        texto.richText = false;
        texto.enableAutoSizing = true;
        texto.fontSize = texto.fontSizeMax = tamano;
        texto.fontSizeMin = minimo;
        texto.overflowMode = TextOverflowModes.Ellipsis;
        texto.textWrappingMode = TextWrappingModes.Normal;
    }

    private TMP_Dropdown CrearSelector(string nombre, List<string> opciones, float y, float altoLista)
    {
        var control = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
        control.name = nombre;
        var rect = (RectTransform)control.transform;
        rect.SetParent(AreaActiva, false);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(contenedorSelectorPerfil.rect.width, 46f);

        var selector = control.GetComponent<TMP_Dropdown>();
        MarcarFoco(selector, Superficie, Cian);
        selector.alphaFadeSpeed = 0f;
        EstiloTexto(selector.captionText, fuenteTexto, Texto, 19f, 17f);
        selector.captionText.rectTransform.offsetMin = new Vector2(16f, 2f);
        selector.captionText.rectTransform.offsetMax = new Vector2(-42f, -2f);
        var flecha = control.transform.Find("Arrow").GetComponent<Image>();
        flecha.rectTransform.anchoredPosition = new Vector2(-23f, 0f);
        CrearIndicador(flecha, "↓");

        var lista = selector.template;
        lista.sizeDelta = new Vector2(0f, altoLista);
        lista.anchoredPosition = new Vector2(0f, -4f);
        lista.GetComponent<Image>().color = Superficie;
        var scroll = lista.GetComponent<ScrollRect>();
        scroll.scrollSensitivity = 48f;
        scroll.content.sizeDelta = new Vector2(0f, 52f);
        scroll.verticalScrollbar.GetComponent<Image>().color = Tinta;
        scroll.verticalScrollbar.targetGraphic.color = Secundario;
        var barra = scroll.verticalScrollbar.navigation;
        barra.mode = Navigation.Mode.None;
        scroll.verticalScrollbar.navigation = barra;

        var item = selector.itemText.GetComponentInParent<Toggle>(true);
        ((RectTransform)item.transform).sizeDelta = new Vector2(0f, 48f);
        item.graphic.rectTransform.anchoredPosition = new Vector2(16f, 0f);
        item.graphic = CrearIndicador((Image)item.graphic, "✓");
        MarcarFoco(item, Superficie, Cian);
        EstiloTexto(selector.itemText, fuenteTexto, Texto, 19f, 16f);
        selector.itemText.rectTransform.offsetMin = new Vector2(32f, 2f);
        selector.itemText.rectTransform.offsetMax = new Vector2(-12f, -2f);
        selector.ClearOptions();
        selector.AddOptions(opciones);
        return selector;
    }

    private TMP_Text CrearIndicador(Image imagen, string simbolo)
    {
        imagen.enabled = false;
        var texto = new GameObject("Indicador", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        texto.gameObject.layer = imagen.gameObject.layer;
        texto.rectTransform.SetParent(imagen.transform, false);
        texto.rectTransform.anchoredPosition = Vector2.zero;
        texto.rectTransform.sizeDelta = new Vector2(22f, 28f);
        EstiloTexto(texto, fuenteTexto, Cian, 18f, 18f);
        texto.alignment = TextAlignmentOptions.Center;
        texto.text = simbolo;
        return texto;
    }

    private static void MarcarFoco(Selectable control, Color relleno, Color foco)
    {
        var fondo = (Image)control.targetGraphic;
        fondo.sprite = null;
        fondo.color = Color.white;
        var interior = new GameObject("Relleno", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        interior.gameObject.layer = fondo.gameObject.layer;
        interior.rectTransform.SetParent(fondo.transform, false);
        interior.rectTransform.SetAsFirstSibling();
        interior.rectTransform.anchorMin = Vector2.zero;
        interior.rectTransform.anchorMax = Vector2.one;
        interior.rectTransform.offsetMin = new Vector2(2f, 2f);
        interior.rectTransform.offsetMax = new Vector2(-2f, -2f);
        interior.color = relleno;
        interior.raycastTarget = false;
        control.colors = new ColorBlock
        {
            normalColor = relleno,
            highlightedColor = Secundario,
            selectedColor = foco,
            pressedColor = Texto,
            disabledColor = relleno,
            colorMultiplier = 1f,
            fadeDuration = 0f
        };
        FocoCapturaMoCap.Instalar(control);
    }

    private static void Navegacion(Selectable control, Selectable arriba = null, Selectable abajo = null,
        Selectable izquierda = null, Selectable derecha = null)
    {
        control.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = arriba,
            selectOnDown = abajo,
            selectOnLeft = izquierda,
            selectOnRight = derecha
        };
    }

    private void LateUpdate()
    {
        if (contenedorSelectorPerfil == null || EventSystem.current == null) return;
        if (ordenTab != null && FocoCapturaMoCap.TabPulsado(out bool retroceder))
            FocoCapturaMoCap.RecorrerTab(retroceder, ordenTab);
        var seleccionado = EventSystem.current.currentSelectedGameObject;
        if (seleccionado == focoAnterior) return;
        focoAnterior = seleccionado;
        if (seleccionado == null || !seleccionado.TryGetComponent<Toggle>(out var opcion)) return;
        var lista = opcion.GetComponentInParent<ScrollRect>();
        if (lista == null || !lista.transform.IsChildOf(AreaActiva)) return;

        // TMP da foco al elemento seleccionado, pero no desplaza la lista con el teclado.
        var limites = RectTransformUtility.CalculateRelativeRectTransformBounds(lista.viewport, opcion.transform);
        var vista = lista.viewport.rect;
        float desborde = lista.content.rect.height - vista.height;
        if (desborde <= 0f) return;
        float ajuste = Mathf.Max(0f, limites.max.y - vista.yMax) + Mathf.Min(0f, limites.min.y - vista.yMin);
        lista.verticalNormalizedPosition = Mathf.Clamp01(lista.verticalNormalizedPosition + ajuste / desborde);
    }

    // Función para el Botón "Menú Principal" (Útil para volver desde otras escenas)
    public void IrAlMenuPrincipal()
    {
        ConfigurarEscenaEjercicio.PrepararComparacion(null, null);
        Debug.Log("<color=green>[MENÚ]</color> Volviendo al Menú Principal...");
        Time.timeScale = 1f; // Prevenir bugs de pausa
        SceneManager.LoadScene(escenaMenuPrincipal);
    }

    // Función para el Botón "Tomar Datos"
    public void IrATomarDatos()
    {
        Debug.Log("<color=green>[MENÚ]</color> Cargando escena de Tomar Datos...");
        SceneManager.LoadScene(escenaTomarDatos);
    }

    // Función para el Botón "Comparación"
    public void IrAComparacion()
    {
        AbrirComparacion(null, null);
    }

    private void AbrirDemostracion()
    {
        var perfil = Resources.Load<PerfilEjercicio>("PerfilesEjercicio/Press banca plano");
        var evaluado = Resources.Load<TextAsset>("Demostracion/Demo evaluada - Press banca");
        if (perfil == null || !perfil.TryValidarReferencia(out _) || evaluado == null)
        {
            Debug.LogError("[COMPARADOR] Faltan los CSV de la demostración de banca plana.");
            return;
        }
        ConfigurarEscenaEjercicio.PrepararDemostracion(perfil, evaluado);
        CargarEscenaComparacion();
    }

    internal void AbrirComparacion(string rutaSesion, PerfilEjercicio perfil)
    {
        ConfigurarEscenaEjercicio.PrepararComparacion(rutaSesion, perfil);
        CargarEscenaComparacion();
    }

    private void CargarEscenaComparacion()
    {
        Debug.Log("<color=green>[MENÚ]</color> Cargando escena de Comparación...");
        SceneManager.LoadScene(escenaComparacion);
    }

    // Función para el Botón "Salir"
    public void SalirDeLaAplicacion()
    {
        Debug.Log("<color=red>[MENÚ]</color> Cerrando la aplicación...");
        Application.Quit();

#if UNITY_EDITOR
        // Si estamos en el editor de Unity, detenemos el Play Mode para ver que el botón funciona
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
