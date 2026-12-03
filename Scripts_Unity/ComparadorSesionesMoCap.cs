using UnityEngine;
using TMPro;
using System.IO;
using System.Diagnostics;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using EasyChart.UGUI; // Namespace del Asset EasyChart
using EasyChart;


[System.Serializable]
public class BarraGraficaUI
{
    [Tooltip("El nombre exacto de la articulación en el CSV de Python (ej. Rodilla_Izq, Cadera_Der, Tobillo_Izq)")]
    public string nombreArticulacion;

    [Tooltip("El componente Image de la barra visual. Debe estar configurado como Image Type: Filled para escalar automáticamente.")]
    public UnityEngine.UI.Image imagenBarra;

    [Tooltip("El componente de texto (TextMeshPro) donde se mostrará el porcentaje de peso de desviación")]
    public TMP_Text textoPorcentaje;
}

/// <summary>
/// Script de Unity para la escena de Comparación cinemática.
/// Ejecuta de forma silenciosa el script de Machine Learning (Random Forest) en Python,
/// decodifica los datos JSON en tiempo real e implementa una gráfica de barras nativa en Unity Canvas
/// mediante EasyChart (JSON Injection) y selectores de archivos nativos de Windows en Standalone/Editor.
/// </summary>
public class ComparadorSesionesMoCap : MonoBehaviour
{
    [Header("Referencias de UI (Canvas Unity)")]
    [Tooltip("El componente de texto (TextMeshPro) en el panel izquierdo para mostrar el reporte de similitud")]
    public TMP_Text textResultados;

    [Tooltip("Botón Iniciar para inhabilitarlo durante el procesamiento y evitar ejecuciones simultáneas")]
    public UnityEngine.UI.Button botonIniciar;

    [Header("Referencias de Inputs Opcionales")]
    [Tooltip("Campo de texto opcional para ingresar dinámicamente el nombre del archivo base (ej. Sesion_Referencia.csv)")]
    public TMP_InputField inputArchivoBase;

    [Tooltip("Campo de texto opcional para ingresar dinámicamente el nombre del archivo a comparar (ej. Sesion_Evaluado.csv)")]
    public TMP_InputField inputArchivoComparar;

    [Header("Integración con EasyChart (¡NUEVO!)")]
    [Tooltip("El componente UGUIRuntimeJsonInjection del objeto EasyChart en tu Canvas")]
    public UGUIRuntimeJsonInjection chartInjection;

    [Header("Configuración de Gráfica de Barras Nativa (Fallback)")]
    [Tooltip("Lista de barras visuales manuales en tu Canvas que se escalarán con los datos cinemáticos de IA (Opcional)")]
    public List<BarraGraficaUI> barrasUI = new List<BarraGraficaUI>();

    [Header("Configuración de Rutas y Archivos (Por Defecto)")]
    [Tooltip("Nombre de la sesión base/referencia (ubicada en Registros_MoCap)")]
    public string archivoBase = "Sesion_Referencia.csv";

    [Tooltip("Nombre de la sesión a evaluar (ubicada en Registros_MoCap)")]
    public string archivoComparar = "Sesion_Evaluado.csv";

    // Rutas dinámicas y portables
    private string rutaPythonScript;
    private string rutaRegistrosMoCap;
    private string rutaCSVReferencias;
    private string rutaGraficos;
    private string rutaCodigosPython;

