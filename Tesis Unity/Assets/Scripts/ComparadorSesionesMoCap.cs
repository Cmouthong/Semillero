using UnityEngine;
using TMPro;
using System.IO;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;
using UnityEngine.EventSystems;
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
    private string rutaPythonScript;
    private string rutaRegistrosMoCap;
    private string rutaCodigosPython;
    private PerfilEjercicio perfilEjercicio;
    private string rutaSesionCapturada;
    private TMP_Text etiquetaAccion;
    private string metodo;
    private Navigation navegacionIniciar;
    private Navigation navegacionVolver;
    private TrabajoComparacion trabajo;
    private bool saliendo;
    // También reserva el turno mientras se cierra una ejecución de la escena anterior.
    private static TrabajoComparacion ultimoTrabajo;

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
        rutaPythonScript = Path.Combine(rutaCodigosPython, NombreScript);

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
        var nuevo = new TrabajoComparacion(refNombre, evalNombre, tipo, csv,
            perfil?.Nombre, perfil?.articulacionesDestacadas);
        string temporales = Path.Combine(Application.temporaryCachePath, "MoCap");
        string exe = Path.Combine(rutaCodigosPython, NombreEjecutable);
        string py = rutaPythonScript;
        string registros = rutaRegistrosMoCap;
        nuevo.Tarea = Task.Run(() => nuevo.Ejecutar(registros, temporales, exe, py));
        ultimoTrabajo = trabajo = nuevo;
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
        if (trabajo != null) trabajo.Cancelado = true;
        gestorMenu.IrAlMenuPrincipal();
    }

    private void OnEnable()
    {
        if (trabajo != null) ActualizarAccion(true);
    }

    private void OnDisable()
    {
        if (trabajo != null) trabajo.Cancelado = true;
    }

    private void InvalidarAnalisis()
    {
        if (trabajo == null || trabajo.Cancelado) return;
        trabajo.Cancelado = true;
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
        trabajo = null;
        if (ultimoTrabajo == anterior) ultimoTrabajo = null;
        if (saliendo) return;
        ActualizarAccion(false);
        iniciar?.Select();
        if (anterior.Cancelado || anterior.Referencia != ArchivoSolicitado(inputArchivoBase, archivoBase) ||
            anterior.Evaluado != ArchivoSolicitado(inputArchivoComparar, archivoComparar))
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

        var reporte = new StringBuilder();
        const string prefijoJson = "__JSON_DATA__:";
        string json = null;
        foreach (string l in resultado.Salida.Split('\n'))
        {
            string linea = l.Trim();
            if (linea.StartsWith(prefijoJson, StringComparison.Ordinal)) json = linea.Substring(prefijoJson.Length).Trim();
            else if (!linea.StartsWith("======") && !linea.StartsWith("------")) reporte.AppendLine(linea);
        }
        var importancias = ParsearImportanciasJson(json);
        if (importancias.Count == 0)
        {
            Debug.LogWarning($"[COMPARADOR] Reporte sin similitudes: {json}");
            MostrarSeleccion("El analizador no devolvió resultados válidos. Comprueba el auxiliar y vuelve a intentar.", true);
            return;
        }

        string origen = anterior.CsvPerfil != null
            ? $"{anterior.Perfil} · {anterior.Referencia}" : Path.GetFileName(resultado.RutaReferencia);
        string procedencia = $"{anterior.TipoReferencia}\n{origen}\n\nSesión evaluada\n{Path.GetFileName(resultado.RutaEvaluado)}";
        string contenido = reporte.ToString().Trim();
        int finResumen = contenido.IndexOf(Environment.NewLine + Environment.NewLine, StringComparison.Ordinal);
        // Mantener el contexto del porcentaje arriba del visor. Los auxiliares
        // anteriores no publican el bloque inicial y conservan su orden.
        contenido = finResumen >= 0 && contenido.StartsWith("Similitud angular (DTW):", StringComparison.Ordinal)
            ? contenido.Insert(finResumen, $"\n\n{procedencia}")
            : $"{procedencia}\n\n{contenido}";
        string rutas = $"Ruta de la sesión evaluada\n{resultado.RutaEvaluado}";
        if (anterior.CsvPerfil == null) rutas = $"Ruta de la referencia\n{resultado.RutaReferencia}\n\n" + rutas;
        MostrarVista(true);
        MostrarTexto($"{contenido}\n\n{rutas}", Texto);
        graficoSimilitud?.Mostrar(importancias, anterior.Articulaciones);
        cambiarArchivos?.Select();
    }

    /// <summary>
    /// Procesa el bloque JSON de importancias y genera un diccionario clave-valor.
    /// </summary>
    private Dictionary<string, float> ParsearImportanciasJson(string jsonString)
    {
        Dictionary<string, float> importanciasParseadas = new Dictionary<string, float>();
        if (string.IsNullOrEmpty(jsonString)) return importanciasParseadas;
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

internal sealed class ResultadoComparacion
{
    public string RutaReferencia, RutaEvaluado, ErrorReferencia, ErrorEvaluado, Error, Salida;
}

// Datos capturados antes de abandonar el hilo de Unity. El trabajador nunca toca la escena.
internal sealed class TrabajoComparacion
{
    public readonly string Referencia, Evaluado, TipoReferencia, Perfil;
    public readonly byte[] CsvPerfil;
    public readonly string[] Articulaciones;
    public volatile bool Cancelado;
    public Task<ResultadoComparacion> Tarea;

    public TrabajoComparacion(string referencia, string evaluado, string tipo, byte[] csvPerfil,
        string perfil, string[] articulaciones)
    {
        Referencia = referencia;
        Evaluado = evaluado;
        TipoReferencia = tipo;
        Perfil = perfil;
        CsvPerfil = csvPerfil;
        Articulaciones = articulaciones == null ? null : (string[])articulaciones.Clone();
    }

    public ResultadoComparacion Ejecutar(string registros, string temporales, string exe, string py)
    {
        var resultado = new ResultadoComparacion();
        string temporal = Path.Combine(temporales, Guid.NewGuid().ToString("N"));
        try
        {
            if (Cancelado || !ValidarArchivos(registros, resultado)) return resultado;
            Directory.CreateDirectory(temporal);
            if (CsvPerfil != null)
            {
                resultado.RutaReferencia = Path.Combine(temporal, Referencia);
                try { File.WriteAllBytes(resultado.RutaReferencia, CsvPerfil); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Debug.LogWarning($"[COMPARADOR] No se pudo extraer la referencia del perfil: {e}");
                    resultado.ErrorReferencia = "No se pudo preparar el CSV.";
                    resultado.Error = "Selecciona otro CSV de referencia o comprueba el acceso a la carpeta temporal.";
                    return resultado;
                }
            }

            string argumentos = $"\"{resultado.RutaReferencia}\" \"{resultado.RutaEvaluado}\"";
            bool tieneExe = File.Exists(exe);
            bool tienePython = File.Exists(py);
            if (tieneExe && EjecutarAuxiliar(exe, $"\"{exe}\" {argumentos}", temporal, registros, resultado))
                return resultado;
            if (tienePython && !Cancelado)
            {
                string python = BuscarPythonEnPath();
                if (python == null) Debug.LogWarning("[COMPARADOR] No se encontró python.exe en PATH.");
                else if (EjecutarAuxiliar(python, $"\"{python}\" \"{py}\" {argumentos}", temporal, registros, resultado))
                    return resultado;
            }

            if (!Cancelado && ValidarArchivos(registros, resultado))
            {
                if (!tieneExe) Debug.LogWarning($"[COMPARADOR] Ausente o inaccesible: {exe}");
                if (!tienePython) Debug.LogWarning($"[COMPARADOR] Ausente o inaccesible: {py}");
#if SINCO_DISTRIBUCION && !UNITY_EDITOR
                resultado.Error = "No se pudo completar el análisis. Comprueba la instalación de SINCO y vuelve a intentar.";
#else
                resultado.Error = "No se pudo completar el análisis. Comprueba el analizador en «codigos python» " +
                    "o que Python y sus dependencias estén disponibles. Luego vuelve a intentar.";
#endif
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[COMPARADOR] {e}");
            resultado.Error = "No se pudo preparar el análisis. Comprueba el acceso a la carpeta temporal y vuelve a intentar.";
        }
        finally
        {
            // PyInstaller onefile extrae aquí. Si se termina el árbol, el padre no puede borrar su extracción.
            try { if (Directory.Exists(temporal)) Directory.Delete(temporal, true); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[COMPARADOR] No se pudo retirar la carpeta temporal {temporal}: {e}");
            }
        }
        return resultado;
    }

    private bool ValidarArchivos(string registros, ResultadoComparacion resultado)
    {
        if (CsvPerfil == null)
            resultado.ErrorReferencia = RevisarCsv(registros, Referencia, out resultado.RutaReferencia);
        resultado.ErrorEvaluado = RevisarCsv(registros, Evaluado, out resultado.RutaEvaluado);
        if (resultado.ErrorReferencia == null && resultado.ErrorEvaluado == null) return true;
        resultado.Error = "Revisa las filas marcadas y vuelve a iniciar la comparación.";
        return false;
    }

    private static string BuscarPythonEnPath()
    {
        var entradas = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator);
        foreach (string entrada in entradas)
        {
            string carpeta = entrada.Trim().Trim('"');
            if (!Path.IsPathRooted(carpeta)) continue;
            string interprete = Path.Combine(carpeta, "python.exe");
            if (File.Exists(interprete)) return interprete;
        }
        return null;
    }

    private static string RevisarCsv(string registros, string nombre, out string ruta)
    {
        ruta = null;
        try
        {
            ruta = Path.GetFullPath(Path.Combine(registros, nombre));
            using var archivo = File.Open(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return null;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
            e is ArgumentException || e is NotSupportedException)
        {
            Debug.LogWarning($"[COMPARADOR] CSV «{nombre}»: {e}");
            return e is FileNotFoundException || e is DirectoryNotFoundException
                ? "No se encontró el CSV." : "No se puede abrir el CSV.";
        }
    }

    private bool EjecutarAuxiliar(string exe, string comando, string temporal, string registros, ResultadoComparacion resultado)
    {
        try
        {
            if (Cancelado) return true;
            uint codigo = ProcesoAnalisisWindows.Ejecutar(exe, comando, temporal, registros, () => Cancelado,
                out string salida, out string errores);
            if (Cancelado) return true;
            if (codigo == 0 && salida.Contains("__JSON_DATA__:"))
            {
                resultado.Salida = salida;
                return true;
            }
            Debug.LogWarning($"[COMPARADOR] {comando} terminó con código {codigo}.\nstdout:\n{salida}\nstderr:\n{errores}");
            foreach (string linea in salida.Split('\n'))
            {
                if (linea.StartsWith("Error: la sesión referencia ", StringComparison.Ordinal))
                    resultado.ErrorReferencia = "Revisa las muestras y los ángulos.";
                else if (linea.StartsWith("Error: la sesión evaluada ", StringComparison.Ordinal))
                    resultado.ErrorEvaluado = "Revisa las muestras y los ángulos.";
                else if (linea.StartsWith("Error: No se encontraron columnas biomecánicas", StringComparison.Ordinal))
                    resultado.Error = "Los CSV no tienen columnas de ángulos en común. Elige dos sesiones compatibles.";
            }
            if (resultado.ErrorReferencia != null || resultado.ErrorEvaluado != null ||
                errores.Contains("pandas.errors.ParserError") || errores.Contains("pandas.errors.EmptyDataError"))
                resultado.Error = "No se pudieron leer los datos. Revisa las muestras y los ángulos o elige otro CSV.";
            return resultado.Error != null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[COMPARADOR] {comando}: {e}");
            return Cancelado;
        }
    }
}

internal static class ProcesoAnalisisWindows
{
    private const uint Infinito = 0xFFFFFFFF;
    private const uint LimiteCerrarJob = 0x2000; // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
    private const uint InicioExtendido = 0x00080000;
    private const uint EntornoUnicode = 0x00000400;
    private const uint SinVentana = 0x08000000;

    public static uint Ejecutar(string exe, string comando, string temporal, string registros, Func<bool> cancelado,
        out string salida, out string errores)
    {
        salida = errores = "";
        using var job = CreateJobObject(IntPtr.Zero, null);
        if (job.IsInvalid) throw new Win32Exception();
        var limites = new LimitesJob();
        limites.Basicos.Flags = LimiteCerrarJob;
        if (!SetInformationJobObject(job, 9, ref limites, Marshal.SizeOf<LimitesJob>()))
            throw new Win32Exception();

        CrearPipe(out var leerSalida, out var escribirSalida);
        using var lecturaSalida = leerSalida;
        using var escrituraSalida = escribirSalida;
        CrearPipe(out var leerErrores, out var escribirErrores);
        using var lecturaErrores = leerErrores;
        using var escrituraErrores = escribirErrores;
        CrearPipe(out var leerEntrada, out var escribirEntrada);
        using var lecturaEntrada = leerEntrada;
        using var escrituraEntrada = escribirEntrada;
        if (!SetHandleInformation(lecturaSalida, 1, 0) || !SetHandleInformation(lecturaErrores, 1, 0) ||
            !SetHandleInformation(escrituraEntrada, 1, 0))
            throw new Win32Exception();
        if (cancelado()) return 0;

        using var proceso = Lanzar(exe, comando, temporal, registros, job, lecturaEntrada, escrituraSalida, escrituraErrores);
        escrituraSalida.Dispose();
        escrituraErrores.Dispose();
        escrituraEntrada.Dispose();
        lecturaEntrada.Dispose();

        Task<string> stdout = null, stderr = null;
        uint codigo;
        try
        {
            stdout = Task.Factory.StartNew(() => Drenar(lecturaSalida), CancellationToken.None,
                TaskCreationOptions.LongRunning, TaskScheduler.Default);
            stderr = Task.Factory.StartNew(() => Drenar(lecturaErrores), CancellationToken.None,
                TaskCreationOptions.LongRunning, TaskScheduler.Default);
            bool terminando = false;
            while (ProcesosActivos(job) != 0)
            {
                if (stdout.IsFaulted || stderr.IsFaulted)
                    throw new IOException("Falló la lectura de una salida del analizador.", stdout.Exception ?? stderr.Exception);
                if (!terminando && cancelado())
                {
                    if (!TerminateJobObject(job, 1)) throw new Win32Exception();
                    terminando = true;
                }
                Thread.Sleep(25);
            }
            if (WaitForSingleObject(proceso, Infinito) != 0 || !GetExitCodeProcess(proceso, out codigo))
                throw new Win32Exception();
        }
        finally
        {
            // Ante cualquier excepción, cerrar el job también corta el árbol y permite el EOF de ambos pipes.
            job.Dispose();
            if (stdout != null && stderr != null) Task.WaitAll(stdout, stderr);
            else stdout?.Wait();
        }
        salida = stdout.Result;
        errores = stderr.Result;
        return codigo;
    }

    private static void CrearPipe(out SafeFileHandle lectura, out SafeFileHandle escritura)
    {
        var seguridad = new Seguridad { Tamano = Marshal.SizeOf<Seguridad>(), Heredable = 1 };
        if (!CreatePipe(out lectura, out escritura, ref seguridad, 0)) throw new Win32Exception();
    }

    private static SafeFileHandle Lanzar(string exe, string comando, string temporal, string registros, SafeFileHandle job,
        SafeFileHandle entrada, SafeFileHandle salida, SafeFileHandle errores)
    {
        IntPtr lista = IntPtr.Zero, jobPtr = IntPtr.Zero, pipes = IntPtr.Zero, entorno = IntPtr.Zero;
        bool listaInicializada = false;
        try
        {
            IntPtr tamano = IntPtr.Zero;
            InitializeProcThreadAttributeList(IntPtr.Zero, 2, 0, ref tamano);
            lista = Marshal.AllocHGlobal(tamano);
            if (!InitializeProcThreadAttributeList(lista, 2, 0, ref tamano)) throw new Win32Exception();
            listaInicializada = true;

            // JOB_LIST asigna antes de ejecutar la primera instrucción. Así el bootloader onefile
            // y su worker nacen dentro del mismo job, sin buscar procesos por nombre ni por PID.
            jobPtr = Marshal.AllocHGlobal(IntPtr.Size);
            Marshal.WriteIntPtr(jobPtr, job.DangerousGetHandle());
            pipes = Marshal.AllocHGlobal(3 * IntPtr.Size);
            Marshal.WriteIntPtr(pipes, 0, entrada.DangerousGetHandle());
            Marshal.WriteIntPtr(pipes, IntPtr.Size, salida.DangerousGetHandle());
            Marshal.WriteIntPtr(pipes, 2 * IntPtr.Size, errores.DangerousGetHandle());
            if (!UpdateProcThreadAttribute(lista, 0, new IntPtr(0x2000D), jobPtr, new IntPtr(IntPtr.Size),
                    IntPtr.Zero, IntPtr.Zero) ||
                !UpdateProcThreadAttribute(lista, 0, new IntPtr(0x20002), pipes, new IntPtr(3 * IntPtr.Size),
                    IntPtr.Zero, IntPtr.Zero))
                throw new Win32Exception();

            var variables = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (DictionaryEntry par in Environment.GetEnvironmentVariables())
                variables[(string)par.Key] = (string)par.Value;
            variables["TEMP"] = variables["TMP"] = temporal;
            variables["PYTHONIOENCODING"] = "utf-8";
            variables["MPLCONFIGDIR"] = temporal;
            variables["SINCO_REGISTROS"] = registros;
            var bloque = new StringBuilder();
            foreach (var par in variables) bloque.Append(par.Key).Append('=').Append(par.Value).Append('\0');
            entorno = Marshal.StringToHGlobalUni(bloque.ToString());

            var inicio = new InicioExtendidoWin32 { Atributos = lista };
            inicio.Info.Tamano = Marshal.SizeOf<InicioExtendidoWin32>();
            inicio.Info.Flags = 0x100; // STARTF_USESTDHANDLES
            inicio.Info.Entrada = entrada.DangerousGetHandle();
            inicio.Info.Salida = salida.DangerousGetHandle();
            inicio.Info.Errores = errores.DangerousGetHandle();
            if (!CreateProcessW(exe, new StringBuilder(comando), IntPtr.Zero, IntPtr.Zero, true,
                    InicioExtendido | EntornoUnicode | SinVentana, entorno, null, ref inicio, out var info))
                throw new Win32Exception();
            CloseHandle(info.Hilo);
            return new SafeFileHandle(info.Proceso, true);
        }
        finally
        {
            if (listaInicializada) DeleteProcThreadAttributeList(lista);
            Marshal.FreeHGlobal(lista);
            Marshal.FreeHGlobal(jobPtr);
            Marshal.FreeHGlobal(pipes);
            Marshal.FreeHGlobal(entorno);
        }
    }

    private static uint ProcesosActivos(SafeFileHandle job)
    {
        if (!QueryInformationJobObject(job, 1, out var cuentas, Marshal.SizeOf<CuentasJob>(), IntPtr.Zero))
            throw new Win32Exception();
        return cuentas.Activos;
    }

    private static string Drenar(SafeFileHandle lectura)
    {
        const int maximo = 128 * 1024;
        using var almacen = new MemoryStream();
        var bloque = new byte[8192];
        bool truncado = false;
        while (true)
        {
            if (!ReadFile(lectura, bloque, bloque.Length, out int bytes, IntPtr.Zero))
            {
                int error = Marshal.GetLastWin32Error();
                if (error == 109) break; // ERROR_BROKEN_PIPE: todos los escritores han cerrado.
                throw new Win32Exception(error);
            }
            if (bytes == 0) break;
            int guardar = Math.Min(bytes, maximo - (int)almacen.Length);
            almacen.Write(bloque, 0, guardar);
            truncado |= guardar < bytes;
        }
        string texto = Encoding.UTF8.GetString(almacen.GetBuffer(), 0, (int)almacen.Length);
        return truncado ? texto + "\n[Salida truncada]" : texto;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Seguridad { public int Tamano; public IntPtr Descriptor; public int Heredable; }

    [StructLayout(LayoutKind.Sequential)]
    private struct LimitesBasicosJob
    {
        public long TiempoProceso, TiempoJob;
        public uint Flags;
        public UIntPtr Minimo, Maximo;
        public uint LimiteProcesos;
        public UIntPtr Afinidad;
        public uint Prioridad, Scheduling;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LimitesJob
    {
        public LimitesBasicosJob Basicos;
        public ulong Lecturas, Escrituras, Otras, BytesLeidos, BytesEscritos, OtrosBytes;
        public UIntPtr MemoriaProceso, MemoriaJob, PicoProceso, PicoJob;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CuentasJob
    {
        public long Usuario, Kernel, PeriodoUsuario, PeriodoKernel;
        public uint Fallos, Total, Activos, Terminados;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct InicioWin32
    {
        public int Tamano;
        public IntPtr Reservado, Escritorio, Titulo;
        public uint X, Y, Ancho, Alto, Columnas, Filas, Color, Flags;
        public ushort Mostrar, TamanoReservado;
        public IntPtr BytesReservados, Entrada, Salida, Errores;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct InicioExtendidoWin32 { public InicioWin32 Info; public IntPtr Atributos; }

    [StructLayout(LayoutKind.Sequential)]
    private struct InfoProceso { public IntPtr Proceso, Hilo; public uint IdProceso, IdHilo; }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateJobObject(IntPtr seguridad, string nombre);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(SafeFileHandle job, int clase, ref LimitesJob info, int tamano);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool QueryInformationJobObject(SafeFileHandle job, int clase, out CuentasJob info,
        int tamano, IntPtr devuelto);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateJobObject(SafeFileHandle job, uint codigo);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CreatePipe(out SafeFileHandle lectura, out SafeFileHandle escritura,
        ref Seguridad seguridad, int capacidad);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetHandleInformation(SafeFileHandle handle, uint mask, uint flags);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadFile(SafeFileHandle archivo, [Out] byte[] buffer, int capacidad,
        out int leidos, IntPtr solapado);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool InitializeProcThreadAttributeList(IntPtr lista, int cantidad, int flags, ref IntPtr tamano);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool UpdateProcThreadAttribute(IntPtr lista, uint flags, IntPtr atributo,
        IntPtr valor, IntPtr tamano, IntPtr anterior, IntPtr devuelto);
    [DllImport("kernel32.dll")]
    private static extern void DeleteProcThreadAttributeList(IntPtr lista);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool CreateProcessW(string exe, StringBuilder comando, IntPtr seguridadProceso,
        IntPtr seguridadHilo, bool heredar, uint flags, IntPtr entorno, string directorio,
        ref InicioExtendidoWin32 inicio, out InfoProceso info);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(SafeFileHandle handle, uint milisegundos);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetExitCodeProcess(SafeFileHandle proceso, out uint codigo);
}
