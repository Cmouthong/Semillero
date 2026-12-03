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
/// Ejecuta de forma silenciosa el script de Machine Learning (Random Forest) en Python,
/// muestra los resultados y los porcentajes de similitud en el Canvas.
/// </summary>
public class ComparadorSesionesMoCap : MonoBehaviour
{
    [Header("Referencias de UI (Canvas Unity)")]
    [Tooltip("El componente de texto (TextMeshPro) en el panel izquierdo para mostrar el reporte de similitud")]
    public TMP_Text textResultados;
    [SerializeField] private RectTransform panelReporte;

    [Header("Referencias de Inputs Opcionales")]
    [Tooltip("Campo de texto opcional para ingresar dinámicamente el nombre del archivo base (ej. Sesion_Referencia.csv)")]
    public TMP_InputField inputArchivoBase;

    [Tooltip("Campo de texto opcional para ingresar dinámicamente el nombre del archivo a comparar (ej. Sesion_Evaluado.csv)")]
    public TMP_InputField inputArchivoComparar;

    [SerializeField] private GraficoSimilitudMoCap graficoSimilitud;

    [Header("Configuración de Rutas y Archivos (Por Defecto)")]
    [Tooltip("Nombre de la sesión base/referencia (ubicada en Registros_MoCap)")]
    public string archivoBase = "Sesion_Referencia.csv";

    [Tooltip("Nombre de la sesión a evaluar (ubicada en Registros_MoCap)")]
    public string archivoComparar = "Sesion_Evaluado.csv";

    // Rutas dinámicas y portables
    private string rutaPythonScript;
    private string rutaRegistrosMoCap;
    private string rutaCodigosPython;

    void Awake()
    {
        // Calcular rutas relativas de forma 100% dinámica para que funcione en cualquier disco y computadora
        // Application.dataPath apunta a la carpeta Assets en el editor y a la carpeta Data en el .exe compilado
        rutaRegistrosMoCap = Path.GetFullPath(Path.Combine(Application.dataPath, "../Registros_MoCap"));
        rutaCodigosPython = Path.GetFullPath(Path.Combine(Application.dataPath, "../codigos python"));
        rutaPythonScript = Path.GetFullPath(Path.Combine(rutaCodigosPython, "comparar_sesiones.py"));

        // Asegurar la existencia física de las carpetas
        if (!Directory.Exists(rutaRegistrosMoCap))
        {
            Directory.CreateDirectory(rutaRegistrosMoCap);
        }
        if (!Directory.Exists(rutaCodigosPython))
        {
            Directory.CreateDirectory(rutaCodigosPython);
        }

        GarantizarExistenciaArchivosIA();
    }

    /// <summary>
    /// Busca y copia automáticamente los ejecutable/scripts de IA a Registros_MoCap si no existen en la Build.
    /// Esto permite que el ejecutable funcione en cualquier PC sin requerir instalación de Python.
    /// </summary>
    private void GarantizarExistenciaArchivosIA()
    {
        string targetExe = Path.Combine(rutaCodigosPython, "comparar_sesiones.exe");
        string targetPy = Path.Combine(rutaCodigosPython, "comparar_sesiones.py");

        if (!File.Exists(targetExe))
        {
            // Lista de rutas de origen potenciales en caso de ejecución en Build compilada o Editor
            string[] posiblesOrigenesExe = new string[]
            {
                Path.GetFullPath(Path.Combine(Application.dataPath, "codigos python/comparar_sesiones.exe")),
                Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tesis/codigos python/comparar_sesiones.exe")),
                Path.GetFullPath(Path.Combine(Application.streamingAssetsPath, "comparar_sesiones.exe")),
                @"D:\Creacion de juegos\Tesis\codigos python\comparar_sesiones.exe"
            };

            foreach (var rutaOrigen in posiblesOrigenesExe)
            {
                if (File.Exists(rutaOrigen))
                {
                    try
                    {
                        File.Copy(rutaOrigen, targetExe, true);
                        UnityEngine.Debug.Log($"<color=green>[IA STANDALONE]</color> Se copió comparar_sesiones.exe a {targetExe}");
                        break;
                    }
                    catch (System.Exception e)
                    {
                        UnityEngine.Debug.LogWarning($"[IA STANDALONE] No se pudo copiar comparar_sesiones.exe: {e.Message}");
                    }
                }
            }
        }

        if (!File.Exists(targetPy))
        {
            string[] posiblesOrigenesPy = new string[]
            {
                Path.GetFullPath(Path.Combine(Application.dataPath, "codigos python/comparar_sesiones.py")),
                Path.GetFullPath(Path.Combine(Application.dataPath, "../../Tesis/codigos python/comparar_sesiones.py")),
                Path.GetFullPath(Path.Combine(Application.streamingAssetsPath, "comparar_sesiones.py")),
                @"D:\Creacion de juegos\Tesis\codigos python\comparar_sesiones.py"
            };

            foreach (var rutaOrigen in posiblesOrigenesPy)
            {
                if (File.Exists(rutaOrigen))
                {
                    try
                    {
                        File.Copy(rutaOrigen, targetPy, true);
                        UnityEngine.Debug.Log($"<color=green>[IA SCRIPT]</color> Se copió comparar_sesiones.py a {targetPy}");
                        break;
                    }
                    catch (System.Exception e)
                    {
                        UnityEngine.Debug.LogWarning($"[IA SCRIPT] No se pudo copiar comparar_sesiones.py: {e.Message}");
                    }
                }
            }
        }
    }

