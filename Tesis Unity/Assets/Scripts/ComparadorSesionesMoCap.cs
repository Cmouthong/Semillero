using UnityEngine;
using TMPro;
using System.IO;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Script de Unity para la escena de Comparación cinemática.
/// Conserva la selección y presenta el resultado del análisis DTW.
/// </summary>
public class ComparadorSesionesMoCap : MonoBehaviour
{
    public const string NombreEjecutable = TrabajoComparacion.NombreEjecutable;
    public const string NombreScript = TrabajoComparacion.NombreScript;
    [Header("Referencias de UI (Canvas Unity)")]
    public TMP_Text textResultados;
    [SerializeField] private GameObject seleccion;
    [SerializeField] private GameObject resultados;
    [SerializeField] private TMP_Text titulo;
    [SerializeField] private GameObject avisoSintetico;
    [SerializeField] private RectTransform panelEstado;
    [SerializeField] private RectTransform panelReporte;
    [SerializeField] private Button iniciar;
    [SerializeField] private Button cambiarArchivos;
    [SerializeField] private Button volver;
    [SerializeField] private GestorMenuPrincipal gestorMenu;
    [SerializeField] private Button elegirBase;
    [SerializeField] private Button elegirEvaluado;
    [SerializeField] private TMP_Text etiquetaBase;
    [SerializeField] private TMP_Text etiquetaEvaluado;
    [SerializeField] private TMP_Text estadoAccion;
    [SerializeField] private TMP_FontAsset fuenteTexto;

    private static readonly Color Texto = new Color32(241, 246, 250, 255);
    private static readonly Color Secundario = new Color32(169, 186, 200, 255);
    private static readonly Color Alerta = new Color32(255, 138, 120, 255);
    private const string AvisoDemostracion = "Referencia sintética de demostración";
    private const string AvisoEvaluadaDemo = "Sesión sintética de demostración";
    private ScrollRect desplazamiento;
    private Button modoPantalla;
    private Button exportarInforme;
    private TMP_Text estadoInforme;
    private TMP_Text similitudResumen, coberturaResumen, duracionBaseResumen, duracionEvaluadaResumen;
    private TMP_Text origenBaseResumen, origenEvaluadoResumen;

    [Header("Referencias de Inputs Opcionales")]
    [Tooltip("Campo de texto opcional para ingresar el nombre del archivo base")]
    public TMP_InputField inputArchivoBase;

    [Tooltip("Campo de texto opcional para ingresar el nombre del archivo a comparar")]
    public TMP_InputField inputArchivoComparar;

    [SerializeField] private GraficoSimilitudMoCap graficoSimilitud;

    [Header("Configuración de Rutas y Archivos (Por Defecto)")]
    [Tooltip("Nombre de la sesión base/referencia (ubicada en Registros_MoCap)")]
    public string archivoBase = "Ejemplo_sintetico_referencia.csv";

    [Tooltip("Nombre de la sesión a evaluar (ubicada en Registros_MoCap)")]
    public string archivoComparar = "Ejemplo_sintetico_evaluado.csv";

    // Rutas dinámicas y portables
    private string rutaRegistrosMoCap;
    private string rutaCodigosPython;
    private PerfilEjercicio perfilEjercicio;
    private string rutaSesionCapturada;
    private TextAsset evaluadoDemo;
    private TMP_Text etiquetaAccion;
    private string metodo;
    private Navigation navegacionIniciar;
    private Navigation navegacionVolver;
    private TrabajoComparacion trabajo;
    private ProcedenciaComparacion procedencia;
    private ResultadoComparacion resultadoAceptado;
    private ProcedenciaComparacion procedenciaAceptada;
    private FilaCsv filaBase;
    private FilaCsv filaEvaluada;
    private OrigenCsv origenBase;
    private OrigenCsv origenEvaluado;
    private string entradaBaseConfirmada;
    private string entradaEvaluadaConfirmada;
    private bool saliendo;
    // También reserva el turno mientras se cierra una ejecución de la escena anterior.
    private static TrabajoComparacion ultimoTrabajo;

    private enum OrigenCsv { Manual, Perfil, Captura, Selector, Demostracion }

    private sealed class RutaVisible : ITextPreprocessor
    {
        // Sustitución de un carácter por otro: el cursor y la selección siguen
        // apuntando a los mismos índices en la ruta original del campo.
        public string PreprocessText(string texto) => texto.Replace('\\', '/');
    }

    private static readonly RutaVisible formatoRuta = new RutaVisible();

    private sealed class FilaCsv
    {
        public TMP_Text Nombre, Carpeta, Origen, Error;
    }

    private sealed class ProcedenciaComparacion
    {
        public readonly string Referencia, Evaluado, TipoReferencia, TipoEvaluado, Perfil, IdPerfilCiclos;
        public readonly bool ReferenciaDelPerfil;
        public readonly string[] Articulaciones;

        public ProcedenciaComparacion(string referencia, string evaluado, string tipo, string tipoEvaluado, bool referenciaDelPerfil,
            string perfil, string[] articulaciones, string idPerfilCiclos)
        {
            Referencia = referencia;
            Evaluado = evaluado;
            TipoReferencia = tipo;
            TipoEvaluado = tipoEvaluado;
            ReferenciaDelPerfil = referenciaDelPerfil;
            Perfil = perfil;
            IdPerfilCiclos = idPerfilCiclos;
            Articulaciones = articulaciones == null ? null : (string[])articulaciones.Clone();
        }
    }

    public void ConfigurarEjercicio(PerfilEjercicio perfil, string rutaSesion = null)
    {
        InvalidarAnalisis();
        perfilEjercicio = perfil;
        rutaSesionCapturada = rutaSesion;
        evaluadoDemo = null;
    }

    internal void ConfigurarDemostracion(PerfilEjercicio perfil, TextAsset demo)
    {
        ConfigurarEjercicio(perfil);
        evaluadoDemo = demo;
    }

