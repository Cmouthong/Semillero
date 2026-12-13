using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Selectable))]
public sealed class FocoCapturaMoCap : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    private Outline contorno;
    private ScrollRect lista;
    private RectTransform elementoVisible;

    public void Configurar(Graphic grafico, Color color, ScrollRect scroll = null, RectTransform elemento = null)
    {
        lista = scroll;
        elementoVisible = elemento;
        contorno = grafico.GetComponent<Outline>() ?? grafico.gameObject.AddComponent<Outline>();
        contorno.effectColor = color;
        contorno.effectDistance = new Vector2(2f, 2f);
        contorno.useGraphicAlpha = false;
        contorno.enabled = false;
    }

    public void OnSelect(BaseEventData evento)
    {
        if (contorno == null) return;
        contorno.enabled = true;
        DesplazarHastaControl();
    }

    internal void DesplazarHastaControl()
    {
        if (lista == null) return;

        Canvas.ForceUpdateCanvases();
        var visible = lista.viewport.rect;
        var control = RectTransformUtility.CalculateRelativeRectTransformBounds(
            lista.viewport, elementoVisible != null ? elementoVisible : transform);
        float recorrido = lista.content.rect.height - visible.height;
        if (recorrido <= 0f) return;

        float margen = Mathf.Clamp((visible.height - control.size.y) / 2f, 0f, 4f);
        float ajuste = Mathf.Max(0f, control.max.y - visible.yMax + margen)
                     + Mathf.Min(0f, control.min.y - visible.yMin - margen);
        lista.StopMovement();
        lista.verticalNormalizedPosition = Mathf.Clamp01(lista.verticalNormalizedPosition + ajuste / recorrido);
    }

    public void OnDeselect(BaseEventData evento)
    {
        if (contorno != null) contorno.enabled = false;
    }

    private void OnDisable()
    {
        if (contorno != null) contorno.enabled = false;
    }
}
