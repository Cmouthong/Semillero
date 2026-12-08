using UnityEngine;
using TMPro;
using System.IO;
using System.Diagnostics;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine.UI;

/// <summary>
/// Script de Unity para la escena de Comparación cinemática.
/// Ejecuta el analizador DTW,
/// muestra los resultados y los porcentajes de similitud en el Canvas.
/// </summary>
public class ComparadorSesionesMoCap : MonoBehaviour
{
    public const string NombreEjecutable = "analizador_mocap_dtw.exe";
    public const string NombreScript = "comparar_sesiones.py";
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
    private string rutaPythonScript;
    private string rutaRegistrosMoCap;
    private string rutaCodigosPython;
    private PerfilEjercicio perfilEjercicio;
    private string rutaSesionCapturada;

    public void ConfigurarEjercicio(PerfilEjercicio perfil, string rutaSesion = null)
    {
        perfilEjercicio = perfil;
        rutaSesionCapturada = rutaSesion;
    }

    void Awake()
    {
        // Calcular rutas relativas de forma 100% dinámica para que funcione en cualquier disco y computadora
        // Application.dataPath apunta a la carpeta Assets en el editor y a la carpeta Data en el .exe compilado
        rutaRegistrosMoCap = Path.GetFullPath(Path.Combine(Application.dataPath, "../Registros_MoCap"));
        rutaCodigosPython = Path.GetFullPath(Path.Combine(Application.dataPath, "../codigos python"));
        rutaPythonScript = Path.Combine(rutaCodigosPython, NombreScript);

        // Asegurar la existencia física de las carpetas
        if (!Directory.Exists(rutaRegistrosMoCap))
        {
            Directory.CreateDirectory(rutaRegistrosMoCap);
        }
    }

    void Start()
    {
        if (textResultados == null && panelEstado != null)
            CrearReporte();

        AutoCurarReferencias();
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
        archivoBase = ArchivoSolicitado(inputArchivoBase, archivoBase);
        archivoComparar = ArchivoSolicitado(inputArchivoComparar, archivoComparar);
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
            mensaje = $"Sesión de captura · {perfilEjercicio?.Nombre ?? "Configuración manual"}\n" +
                $"CSV de origen: {Path.GetFileName(archivoComparar)}\n\n" + mensaje;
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
        string path = OpenFileDialogWin32("Seleccionar Archivo Base CSV (Referencia)", rutaRegistrosMoCap);
        if (string.IsNullOrEmpty(path)) return;
        archivoBase = path;
        inputArchivoBase?.SetTextWithoutNotify(path);
        ActualizarSeleccion();
    }

    /// <summary>
    /// Abre un diálogo nativo de Windows para seleccionar el Archivo a Comparar CSV.
    /// Vinculado directamente con el OnClick del botón 'Archivo a comparar csv'.
    /// </summary>
    public void SeleccionarArchivoCompararUI()
    {
        string path = OpenFileDialogWin32("Seleccionar Archivo a Comparar CSV (Evaluado)", rutaRegistrosMoCap);
        if (string.IsNullOrEmpty(path)) return;
        archivoComparar = path;
        inputArchivoComparar?.SetTextWithoutNotify(path);
        ActualizarSeleccion();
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
        // Forzar autocuración antes de validar por si se perdieron las referencias en el Inspector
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
            return;
        }