    void Awake()
    {
        rutaRegistrosMoCap = RutasMoCap.Registros;
        rutaCodigosPython = RutasMoCap.Auxiliares;

        // Una carpeta inaccesible no debe impedir abrir Comparación o elegir rutas absolutas.
        try { Directory.CreateDirectory(rutaRegistrosMoCap); }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning($"[COMPARADOR] {rutaRegistrosMoCap}: {e}");
        }
    }

    void Start()
    {
        if (textResultados == null && panelEstado != null)
            CrearReporte();

        AutoCurarReferencias();
        etiquetaAccion = iniciar?.GetComponentInChildren<TMP_Text>();
        metodo = estadoAccion?.text;
        PrepararFilasCsv();
        if (volver != null && volver.transform.parent is RectTransform estudio && seleccion != null)
            modoPantalla = ControladorModoVentana.CrearBoton(estudio, fuenteTexto);
        if (resultados != null && cambiarArchivos != null && panelReporte != null) CrearAccionInforme();
        foreach (var control in new Selectable[] { inputArchivoBase, elegirBase, inputArchivoComparar,
                     elegirEvaluado, iniciar, volver, cambiarArchivos, exportarInforme, desplazamiento?.verticalScrollbar })
            FocoCapturaMoCap.Instalar(control);
        if (iniciar != null) navegacionIniciar = iniciar.navigation;
        if (volver != null) navegacionVolver = volver.navigation;
        if (evaluadoDemo != null)
        {
            archivoComparar = evaluadoDemo.name + ".csv";
            inputArchivoComparar?.SetTextWithoutNotify(archivoComparar);
            origenEvaluado = OrigenCsv.Demostracion;
        }
        else if (rutaSesionCapturada != null)
        {
            archivoComparar = rutaSesionCapturada;
            inputArchivoComparar?.SetTextWithoutNotify(archivoComparar);
            origenEvaluado = OrigenCsv.Captura;
        }

        string aviso = null;
        if (perfilEjercicio != null && !perfilEjercicio.TryValidarReferencia(out string error))
        {
            aviso = $"{error} Selecciona un archivo base CSV para comparar manualmente.";
            UnityEngine.Debug.LogWarning($"[MoCap Perfil] {aviso}");
            perfilEjercicio = null;
        }

        if (perfilEjercicio != null || rutaSesionCapturada != null || aviso != null)
        {
            archivoBase = perfilEjercicio == null ? "" : perfilEjercicio.referenciaCsv.name + ".csv";
            inputArchivoBase?.SetTextWithoutNotify(archivoBase);
            if (perfilEjercicio != null)
                origenBase = evaluadoDemo != null ? OrigenCsv.Demostracion : OrigenCsv.Perfil;
        }

        entradaBaseConfirmada = inputArchivoBase?.text;
        entradaEvaluadaConfirmada = inputArchivoComparar?.text;
        VincularEdicion(inputArchivoBase, true);
        VincularEdicion(inputArchivoComparar, false);
        ActualizarSeleccion();
        if (aviso != null && textResultados != null) MostrarSeleccion(aviso, true);
        else if (rutaSesionCapturada != null && perfilEjercicio == null)
            MostrarSeleccion("Selecciona un CSV de referencia.", true);
    }

    private void LateUpdate()
    {
        if (!FocoCapturaMoCap.TabPulsado(out bool retroceder)) return;

        var barra = desplazamiento?.verticalScrollbar;
        var orden = resultados != null && resultados.activeInHierarchy
            ? new Selectable[] { barra, cambiarArchivos, exportarInforme, modoPantalla, volver }
            : new Selectable[] { inputArchivoBase, elegirBase, inputArchivoComparar, elegirEvaluado,
                iniciar, barra, modoPantalla, volver };
        FocoCapturaMoCap.RecorrerTab(retroceder, orden);
    }

    private bool EsReferenciaDelPerfil(string nombre) =>
        perfilEjercicio?.referenciaCsv != null && nombre == perfilEjercicio.referenciaCsv.name + ".csv" &&
        (evaluadoDemo == null || origenBase == OrigenCsv.Demostracion);

    private bool EsReferenciaSintetica(string nombre) =>
        EsReferenciaDelPerfil(nombre) && (origenBase == OrigenCsv.Demostracion || perfilEjercicio.referenciaSintetica);

    private void VincularEdicion(TMP_InputField campo, bool referencia)
    {
        if (campo == null) return;
        campo.onValueChanged.AddListener(_ =>
        {
            // Fuera de una edición se admiten asignaciones programáticas. TMP
            // también emite este evento al restaurar el texto con Escape.
            if (!campo.isFocused) ConfirmarEdicion();
        });
        campo.onEndEdit.AddListener(_ =>
        {
            if (!campo.wasCanceled) ConfirmarEdicion();
        });

        void ConfirmarEdicion()
        {
            string anterior = referencia ? entradaBaseConfirmada : entradaEvaluadaConfirmada;
            if (campo.text != anterior) CambiarSeleccion(referencia, OrigenCsv.Manual);
        }
    }

    private void CambiarSeleccion(bool referencia, OrigenCsv origen)
    {
        InvalidarAnalisis();
        if (referencia)
        {
            origenBase = origen;
            entradaBaseConfirmada = inputArchivoBase?.text;
        }
        else
        {
            origenEvaluado = origen;
            entradaEvaluadaConfirmada = inputArchivoComparar?.text;
        }
        var fila = referencia ? filaBase : filaEvaluada;
        if (fila != null) fila.Error.text = "";
        ActualizarSeleccion();
    }

    private void ActualizarSeleccion()
    {
        string referencia = ArchivoSolicitado(inputArchivoBase, archivoBase, entradaBaseConfirmada);
        string evaluado = ArchivoSolicitado(inputArchivoComparar, archivoComparar, entradaEvaluadaConfirmada);
        if (referencia != archivoBase || evaluado != archivoComparar) InvalidarAnalisis();
        archivoBase = referencia;
        archivoComparar = evaluado;
        if (trabajo != null) return;
        MostrarArchivos();
        graficoSimilitud?.Mostrar(null);
        MostrarSeleccion();
    }

    private void MostrarSeleccion(string mensaje = "Revisa o cambia los archivos antes de iniciar.", bool alerta = false)
    {
        if (textResultados == null) return;

        if (avisoSintetico != null)
            avisoSintetico.SetActive(EsReferenciaSintetica(archivoBase) && origenBase != OrigenCsv.Demostracion);

        MostrarTexto(mensaje, alerta ? Alerta : Secundario);
    }

    public void CambiarArchivos()
    {
        MostrarVista(false);
        if (trabajo != null)
        {
            InvalidarAnalisis();
            return;
        }
        ActualizarSeleccion();
        iniciar?.Select();
    }

    private void MostrarVista(bool verResultados)
    {
        if (estadoInforme != null) estadoInforme.text = "";
        if (exportarInforme != null) exportarInforme.interactable = verResultados;
        if (!verResultados)
        {
            resultadoAceptado = null;
            procedenciaAceptada = null;
        }
        if (resultados != null) resultados.SetActive(verResultados);
        if (seleccion != null) seleccion.SetActive(!verResultados);
        if (titulo != null) titulo.text = verResultados ? "Resultados" : "Comparar sesiones";
        if (desplazamiento != null)
        {
            desplazamiento.transform.SetParent(verResultados ? panelReporte : panelEstado, false);
            if (graficoSimilitud != null) graficoSimilitud.gameObject.SetActive(verResultados);
        }
        if (verResultados && avisoSintetico != null) avisoSintetico.SetActive(false);
    }

    private void MostrarTexto(string mensaje, Color color)
    {
        textResultados.text = mensaje;
        textResultados.color = color;
        if (desplazamiento == null) return;

        desplazamiento.StopMovement();
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)desplazamiento.transform);
        desplazamiento.verticalNormalizedPosition = 1f;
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

    private void PrepararFilasCsv()
    {
        if (seleccion == null || etiquetaBase == null || etiquetaEvaluado == null ||
            inputArchivoBase == null || inputArchivoComparar == null || elegirBase == null || elegirEvaluado == null ||
            iniciar == null || estadoAccion == null || panelEstado == null)
            return;

        filaBase = CrearFilaCsv(etiquetaBase, inputArchivoBase, elegirBase, 6f);
        filaEvaluada = CrearFilaCsv(etiquetaEvaluado, inputArchivoComparar, elegirEvaluado, 127f);
        UbicarEnSeleccion((RectTransform)iniciar.transform, 20f, 250f, 204f, 42f);
        UbicarEnSeleccion(estadoAccion.rectTransform, 242f, 250f, 346f, 42f);
        // El estado y el modo de pantalla ocupan columnas separadas en el pie.
        panelEstado.offsetMax = new Vector2(-194f, -296f);
    }

    private FilaCsv CrearFilaCsv(TMP_Text rol, TMP_InputField campo, Button elegir, float arriba)
    {
        RectTransform padre = (RectTransform)seleccion.transform;
        var banda = CrearRect("Fila " + rol.name, padre, typeof(Image));
        banda.SetAsFirstSibling();
        UbicarEnSeleccion(banda, 8f, arriba, 592f, 117f);
        var fondo = banda.GetComponent<Image>();
        fondo.color = new Color32(24, 41, 58, 255);
        fondo.raycastTarget = false;

        UbicarEnSeleccion(rol.rectTransform, 20f, arriba + 3f, 154f, 20f);
        rol.richText = false;
        UbicarEnSeleccion((RectTransform)campo.transform, 66f, arriba + 69f, 367f, 27f);
        UbicarEnSeleccion((RectTransform)elegir.transform, 443f, arriba + 69f, 145f, 27f);
        campo.textComponent.textWrappingMode = TextWrappingModes.PreserveWhitespaceNoWrap;
        campo.textComponent.textPreprocessor = formatoRuta;
        if (campo.placeholder is TMP_Text muestra) muestra.text = "Escribe la ruta o el nombre del CSV";
        CrearRotulo("Ruta de " + rol.name, 20f, 69f, 44f, 27f, 13f, Secundario).text = "Ruta";

        return new FilaCsv
        {
            Nombre = CrearRotulo("Archivo de " + rol.name, 20f, 24f, 568f, 26f, 19.5f, Texto),
            Carpeta = CrearRotulo("Carpeta de " + rol.name, 20f, 51f, 568f, 17f, 12.5f, Secundario),
            Origen = CrearRotulo("Procedencia de " + rol.name, 182f, 3f, 406f, 20f, 14f, Secundario),
            Error = CrearRotulo("Error de " + rol.name, 20f, 97f, 568f, 18f, 13.5f, Alerta)
        };

        TMP_Text CrearRotulo(string nombre, float x, float y, float ancho, float alto, float tamano, Color color)
        {
            var rect = CrearRect(nombre, padre, typeof(TextMeshProUGUI));
            UbicarEnSeleccion(rect, x, arriba + y, ancho, alto);
            var texto = rect.GetComponent<TMP_Text>();
            texto.text = "";
            texto.font = fuenteTexto;
            texto.fontSize = tamano;
            texto.color = color;
            texto.alignment = TextAlignmentOptions.MidlineLeft;
            texto.textWrappingMode = TextWrappingModes.NoWrap;
            texto.overflowMode = TextOverflowModes.Ellipsis;
            texto.richText = false;
            texto.parseCtrlCharacters = false;
            texto.raycastTarget = false;
            return texto;
        }
    }

    // Coordenadas de la columna de 608 unidades que ya centra y escala la escena.
    private static void UbicarEnSeleccion(RectTransform rect, float x, float y, float ancho, float alto)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, alto);
    }

    private void MostrarArchivos()
    {
        if (filaBase == null || filaEvaluada == null) return;

        string nombreBase = NombreCsv(archivoBase);
        string nombreEvaluado = NombreCsv(archivoComparar);
        bool embebida = EsReferenciaDelPerfil(archivoBase);
        const string incluida = "Incluida en SINCO";
        string carpetaBase = origenBase == OrigenCsv.Demostracion ? incluida
            : embebida ? "Incluida en el perfil" : CarpetaCsv(archivoBase);
        string carpetaEvaluada = origenEvaluado == OrigenCsv.Demostracion ? incluida : CarpetaCsv(archivoComparar);
        int diferencia = -1;
        if (nombreBase.Equals(nombreEvaluado, StringComparison.OrdinalIgnoreCase) && carpetaBase != carpetaEvaluada)
        {
            // Ante homónimos, dejar a la vista la parte que distingue las carpetas,
            // incluso cuando solo cambia un directorio intermedio.
            diferencia = 0;
            int limite = Math.Min(carpetaBase.Length, carpetaEvaluada.Length);
            while (diferencia < limite && carpetaBase[diferencia] == carpetaEvaluada[diferencia])
                diferencia++;
        }

        string origenReferencia = origenBase == OrigenCsv.Demostracion ? AvisoDemostracion : embebida
            ? $"{(EsReferenciaSintetica(archivoBase) ? "Demo del perfil" : "Referencia del perfil")}: {perfilEjercicio.Nombre}"
            : DescribirOrigen(origenBase);
        if (embebida && origenBase == OrigenCsv.Manual)
            origenReferencia = "Ruta escrita · " + origenReferencia;

        MostrarFila(filaBase, nombreBase, carpetaBase, origenReferencia);
        MostrarFila(filaEvaluada, nombreEvaluado, carpetaEvaluada, DescribirOrigen(origenEvaluado));

        void MostrarFila(FilaCsv fila, string nombre, string carpeta, string origen)
        {
            fila.Nombre.text = nombre.Length == 0 ? "Sin archivo" : nombre;
            fila.Origen.text = nombre.Length == 0 ? "" : origen;
            int inicio = diferencia >= 0 ? Math.Max(0, diferencia - 12) : Math.Max(0, carpeta.Length - 62);
            inicio = Math.Min(inicio, carpeta.Length);
            string ubicacion = inicio == 0 ? carpeta : "…" + carpeta.Substring(inicio);
            fila.Carpeta.text = formatoRuta.PreprocessText(ubicacion);
        }
    }

    private static string DescribirOrigen(OrigenCsv origen) =>
        origen == OrigenCsv.Captura ? "Grabada en esta sesión" :
        origen == OrigenCsv.Demostracion ? AvisoEvaluadaDemo :
        origen == OrigenCsv.Selector ? "Archivo elegido" : "Ruta escrita";

    private static string NombreCsv(string ruta) =>
        ruta.Substring(ruta.LastIndexOfAny(SeparadoresRuta) + 1);

    private static readonly char[] SeparadoresRuta = { '\\', '/' };

    private string CarpetaCsv(string ruta)
    {
        if (ruta.Length == 0) return "";
        try { return Path.GetDirectoryName(Path.GetFullPath(Path.Combine(rutaRegistrosMoCap, ruta))) ?? ""; }
        catch (PathTooLongException)
        {
            return ruta.Substring(0, Math.Max(0, ruta.LastIndexOfAny(SeparadoresRuta)));
        }
        catch (Exception e) when (e is IOException || e is ArgumentException || e is NotSupportedException)
        {
            return "Ruta no válida";
        }
    }

    private void CrearResumen()
    {
        var resumen = CrearRect("Resumen de comparación", (RectTransform)resultados.transform, typeof(Image));
        resumen.anchorMin = new Vector2(0f, 1f);
        resumen.offsetMin = new Vector2(0f, -215f);
        resumen.offsetMax = new Vector2(0f, -78f);
        resumen.GetComponent<Image>().color = new Color32(32, 52, 71, 255);
        resumen.GetComponent<Image>().raycastTarget = false;

        CrearRotulo("Etiqueta de similitud", "Similitud angular", 0f, .5f, 5f, 22f, 14f, Secundario);
        CrearRotulo("Etiqueta de cobertura", "Series comparadas de la referencia", .5f, 1f, 5f, 22f, 14f, Secundario);
        similitudResumen = CrearRotulo("Similitud del resultado", "", 0f, .5f, 28f, 35f, 28f, Texto);
        coberturaResumen = CrearRotulo("Cobertura del resultado", "", .5f, 1f, 28f, 35f, 28f, Texto);
        if (titulo != null)
            similitudResumen.font = coberturaResumen.font = titulo.font;

        duracionBaseResumen = CrearRotulo("Duración de la referencia", "", 0f, .5f, 64f, 23f, 15f, Texto);
        duracionEvaluadaResumen = CrearRotulo("Duración de la evaluada", "", .5f, 1f, 64f, 23f, 15f, Texto);
        origenBaseResumen = CrearRotulo("Origen de la referencia", "", 0f, .5f, 88f, 22f, 14f, Secundario);
        origenEvaluadoResumen = CrearRotulo("Origen de la evaluada", "", .5f, 1f, 88f, 22f, 14f, Secundario);
        CrearRotulo("Ayuda de similitud", "DTW compara ángulos alineados. No evalúa el ritmo, la técnica ni la seguridad.",
            0f, 1f, 111f, 22f, 14f, Secundario);

        var detalle = (RectTransform)panelReporte.parent;
        detalle.offsetMin = Vector2.up * 92f;
        detalle.offsetMax = Vector2.down * 225f;
        // Dejar el reporte y las barras dentro de su propio visor.
        panelReporte.offsetMax = new Vector2(-16f, -37f);

        TMP_Text CrearRotulo(string nombre, string contenido, float izquierda, float derecha,
            float arriba, float alto, float tamano, Color color)
        {
            var rect = CrearRect(nombre, resumen, typeof(TextMeshProUGUI));
            rect.anchorMin = new Vector2(izquierda, 1f);
            rect.anchorMax = new Vector2(derecha, 1f);
            rect.offsetMin = new Vector2(16f, -arriba - alto);
            rect.offsetMax = new Vector2(-16f, -arriba);
            var texto = rect.GetComponent<TMP_Text>();
            if (fuenteTexto != null) texto.font = fuenteTexto;
            texto.text = contenido;
            texto.fontSize = tamano;
            texto.color = color;
            texto.alignment = TextAlignmentOptions.MidlineLeft;
            texto.textWrappingMode = TextWrappingModes.NoWrap;
            texto.richText = false;
            texto.raycastTarget = false;
            return texto;
        }
    }

    private void CrearAccionInforme()
    {
        exportarInforme = Instantiate(cambiarArchivos, cambiarArchivos.transform.parent, false);
        exportarInforme.name = "Exportar informe";
        exportarInforme.GetComponentInChildren<TMP_Text>(true).text = exportarInforme.name;
        exportarInforme.onClick = new Button.ButtonClickedEvent();
        exportarInforme.onClick.AddListener(ExportarInforme);
        exportarInforme.interactable = false;
        var rect = (RectTransform)exportarInforme.transform;
        rect.anchoredPosition += Vector2.right * (rect.rect.width + 12f);

        var estado = CrearRect("Estado del informe", (RectTransform)resultados.transform, typeof(TextMeshProUGUI));
        estado.anchorMax = Vector2.right;
        estado.offsetMin = new Vector2(2f, 64f);
        estado.offsetMax = new Vector2(-2f, 115f);
        estadoInforme = estado.GetComponent<TMP_Text>();
        if (fuenteTexto != null) estadoInforme.font = fuenteTexto;
        estadoInforme.fontSize = estadoInforme.fontSizeMax = 14f;
        estadoInforme.fontSizeMin = 11f;
        estadoInforme.enableAutoSizing = true;
        estadoInforme.alignment = TextAlignmentOptions.MidlineLeft;
        estadoInforme.textWrappingMode = TextWrappingModes.Normal;
        estadoInforme.overflowMode = TextOverflowModes.Ellipsis;
        estadoInforme.richText = false;
        estadoInforme.parseCtrlCharacters = false;
        estadoInforme.raycastTarget = false;
        var detalle = (RectTransform)panelReporte.parent;
        detalle.offsetMin = new Vector2(detalle.offsetMin.x, 121f);
    }

    private void ExportarInforme()
    {
        if (saliendo || resultadoAceptado == null || !resultados.activeInHierarchy) return;
        var origen = procedenciaAceptada;
        try
        {
            string html = InformeSesion.CrearHtml(resultadoAceptado,
                (origen.TipoReferencia, origen.TipoReferencia == AvisoDemostracion),
                (origen.TipoEvaluado, origen.TipoEvaluado == AvisoEvaluadaDemo), origen.Perfil);
            string ruta = InformeSesion.Exportar(rutaRegistrosMoCap, html);
            estadoInforme.color = Secundario;
            estadoInforme.text = $"Informe guardado: {ruta.Replace('\\', '/')}";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Debug.LogWarning($"[COMPARADOR] No se pudo exportar el informe: {e}");
            estadoInforme.color = Alerta;
            estadoInforme.text = "No se pudo guardar el informe. Comprueba el acceso a la carpeta Informes y vuelve a intentar.";
        }
    }

    private void CrearReporte()
    {
        var contenedor = CrearRect("Desplazamiento del reporte", panelEstado, typeof(ScrollRect));
        var ventana = CrearRect("Ventana del reporte", contenedor, typeof(Image), typeof(RectMask2D));
        ventana.offsetMax = new Vector2(-20f, 0f);
        ventana.GetComponent<Image>().color = Color.clear;

        var contenido = CrearRect("Contenido del reporte", ventana, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contenido.anchorMin = new Vector2(0f, 1f);
        contenido.anchorMax = Vector2.one;
        contenido.pivot = new Vector2(0.5f, 1f);
        var lista = contenido.GetComponent<VerticalLayoutGroup>();
        lista.spacing = 12f;
        lista.childControlWidth = lista.childControlHeight = true;
        lista.childForceExpandHeight = false;
        contenido.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        if (graficoSimilitud != null)
        {
            graficoSimilitud.transform.SetParent(contenido, false);
            graficoSimilitud.gameObject.AddComponent<LayoutElement>();
            graficoSimilitud.gameObject.SetActive(false);
        }
        var rect = CrearRect("Texto del reporte", contenido, typeof(TextMeshProUGUI));
        if (resultados != null && panelReporte != null) CrearResumen();

        textResultados = rect.GetComponent<TMP_Text>();
        if (fuenteTexto != null) textResultados.font = fuenteTexto;
        textResultados.fontSize = 14f;
        textResultados.alignment = TextAlignmentOptions.TopLeft;
        textResultados.textWrappingMode = TextWrappingModes.Normal;
        textResultados.lineSpacing = 5f;
        textResultados.richText = false;
        textResultados.raycastTarget = false;

        var pista = CrearRect("Pista de desplazamiento", contenedor, typeof(Image), typeof(Scrollbar));
        pista.anchorMin = Vector2.right;
        pista.offsetMin = new Vector2(-12f, 0f);
        pista.GetComponent<Image>().color = new Color32(16, 29, 43, 255);
        var recorrido = CrearRect("Recorrido", pista);
        var agarre = CrearRect("Control de desplazamiento", recorrido, typeof(Image));
        var barra = pista.GetComponent<Scrollbar>();
        barra.targetGraphic = agarre.GetComponent<Image>();
        barra.handleRect = agarre;
        barra.direction = Scrollbar.Direction.BottomToTop;
        var colores = barra.colors;
        colores.normalColor = Secundario;
        colores.highlightedColor = colores.selectedColor = new Color32(101, 216, 241, 255);
        colores.pressedColor = Texto;
        barra.colors = colores;

        desplazamiento = contenedor.GetComponent<ScrollRect>();
        desplazamiento.viewport = ventana;
        desplazamiento.content = contenido;
        desplazamiento.horizontal = false;
        desplazamiento.movementType = ScrollRect.MovementType.Clamped;
        desplazamiento.scrollSensitivity = 26f;
        desplazamiento.verticalScrollbar = barra;
        desplazamiento.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
    }

    /// <summary>
    /// Busca y enlaza de forma automática las referencias perdidas en el Inspector para evitar excepciones de ejecución.
    /// </summary>
    public void AutoCurarReferencias()
    {
        // Recuperar la referencia al reporte de texto.
        if (textResultados == null)
        {
            GameObject contentGo = GameObject.Find("Content");
            if (contentGo != null)
            {
                textResultados = contentGo.GetComponentInChildren<TMP_Text>();
            }

            if (textResultados == null)
            {
                GameObject resultadosGo = GameObject.Find("Resultados");
                if (resultadosGo != null)
                {
                    textResultados = resultadosGo.GetComponentInChildren<TMP_Text>();
                }
            }

            if (textResultados == null)
            {
                // Buscar cualquier texto en la escena que esté bajo un objeto relacionado con "Resultados"
                var todosLosTextos = FindObjectsByType<TMP_Text>();
                foreach (var txt in todosLosTextos)
                {
                    if (txt.transform.parent != null && 
                        (txt.transform.parent.name.Contains("Content") || txt.transform.parent.name.Contains("Resultados") || txt.name.Contains("Resultados")))
                    {
                        textResultados = txt;
                        break;
                    }
                }
            }
        }

        // 3. Curar Inputs de texto opcionales
        if (inputArchivoBase == null || inputArchivoComparar == null)
        {
            var inputs = FindObjectsByType<TMP_InputField>();
            if (inputs != null && inputs.Length > 0)
            {
                List<TMP_InputField> listaInputs = new List<TMP_InputField>(inputs);
                // Buscar asignaciones por nombre de parent o GameObject
                foreach (var input in listaInputs)
                {
                    string parentName = input.transform.parent != null ? input.transform.parent.name.ToLower() : "";
                    string inputName = input.name.ToLower();
                    
                    if (inputName.Contains("base") || parentName.Contains("base") || inputName.Contains("referencia") || parentName.Contains("referencia"))
                    {
                        if (inputArchivoBase == null) inputArchivoBase = input;
                    }
                    else if (inputName.Contains("comparar") || parentName.Contains("comparar") || inputName.Contains("evaluado") || parentName.Contains("evaluado"))
                    {
                        if (inputArchivoComparar == null) inputArchivoComparar = input;
                    }
                }

                // Fallback por orden si no se encontraron por nombre
                if (inputArchivoBase == null && listaInputs.Count >= 1) inputArchivoBase = listaInputs[0];
                if (inputArchivoComparar == null && listaInputs.Count >= 2) inputArchivoComparar = listaInputs[1];
            }
        }
    }

    /// <summary>
    /// Abre un diálogo nativo de Windows para seleccionar el Archivo Base CSV.
    /// Vinculado directamente con el OnClick del botón 'Archivo base csv'.
    /// </summary>
    public void SeleccionarArchivoBaseUI()
    {
        ElegirArchivo(true);
    }

    /// <summary>
    /// Abre un diálogo nativo de Windows para seleccionar el Archivo a Comparar CSV.
    /// Vinculado directamente con el OnClick del botón 'Archivo a comparar csv'.
    /// </summary>
    public void SeleccionarArchivoCompararUI()
    {
        ElegirArchivo(false);
    }

    private void ElegirArchivo(bool referencia)
    {
        if (saliendo || trabajo != null || !isActiveAndEnabled) return;
        try
        {
            string path = OpenFileDialogWin32(referencia ? "Seleccionar CSV de referencia" : "Seleccionar CSV evaluado",
                rutaRegistrosMoCap);
            if (string.IsNullOrEmpty(path)) return; // Cancelar el selector conserva el valor y el diagnóstico de la fila.
            var campo = referencia ? inputArchivoBase : inputArchivoComparar;
            if (campo != null) campo.SetTextWithoutNotify(path);
            else if (referencia) archivoBase = path;
            else archivoComparar = path;
            CambiarSeleccion(referencia, OrigenCsv.Selector);
            (referencia ? elegirBase : elegirEvaluado)?.Select();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[COMPARADOR] Selector de archivos: {e}");
            var fila = referencia ? filaBase : filaEvaluada;
            if (fila != null) fila.Error.text = "No se pudo abrir el selector. Escribe la ruta o vuelve a intentarlo.";
        }
    }

    private static string ArchivoSolicitado(TMP_InputField input, string valor, string confirmada)
    {
        // Una edición activa es un borrador hasta perder el foco o pulsar Enter.
        string entrada = (input == null ? valor : input.isFocused ? confirmada : input.text)?.Trim();
        if (string.IsNullOrEmpty(entrada)) return "";
        return entrada.EndsWith(".csv", System.StringComparison.OrdinalIgnoreCase) ? entrada : entrada + ".csv";
    }

    /// <summary>
    /// Invoca la comparación de las dos sesiones desde el botón "Iniciar".
    /// </summary>
    public void EjecutarComparacion()
    {
        if (saliendo || trabajo != null || !isActiveAndEnabled || (seleccion != null && !seleccion.activeInHierarchy)) return;
        if (ultimoTrabajo != null && !ultimoTrabajo.Tarea.IsCompleted)
        {
            MostrarSeleccion("El análisis anterior se está cerrando. Vuelve a intentar en un momento.");
            return;
        }
        AutoCurarReferencias();
        if (textResultados == null)
        {
            UnityEngine.Debug.LogError("[COMPARADOR] Falta la referencia a textResultados (Text Area) en el script.");
            return;
        }

        inputArchivoBase?.DeactivateInputField(true);
        inputArchivoComparar?.DeactivateInputField(true);
        ActualizarSeleccion();
        MarcarFilas();
        string refNombre = archivoBase;
        string evalNombre = archivoComparar;
        if (refNombre.Length == 0 || evalNombre.Length == 0)
        {
            string faltante = refNombre.Length == 0 && evalNombre.Length == 0 ? "los CSV de referencia y evaluado"
                : refNombre.Length == 0 ? "un CSV de referencia" : "un CSV evaluado";
            MostrarSeleccion($"Selecciona {faltante} para iniciar la comparación.", true);
            MarcarFilas(refNombre.Length == 0 ? "Selecciona un CSV." : null,
                evalNombre.Length == 0 ? "Selecciona un CSV." : null);
            return;
        }

        var perfil = perfilEjercicio;
        bool referenciaDelPerfil = EsReferenciaDelPerfil(refNombre);
        string tipo = EsReferenciaSintetica(refNombre) ? AvisoDemostracion
            : referenciaDelPerfil ? "Referencia del perfil" : DescribirOrigen(origenBase);
        byte[] csv = referenciaDelPerfil ? perfil.referenciaCsv.bytes : null;
        byte[] csvEvaluado = origenEvaluado == OrigenCsv.Demostracion ? evaluadoDemo.bytes : null;
        string temporales = Path.Combine(Application.temporaryCachePath, "MoCap");
        string definicionRepeticiones = perfil == null ? "{}" : perfil.SerializarRepeticiones();
        procedencia = new ProcedenciaComparacion(refNombre, evalNombre, tipo, DescribirOrigen(origenEvaluado), referenciaDelPerfil,
            perfil?.Nombre, perfil?.articulacionesDestacadas, definicionRepeticiones == "{}" ? null : perfil.name);
        ultimoTrabajo = trabajo = new TrabajoComparacion(refNombre, evalNombre, csv, rutaRegistrosMoCap,
            temporales, rutaCodigosPython, Debug.LogWarning, csvEvaluado, definicionRepeticiones);
        ActualizarAccion(true);
        MostrarSeleccion("Puedes cancelar el análisis o volver al inicio.");
        iniciar?.Select();
    }

    public void ActivarAccionComparacion()
    {
        if (saliendo) return;
        if (trabajo == null) EjecutarComparacion();
        else InvalidarAnalisis();
    }

    public void IrAlMenuPrincipal()
    {
        if (saliendo) return;
        // LoadScene puede descargar Comparación después del próximo Update.
        saliendo = true;
        trabajo?.Cancelar();
        gestorMenu.IrAlMenuPrincipal();
    }

    private void OnEnable()
    {
        if (trabajo != null) ActualizarAccion(true);
    }

    private void OnDisable()
    {
        trabajo?.Cancelar();
    }

    private void InvalidarAnalisis()
    {
        if (trabajo == null || trabajo.Cancelado) return;
        trabajo.Cancelar();
        bool teniaFoco = iniciar != null && EventSystem.current?.currentSelectedGameObject == iniciar.gameObject;
        ActualizarAccion(true);
        if (teniaFoco) volver?.Select();
    }

    private void ActualizarAccion(bool ocupado)
    {
        bool cerrando = ocupado && trabajo.Cancelado;
        if (estadoAccion != null)
        {
            estadoAccion.text = !ocupado ? metodo : cerrando ? "Cancelando análisis…" : "Analizando las sesiones…";
            estadoAccion.color = ocupado ? Texto : Secundario;
        }
        string accion = ocupado ? "Cancelar análisis" : "Iniciar comparación";
        if (etiquetaAccion != null) etiquetaAccion.text = accion;
        if (iniciar != null)
        {
            iniciar.gameObject.name = accion;
            iniciar.interactable = !cerrando;
            iniciar.navigation = ocupado && volver != null
                ? new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = volver }
                : navegacionIniciar;
        }
        if (volver != null)
            volver.navigation = ocupado && !cerrando && iniciar != null
                ? new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = iniciar }
                : navegacionVolver;
        if (inputArchivoBase != null) inputArchivoBase.interactable = !ocupado;
        if (inputArchivoComparar != null) inputArchivoComparar.interactable = !ocupado;
        if (elegirBase != null) elegirBase.interactable = !ocupado;
        if (elegirEvaluado != null) elegirEvaluado.interactable = !ocupado;
    }

    private void MarcarFilas(string referencia = null, string evaluado = null)
    {
        if (filaBase != null) filaBase.Error.text = referencia ?? "";
        if (filaEvaluada != null) filaEvaluada.Error.text = evaluado ?? "";
        if (referencia != null) inputArchivoBase?.Select();
        else if (evaluado != null) inputArchivoComparar?.Select();
    }

    private void Update()
    {
        var anterior = trabajo;
        if (anterior == null || !anterior.Tarea.IsCompleted) return;
        var origenAnalisis = procedencia;
        trabajo = null;
        procedencia = null;
        if (ultimoTrabajo == anterior) ultimoTrabajo = null;
        if (saliendo) return;
        ActualizarAccion(false);
        iniciar?.Select();
        if (anterior.Cancelado || origenAnalisis.Referencia != ArchivoSolicitado(inputArchivoBase, archivoBase, entradaBaseConfirmada) ||
            origenAnalisis.Evaluado != ArchivoSolicitado(inputArchivoComparar, archivoComparar, entradaEvaluadaConfirmada))
        {
            ActualizarSeleccion();
            MostrarSeleccion("Análisis cancelado. Puedes cambiar los archivos o volver a iniciar.");
            return;
        }

        ResultadoComparacion resultado;
        try
        {
            // IsCompleted arriba: solo se consume el resultado publicado, sin esperar al auxiliar.
            resultado = anterior.Tarea.GetAwaiter().GetResult();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[COMPARADOR] {e}");
            MostrarSeleccion("No se pudo preparar el análisis. Comprueba el acceso a la carpeta temporal y vuelve a intentar.", true);
            return;
        }
        if (resultado.Error != null)
        {
            MarcarFilas(resultado.ErrorReferencia, resultado.ErrorEvaluado);
            MostrarSeleccion(resultado.Error, true);
            return;
        }

        if (origenAnalisis.TipoEvaluado != AvisoEvaluadaDemo && anterior.OrigenEvaluado.HasValue)
            _ = HistorialSesiones.Actualizar(rutaRegistrosMoCap, resultado, origenAnalisis.IdPerfilCiclos,
                Debug.LogWarning, anterior.OrigenEvaluado);
        string origen = origenAnalisis.ReferenciaDelPerfil
            ? $"{origenAnalisis.Perfil} · {origenAnalisis.Referencia}" : Path.GetFileName(resultado.RutaReferencia);
        string detalleOrigen = $"{origenAnalisis.TipoReferencia}\n{origen}\n\nSesión evaluada\n" +
            $"{origenAnalisis.TipoEvaluado}\n{Path.GetFileName(resultado.RutaEvaluado)}";
        string rutas = origenAnalisis.TipoEvaluado == AvisoEvaluadaDemo ? ""
            : $"\n\nRuta de la sesión evaluada\n{resultado.RutaEvaluado}";
        if (!origenAnalisis.ReferenciaDelPerfil) rutas = $"\n\nRuta de la referencia\n{resultado.RutaReferencia}" + rutas;
        resultadoAceptado = resultado;
        procedenciaAceptada = origenAnalisis;
        MostrarVista(true);
        graficoSimilitud?.Mostrar(resultado.Importancias, origenAnalisis.Articulaciones);
        MostrarResumen(resultado, origenAnalisis);
        string avisoTempo = resultado.Repeticiones == null
            ? "\n\nRepeticiones y tempo: métricas no disponibles en la salida del analizador." : "";
        string avisoMovimiento = resultado.TieneInformeMovimiento ? "" :
            "\n\nRango de movimiento y diferencia bilateral: métricas no disponibles en la salida del analizador.";
        MostrarTexto($"{resultado.Reporte}{avisoTempo}{avisoMovimiento}\n\n{detalleOrigen}{rutas}", Texto);
        cambiarArchivos?.Select();
    }

    private void MostrarResumen(ResultadoComparacion resultado, ProcedenciaComparacion origen)
    {
        if (similitudResumen == null) return;
        similitudResumen.text = resultado.SimilitudAngular is double porcentaje
            ? $"{porcentaje.ToString("0.##", CultureInfo.InvariantCulture)} %" : "No disponible";
        coberturaResumen.text = resultado.Cobertura is { } cobertura
            ? $"{cobertura.comparadas} de {cobertura.total}" : "No disponible";
        duracionBaseResumen.text = $"Referencia: {resultado.DuracionReferencia ?? "duración no disponible"}";
        duracionEvaluadaResumen.text = $"Sesión evaluada: {resultado.DuracionEvaluada ?? "duración no disponible"}";
        origenBaseResumen.text = origen.TipoReferencia;
        origenBaseResumen.color = origen.TipoReferencia == AvisoDemostracion ? Alerta : Secundario;
        origenEvaluadoResumen.text = origen.TipoEvaluado;
        origenEvaluadoResumen.color = origen.TipoEvaluado == AvisoEvaluadaDemo ? Alerta : Secundario;
    }

    #region DIÁLOGO DE SELECCIÓN DE ARCHIVOS NATIVO (WIN32 P/INVOKE / EDITOR WINDOW)

    /// <summary>
    /// Abre el diálogo nativo de Windows (Open File Dialog).
    /// Emplea el método nativo de Unity en el Editor para evitar conflictos de hilos de búsqueda,
    /// y compila de forma transparente con P/Invoke de Windows en Builds Standalone compiladas (.exe).
    /// </summary>
    private string OpenFileDialogWin32(string titulo, string carpetaInicial)
    {
#if UNITY_EDITOR
        // En el Editor de Unity, la API de EditorUtility es 100% estable, no altera el directorio actual del proceso
        // y previene las excepciones del indexador de búsquedas en segundo plano.
        string selectedPath = UnityEditor.EditorUtility.OpenFilePanel(titulo, carpetaInicial, "csv");
        if (!string.IsNullOrEmpty(selectedPath))
        {
            return selectedPath;
        }
        return null;
#else
        // En la Build compilada Standalone (.exe), compila este bloque P/Invoke nativo de Windows.
        OpenFileName ofn = new OpenFileName();
        ofn.structSize = Marshal.SizeOf(ofn);
        
        // Filtro de archivos finalizado en dobles nulos
        ofn.filter = "Archivos CSV (*.csv)\0*.csv\0Todos los archivos (*.*)\0*.*\0";
        
        // Asignación de búfers de caracteres
        ofn.file = new string('\0', 260);
        ofn.maxFile = ofn.file.Length;
        
        ofn.fileTitle = new string('\0', 64);
        ofn.maxFileTitle = ofn.fileTitle.Length;
        
        ofn.initialDir = carpetaInicial.Replace("/", "\\");
        ofn.title = titulo;
        
        // Flags: Explorer, File Must Exist, Path Must Exist, No Change Dir (0x00000008)
        ofn.flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008;
        
        string directorioAnterior = Directory.GetCurrentDirectory();
        bool result;
        uint error;
        try
        {
            result = LocalFileBrowser.GetOpenFileName(ofn);
            error = result ? 0 : LocalFileBrowser.CommDlgExtendedError();
        }
        finally
        {
            // El diálogo de Windows puede cambiar el directorio pese a OFN_NOCHANGEDIR.
            if (Directory.GetCurrentDirectory() != directorioAnterior)
                Directory.SetCurrentDirectory(directorioAnterior);
        }

        if (result)
        {
            // Remover caracteres nulos de fin de cadena que provienen del búfer C++ de Win32
            string pathLimpio = ofn.file.Trim().Replace("\0", "");
            return pathLimpio;
        }
        
        if (error != 0) throw new IOException($"GetOpenFileName: 0x{error:X}");
        return null;
#endif
    }

    #endregion
}

#region ESTRUCTURAS P/INVOKE DE WINDOWS

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
public class OpenFileName
{
    public int structSize = 0;
    public System.IntPtr dlgOwner = System.IntPtr.Zero;
    public System.IntPtr instance = System.IntPtr.Zero;
    public string filter = null;
    public string customFilter = null;
    public int maxCustFilter = 0;
    public int filterIndex = 0;
    public string file = null;
    public int maxFile = 0;
    public string fileTitle = null;
    public int maxFileTitle = 0;
    public string initialDir = null;
    public string title = null;
    public int flags = 0;
    public short fileOffset = 0;
    public short fileExtension = 0;
    public string defExt = null;
    public System.IntPtr custData = System.IntPtr.Zero;
    public System.IntPtr hook = System.IntPtr.Zero;
    public string templateName = null;
    public System.IntPtr reservedPtr = System.IntPtr.Zero;
    public int reservedInt = 0;
    public int flagsEx = 0;
}

public class LocalFileBrowser
{
    [DllImport("comdlg32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    public static extern bool GetOpenFileName([In, Out] OpenFileName ofn);

    [DllImport("comdlg32.dll")]
    public static extern uint CommDlgExtendedError();
}

#endregion
