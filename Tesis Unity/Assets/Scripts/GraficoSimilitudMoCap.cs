using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class GraficoSimilitudMoCap : MonoBehaviour
{
    private static readonly string[] Articulaciones =
    {
        "Cadera", "Cadera Izq", "Cadera Der", "Rodilla Izq", "Tobillo Izq", "Rodilla Der", "Tobillo Der",
        "Hombro Izq", "Codo Izq", "Hombro Der", "Codo Der"
    };

    private static readonly Color Fondo = new Color32(21, 33, 49, 255);
    private static readonly Color Pista = new Color32(51, 71, 93, 255);
    private static readonly Color Relleno = new Color32(81, 199, 225, 255);
    private static readonly Color Destacado = new Color32(255, 198, 88, 255);

    private RectTransform[] filas;
    private Image[] barras;
    private TMP_Text[] porcentajes;
    private TMP_Text estado;

    private void Start()
    {
        if (filas == null)
            Mostrar(null);
    }

    public void Mostrar(IReadOnlyDictionary<string, float> similitudes, string[] articulacionesDestacadas = null)
    {
        if (filas == null)
            CrearGrafico();

        int visibles = 0;
        for (int i = 0; i < Articulaciones.Length; i++)
        {
            string clave = Articulaciones[i].Replace(' ', '_');
            float valor = 0f;
            bool presente = similitudes != null &&
                (similitudes.TryGetValue(clave + "(deg)", out valor) ||
                 similitudes.TryGetValue(clave, out valor)) && float.IsFinite(valor);

            filas[i].gameObject.SetActive(presente);
            if (!presente)
                continue;

            valor = Mathf.Clamp(valor, 0f, 100f);
            float superior = 0.83f - visibles * 0.072f;
            Posicionar(filas[i], 0.04f, superior - 0.065f, 0.96f, superior);
            Posicionar(barras[i].rectTransform, 0f, 0f, valor / 100f, 1f);
            barras[i].color = articulacionesDestacadas != null &&
                Array.IndexOf(articulacionesDestacadas, clave + "(deg)") >= 0 ? Destacado : Relleno;
            porcentajes[i].text = $"{valor:F1}%";
            visibles++;
        }

        estado.gameObject.SetActive(visibles == 0);
        estado.text = similitudes == null ? "Sin resultados de comparación" : "Sin datos de similitud";
    }

    private void CrearGrafico()
    {
        RectTransform panel = (RectTransform)transform;
        CrearImagen(panel, "Fondo", Fondo, 0f, 0f, 1f, 1f);
        CrearTexto(panel, "Similitud postural por articulación", TextAlignmentOptions.Center,
            34f, 0.04f, 0.85f, 0.96f, 0.97f);
        estado = CrearTexto(panel, "", TextAlignmentOptions.Center, 25f, 0.04f, 0.36f, 0.96f, 0.56f);

        filas = new RectTransform[Articulaciones.Length];
        barras = new Image[Articulaciones.Length];
        porcentajes = new TMP_Text[Articulaciones.Length];
        for (int i = 0; i < Articulaciones.Length; i++)
        {
            var fila = new GameObject(Articulaciones[i], typeof(RectTransform)).GetComponent<RectTransform>();
            fila.SetParent(panel, false);
            filas[i] = fila;

            CrearTexto(fila, Articulaciones[i], TextAlignmentOptions.MidlineLeft,
                24f, 0f, 0f, 0.29f, 1f);
            RectTransform pista = CrearImagen(fila, "Pista", Pista, 0.30f, 0.25f, 0.85f, 0.75f);
            barras[i] = CrearImagen(pista, "Barra", Relleno, 0f, 0f, 0f, 1f).GetComponent<Image>();
            porcentajes[i] = CrearTexto(fila, "", TextAlignmentOptions.MidlineRight,
                24f, 0.86f, 0f, 1f, 1f);
        }
    }

    private static RectTransform CrearImagen(RectTransform padre, string nombre, Color color,
        float izquierda, float inferior, float derecha, float superior)
    {
        var imagen = new GameObject(nombre, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        imagen.rectTransform.SetParent(padre, false);
        imagen.color = color;
        imagen.raycastTarget = false;
        Posicionar(imagen.rectTransform, izquierda, inferior, derecha, superior);
        return imagen.rectTransform;
    }

    private static TMP_Text CrearTexto(RectTransform padre, string contenido, TextAlignmentOptions alineacion,
        float tamano, float izquierda, float inferior, float derecha, float superior)
    {
        var texto = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        texto.rectTransform.SetParent(padre, false);
        texto.text = contenido;
        texto.alignment = alineacion;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 10f;
        texto.fontSizeMax = tamano;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.overflowMode = TextOverflowModes.Ellipsis;
        texto.raycastTarget = false;
        Posicionar(texto.rectTransform, izquierda, inferior, derecha, superior);
        return texto;
    }

    private static void Posicionar(RectTransform rect, float izquierda, float inferior, float derecha, float superior)
    {
        rect.anchorMin = new Vector2(izquierda, inferior);
        rect.anchorMax = new Vector2(derecha, superior);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
