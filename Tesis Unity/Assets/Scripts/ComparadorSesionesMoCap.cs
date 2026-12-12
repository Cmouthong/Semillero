using UnityEngine;
using TMPro;
using System.IO;
using System;
using System.Collections.Generic;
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
    private ScrollRect desplazamiento;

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
    private TMP_Text etiquetaAccion;
    private string metodo;
    private Navigation navegacionIniciar;
    private Navigation navegacionVolver;
    private TrabajoComparacion trabajo;
    private ProcedenciaComparacion procedencia;
    private bool saliendo;
    // También reserva el turno mientras se cierra una ejecución de la escena anterior.
    private static TrabajoComparacion ultimoTrabajo;

    private sealed class ProcedenciaComparacion
    {
        public readonly string Referencia, Evaluado, TipoReferencia, Perfil;
        public readonly bool ReferenciaDelPerfil;
        public readonly string[] Articulaciones;

        public ProcedenciaComparacion(string referencia, string evaluado, string tipo, bool referenciaDelPerfil,
            string perfil, string[] articulaciones)
        {
            Referencia = referencia;
            Evaluado = evaluado;
            TipoReferencia = tipo;
            ReferenciaDelPerfil = referenciaDelPerfil;
            Perfil = perfil;
            Articulaciones = articulaciones == null ? null : (string[])articulaciones.Clone();
        }
    }

    public void ConfigurarEjercicio(PerfilEjercicio perfil, string rutaSesion = null)
    {
        InvalidarAnalisis();
        perfilEjercicio = perfil;
        rutaSesionCapturada = rutaSesion;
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
        if (etiquetaBase != null) etiquetaBase.richText = true;
        if (etiquetaEvaluado != null) etiquetaEvaluado.richText = true;
        if (iniciar != null) navegacionIniciar = iniciar.navigation;
        if (volver != null) navegacionVolver = volver.navigation;
        if (rutaSesionCapturada != null)
        {
            archivoComparar = rutaSesionCapturada;
            inputArchivoComparar?.SetTextWithoutNotify(archivoComparar);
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
        }

        if (inputArchivoBase != null) inputArchivoBase.onValueChanged.AddListener(_ => ActualizarSeleccion());
        if (inputArchivoComparar != null) inputArchivoComparar.onValueChanged.AddListener(_ => ActualizarSeleccion());
        ActualizarSeleccion();
        if (aviso != null && textResultados != null) MostrarSeleccion(aviso, true);
        else if (rutaSesionCapturada != null && perfilEjercicio == null)
            MostrarSeleccion("Selecciona un CSV de referencia.", true);
    }

    private bool EsReferenciaDelPerfil(string nombre) =>
        perfilEjercicio?.referenciaCsv != null && nombre == perfilEjercicio.referenciaCsv.name + ".csv";

    private bool EsReferenciaSintetica(string nombre) =>
        EsReferenciaDelPerfil(nombre) && perfilEjercicio.referenciaSintetica;

    private void ActualizarSeleccion()
    {
        string referencia = ArchivoSolicitado(inputArchivoBase, archivoBase);
        string evaluado = ArchivoSolicitado(inputArchivoComparar, archivoComparar);
        if (referencia != archivoBase || evaluado != archivoComparar) InvalidarAnalisis();
        archivoBase = referencia;
        archivoComparar = evaluado;
        if (trabajo != null) return;
        MarcarFilas();
        graficoSimilitud?.Mostrar(null);
        MostrarSeleccion();
    }

    private void MostrarSeleccion(string mensaje = "Revisa o cambia los archivos antes de iniciar.", bool alerta = false)
    {
        if (textResultados == null) return;

        bool sintetica = EsReferenciaSintetica(archivoBase);
        if (avisoSintetico != null) avisoSintetico.SetActive(sintetica);

        if (!string.IsNullOrEmpty(rutaSesionCapturada) && archivoComparar == rutaSesionCapturada)
        {
            mensaje += $"\n\nSesión de captura · {perfilEjercicio?.Nombre ?? "Configuración manual"}\n" +
                $"CSV de origen: {Path.GetFileName(archivoComparar)}";
        }
        if (sintetica)
        {
            mensaje += $"\n\n«{perfilEjercicio.Nombre}» usa un CSV sintético de demostración. " +
                "Puedes seleccionar una grabación propia como referencia.";
        }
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
        if (resultados != null) resultados.SetActive(verResultados);
        if (seleccion != null) seleccion.SetActive(!verResultados);
        if (titulo != null) titulo.text = verResultados ? "Resultados" : "Comparar sesiones";
        if (desplazamiento != null)
            desplazamiento.transform.SetParent(verResultados ? panelReporte : panelEstado, false);
    }

    private void MostrarTexto(string mensaje, Color color)
    {
        textResultados.text = mensaje;
        textResultados.color = color;
        if (desplazamiento == null) return;

        desplazamiento.StopMovement();
        LayoutRebuilder.ForceRebuildLayoutImmediate(desplazamiento.content);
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

    private void CrearReporte()
    {
        var contenedor = CrearRect("Desplazamiento del reporte", panelEstado, typeof(ScrollRect));
        var ventana = CrearRect("Ventana del reporte", contenedor, typeof(Image), typeof(RectMask2D));
        ventana.offsetMax = new Vector2(-20f, 0f);
        ventana.GetComponent<Image>().color = Color.clear;

        var rect = CrearRect("Texto del reporte", ventana, typeof(TextMeshProUGUI), typeof(ContentSizeFitter));
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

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
        desplazamiento.content = rect;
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
            ActualizarSeleccion();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[COMPARADOR] Selector de archivos: {e}");
            MostrarSeleccion("No se pudo abrir el selector. Escribe la ruta del CSV o vuelve a intentarlo.", true);
        }
    }

    private static string ArchivoSolicitado(TMP_InputField input, string valor)
    {
        // Un campo presente es la fuente de verdad, incluso cuando está vacío.
        string entrada = (input != null ? input.text : valor)?.Trim();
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

        ActualizarSeleccion();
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
        string tipo = EsReferenciaSintetica(refNombre) ? "Referencia sintética de demostración"
            : referenciaDelPerfil ? "Referencia del perfil" : "Referencia seleccionada";
        byte[] csv = referenciaDelPerfil ? perfil.referenciaCsv.bytes : null;
        procedencia = new ProcedenciaComparacion(refNombre, evalNombre, tipo, referenciaDelPerfil,
            perfil?.Nombre, perfil?.articulacionesDestacadas);
        string temporales = Path.Combine(Application.temporaryCachePath, "MoCap");
        ultimoTrabajo = trabajo = new TrabajoComparacion(refNombre, evalNombre, csv, rutaRegistrosMoCap,
            temporales, rutaCodigosPython, Debug.LogWarning);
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
        if (etiquetaBase != null)
            etiquetaBase.text = "Referencia" + (referencia == null ? "" : $"  <color=#FF8A78>{referencia}</color>");
        if (etiquetaEvaluado != null)
            etiquetaEvaluado.text = "Sesión evaluada" + (evaluado == null ? "" : $"  <color=#FF8A78>{evaluado}</color>");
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
        if (anterior.Cancelado || origenAnalisis.Referencia != ArchivoSolicitado(inputArchivoBase, archivoBase) ||
            origenAnalisis.Evaluado != ArchivoSolicitado(inputArchivoComparar, archivoComparar))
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

        string origen = origenAnalisis.ReferenciaDelPerfil
            ? $"{origenAnalisis.Perfil} · {origenAnalisis.Referencia}" : Path.GetFileName(resultado.RutaReferencia);
        string detalleOrigen = $"{origenAnalisis.TipoReferencia}\n{origen}\n\nSesión evaluada\n{Path.GetFileName(resultado.RutaEvaluado)}";
        string contenido = resultado.Reporte;
        int finResumen = contenido.IndexOf(Environment.NewLine + Environment.NewLine, StringComparison.Ordinal);
        // Mantener el contexto del porcentaje arriba del visor. Los auxiliares
        // anteriores no publican el bloque inicial y conservan su orden.
        contenido = finResumen >= 0 && contenido.StartsWith("Similitud angular (DTW):", StringComparison.Ordinal)
            ? contenido.Insert(finResumen, $"\n\n{detalleOrigen}")
            : $"{detalleOrigen}\n\n{contenido}";
        string rutas = $"Ruta de la sesión evaluada\n{resultado.RutaEvaluado}";
        if (!origenAnalisis.ReferenciaDelPerfil) rutas = $"Ruta de la referencia\n{resultado.RutaReferencia}\n\n" + rutas;
        MostrarVista(true);
        MostrarTexto($"{contenido}\n\n{rutas}", Texto);
        graficoSimilitud?.Mostrar(resultado.Importancias, origenAnalisis.Articulaciones);
        cambiarArchivos?.Select();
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