    void Start()
    {
        if (textResultados == null && panelReporte != null)
            CrearReporte();

        AutoCurarReferencias();
    }

    private void CrearReporte()
    {
        var fondo = panelReporte.gameObject.AddComponent<Image>();
        fondo.color = new Color32(34, 34, 34, 255);
        panelReporte.gameObject.AddComponent<RectMask2D>();

        var contenido = new GameObject("Texto del reporte", typeof(RectTransform), typeof(TextMeshProUGUI),
            typeof(ContentSizeFitter));
        contenido.layer = panelReporte.gameObject.layer;
        var rect = (RectTransform)contenido.transform;
        rect.SetParent(panelReporte, false);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(-32f, 0f);
        rect.anchoredPosition = new Vector2(0f, -16f);
        contenido.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        textResultados = contenido.GetComponent<TMP_Text>();
        textResultados.fontSize = 24f;
        textResultados.margin = new Vector4(0f, 0f, 0f, 24f);
        textResultados.text = "Resultados de la comparación";
        textResultados.raycastTarget = false;

        var desplazamiento = panelReporte.gameObject.AddComponent<ScrollRect>();
        desplazamiento.viewport = panelReporte;
        desplazamiento.content = rect;
        desplazamiento.horizontal = false;
        desplazamiento.movementType = ScrollRect.MovementType.Clamped;
        desplazamiento.scrollSensitivity = 32f;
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
        if (!string.IsNullOrEmpty(path))
        {
            string nombreArchivo = Path.GetFileName(path);
            
            // Si el archivo seleccionado está fuera de la carpeta Registros_MoCap, se copia allí de forma segura
            string destino = Path.Combine(rutaRegistrosMoCap, nombreArchivo);
            if (Path.GetFullPath(path) != Path.GetFullPath(destino))
            {
                try { File.Copy(path, destino, true); } catch (System.Exception e) { UnityEngine.Debug.LogWarning($"No se pudo copiar el archivo: {e.Message}"); }
            }

            if (inputArchivoBase != null)
            {
                inputArchivoBase.text = nombreArchivo;
            }
            else
            {
                archivoBase = nombreArchivo;
                UnityEngine.Debug.Log($"Archivo Base configurado como: {nombreArchivo}");
            }
        }
    }

    /// <summary>
    /// Abre un diálogo nativo de Windows para seleccionar el Archivo a Comparar CSV.
    /// Vinculado directamente con el OnClick del botón 'Archivo a comparar csv'.
    /// </summary>
    public void SeleccionarArchivoCompararUI()
    {
        string path = OpenFileDialogWin32("Seleccionar Archivo a Comparar CSV (Evaluado)", rutaRegistrosMoCap);
        if (!string.IsNullOrEmpty(path))
        {
            string nombreArchivo = Path.GetFileName(path);
            
            // Si el archivo seleccionado está fuera de la carpeta Registros_MoCap, se copia allí de forma segura
            string destino = Path.Combine(rutaRegistrosMoCap, nombreArchivo);
            if (Path.GetFullPath(path) != Path.GetFullPath(destino))
            {
                try { File.Copy(path, destino, true); } catch (System.Exception e) { UnityEngine.Debug.LogWarning($"No se pudo copiar el archivo: {e.Message}"); }
            }

            if (inputArchivoComparar != null)
            {
                inputArchivoComparar.text = nombreArchivo;
            }
            else
            {
                archivoComparar = nombreArchivo;
                UnityEngine.Debug.Log($"Archivo a Comparar configurado como: {nombreArchivo}");
            }
        }
    }

    /// <summary>
    /// Invoca el análisis biomecánico con IA. Método asociado al botón "Iniciar" en tu Canvas.
    /// </summary>
    public void EjecutarComparacionConIA()
    {
        // Forzar autocuración antes de validar por si se perdieron las referencias en el Inspector
        AutoCurarReferencias();

        if (textResultados == null)
        {
            UnityEngine.Debug.LogError("[COMPARADOR] Falta la referencia a textResultados (Text Area) en el script.");
            return;
        }

        // Limpiar interfaz antes del análisis
        textResultados.text = "Iniciando analisis cinematico adversarial con Random Forest (IA)... Por favor espera.";

        graficoSimilitud?.Mostrar(null);

        // Iniciar corrutina para evitar congelar el hilo principal de Unity mientras corre Python
        StartCoroutine(ProcesarAnalisisAdversarial());
    }

