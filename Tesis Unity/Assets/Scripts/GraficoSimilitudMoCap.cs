using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static CompositorMoCap;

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

    private (RectTransform rect, Image barra, TMP_Text etiqueta, TMP_Text porcentaje)[] filas;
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
            (filas, estado, leyenda) = ComponerGrafico((RectTransform)transform, fuenteTexto, fuenteEncabezados, Articulaciones);

        int visibles = 0;
        bool hayDestacadas = false;
        for (int i = 0; i < Articulaciones.Length; i++)
        {
            string clave = Articulaciones[i].Replace(' ', '_');
            float valor = 0f;
            bool presente = similitudes != null &&
                (similitudes.TryGetValue(clave + "(deg)", out valor) ||
                 similitudes.TryGetValue(clave, out valor)) && float.IsFinite(valor);

            var (fila, barra, etiqueta, porcentaje) = filas[i];
            fila.gameObject.SetActive(presente);
            if (!presente)
                continue;

            valor = Mathf.Clamp(valor, 0f, 100f);
            DisponerFilaGrafico(fila, barra, visibles, valor);
            bool destacada = articulacionesDestacadas != null &&
                Array.IndexOf(articulacionesDestacadas, clave + "(deg)") >= 0;
            etiqueta.text = destacada ? Articulaciones[i] + " *" : Articulaciones[i];
            barra.color = destacada ? Accion : Secundario;
            porcentaje.color = destacada ? Accion : Texto;
            porcentaje.fontStyle = destacada ? FontStyles.Bold : FontStyles.Normal;
            porcentaje.text = $"{valor:F1}%";
            hayDestacadas |= destacada;
            visibles++;
        }

        estado.gameObject.SetActive(visibles == 0);
        leyenda.gameObject.SetActive(hayDestacadas);
        if (TryGetComponent(out LayoutElement espacio))
            espacio.preferredHeight = AlturaGrafico(visibles, hayDestacadas);
    }
}
