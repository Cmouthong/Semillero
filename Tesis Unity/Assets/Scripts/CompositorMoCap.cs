using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Composición estable y estilos de las vistas uGUI de SINCO.
internal static partial class CompositorMoCap
{
    internal static readonly Color Tinta = new Color32(16, 29, 43, 255);
    internal static readonly Color Superficie = new Color32(32, 52, 71, 255);
    internal static readonly Color Texto = new Color32(241, 246, 250, 255);
    internal static readonly Color Secundario = new Color32(169, 186, 200, 255);
    internal static readonly Color Accion = new Color32(101, 216, 241, 255);
    internal static readonly Color Alerta = new Color32(255, 138, 120, 255);

    internal static void Rotular(TMP_Text rotulo, TMP_FontAsset fuente, float tamano, Color color,
        TextAlignmentOptions alineacion = TextAlignmentOptions.MidlineLeft)
    {
        if (fuente != null) rotulo.font = fuente;
        rotulo.fontSize = tamano;
        rotulo.alignment = alineacion;
        rotulo.color = color;
        rotulo.raycastTarget = false;
    }

    private static void Estados(Selectable control, Color normal, Color resaltado, Color pulsado,
        Color seleccionado, Color desactivado, float duracion)
    {
        control.transition = Selectable.Transition.ColorTint;
        control.colors = new ColorBlock
        {
            normalColor = normal,
            highlightedColor = resaltado,
            pressedColor = pulsado,
            selectedColor = seleccionado,
            disabledColor = desactivado,
            colorMultiplier = 1f,
            fadeDuration = duracion
        };
    }

    internal static void Navegacion(Selectable control, Selectable arriba = null, Selectable abajo = null,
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

    private static RectTransform CrearRect(string nombre, RectTransform padre, params System.Type[] componentes)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform)) { layer = padre.gameObject.layer };
        var rect = (RectTransform)objeto.transform;
        rect.SetParent(padre, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        foreach (var componente in componentes) objeto.AddComponent(componente);
        return rect;
    }

    private static void UbicarArribaIzquierda(RectTransform rect, float x, float y, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, alto);
    }

    private static Button BotonPantalla(RectTransform padre, TMP_FontAsset fuente, Vector2 posicion)
    {
        var rect = CrearRect("Modo de pantalla", padre, typeof(Image), typeof(Button));
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.right;
        rect.sizeDelta = new Vector2(176f, 34f);
        rect.anchoredPosition = posicion;
        var boton = rect.GetComponent<Button>();
        boton.targetGraphic = rect.GetComponent<Image>();
        boton.image.color = Superficie;
        boton.navigation = new Navigation { mode = Navigation.Mode.None };

        var etiqueta = CrearRect("Etiqueta", rect, typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        etiqueta.rectTransform.offsetMin = new Vector2(4f, 0f);
        etiqueta.rectTransform.offsetMax = new Vector2(-4f, 0f);
        Rotular(etiqueta, fuente, 14f, Texto, TextAlignmentOptions.Center);
        ControladorModoVentana.VincularBoton(boton);
        FocoCapturaMoCap.Instalar(boton);
        return boton;
    }
}
