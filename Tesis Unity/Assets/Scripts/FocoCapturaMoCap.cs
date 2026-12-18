using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Selectable))]
public sealed class FocoCapturaMoCap : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    [SerializeField] private RectTransform marco;
    private ScrollRect lista;
    private RectTransform elementoVisible;

    private void Configurar(Graphic grafico, ScrollRect scroll, RectTransform elemento)
    {
        lista = scroll;
        elementoVisible = elemento;
        if (marco == null)
        {
            // Las imágenes tienen su propio CanvasRenderer: ColorTint del botón
            // no atenúa el cian ni el borde tinta al enfocar un control.
            marco = Contenedor(grafico.rectTransform, "Marco de foco");
            marco.SetAsFirstSibling();
            CrearBorde("Contorno cian", CompositorMoCap.Accion, -2f, 0f);
            CrearBorde("Borde tinta", CompositorMoCap.Tinta, 0f, 2f);
        }
        Mostrar(EventSystem.current?.currentSelectedGameObject == gameObject);
    }

    private static RectTransform Contenedor(RectTransform padre, string nombre)
    {
        var rect = (RectTransform)new GameObject(nombre, typeof(RectTransform)).transform;
        rect.SetParent(padre, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private void CrearBorde(string nombre, Color color, float exterior, float interior)
    {
        var borde = Contenedor(marco, nombre);
        Lado(Vector2.zero, Vector2.up, new Vector2(exterior, 0f), new Vector2(interior, 0f));
        Lado(Vector2.right, Vector2.one, new Vector2(-interior, 0f), new Vector2(-exterior, 0f));
        Lado(Vector2.zero, Vector2.right, new Vector2(exterior, exterior), new Vector2(-exterior, interior));
        Lado(Vector2.up, Vector2.one, new Vector2(exterior, -interior), new Vector2(-exterior, -exterior));

        void Lado(Vector2 inicio, Vector2 fin, Vector2 minimo, Vector2 maximo)
        {
            var linea = new GameObject("Borde", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            linea.rectTransform.SetParent(borde, false);
            linea.rectTransform.anchorMin = inicio;
            linea.rectTransform.anchorMax = fin;
            linea.rectTransform.offsetMin = minimo;
            linea.rectTransform.offsetMax = maximo;
            linea.color = color;
            linea.raycastTarget = false;
        }
    }

    internal static void Instalar(Selectable control, ScrollRect scroll = null, RectTransform elemento = null)
    {
        if (control == null || control.targetGraphic == null) return;
        var foco = control.GetComponent<FocoCapturaMoCap>() ?? control.gameObject.AddComponent<FocoCapturaMoCap>();
        foco.Configurar(control.targetGraphic, scroll, elemento);
    }

    internal static bool TabPulsado(out bool retroceder)
    {
        retroceder = false;
#if ENABLE_INPUT_SYSTEM
        var teclado = UnityEngine.InputSystem.Keyboard.current;
        if (teclado == null || !teclado.tabKey.wasPressedThisFrame) return false;
        retroceder = teclado.leftShiftKey.isPressed || teclado.rightShiftKey.isPressed;
#else
        if (!Input.GetKeyDown(KeyCode.Tab)) return false;
        retroceder = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
        return EventSystem.current != null;
    }

    internal static void RecorrerTab(bool retroceder, IEnumerable<Selectable> orden)
    {
        var actual = EventSystem.current.currentSelectedGameObject;
        // Las listas desplegadas conservan su navegación propia y Escape.
        if (actual != null && actual.GetComponentInParent<Toggle>() != null) return;

        var disponibles = new List<Selectable>();
        foreach (var control in orden)
        {
            if (control is TMP_Dropdown selector && selector.IsExpanded) return;
            if (control != null && control.isActiveAndEnabled && control.IsInteractable())
                disponibles.Add(control);
        }
        if (disponibles.Count == 0) return;
        int indice = disponibles.FindIndex(control => control.gameObject == actual);
        int siguiente = indice < 0 ? (retroceder ? disponibles.Count - 1 : 0) :
            (indice + (retroceder ? -1 : 1) + disponibles.Count) % disponibles.Count;
        disponibles[siguiente].Select();
    }

    public void OnSelect(BaseEventData evento)
    {
        Mostrar(true);
        DesplazarHastaControl();
    }

    internal void DesplazarHastaControl()
    {
        if (lista == null) return;

        Canvas.ForceUpdateCanvases();
        DesplazarHasta(lista, elementoVisible != null ? elementoVisible : transform, 4f, detener: true);
    }

    private static void DesplazarHasta(ScrollRect lista, Transform elemento, float margenMaximo, bool detener)
    {
        var visible = lista.viewport.rect;
        var control = RectTransformUtility.CalculateRelativeRectTransformBounds(lista.viewport, elemento);
        float recorrido = lista.content.rect.height - visible.height;
        if (recorrido <= 0f) return;

        float margen = Mathf.Clamp((visible.height - control.size.y) / 2f, 0f, margenMaximo);
        float ajuste = Mathf.Max(0f, control.max.y - visible.yMax + margen)
                     + Mathf.Min(0f, control.min.y - visible.yMin - margen);
        if (detener) lista.StopMovement();
        lista.verticalNormalizedPosition = Mathf.Clamp01(lista.verticalNormalizedPosition + ajuste / recorrido);
    }

    // TMP selecciona el Toggle al abrir la lista, pero no lo desplaza con las flechas.
    internal static void DesplazarOpcion(GameObject seleccionado, RectTransform area)
    {
        if (seleccionado == null || !seleccionado.TryGetComponent<Toggle>(out var opcion)) return;
        var scroll = opcion.GetComponentInParent<ScrollRect>();
        if (scroll != null && scroll.transform.IsChildOf(area))
            DesplazarHasta(scroll, opcion.transform, 0f, detener: false);
    }

    public void OnDeselect(BaseEventData evento) => Mostrar(false);

    private void OnDisable() => Mostrar(false);

    private void Mostrar(bool visible)
    {
        if (marco != null) marco.gameObject.SetActive(visible);
    }
}