    void Awake()
    {
        // Calcular rutas relativas de forma 100% dinámica para que funcione en cualquier disco y computadora
        // Application.dataPath apunta a la carpeta Assets en el editor y a la carpeta Data en el .exe compilado
        rutaRegistrosMoCap = Path.GetFullPath(Path.Combine(Application.dataPath, "../Registros_MoCap"));
        rutaCSVReferencias = Path.GetFullPath(Path.Combine(rutaRegistrosMoCap, "CSV_Referencias"));
        rutaGraficos = Path.GetFullPath(Path.Combine(rutaRegistrosMoCap, "Graficos"));
        rutaCodigosPython = Path.GetFullPath(Path.Combine(Application.dataPath, "../codigos python"));
        rutaPythonScript = Path.GetFullPath(Path.Combine(rutaCodigosPython, "comparar_sesiones.py"));

        // Asegurar la existencia física de las carpetas
        if (!Directory.Exists(rutaRegistrosMoCap))
        {
            Directory.CreateDirectory(rutaRegistrosMoCap);
        }
        if (!Directory.Exists(rutaCSVReferencias))
        {
            Directory.CreateDirectory(rutaCSVReferencias);
        }
        if (!Directory.Exists(rutaGraficos))
        {
            Directory.CreateDirectory(rutaGraficos);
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
        AutoCurarReferencias();
    }

    /// <summary>
    /// Busca y enlaza de forma automática las referencias perdidas en el Inspector para evitar excepciones de ejecución.
    /// </summary>
    public void AutoCurarReferencias()
    {
        // 1. Curar UGUIRuntimeJsonInjection (Gráfico de EasyChart)
        if (chartInjection == null)
        {
            chartInjection = FindAnyObjectByType<UGUIRuntimeJsonInjection>();
        }

        // 2. Curar textResultados (TMP_Text de la interfaz)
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

        // 4. Curar Botón Iniciar si no está asignado
        if (botonIniciar == null)
        {
            var botones = FindObjectsByType<UnityEngine.UI.Button>();
            foreach (var btn in botones)
            {
                string bName = btn.name.ToLower();
                var tmp = btn.GetComponentInChildren<TMP_Text>();
                string tText = tmp != null ? tmp.text.ToLower() : "";
                if (bName.Contains("iniciar") || tText.Contains("iniciar"))
                {
                    botonIniciar = btn;
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Abre un diálogo nativo de Windows para seleccionar el Archivo Base CSV.
    /// Vinculado directamente con el OnClick del botón 'Archivo base csv'.
    /// </summary>
    public void SeleccionarArchivoBaseUI()
    {
        string carpetaInicial = Directory.Exists(rutaCSVReferencias) ? rutaCSVReferencias : rutaRegistrosMoCap;
        string path = OpenFileDialogWin32("Seleccionar Archivo Base CSV (Referencia)", carpetaInicial);
        if (!string.IsNullOrEmpty(path))
        {
            string nombreArchivo = Path.GetFileName(path);
            
            // Si el archivo seleccionado está fuera de la carpeta CSV_Referencias, se copia allí de forma segura
            string destino = Path.Combine(rutaCSVReferencias, nombreArchivo);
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
        string carpetaInicial = Directory.Exists(rutaCSVReferencias) ? rutaCSVReferencias : rutaRegistrosMoCap;
        string path = OpenFileDialogWin32("Seleccionar Archivo a Comparar CSV (Evaluado)", carpetaInicial);
        if (!string.IsNullOrEmpty(path))
        {
            string nombreArchivo = Path.GetFileName(path);
            
            // Si el archivo seleccionado está fuera de la carpeta CSV_Referencias, se copia allí de forma segura
            string destino = Path.Combine(rutaCSVReferencias, nombreArchivo);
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
        textResultados.text = "Iniciando analisis cinematico con Dynamic Time Warping (DTW)... Por favor espera.";

        // Resetear visualmente las barras manuales
        foreach (var barra in barrasUI)
        {
            if (barra != null)
            {
                if (barra.imagenBarra != null) barra.imagenBarra.fillAmount = 0f;
                if (barra.textoPorcentaje != null) barra.textoPorcentaje.text = "0.0%";
            }
        }

        // Iniciar corrutina para evitar congelar el hilo principal de Unity mientras corre Python
        if (botonIniciar != null) botonIniciar.interactable = false;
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

        // 1. Validar que existan los archivos en disco antes de procesar (en CSV_Referencias o raíz de Registros_MoCap)
        string pathRef = Path.Combine(rutaCSVReferencias, refNombre);
        if (!File.Exists(pathRef)) pathRef = Path.Combine(rutaRegistrosMoCap, refNombre);

        string pathEval = Path.Combine(rutaCSVReferencias, evalNombre);
        if (!File.Exists(pathEval)) pathEval = Path.Combine(rutaRegistrosMoCap, evalNombre);

        if (!File.Exists(pathRef) || !File.Exists(pathEval))
        {
            textResultados.text = $"<color=red><b>Error de Archivos:</b></color>\nNo se encontraron los archivos CSV en la carpeta CSV_Referencias ni en Registros_MoCap.\n" +
                                 $"* Asegurate de que existan:\n  - <b>{refNombre}</b>\n  - <b>{evalNombre}</b>";
            if (botonIniciar != null) botonIniciar.interactable = true;
            yield break;
        }

        string salidaProceso = "";
        string erroresProceso = "";
        bool procesoExitoso = false;

        yield return null; // Pausa un frame para refrescar la UI de espera

        string pathExe = Path.GetFullPath(Path.Combine(rutaCodigosPython, "comparar_sesiones.exe"));
        bool usarExe = File.Exists(pathExe);
        bool usarPy = File.Exists(rutaPythonScript);

        // Si el script .py fue actualizado más recientemente que el .exe y Python está disponible, usar el script .py actualizado
        if (usarPy && usarExe && File.Exists(@"C:\Python314\python.exe"))
        {
            if (File.GetLastWriteTimeUtc(rutaPythonScript) > File.GetLastWriteTimeUtc(pathExe))
            {
                usarExe = false;
            }
        }

        if (!usarExe && !usarPy)
        {
            textResultados.text = $"<color=red><b>Falta el Motor de IA:</b></color>\n" +
                                 $"No se encontró el archivo ejecutable autónomo <b>comparar_sesiones.exe</b> ni el script <b>comparar_sesiones.py</b> en la carpeta 'codigos python'.\n\n" +
                                 $"<b>Solución:</b> Copia el archivo 'comparar_sesiones.exe' dentro de la carpeta 'codigos python' del proyecto ejecutable. No es necesario instalar Python.";
            if (botonIniciar != null) botonIniciar.interactable = true;
            yield break;
        }

        ProcessStartInfo startInfo = new ProcessStartInfo();
        startInfo.UseShellExecute = false;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;
        startInfo.CreateNoWindow = true; // OCULTA la ventana negra del CMD / DOS

        if (usarExe)
        {
            startInfo.FileName = pathExe;
            startInfo.Arguments = $"\"{pathRef}\" \"{pathEval}\"";
        }
        else
        {
            string cmdPython = "python.exe";
            if (File.Exists(@"C:\Python314\python.exe"))
            {
                cmdPython = @"C:\Python314\python.exe";
            }
            startInfo.FileName = cmdPython;
            startInfo.Arguments = $"\"{rutaPythonScript}\" \"{pathRef}\" \"{pathEval}\"";
            startInfo.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
        }

        startInfo.StandardOutputEncoding = System.Text.Encoding.UTF8;
        startInfo.StandardErrorEncoding = System.Text.Encoding.UTF8;

        bool procesoFinalizado = false;
        System.Exception errorFondo = null;

        // Ejecutar en segundo plano mediante Task para NO congelar el hilo principal de Unity
        // y evitar que Windows muestre el mensaje 'Tesis.exe no responde'
        System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                using (Process process = Process.Start(startInfo))
                {
                    var stdoutTask = process.StandardOutput.ReadToEndAsync();
                    var stderrTask = process.StandardError.ReadToEndAsync();

                    // Tolerancia extendida de 180 segundos (3 minutos)
                    bool terminoATiempo = process.WaitForExit(180000);
                    if (!terminoATiempo)
                    {
                        try { process.Kill(); } catch { }
                        throw new System.TimeoutException("El procesamiento de IA excedió el tiempo máximo de tolerancia (180s).");
                    }

                    stdoutTask.Wait();
                    stderrTask.Wait();

                    salidaProceso = stdoutTask.Result;
                    erroresProceso = stderrTask.Result;
                    procesoExitoso = (process.ExitCode == 0);
                }
            }
            catch (System.Exception ex)
            {
                errorFondo = ex;
                procesoExitoso = false;
            }
            finally
            {
                procesoFinalizado = true;
            }
        });

        // Animación fluida de carga y refresco de interfaz en el hilo principal
        float tiempoInicio = Time.realtimeSinceStartup;
        string[] framesAnim = new string[] { "⠋", "⠙", "⠹", "⠸", "⠼", "⠴", "⠦", "⠧", "⠇", "⠏" };
        string[] barrasAnim = new string[] {
            "■□□□□□□□□□", "■■□□□□□□□□", "■■■□□□□□□□", "■■■■□□□□□□", "■■■■■□□□□□",
            "■■■■■■□□□□", "■■■■■■■□□□", "■■■■■■■■□□", "■■■■■■■■■□", "■■■■■■■■■■",
            "□■■■■■■■■■", "□□■■■■■■■■", "□□□■■■■■■■", "□□□□■■■■■■", "□□□□□■■■■■",
            "□□□□□□■■■■", "□□□□□□□■■■", "□□□□□□□□■■", "□□□□□□□□□■"
        };
        int frameIdx = 0;
        int barraIdx = 0;
        float timerFrame = 0f;
        float timerBarra = 0f;

        while (!procesoFinalizado)
        {
            timerFrame += Time.unscaledDeltaTime;
            timerBarra += Time.unscaledDeltaTime;

            if (timerFrame >= 0.08f)
            {
                timerFrame = 0f;
                frameIdx = (frameIdx + 1) % framesAnim.Length;
            }
            if (timerBarra >= 0.12f)
            {
                timerBarra = 0f;
                barraIdx = (barraIdx + 1) % barrasAnim.Length;
            }

            float transcurrido = Time.realtimeSinceStartup - tiempoInicio;

            textResultados.text = 
                $"<align=center><size=120%><color=#00e1d9><b>{framesAnim[frameIdx]} PROCESANDO ANÁLISIS BIOMECÁNICO (IA)...</b></color></size></align>\n\n" +
                $"<align=center><color=#ffcc00><b>[{barrasAnim[barraIdx]}]</b></color></align>\n\n" +
                $"<size=90%><color=#ffffff>" +
                $"• Cargando datasets cinemáticos de referencia y evaluado...\n" +
                $"• Alineando series temporales elásticamente con Dynamic Time Warping (DTW)...\n" +
                $"• Calculando MAE alineado y similitud postural por articulación...\n" +
                $"• Evaluando cadencia instantánea (RPM) y ciclos de pedaleo...\n" +
                $"• Generando gráficas comparativas con Matplotlib...</color></size>\n\n" +
                $"<align=center><color=#e0e0e0>Tiempo transcurrido: <b>{transcurrido:F1}s</b> (Tolerancia: 180s)</color>\n" +
                $"<size=80%><i><color=#a0a0a0>Unity continúa activo y respondiendo con fluidez.</color></i></size></align>";

            yield return null;
        }

        // Reactivar botón al finalizar
        if (botonIniciar != null) botonIniciar.interactable = true;

        if (errorFondo != null)
        {
            textResultados.text = $"<color=red><b>Error durante la ejecución del proceso:</b></color>\n{errorFondo.Message}";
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
                Dictionary<string, float> importancias = ParsearImportanciasJson(datosJsonString);
                
                // 5. Inyectar datos dinámicamente en EasyChart
                if (chartInjection != null)
                {
                    InyectarDatosEnEasyChart(importancias);
                }

                // 6. Actualizar las Barras UI nativas de fallback si están configuradas
                ActualizarGraficoFallback(importancias);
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

    /// <summary>
    /// Genera la estructura de inyección ChartFeed requerida por EasyChart en formato JSON y la aplica en tiempo de ejecución.
    /// </summary>
    private void InyectarDatosEnEasyChart(Dictionary<string, float> importancias)
    {
        if (chartInjection == null) return;

        try
        {
            // 1. Mapear de forma estrictamente ordenada y anatómica las similitudes
            float[] similitudes = new float[10];
            for (int i = 0; i < 10; i++) similitudes[i] = 0f; // Iniciar en 0 para evitar barras fantasma de 100%

            foreach (var kvp in importancias)
            {
                int index = ObtenerIndiceArticulacion(kvp.Key);
                if (index >= 0 && index < 10)
                {
                    similitudes[index] = kvp.Value;
                }
            }

            // 2. Personalizar las series y ejes del gráfico en tiempo de ejecución en memoria
            UGUIChartBridge bridge = chartInjection.GetComponent<UGUIChartBridge>();
            if (bridge != null && bridge.Profile != null)
            {
                // Clonar el perfil de diseño para no corromper el archivo .asset físico del disco
                var originalProfile = bridge.Profile;
                if ((originalProfile.hideFlags & HideFlags.DontSave) == 0)
                {
                    var runtimeProfile = ScriptableObject.Instantiate(originalProfile);
                    runtimeProfile.name = originalProfile.name + " (Runtime)";
                    runtimeProfile.hideFlags = HideFlags.DontSave;
                    bridge.Profile = runtimeProfile;
                    UnityEngine.Debug.Log($"<color=cyan>[DEBUG EASYCHART]</color> Creado clon de perfil en runtime: {runtimeProfile.name}");
                }

                bridge.Profile.EnsureRuntimeData();

                // 3. Crear listas dinámicas de categorías (etiquetas) y valores según lo analizado por Python
                List<string> etiquetasActivas = new List<string>();
                List<float> valoresActivos = new List<float>();

                if (importancias.ContainsKey("Cadera_Izq(deg)") || importancias.ContainsKey("Cadera_Izq")) { etiquetasActivas.Add("Cadera Izq"); valoresActivos.Add(similitudes[0]); }
                if (importancias.ContainsKey("Cadera_Der(deg)") || importancias.ContainsKey("Cadera_Der")) { etiquetasActivas.Add("Cadera Der"); valoresActivos.Add(similitudes[1]); }
                if (importancias.ContainsKey("Rodilla_Izq(deg)") || importancias.ContainsKey("Rodilla_Izq")) { etiquetasActivas.Add("Rodilla Izq"); valoresActivos.Add(similitudes[2]); }
                if (importancias.ContainsKey("Tobillo_Izq(deg)") || importancias.ContainsKey("Tobillo_Izq")) { etiquetasActivas.Add("Tobillo Izq"); valoresActivos.Add(similitudes[3]); }
                if (importancias.ContainsKey("Rodilla_Der(deg)") || importancias.ContainsKey("Rodilla_Der")) { etiquetasActivas.Add("Rodilla Der"); valoresActivos.Add(similitudes[4]); }
                if (importancias.ContainsKey("Tobillo_Der(deg)") || importancias.ContainsKey("Tobillo_Der")) { etiquetasActivas.Add("Tobillo Der"); valoresActivos.Add(similitudes[5]); }
                if (importancias.ContainsKey("Hombro_Izq(deg)") || importancias.ContainsKey("Hombro_Izq")) { etiquetasActivas.Add("Hombro Izq"); valoresActivos.Add(similitudes[6]); }
                if (importancias.ContainsKey("Codo_Izq(deg)") || importancias.ContainsKey("Codo_Izq")) { etiquetasActivas.Add("Codo Izq"); valoresActivos.Add(similitudes[7]); }
                if (importancias.ContainsKey("Hombro_Der(deg)") || importancias.ContainsKey("Hombro_Der")) { etiquetasActivas.Add("Hombro Der"); valoresActivos.Add(similitudes[8]); }
                if (importancias.ContainsKey("Codo_Der(deg)") || importancias.ContainsKey("Codo_Der")) { etiquetasActivas.Add("Codo Der"); valoresActivos.Add(similitudes[9]); }

                // Fallback de seguridad si no vino ninguna articulación
                if (etiquetasActivas.Count == 0)
                {
                    etiquetasActivas = new List<string> { "Cadera Izq", "Cadera Der", "Rodilla Izq", "Tobillo Izq", "Rodilla Der", "Tobillo Der" };
                    valoresActivos = new List<float> { 0f, 0f, 0f, 0f, 0f, 0f };
                }

                // Configurar etiquetas de categorías en el eje X (XBottom) con tamaño de fuente menor para evitar solapamientos
                if (bridge.Profile.axes != null)
                {
                    foreach (var axis in bridge.Profile.axes)
                    {
                        if (axis != null)
                        {
                            if (axis.id == AxisId.XBottom)
                            {
                                axis.axisType = AxisType.Category;
                                axis.labels = etiquetasActivas;
                                axis.fontSize = 8; // Reducir a 8pt para evitar solapamientos de letras
                            }
                            // Forzar rango de 0% a 100% en los ejes Y de valor
                            else if (axis.id == AxisId.YLeft || axis.id == AxisId.YRight)
                            {
                                axis.autoRangeMin = false;
                                axis.minValue = 0f;
                                axis.autoRangeMax = false;
                                axis.maxValue = 100f;
                                axis.fontSize = 8; // Eje Y proporcional
                            }
                        }
                    }
                }

                // Configurar la primera serie con los datos cinemáticos reales mapeados en C#
                if (bridge.Profile.series != null && bridge.Profile.series.Count > 0)
                {
                    var s = bridge.Profile.series[0];
                    if (s != null)
                    {
                        s.name = "Similitud Postural %";
                        s.visible = true;
                        s.type = SerieType.Bar;

                        if (s.seriesData == null)
                        {
                            s.seriesData = new List<SeriesData>();
                        }

                        // Asegurar que la serie tenga exactamente la misma cantidad de puntos que las categorías activas
                        int totalPuntos = etiquetasActivas.Count;
                        while (s.seriesData.Count < totalPuntos) s.seriesData.Add(new SeriesData());
                        if (s.seriesData.Count > totalPuntos) s.seriesData.RemoveRange(totalPuntos, s.seriesData.Count - totalPuntos);

                        // Asignar coordenadas y valores directamente en memoria sin pasar por strings
                        for (int i = 0; i < totalPuntos; i++)
                        {
                            var dp = s.seriesData[i];
                            if (dp == null) dp = s.seriesData[i] = new SeriesData();
                            dp.x = i;
                            dp.y = valoresActivos[i];
                            dp.value = valoresActivos[i];
                        }

                        // Registrar datos asignados reales en la consola para depuración
                        System.Text.StringBuilder datasLog = new System.Text.StringBuilder();
                        datasLog.AppendLine($"Datos asignados en {s.name} ({s.seriesData.Count} puntos):");
                        for (int di = 0; di < s.seriesData.Count; di++)
                        {
                            var dp = s.seriesData[di];
                            datasLog.AppendLine($"  Punto {di}: label={etiquetasActivas[di]}, y={dp.y}");
                        }
                        UnityEngine.Debug.Log($"<color=cyan>[DEBUG EASYCHART]</color> {datasLog.ToString()}");
                    }

                    // Ocultar y limpiar todas las demás series para evitar barras/leyendas redundantes (Serie 2, Serie 3)
                    for (int i = 1; i < bridge.Profile.series.Count; i++)
                    {
                        var sExtra = bridge.Profile.series[i];
                        if (sExtra != null)
                        {
                            sExtra.visible = false;
                            sExtra.name = ""; // Vaciar nombre para eliminar Serie 2 y Serie 3 de la leyenda
                            sExtra.seriesData?.Clear();
                        }
                    }
                }

                // Forzar la reconstrucción visual de la gráfica
                bridge.Refresh();
            }
            
            UnityEngine.Debug.Log("<color=green>[EASYCHART]</color> ¡Visualización asignada y renderizada con éxito en EasyChart!");
        }
        catch (System.Exception e)
        {
            UnityEngine.Debug.LogError($"[EASYCHART] Falló la inyección en memoria: {e.Message}\n{e.StackTrace}");
        }
    }

    /// <summary>
    /// Resuelve el índice anatómico estricto de la articulación (0 a 8).
    /// </summary>
    private int ObtenerIndiceArticulacion(string key)
    {
        string limpia = key.Replace("(deg)", "").Replace("_", "").Replace(" ", "").ToLower().Trim();

        if (limpia.Contains("caderaizq")) return 0;
        if (limpia.Contains("caderader")) return 1;
        if (limpia.Contains("rodillaizq")) return 2;
        if (limpia.Contains("tobilloizq")) return 3;
        if (limpia.Contains("rodillader")) return 4;
        if (limpia.Contains("tobilloder")) return 5;
        if (limpia.Contains("hombroizq")) return 6;
        if (limpia.Contains("codoizq")) return 7;
        if (limpia.Contains("hombroder")) return 8;
        if (limpia.Contains("cododer")) return 9;

        // Fallback para compatibilidad
        if (limpia.Equals("cadera")) return 0;

        return -1;
    }

    /// <summary>
    /// Actualiza las barras UI tradicionales configuradas de forma manual en el Canvas.
    /// </summary>
    private void ActualizarGraficoFallback(Dictionary<string, float> importanciasParseadas)
    {
        foreach (var barra in barrasUI)
        {
            if (barra == null || string.IsNullOrEmpty(barra.nombreArticulacion)) continue;

            string nombreClave = barra.nombreArticulacion.Trim();
            float porcentaje = 0f;
            bool encontrado = false;

            foreach (var kvp in importanciasParseadas)
            {
                string keyLimpia = kvp.Key.Replace("(deg)", "").Replace("_", " ").Replace(" ", "").Trim().ToLower();
                string inputLimpio = nombreClave.Replace("(deg)", "").Replace("_", " ").Replace(" ", "").Trim().ToLower();

                if (keyLimpia.Equals(inputLimpio) || keyLimpia.Contains(inputLimpio) || inputLimpio.Contains(keyLimpia))
                {
                    porcentaje = kvp.Value;
                    encontrado = true;
                    break;
                }
            }

            if (encontrado)
            {
                if (barra.imagenBarra != null)
                {
                    barra.imagenBarra.fillAmount = porcentaje / 100f;
                    barra.imagenBarra.gameObject.SetActive(true);
                }

                if (barra.textoPorcentaje != null)
                {
                    barra.textoPorcentaje.text = $"{porcentaje:F1}%";
                }
            }
            else
            {
                if (barra.imagenBarra != null) barra.imagenBarra.fillAmount = 0f;
                if (barra.textoPorcentaje != null) barra.textoPorcentaje.text = "0.0%";
            }
        }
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
