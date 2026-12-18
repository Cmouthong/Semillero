using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal static partial class CompositorMoCap
{
    internal static (TMP_Text titulo, TMP_Text familia, TMP_Dropdown selectorPerfil, TMP_Dropdown selectorCarga,
        TMP_Text ayudaCarga, Button probar, Button historial, TMP_Text ayudaDemo, Button modoPantalla)
        ComponerInicio(RectTransform area, TMP_FontAsset titulos, TMP_FontAsset lectura, List<string> opciones,
            Button preparar, Button comparar, Button salir, UnityAction abrirDemo, UnityAction abrirHistorial)
    {
        var titulo = TextoInicio(area, "Ejercicio seleccionado", titulos, Texto, 52, 28, 111, 94);
        var familia = TextoInicio(area, "Familia del ejercicio", lectura, Secundario, 18, 15, 49, 28);
        var perfil = SelectorInicio(area, lectura, "Selector de perfil de ejercicio", opciones, 4, 200);
        perfil.captionText.text = "Cambiar perfil de ejercicio";
        perfil.captionText = null;
        var carga = SelectorInicio(area, lectura, "Carga externa de sesión",
            new List<string> { "Carga externa: sin indicar", "Sin carga externa" }, -60, 104);
        var ayudaCarga = TextoInicio(area, "Ayuda de carga", lectura, Secundario, 17, 16, -96, 23);
        ayudaCarga.text = "Mismo gesto sin peso añadido. Solo para esta sesión.";
        var probar = BotonInicio(area, lectura, "Probar sin sensores", abrirDemo);
        UbicarAccion(probar, 174, 172, 0);
        var historial = BotonInicio(area, lectura, "Historial", abrirHistorial);
        UbicarAccion(historial, 120, 104, 191);
        var ayudaDemo = TextoInicio(area, "Ayuda de demostración", lectura, Secundario, 17, 16, 0, 27);
        ayudaDemo.text = "La demo abre dos CSV de banca.";
        ayudaDemo.rectTransform.sizeDelta = new Vector2(334, 27);

        preparar.GetComponentInChildren<TMP_Text>().fontSize = 18;
        var etiquetaComparar = comparar.GetComponentInChildren<TMP_Text>();
        etiquetaComparar.fontSize = 17;
        etiquetaComparar.textWrappingMode = TextWrappingModes.NoWrap;
        EstiloInicio(preparar, Accion, Texto);
        EstiloInicio(comparar, Superficie, Accion);
        EstiloInicio(salir, Tinta, Accion);
        var modoPantalla = BotonPantalla(area, lectura, new Vector2(0, 14));
        return (titulo, familia, perfil, carga, ayudaCarga, probar, historial, ayudaDemo, modoPantalla);
    }

    internal static void DisponerAccionesInicio(bool admiteCarga, Button preparar, Button comparar, Button probar,
        TMP_Text ayudaDemo)
    {
        float y = admiteCarga ? -134 : -80;
        CentrarY((RectTransform)preparar.transform, y);
        CentrarY((RectTransform)comparar.transform, y);
        CentrarY((RectTransform)probar.transform, y);
        ayudaDemo.rectTransform.anchoredPosition = new Vector2(-93, y - 37);

        void CentrarY(RectTransform rect, float altura) =>
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, altura);
    }

    internal static (RectTransform area, Button volver, TMP_Text estado) ComponerHistorial(
        RectTransform inicio, TMP_FontAsset titulos, TMP_FontAsset lectura, UnityAction regresar)
    {
        var area = (RectTransform)new GameObject("Historial local", typeof(RectTransform)).transform;
        area.SetParent(inicio.parent, false);
        area.sizeDelta = inicio.sizeDelta;
        var titulo = TextoInicio(area, "Título historial", titulos, Texto, 31, 24, 190, 46);
        titulo.rectTransform.sizeDelta = new Vector2(360, 46);
        titulo.rectTransform.anchoredPosition = new Vector2(-80, 190);
        titulo.text = "Historial local";
        var volver = BotonInicio(area, lectura, "Volver a Inicio", regresar);
        UbicarAccion(volver, 183, 154, 190);
        Navegacion(volver);
        var estado = TextoInicio(area, "Estado historial", lectura, Secundario, 18, 15, -199, 34);
        return (area, volver, estado);
    }

    internal static (TMP_Dropdown filtro, TMP_Dropdown medida, TMP_Text reciente, TMP_Text previa,
        Button nuevas, Button antiguas, TMP_Text pagina) ComponerSesionesHistorial(
            RectTransform area, TMP_FontAsset lectura, List<string> perfiles)
    {
        var filtro = SelectorInicio(area, lectura, "Perfil del historial", perfiles, 134, 190);
        var medida = SelectorInicio(area, lectura, "Medida del historial", new List<string>(), 78, 175);
        var reciente = TextoInicio(area, "Sesión reciente", lectura, Texto, 18, 14, 8, 86);
        var previa = TextoInicio(area, "Sesión anterior", lectura, Secundario, 18, 14, -83, 86);
        var nuevas = BotonInicio(area, lectura, "Más recientes", null);
        var antiguas = BotonInicio(area, lectura, "Más antiguas", null);
        UbicarAccion(nuevas, -181, 158, -154);
        UbicarAccion(antiguas, 181, 158, -154);
        var pagina = TextoInicio(area, "Página historial", lectura, Accion, 17, 14, -154, 36);
        pagina.rectTransform.sizeDelta = new Vector2(180, 36);
        pagina.alignment = TextAlignmentOptions.Center;
        return (filtro, medida, reciente, previa, nuevas, antiguas, pagina);
    }

    private static Button BotonInicio(RectTransform area, TMP_FontAsset fuente, string nombre, UnityAction accion)
    {
        var boton = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
        boton.gameObject.layer = area.gameObject.layer;
        boton.transform.SetParent(area, false);
        boton.targetGraphic = boton.GetComponent<Image>();
        EstiloInicio(boton, Superficie, Accion);
        var etiqueta = CrearRect("Etiqueta de " + nombre, (RectTransform)boton.transform, typeof(TextMeshProUGUI))
            .GetComponent<TMP_Text>();
        EstiloTextoInicio(etiqueta, fuente, Texto, 18, 16);
        etiqueta.rectTransform.offsetMin = new Vector2(5, 0);
        etiqueta.rectTransform.offsetMax = new Vector2(-5, 0);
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
        rect.sizeDelta = new Vector2(ancho, 44);
    }

    private static TMP_Text TextoInicio(RectTransform area, string nombre, TMP_FontAsset fuente, Color color,
        float tamano, float minimo, float y, float alto)
    {
        var texto = new GameObject(nombre, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        texto.gameObject.layer = area.gameObject.layer;
        texto.rectTransform.SetParent(area, false);
        texto.rectTransform.anchoredPosition = new Vector2(0, y);
        texto.rectTransform.sizeDelta = new Vector2(area.rect.width, alto);
        EstiloTextoInicio(texto, fuente, color, tamano, minimo);
        return texto;
    }

    private static void EstiloTextoInicio(TMP_Text texto, TMP_FontAsset fuente, Color color, float tamano, float minimo)
    {
        Rotular(texto, fuente, tamano, color);
        texto.richText = false;
        texto.enableAutoSizing = true;
        texto.fontSizeMax = tamano;
        texto.fontSizeMin = minimo;
        texto.overflowMode = TextOverflowModes.Ellipsis;
        texto.textWrappingMode = TextWrappingModes.Normal;
    }

    private static TMP_Dropdown SelectorInicio(RectTransform area, TMP_FontAsset fuente, string nombre,
        List<string> opciones, float y, float altoLista)
    {
        var control = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
        control.name = nombre;
        var rect = (RectTransform)control.transform;
        rect.SetParent(area, false);
        rect.anchoredPosition = new Vector2(0, y);
        rect.sizeDelta = new Vector2(area.rect.width, 46);

        var selector = control.GetComponent<TMP_Dropdown>();
        EstiloInicio(selector, Superficie, Accion);
        selector.alphaFadeSpeed = 0f;
        EstiloTextoInicio(selector.captionText, fuente, Texto, 19, 17);
        selector.captionText.rectTransform.offsetMin = new Vector2(16, 2);
        selector.captionText.rectTransform.offsetMax = new Vector2(-42, -2);
        var flecha = control.transform.Find("Arrow").GetComponent<Image>();
        flecha.rectTransform.anchoredPosition = new Vector2(-23, 0);
        Indicador(flecha, "↓");

        var lista = selector.template;
        lista.sizeDelta = new Vector2(0, altoLista);
        lista.anchoredPosition = new Vector2(0, -4);
        lista.GetComponent<Image>().color = Superficie;
        var scroll = lista.GetComponent<ScrollRect>();
        scroll.scrollSensitivity = 48f;
        scroll.content.sizeDelta = new Vector2(0, 52);
        scroll.verticalScrollbar.GetComponent<Image>().color = Tinta;
        scroll.verticalScrollbar.targetGraphic.color = Secundario;
        var barra = scroll.verticalScrollbar.navigation;
        barra.mode = Navigation.Mode.None;
        scroll.verticalScrollbar.navigation = barra;

        var item = selector.itemText.GetComponentInParent<Toggle>(true);
        ((RectTransform)item.transform).sizeDelta = new Vector2(0, 48);
        item.graphic.rectTransform.anchoredPosition = new Vector2(16, 0);
        item.graphic = Indicador((Image)item.graphic, "✓");
        EstiloInicio(item, Superficie, Accion);
        EstiloTextoInicio(selector.itemText, fuente, Texto, 19, 16);
        selector.itemText.rectTransform.offsetMin = new Vector2(32, 2);
        selector.itemText.rectTransform.offsetMax = new Vector2(-12, -2);
        selector.ClearOptions();
        selector.AddOptions(opciones);
        return selector;

        TMP_Text Indicador(Image imagen, string simbolo)
        {
            imagen.enabled = false;
            var texto = new GameObject("Indicador", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            texto.gameObject.layer = imagen.gameObject.layer;
            texto.rectTransform.SetParent(imagen.transform, false);
            texto.rectTransform.anchoredPosition = Vector2.zero;
            texto.rectTransform.sizeDelta = new Vector2(22, 28);
            EstiloTextoInicio(texto, fuente, Accion, 18, 18);
            texto.alignment = TextAlignmentOptions.Center;
            texto.text = simbolo;
            return texto;
        }
    }

    private static void EstiloInicio(Selectable control, Color relleno, Color foco)
    {
        var fondo = (Image)control.targetGraphic;
        fondo.sprite = null;
        fondo.color = Color.white;
        var interior = CrearRect("Relleno", fondo.rectTransform, typeof(Image)).GetComponent<Image>();
        interior.rectTransform.SetAsFirstSibling();
        interior.rectTransform.offsetMin = new Vector2(2, 2);
        interior.rectTransform.offsetMax = new Vector2(-2, -2);
        interior.color = relleno;
        interior.raycastTarget = false;
        Estados(control, relleno, Secundario, Texto, foco, relleno, 0);
        FocoCapturaMoCap.Instalar(control);
    }
}
