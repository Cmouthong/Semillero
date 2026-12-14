using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class GraficoSimilitudMoCap : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset fuenteEncabezados;
    [SerializeField] private TMP_FontAsset fuenteTexto;

    private static readonly string[] Articulaciones =
    {
        "Cadera", "Cadera Izq", "Cadera Der", "Rodilla Izq", "Tobillo Izq", "Rodilla Der", "Tobillo Der",
        "Hombro Izq", "Codo Izq", "Hombro Der", "Codo Der"
    };

    private static readonly Color Fondo = new Color32(32, 52, 71, 255);
    private static readonly Color Pista = new Color32(16, 29, 43, 255);
    private static readonly Color Texto = new Color32(241, 246, 250, 255);
    private static readonly Color Secundario = new Color32(169, 186, 200, 255);
    private static readonly Color Destacado = new Color32(101, 216, 241, 255);

    private RectTransform[] filas;
    private Image[] barras;
    private TMP_Text[] etiquetas;
    private TMP_Text[] porcentajes;
    private TMP_Text estado;
    private TMP_Text leyenda;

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
        bool hayDestacadas = false;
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
            float superior = 36f + visibles * 20f;
            filas[i].offsetMin = new Vector2(16f, -superior - 18f);
            filas[i].offsetMax = new Vector2(-16f, -superior);
            Posicionar(barras[i].rectTransform, 0f, 0f, valor / 100f, 1f);
            bool destacada = articulacionesDestacadas != null &&
                Array.IndexOf(articulacionesDestacadas, clave + "(deg)") >= 0;
            etiquetas[i].text = destacada ? Articulaciones[i] + " *" : Articulaciones[i];
            barras[i].color = destacada ? Destacado : Secundario;
            porcentajes[i].color = destacada ? Destacado : Texto;
            porcentajes[i].fontStyle = destacada ? FontStyles.Bold : FontStyles.Normal;
            porcentajes[i].text = $"{valor:F1}%";
            hayDestacadas |= destacada;
            visibles++;
        }

        estado.gameObject.SetActive(visibles == 0);
        leyenda.gameObject.SetActive(hayDestacadas);
        if (TryGetComponent(out LayoutElement espacio))
            espacio.preferredHeight = 42f + Mathf.Max(1, visibles) * 20f + (hayDestacadas ? 22f : 0f);
    }

    private void CrearGrafico()
    {
        RectTransform panel = (RectTransform)transform;
        CrearImagen(panel, "Fondo", Fondo, 0f, 0f, 1f, 1f);
        var titulo = CrearCabecera(panel, "Similitud por articulación", 22f, Texto, 7f, 23f);
        if (fuenteEncabezados != null) titulo.font = fuenteEncabezados;
        else titulo.fontStyle = FontStyles.Bold;
        estado = CrearCabecera(panel, "Sin datos de similitud", 14f, Secundario, 36f, 20f);
        leyenda = CrearTexto(panel, "* Destacada en el perfil", TextAlignmentOptions.MidlineLeft, 12f, Destacado,
            0f, 0f, 1f, 0f);
        leyenda.name = "Leyenda";
        leyenda.rectTransform.offsetMin = new Vector2(16f, 8f);
        leyenda.rectTransform.offsetMax = new Vector2(-16f, 26f);

        filas = new RectTransform[Articulaciones.Length];
        barras = new Image[Articulaciones.Length];
        etiquetas = new TMP_Text[Articulaciones.Length];
        porcentajes = new TMP_Text[Articulaciones.Length];
        for (int i = 0; i < Articulaciones.Length; i++)
        {
            var objeto = new GameObject(Articulaciones[i], typeof(RectTransform)) { layer = panel.gameObject.layer };
            var fila = (RectTransform)objeto.transform;
            fila.SetParent(panel, false);
            Posicionar(fila, 0f, 1f, 1f, 1f);
            filas[i] = fila;

            etiquetas[i] = CrearTexto(fila, Articulaciones[i], TextAlignmentOptions.MidlineLeft, 14f, Texto, 0f, 0f, 0.32f, 1f);
            etiquetas[i].name = "Etiqueta";
            RectTransform pista = CrearImagen(fila, "Pista", Pista, 0.34f, 0.35f, 0.78f, 0.65f);
            barras[i] = CrearImagen(pista, "Barra", Secundario, 0f, 0f, 0f, 1f).GetComponent<Image>();
            porcentajes[i] = CrearTexto(fila, "", TextAlignmentOptions.MidlineRight, 14f, Texto, 0.80f, 0f, 1f, 1f);
            porcentajes[i].name = "Porcentaje";
        }
    }

    private TMP_Text CrearCabecera(RectTransform padre, string contenido, float tamano, Color color, float y, float alto)
    {
        var texto = CrearTexto(padre, contenido, TextAlignmentOptions.MidlineLeft, tamano, color, 0f, 1f, 1f, 1f);
        texto.rectTransform.offsetMin = new Vector2(16f, -y - alto);
        texto.rectTransform.offsetMax = new Vector2(-16f, -y);
        return texto;
    }

    private static RectTransform CrearImagen(RectTransform padre, string nombre, Color color,
        float izquierda, float inferior, float derecha, float superior)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(Image)) { layer = padre.gameObject.layer };
        var imagen = objeto.GetComponent<Image>();
        imagen.rectTransform.SetParent(padre, false);
        imagen.color = color;
        imagen.raycastTarget = false;
        Posicionar(imagen.rectTransform, izquierda, inferior, derecha, superior);
        return imagen.rectTransform;
    }

    private TMP_Text CrearTexto(RectTransform padre, string contenido, TextAlignmentOptions alineacion,
        float tamano, Color color, float izquierda, float inferior, float derecha, float superior)
    {
        var objeto = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI)) { layer = padre.gameObject.layer };
        var texto = objeto.GetComponent<TextMeshProUGUI>();
        texto.rectTransform.SetParent(padre, false);
        if (fuenteTexto != null) texto.font = fuenteTexto;
        texto.text = contenido;
        texto.alignment = alineacion;
        texto.color = color;
        texto.fontSize = tamano;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.overflowMode = TextOverflowModes.Overflow;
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