    private IEnumerator ProcesarAnalisisAdversarial()
    {
        // Determinar dinámicamente los nombres de archivos a comparar
        string refNombre = archivoBase;
        string evalNombre = archivoComparar;

        if (inputArchivoBase != null && !string.IsNullOrEmpty(inputArchivoBase.text))
        {
            refNombre = inputArchivoBase.text.Trim();
            if (!refNombre.ToLower().EndsWith(".csv")) refNombre += ".csv";
        }

        if (inputArchivoComparar != null && !string.IsNullOrEmpty(inputArchivoComparar.text))
        {
            evalNombre = inputArchivoComparar.text.Trim();
            if (!evalNombre.ToLower().EndsWith(".csv")) evalNombre += ".csv";
        }

        // 1. Validar que existan los archivos en disco antes de procesar
        string pathRef = Path.Combine(rutaRegistrosMoCap, refNombre);
        string pathEval = Path.Combine(rutaRegistrosMoCap, evalNombre);

        if (!File.Exists(pathRef) || !File.Exists(pathEval))
        {
            textResultados.text = $"<color=red><b>Error de Archivos:</b></color>\nNo se encontraron los archivos CSV en la carpeta Registros_MoCap.\n" +
                                 $"* Asegurate de que existan:\n  - <b>{refNombre}</b>\n  - <b>{evalNombre}</b>";
            yield break;
        }

        string salidaProceso = "";
        string erroresProceso = "";
        bool procesoExitoso = false;

        // 2. Ejecutar el análisis en un subproceso de fondo de forma completamente silenciosa
        yield return null; // Pausa un frame para refrescar la UI de espera

        string pathExe = Path.GetFullPath(Path.Combine(rutaCodigosPython, "comparar_sesiones.exe"));
        bool usarExe = File.Exists(pathExe);
        bool usarPy = File.Exists(rutaPythonScript);

        if (!usarExe && !usarPy)
        {
            textResultados.text = $"<color=red><b>Falta el Motor de IA:</b></color>\n" +
                                 $"No se encontró el archivo ejecutable autónomo <b>comparar_sesiones.exe</b> ni el script <b>comparar_sesiones.py</b> en la carpeta 'codigos python'.\n\n" +
                                 $"<b>Solución:</b> Copia el archivo 'comparar_sesiones.exe' dentro de la carpeta 'codigos python' del proyecto ejecutable. No es necesario instalar Python.";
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
                startInfo.Arguments = $"\"{refNombre}\" \"{evalNombre}\"";
            }
            else
            {
                // Si no existe el exe pero existe el .py, usamos python.exe
                startInfo.FileName = "python.exe";
                startInfo.Arguments = $"\"{rutaPythonScript}\" \"{refNombre}\" \"{evalNombre}\"";
                
                // Indicar a Python que codifique toda su salida en UTF-8 nativo
                startInfo.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
            }

            // FORZAR CODIFICACIÓN UTF-8: Garantiza que los acentos y la eñe (á, é, í, ó, ú, ñ) se lean perfectamente
            startInfo.StandardOutputEncoding = System.Text.Encoding.UTF8;
            startInfo.StandardErrorEncoding = System.Text.Encoding.UTF8;

            using (Process process = Process.Start(startInfo))
            {
                // Leer las salidas del proceso de forma asíncrona
                salidaProceso = process.StandardOutput.ReadToEnd();
                erroresProceso = process.StandardError.ReadToEnd();
                process.WaitForExit();
                procesoExitoso = (process.ExitCode == 0);
            }
        }
        catch (System.Exception e)
        {
            if (usarExe)
            {
                textResultados.text = $"<color=red><b>Error del Subproceso IA:</b></color>\nNo se pudo ejecutar el archivo de comparación compilado (comparar_sesiones.exe).\n" +
                                     $"Detalle: {e.Message}\n\n" +
                                     $"Asegúrate de que el archivo existe en la carpeta 'codigos python' y que no esté bloqueado por tu antivirus.";
            }
            else
            {
                textResultados.text = $"<color=red><b>Error del Subproceso:</b></color>\nNo se pudo ejecutar el intérprete de Python.\n" +
                                     $"Detalle: {e.Message}\n\n" +
                                     $"Asegúrate de tener Python instalado y añadido al PATH de variables de entorno de Windows.";
            }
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
                if (l.Trim().StartsWith(jsonLineaIdentificador))
                {
                    datosJsonString = l.Trim().Substring(jsonLineaIdentificador.Length).Trim();
                }
                else
                {
                    textoReporteFinal.AppendLine(l);
                }
            }

            // Al forzar UTF-8, los caracteres llegan perfectos nativamente. 
            // Hacemos una limpieza de saltos de línea para que luzca limpio en TMPro.
            string reporteLimpio = textoReporteFinal.ToString().Trim();
            textResultados.text = reporteLimpio;

            // 4. Decodificar el JSON de importancias
            if (!string.IsNullOrEmpty(datosJsonString))
            {
                graficoSimilitud?.Mostrar(ParsearImportanciasJson(datosJsonString));
            }
        }
        else
        {
            textResultados.text = $"<color=red><b>Fallo en el Análisis de IA:</b></color>\n" +
                                 $"El script de Python arrojó un error durante la ejecución.\n\n" +
                                 $"<b>Detalle de errores:</b>\n{erroresProceso}";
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
