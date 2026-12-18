using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static partial class CompositorMoCap
{
    internal static Button BotonPantallaComparacion(RectTransform area, TMP_FontAsset fuente) =>
        BotonPantalla(area, fuente, new Vector2(-8, 24));

    internal sealed class FilaCsv
    {
        internal TMP_Text Nombre, Carpeta, Origen, Error;
    }

    internal static FilaCsv ComponerFilaCsv(RectTransform padre, TMP_Text rol, TMP_InputField campo,
        TMP_FontAsset fuente, ITextPreprocessor formatoRuta)
    {
        // La escena dispone el rol, el campo y el botón. La banda se alinea con el rol.
        float arriba = -rol.rectTransform.anchoredPosition.y - 3;
        var banda = CrearRect("Fila " + rol.name, padre, typeof(Image));
        banda.SetAsFirstSibling();
        UbicarArribaIzquierda(banda, 8, arriba, 592, 117);
        var fondo = banda.GetComponent<Image>();
        fondo.color = new Color32(24, 41, 58, 255);
        fondo.raycastTarget = false;

        rol.richText = false;
        campo.textComponent.textWrappingMode = TextWrappingModes.PreserveWhitespaceNoWrap;
        campo.textComponent.textPreprocessor = formatoRuta;
        if (campo.placeholder is TMP_Text muestra) muestra.text = "Escribe la ruta o el nombre del CSV";
        RotuloFila("Ruta de " + rol.name, 20, 69, 44, 27, 13, Secundario).text = "Ruta";

        return new FilaCsv
        {
            Nombre = RotuloFila("Archivo de " + rol.name, 20, 24, 568, 26, 19.5f, Texto),
            Carpeta = RotuloFila("Carpeta de " + rol.name, 20, 51, 568, 17, 12.5f, Secundario),
            Origen = RotuloFila("Procedencia de " + rol.name, 182, 3, 406, 20, 14, Secundario),
            Error = RotuloFila("Error de " + rol.name, 20, 97, 568, 18, 13.5f, Alerta)
        };

        TMP_Text RotuloFila(string nombre, float x, float y, float ancho, float alto, float tamano, Color color)
        {
            var rect = CrearRect(nombre, padre, typeof(TextMeshProUGUI));
            UbicarArribaIzquierda(rect, x, arriba + y, ancho, alto);
            var texto = rect.GetComponent<TMP_Text>();
            Rotular(texto, fuente, tamano, color);
            texto.text = "";
            texto.textWrappingMode = TextWrappingModes.NoWrap;
            texto.overflowMode = TextOverflowModes.Ellipsis;
            texto.richText = false;
            texto.parseCtrlCharacters = false;
            return texto;
        }
    }

    internal static (TMP_Text similitud, TMP_Text cobertura, TMP_Text duracionBase, TMP_Text duracionEvaluada,
        TMP_Text origenBase, TMP_Text origenEvaluado) ComponerResumen(RectTransform resultados,
            TMP_FontAsset fuente, TMP_FontAsset encabezados)
    {
        var resumen = CrearRect("Resumen de comparación", resultados, typeof(Image));
        resumen.anchorMin = new Vector2(0, 1);
        resumen.offsetMin = new Vector2(0, -215);
        resumen.offsetMax = new Vector2(0, -78);
        resumen.GetComponent<Image>().color = Superficie;
        resumen.GetComponent<Image>().raycastTarget = false;

        RotuloResumen("Etiqueta de similitud", "Similitud angular", 0, .5f, 5, 22, 14, Secundario);
        RotuloResumen("Etiqueta de cobertura", "Series comparadas de la referencia", .5f, 1, 5, 22, 14, Secundario);
        var similitud = RotuloResumen("Similitud del resultado", "", 0, .5f, 28, 35, 28, Texto);
        var cobertura = RotuloResumen("Cobertura del resultado", "", .5f, 1, 28, 35, 28, Texto);
        if (encabezados != null) similitud.font = cobertura.font = encabezados;

        var duracionBase = RotuloResumen("Duración de la referencia", "", 0, .5f, 64, 23, 15, Texto);
        var duracionEvaluada = RotuloResumen("Duración de la evaluada", "", .5f, 1, 64, 23, 15, Texto);
        var origenBase = RotuloResumen("Origen de la referencia", "", 0, .5f, 88, 22, 14, Secundario);
        var origenEvaluado = RotuloResumen("Origen de la evaluada", "", .5f, 1, 88, 22, 14, Secundario);
        RotuloResumen("Ayuda de similitud", "DTW compara ángulos alineados. No evalúa el ritmo, la técnica ni la seguridad.",
            0, 1, 111, 22, 14, Secundario);
        return (similitud, cobertura, duracionBase, duracionEvaluada, origenBase, origenEvaluado);

        TMP_Text RotuloResumen(string nombre, string contenido, float izquierda, float derecha,
            float arriba, float alto, float tamano, Color color)
        {
            var rect = CrearRect(nombre, resumen, typeof(TextMeshProUGUI));
            rect.anchorMin = new Vector2(izquierda, 1);
            rect.anchorMax = new Vector2(derecha, 1);
            rect.offsetMin = new Vector2(16, -arriba - alto);
            rect.offsetMax = new Vector2(-16, -arriba);
            var texto = rect.GetComponent<TMP_Text>();
            Rotular(texto, fuente, tamano, color);
            texto.text = contenido;
            texto.textWrappingMode = TextWrappingModes.NoWrap;
            texto.richText = false;
            return texto;
        }
    }

    internal static (Button exportar, TMP_Text estado) ComponerAccionInforme(RectTransform resultados,
        Button cambiarArchivos, TMP_FontAsset fuente)
    {
        var exportar = Object.Instantiate(cambiarArchivos, cambiarArchivos.transform.parent, false);
        exportar.name = "Exportar informe";
        exportar.GetComponentInChildren<TMP_Text>(true).text = exportar.name;
        exportar.onClick = new Button.ButtonClickedEvent();
        exportar.interactable = false;
        var rect = (RectTransform)exportar.transform;
        rect.anchoredPosition += Vector2.right * (rect.rect.width + 12);

        var estado = CrearRect("Estado del informe", resultados, typeof(TextMeshProUGUI));
        estado.anchorMax = Vector2.right;
        estado.offsetMin = new Vector2(2, 64);
        estado.offsetMax = new Vector2(-2, 115);
        var rotulo = estado.GetComponent<TMP_Text>();
        Rotular(rotulo, fuente, 14, Texto);
        rotulo.fontSizeMax = 14;
        rotulo.fontSizeMin = 11;
        rotulo.enableAutoSizing = true;
        rotulo.textWrappingMode = TextWrappingModes.Normal;
        rotulo.overflowMode = TextOverflowModes.Ellipsis;
        rotulo.richText = false;
        rotulo.parseCtrlCharacters = false;
        return (exportar, rotulo);
    }

    internal static (ScrollRect desplazamiento, TMP_Text reporte) ComponerReporte(
        RectTransform panelEstado, TMP_FontAsset fuente, GraficoSimilitudMoCap grafico)
    {
        var contenedor = CrearRect("Desplazamiento del reporte", panelEstado, typeof(ScrollRect));
        var ventana = CrearRect("Ventana del reporte", contenedor, typeof(Image), typeof(RectMask2D));
        ventana.offsetMax = new Vector2(-20, 0);
        ventana.GetComponent<Image>().color = Color.clear;

        var contenido = CrearRect("Contenido del reporte", ventana, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contenido.anchorMin = new Vector2(0, 1);
        contenido.anchorMax = Vector2.one;
        contenido.pivot = new Vector2(.5f, 1);
        var lista = contenido.GetComponent<VerticalLayoutGroup>();
        lista.spacing = 12;
        lista.childControlWidth = lista.childControlHeight = true;
        lista.childForceExpandHeight = false;
        contenido.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        if (grafico != null)
        {
            grafico.transform.SetParent(contenido, false);
            grafico.gameObject.AddComponent<LayoutElement>();
            grafico.gameObject.SetActive(false);
        }
        var reporte = CrearRect("Texto del reporte", contenido, typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        Rotular(reporte, fuente, 14, Texto, TextAlignmentOptions.TopLeft);
        reporte.textWrappingMode = TextWrappingModes.Normal;
        reporte.lineSpacing = 5;
        reporte.richText = false;

        var pista = CrearRect("Pista de desplazamiento", contenedor, typeof(Image), typeof(Scrollbar));
        pista.anchorMin = Vector2.right;
        pista.offsetMin = new Vector2(-12, 0);
        pista.GetComponent<Image>().color = Tinta;
        var recorrido = CrearRect("Recorrido", pista);
        var agarre = CrearRect("Control de desplazamiento", recorrido, typeof(Image));
        var barra = pista.GetComponent<Scrollbar>();
        barra.targetGraphic = agarre.GetComponent<Image>();
        barra.handleRect = agarre;
        barra.direction = Scrollbar.Direction.BottomToTop;
        var colores = ColorBlock.defaultColorBlock;
        Estados(barra, Secundario, Accion, Texto, Accion, colores.disabledColor, colores.fadeDuration);

        var desplazamiento = contenedor.GetComponent<ScrollRect>();
        desplazamiento.viewport = ventana;
        desplazamiento.content = contenido;
        desplazamiento.horizontal = false;
        desplazamiento.movementType = ScrollRect.MovementType.Clamped;
        desplazamiento.scrollSensitivity = 26;
        desplazamiento.verticalScrollbar = barra;
        desplazamiento.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return (desplazamiento, reporte);
    }

    internal static void EstiloComparacion(TMP_InputField referencia, TMP_InputField evaluado, Button elegirReferencia,
        Button elegirEvaluado, Button iniciar, Button volver, Button cambiar, Button exportar)
    {
        foreach (var campo in new[] { referencia, evaluado })
        {
            if (campo == null) continue;
            var resaltado = new Color32(25, 45, 64, 255);
            Estados(campo, Tinta, resaltado, resaltado, new Color32(41, 76, 97, 255), Tinta, .1f);
            FocoCapturaMoCap.Instalar(campo);
        }
        foreach (var boton in new[] { elegirReferencia, elegirEvaluado, volver, cambiar, exportar })
        {
            if (boton == null) continue;
            bool eligeArchivo = boton == elegirReferencia || boton == elegirEvaluado;
            Estados(boton, new Color32(48, 74, 96, 255), new Color32(58, 96, 120, 255),
                new Color32(39, 71, 93, 255), new Color32(65, 107, 131, 255),
                eligeArchivo ? Tinta : ColorBlock.defaultColorBlock.disabledColor, .1f);
            FocoCapturaMoCap.Instalar(boton);
        }
        if (iniciar == null) return;
        Estados(iniciar, Accion, new Color32(161, 235, 249, 255), new Color32(75, 187, 218, 255),
            new Color32(197, 243, 252, 255), Secundario, .1f);
        FocoCapturaMoCap.Instalar(iniciar);
    }

    internal static ((RectTransform rect, Image barra, TMP_Text etiqueta, TMP_Text porcentaje)[] filas,
        TMP_Text estado, TMP_Text leyenda) ComponerGrafico(RectTransform panel, TMP_FontAsset fuente,
            TMP_FontAsset encabezados, string[] articulaciones)
    {
        ImagenGrafico(panel, "Fondo", Superficie, Vector2.zero, Vector2.one);
        var titulo = Cabecera("Similitud por articulación", 22, Texto, 7, 23);
        if (encabezados != null) titulo.font = encabezados;
        else titulo.fontStyle = FontStyles.Bold;
        var estado = Cabecera("Sin datos de similitud", 14, Secundario, 36, 20);
        var leyenda = TextoGrafico(panel, "Leyenda", "* Destacada en el perfil", 12, Accion, Vector2.zero, Vector2.right);
        leyenda.rectTransform.offsetMin = new Vector2(16, 8);
        leyenda.rectTransform.offsetMax = new Vector2(-16, 26);

        var filas = new (RectTransform, Image, TMP_Text, TMP_Text)[articulaciones.Length];
        for (int i = 0; i < articulaciones.Length; i++)
        {
            var fila = CrearRect(articulaciones[i], panel);
            fila.anchorMin = Vector2.up;
            var etiqueta = TextoGrafico(fila, "Etiqueta", articulaciones[i], 14, Texto, Vector2.zero, new Vector2(.32f, 1));
            var pista = ImagenGrafico(fila, "Pista", Tinta, new Vector2(.34f, .35f), new Vector2(.78f, .65f));
            var barra = ImagenGrafico(pista.rectTransform, "Barra", Secundario, Vector2.zero, Vector2.up);
            var porcentaje = TextoGrafico(fila, "Porcentaje", "", 14, Texto, new Vector2(.8f, 0), Vector2.one,
                TextAlignmentOptions.MidlineRight);
            filas[i] = (fila, barra, etiqueta, porcentaje);
        }
        return (filas, estado, leyenda);

        TMP_Text Cabecera(string contenido, float tamano, Color color, float y, float alto)
        {
            var rotulo = TextoGrafico(panel, "Texto", contenido, tamano, color, Vector2.up, Vector2.one);
            rotulo.rectTransform.offsetMin = new Vector2(16, -y - alto);
            rotulo.rectTransform.offsetMax = new Vector2(-16, -y);
            return rotulo;
        }

        TMP_Text TextoGrafico(RectTransform padre, string nombre, string contenido, float tamano, Color color,
            Vector2 minimo, Vector2 maximo, TextAlignmentOptions alineacion = TextAlignmentOptions.MidlineLeft)
        {
            var rect = CrearRect(nombre, padre, typeof(TextMeshProUGUI));
            rect.anchorMin = minimo;
            rect.anchorMax = maximo;
            var rotulo = rect.GetComponent<TMP_Text>();
            Rotular(rotulo, fuente, tamano, color, alineacion);
            rotulo.text = contenido;
            rotulo.textWrappingMode = TextWrappingModes.NoWrap;
            rotulo.overflowMode = TextOverflowModes.Overflow;
            return rotulo;
        }
    }

    private static Image ImagenGrafico(RectTransform padre, string nombre, Color color, Vector2 minimo, Vector2 maximo)
    {
        var rect = CrearRect(nombre, padre, typeof(Image));
        rect.anchorMin = minimo;
        rect.anchorMax = maximo;
        var imagen = rect.GetComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        return imagen;
    }

    internal static void DisponerFilaGrafico(RectTransform fila, Image barra, int indiceVisible, float porcentaje)
    {
        float superior = 36 + indiceVisible * 20;
        fila.offsetMin = new Vector2(16, -superior - 18);
        fila.offsetMax = new Vector2(-16, -superior);
        barra.rectTransform.anchorMax = new Vector2(porcentaje / 100f, 1);
    }

    internal static float AlturaGrafico(int visibles, bool hayDestacadas) =>
        42 + Mathf.Max(1, visibles) * 20 + (hayDestacadas ? 22 : 0);
}