        MostrarTexto("Iniciando comparación cinemática (DTW)…", Secundario);
        StartCoroutine(ProcesarComparacion(refNombre, evalNombre));
    }

    private IEnumerator ProcesarComparacion(string refNombre, string evalNombre)
    {
        // 1. Validar que existan los archivos en disco antes de procesar
        string pathRef = Path.Combine(rutaRegistrosMoCap, refNombre);
        string pathEval = Path.Combine(rutaRegistrosMoCap, evalNombre);
        bool usarReferenciaDelPerfil = EsReferenciaDelPerfil(refNombre);
        if (usarReferenciaDelPerfil)
        {
            try
            {
                string carpeta = Path.Combine(Application.temporaryCachePath, "MoCap", "Referencias");
                Directory.CreateDirectory(carpeta);
                pathRef = Path.Combine(carpeta, refNombre);
                File.WriteAllBytes(pathRef, perfilEjercicio.referenciaCsv.bytes);
            }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
            {
                MostrarTexto($"No se pudo preparar el CSV de referencia «{refNombre}»:\n{e.Message}", Alerta);
                yield break;
            }
        }

        if (!File.Exists(pathRef) || !File.Exists(pathEval))
        {
            MostrarTexto($"Error de archivos. Verifica las rutas de los CSV:\n{pathRef}\n{pathEval}", Alerta);
            yield break;
        }

        string salidaProceso = "";
        string erroresProceso = "";
        bool procesoExitoso = false;

        // 2. Ejecutar el análisis en un subproceso de fondo de forma completamente silenciosa
        yield return null; // Pausa un frame para refrescar la UI de espera
        if (refNombre != archivoBase || evalNombre != archivoComparar) yield break;

        string pathExe = Path.Combine(rutaCodigosPython, NombreEjecutable);
        bool usarExe = File.Exists(pathExe);
        bool usarPy = File.Exists(rutaPythonScript);

        if (!usarExe && !usarPy)
        {
            MostrarTexto($"No se encontró {NombreEjecutable} ni {NombreScript} en la carpeta local «codigos python».", Alerta);
            yield break;
        }

        try
        {
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.UseShellExecute = false;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            startInfo.CreateNoWindow = true; // OCULTA la ventana negra del CMD / DOS

            if (usarExe)
            {
                // Si el ejecutable compilado existe, lo usamos directamente
                startInfo.FileName = pathExe;
                startInfo.Arguments = $"\"{pathRef}\" \"{pathEval}\"";
            }
            else
            {
                // Si no existe el exe pero existe el .py, usamos python.exe
                startInfo.FileName = "python.exe";
                startInfo.Arguments = $"\"{rutaPythonScript}\" \"{pathRef}\" \"{pathEval}\"";
                
                // Indicar a Python que codifique toda su salida en UTF-8 nativo
                startInfo.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            }

            // FORZAR CODIFICACIÓN UTF-8: Garantiza que los acentos y la eñe (á, é, í, ó, ú, ñ) se lean perfectamente
            startInfo.StandardOutputEncoding = System.Text.Encoding.UTF8;
            startInfo.StandardErrorEncoding = System.Text.Encoding.UTF8;

            using (Process process = Process.Start(startInfo))
            {
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                process.WaitForExit();
                salidaProceso = stdout.GetAwaiter().GetResult();
                erroresProceso = stderr.GetAwaiter().GetResult();
                procesoExitoso = (process.ExitCode == 0);
            }
        }
        catch (System.Exception e)
        {
            string ayuda = usarExe
                ? $"No se pudo ejecutar {NombreEjecutable}. Comprueba que esté disponible en «codigos python»."
                : "No se pudo ejecutar Python. Comprueba que esté instalado y disponible en el PATH.";
            MostrarTexto($"{ayuda}\n\nDetalle: {e.Message}", Alerta);
            yield break;
        }

        // 3. Evaluar y desplegar resultados en el Canvas
        if (procesoExitoso)
        {
            // Buscar y procesar la línea estructurada de JSON
            string jsonLineaIdentificador = "__JSON_DATA__:";
            string datosJsonString = "";
            string[] lineasReporte = salidaProceso.Split('\n');
            System.Text.StringBuilder textoReporteFinal = new System.Text.StringBuilder();

            foreach (var l in lineasReporte)
            {
                string linea = l.Trim();
                if (linea.StartsWith(jsonLineaIdentificador))
                {
                    datosJsonString = linea.Substring(jsonLineaIdentificador.Length).Trim();
                }
                else if (!linea.StartsWith("======") && !linea.StartsWith("------"))
                {
                    textoReporteFinal.AppendLine(linea);
                }
            }

            // Al forzar UTF-8, los caracteres llegan perfectos nativamente. 
            // Hacemos una limpieza de saltos de línea para que luzca limpio en TMPro.
            string reporteLimpio = textoReporteFinal.ToString().Trim();
            string tipoReferencia = EsReferenciaSintetica(refNombre) ? "Referencia sintética de demostración"
                : usarReferenciaDelPerfil ? "Referencia del perfil" : "Referencia seleccionada";
            string origen = usarReferenciaDelPerfil ? $"{perfilEjercicio.Nombre} · {refNombre}" : Path.GetFileName(pathRef);
            string rutas = usarReferenciaDelPerfil
                ? $"Ruta de la sesión evaluada\n{pathEval}"
                : $"Ruta de la referencia\n{pathRef}\n\nRuta de la sesión evaluada\n{pathEval}";
            MostrarVista(true);
            MostrarTexto($"{tipoReferencia}\n{origen}\n\nSesión evaluada\n{Path.GetFileName(pathEval)}\n\n{reporteLimpio}\n\n{rutas}", Texto);
            cambiarArchivos?.Select();

            // 4. Decodificar el JSON de importancias
            if (!string.IsNullOrEmpty(datosJsonString))
            {
                graficoSimilitud?.Mostrar(ParsearImportanciasJson(datosJsonString), perfilEjercicio?.articulacionesDestacadas);
            }
        }
        else
        {
            MostrarTexto($"Fallo en la comparación:\n{salidaProceso}\n{erroresProceso}", Alerta);
        }
    }

    /// <summary>
    /// Procesa el bloque JSON de importancias y genera un diccionario clave-valor.
    /// </summary>
    private Dictionary<string, float> ParsearImportanciasJson(string jsonString)
    {
        Dictionary<string, float> importanciasParseadas = new Dictionary<string, float>();
        try
        {
            string tagImportancias = "\"importancias\":";
            int idx = jsonString.IndexOf(tagImportancias);
            if (idx == -1) return importanciasParseadas;

            string subStr = jsonString.Substring(idx + tagImportancias.Length).Trim();
            int startCurly = subStr.IndexOf('{');
            int endCurly = subStr.IndexOf('}');
            if (startCurly == -1 || endCurly == -1) return importanciasParseadas;

            string impBlock = subStr.Substring(startCurly + 1, endCurly - startCurly - 1);
            string[] elementos = impBlock.Split(',');

            foreach (var elemento in elementos)
            {
                string[] par = elemento.Split(':');
                if (par.Length == 2)
                {
                    string clave = par[0].Replace("\"", "").Trim();
                    string valorStr = par[1].Trim();
                    
                    if (float.TryParse(valorStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out float valor))
                    {
                        importanciasParseadas[clave] = valor;
                    }
                    else if (float.TryParse(valorStr, out float valorLocal))
                    {
                        importanciasParseadas[clave] = valorLocal;
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            UnityEngine.Debug.LogError($"[JSON] Error al parsear el JSON de importancias: {e.Message}");
        }
        return importanciasParseadas;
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
        
        bool result = LocalFileBrowser.GetOpenFileName(ofn);
        
        // Medida de seguridad proactiva: Asegurar que el directorio de trabajo se restablezca a la raíz del proyecto
        try
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            Directory.SetCurrentDirectory(projectRoot);
        }
        catch (System.Exception) {}

        if (result)
        {
            // Remover caracteres nulos de fin de cadena que provienen del búfer C++ de Win32
            string pathLimpio = ofn.file.Trim().Replace("\0", "");
            return pathLimpio;
        }
        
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
}

#endregion
