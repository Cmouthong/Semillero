using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ejecutar solo en una copia aislada con run_perfil_ejercicio.ps1.
[InitializeOnLoad]
public static partial class VerificarPerfilEjercicio
{
    private const string Menu = "MenuPrincipal";
    private const string Captura = "EscenaCapturaMoCap";
    private const string Comparacion = "EscenaComparacion";
    private const string ClaveMontaje = "MoCap_MontajeV1_Brazo Izquierdo_LeftUpperArm_5C:CF:7F:12:85:17";
    private const string MontajeDePrueba = "{\"sensor\":{\"x\":0,\"y\":0,\"z\":0,\"w\":1},\"hueso\":{\"x\":0,\"y\":0,\"z\":0,\"w\":1}}";
    private const string MacManual = "02:00:00:00:00:01";
    private const string ArchivoEvaluado = "AnalisisPedaleo_Sintetico.csv";
    private const string PerfilSinCsv = "Sentadilla sin referencia";
    private const string PerfilSoloCabecera = "Sentadilla solo cabecera";
    private const string PerfilLargo = "Sentadilla unilateral con pausa y control del descenso";
    private const string FamiliaLarga = "Variantes de fuerza y estabilidad";
    private const string CarpetaPerfiles = "Assets/Resources/PerfilesEjercicio";
    private const string AccionComparar = "Comparar esta sesión";
    private static readonly string[] SlotsBanca =
    {
        "Cadera", "Pecho", "Brazo Izquierdo", "Antebrazo Izquierdo", "Brazo Derecho", "Antebrazo Derecho"
    };
    private static readonly string[] SlotsSentadilla =
    {
        "Cadera", "Pecho", "Muslo Izquierdo", "Pierna Izquierda", "Muslo Derecho", "Pierna Derecha"
    };
    private static Action paso;
    private static string escena;
    private static int desdeFrame;
    private static double limite;
    private static readonly bool OverlayCaptura = Environment.GetCommandLineArgs().Contains("-mocapCapturaOverlay");
    private static readonly bool OverlayComparacion = Environment.GetCommandLineArgs().Contains("-mocapComparacionOverlay");
    private static readonly bool OmitirMontaje = Environment.GetCommandLineArgs().Contains("-mocapOmitirMontaje");
    private static readonly string TamanoOverlay = Environment.GetCommandLineArgs()
        .SkipWhile(arg => arg != (OverlayComparacion ? "-mocapComparacionOverlay" :
            OverlayCaptura ? "-mocapCapturaOverlay" : "-mocapInicioOverlay")).Skip(1).FirstOrDefault();
    private static Vector2Int resolucionOverlay;
    private static bool overlayComprobado;

    static VerificarPerfilEjercicio()
    {
        EditorApplication.playModeStateChanged += estado =>
        {
            if (estado == PlayModeStateChange.EnteredEditMode && SessionState.GetBool("H021 salir", false))
            {
                SessionState.EraseBool("H021 salir");
                Debug.Log("[H-021] PASS botón Salir detuvo Play Mode");
                Terminar(0);
                return;
            }
            if (estado != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("H009", false)) return;
            Siguiente(Menu, VarianteH045 ? (ReabrirH045 ? VerificarReinicioH045 : IniciarH045) :
                TamanoOverlay != null ? PrepararOverlay :
                Environment.GetCommandLineArgs().Contains("-mocapPerfilReabrir") ? Reabrir : Inicio);
            EditorApplication.update += Avanzar;
        };
    }

    public static void Ejecutar()
    {
        Exigir(Application.productName.StartsWith("MoCapHarnessH009", StringComparison.Ordinal) &&
            Environment.GetCommandLineArgs().Contains("-mocapPerfilTest"), "La prueba requiere una copia aislada sin puerto serie.");
        if (GuiaAngularH065)
        {
            PrepararGuiaAngularH065();
        }
        else if (HistorialH064)
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetString("MoCap_COM", PuertoSerieSimulado.Ausente);
            PlayerPrefs.SetString("MoCap_MAC_Cadera", MacManual);
            try
            {
                if (!Directory.Exists(Registros())) VerificarHistorial.Preparar(Registros());
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Terminar(1);
                return;
            }
        }
        else if (VarianteH045)
        {
            if (!ReabrirH045) PrepararPreferenciasH045();
        }
        else if (!Environment.GetCommandLineArgs().Contains("-mocapPerfilReabrir"))
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetString("MoCap_COM", OverlayCaptura ? PuertoSerieSimulado.Ausente : PuertoSerieSimulado.Alternativo);
            PlayerPrefs.SetString("MoCap_MAC_Cadera", MacManual);
            PlayerPrefs.SetString("MoCap_MapX_Cadera", "-z");
            PlayerPrefs.SetString("MoCap_MapX_Pecho", "-x");
            PlayerPrefs.SetString(ClaveMontaje, MontajeDePrueba);
            string ruta = $"{CarpetaPerfiles}/{PerfilSinCsv}.asset";
            if (AssetDatabase.LoadAssetAtPath<PerfilEjercicio>(ruta) == null)
                Exigir(AssetDatabase.CopyAsset($"{CarpetaPerfiles}/Sentadilla.asset", ruta), "No se pudo duplicar Sentadilla.");
            var invalido = AssetDatabase.LoadAssetAtPath<PerfilEjercicio>(ruta);
            var perfilSerializado = new SerializedObject(invalido);
            perfilSerializado.FindProperty("nombre").stringValue = PerfilSinCsv;
            perfilSerializado.FindProperty("referenciaCsv").objectReferenceValue = null;
            perfilSerializado.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Exigir(!invalido.TryValidarReferencia(out string error) &&
                error.Contains(PerfilSinCsv) && error.Contains("CSV"), "Falta diagnóstico de la referencia.");
            ConfigurarEscenaEjercicio.GuardarSeleccion(invalido);

            string rutaCsvVacio = $"{CarpetaPerfiles}/Solo cabecera.csv";
            string rutaAbsolutaCsv = Path.Combine(Application.dataPath, "Resources/PerfilesEjercicio/Solo cabecera.csv");
            File.WriteAllText(rutaAbsolutaCsv, "Tiempo(s),Codo_Izq(deg)\n");
            AssetDatabase.ImportAsset(rutaCsvVacio);
            var csvVacio = AssetDatabase.LoadAssetAtPath<TextAsset>(rutaCsvVacio);
            Exigir(csvVacio != null, "No se pudo importar el CSV de prueba.");
            string rutaSoloCabecera = $"{CarpetaPerfiles}/{PerfilSoloCabecera}.asset";
            if (AssetDatabase.LoadAssetAtPath<PerfilEjercicio>(rutaSoloCabecera) == null)
                Exigir(AssetDatabase.CopyAsset($"{CarpetaPerfiles}/Sentadilla.asset", rutaSoloCabecera),
                    "No se pudo duplicar Sentadilla para el CSV vacío.");
            var soloCabecera = AssetDatabase.LoadAssetAtPath<PerfilEjercicio>(rutaSoloCabecera);
            var soloCabeceraSerializado = new SerializedObject(soloCabecera);
            soloCabeceraSerializado.FindProperty("nombre").stringValue = PerfilSoloCabecera;
            soloCabeceraSerializado.FindProperty("referenciaCsv").objectReferenceValue = csvVacio;
            soloCabeceraSerializado.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Exigir(!soloCabecera.TryValidarReferencia(out string errorCabecera) &&
                errorCabecera.Contains(PerfilSoloCabecera) && errorCabecera.Contains("solo tiene cabecera"),
                "El catálogo aceptó un CSV de referencia sin muestras.");

            string nuevo = $"{CarpetaPerfiles}/Flexion de prueba.asset";
            if (AssetDatabase.LoadAssetAtPath<PerfilEjercicio>(nuevo) == null)
                Exigir(AssetDatabase.CopyAsset($"{CarpetaPerfiles}/Press banca plano.asset", nuevo),
                    "No se pudo crear un perfil de calistenia para el banco.");
            var nuevoSerializado = new SerializedObject(AssetDatabase.LoadAssetAtPath<PerfilEjercicio>(nuevo));
            nuevoSerializado.FindProperty("nombre").stringValue = "Flexión de prueba";
            nuevoSerializado.FindProperty("familia").stringValue = "Calistenia";
            nuevoSerializado.FindProperty("admiteSinCargaExterna").boolValue = false;
            nuevoSerializado.ApplyModifiedPropertiesWithoutUndo();
            string largo = $"{CarpetaPerfiles}/Variante larga.asset";
            if (AssetDatabase.LoadAssetAtPath<PerfilEjercicio>(largo) == null)
                Exigir(AssetDatabase.CopyAsset($"{CarpetaPerfiles}/Sentadilla.asset", largo), "Falta la variante larga.");
            var largoSerializado = new SerializedObject(AssetDatabase.LoadAssetAtPath<PerfilEjercicio>(largo));
            largoSerializado.FindProperty("nombre").stringValue = PerfilLargo;
            largoSerializado.FindProperty("familia").stringValue = FamiliaLarga;
            largoSerializado.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            if (TamanoOverlay == null) VerificarEmpaquetado();
        }
        EditorSceneManager.OpenScene($"Assets/Scenes/{Menu}.unity");
        SessionState.SetBool("H009", true);
        EditorApplication.EnterPlaymode();
    }

    private static void Inicio()
    {
        Exigir(TextoInicio("Identidad de la aplicación").text ==
            "SINCO  <color=#A9BAC8>/  Estudio de movimiento</color>",
            "Inicio no muestra la marca SINCO.");
        Exigir(Selector().value == 0 && ConfigurarEscenaEjercicio.LeerSeleccion() == null &&
            !Selector().options.Any(opcion => opcion.text.Contains(PerfilSinCsv) ||
                opcion.text.Contains(PerfilSoloCabecera)),
            "El menú debe rechazar los perfiles sin CSV o con solo cabecera y volver a manual.");
        string[] catalogo = Selector().options.Select(opcion => opcion.text).ToArray();
        Exigir(catalogo.Count(opcion => opcion.StartsWith("Empuje · ", StringComparison.Ordinal)) == 3 &&
            catalogo.Contains("Sentadilla · Sentadilla") && catalogo.Contains("Bisagra de cadera · Peso muerto") &&
            catalogo.Contains("Calistenia · Flexión de prueba"), "El catálogo no agrupó o no cargó los perfiles.");
        Exigir(!Carga().gameObject.activeSelf, "El modo manual no debe sugerir una condición de carga.");
        var selector = Selector();
        var preparar = GameObject.Find("Preparar captura").GetComponent<Button>();
        var comparar = GameObject.Find("Comparar archivos").GetComponent<Button>();
        var probar = GameObject.Find("Probar sin sensores").GetComponent<Button>();
        var salir = GameObject.Find("Salir").GetComponent<Button>();
        Exigir(TextoInicio("Ejercicio seleccionado").text == "Configuración manual" &&
            TextoInicio("Familia del ejercicio").text.Contains("configuración de sensores") &&
            selector.GetComponentInChildren<TMP_Text>().text == "Cambiar perfil de ejercicio" &&
            EventSystem.current.currentSelectedGameObject == selector.gameObject, "El modo manual o su foco inicial faltan.");
        VerificarDisposicionInicio("manual");
        MoverFoco(MoveDirection.Down, preparar);
        MoverFoco(MoveDirection.Right, comparar);
        MoverFoco(MoveDirection.Down, salir);
        MoverFoco(MoveDirection.Down, selector);
        SometerFoco(selector);
        var lista = VerificarListaInicio(selector);
        var opciones = lista.content.GetComponentsInChildren<Toggle>();
        Exigir(opciones.Length == catalogo.Length && EventSystem.current.currentSelectedGameObject == opciones[0].gameObject,
            "La lista no da foco a la selección actual.");
        for (int i = 1; i < opciones.Length; i++)
            MoverFoco(MoveDirection.Down, opciones[i]);
        Siguiente(Menu, () =>
        {
            Exigir(Contiene(RectEnPantalla(lista.viewport), RectEnPantalla((RectTransform)opciones.Last().transform)),
                "El teclado llega a una opción que queda recortada por la lista.");
            VerificarPuntero(opciones.Last());
            VerificarTextoInicio(opciones.Last().GetComponentsInChildren<TMP_Text>()
                .Single(texto => texto.text.Contains(PerfilLargo)));
            SometerFoco(opciones.Last());
            Siguiente(Menu, () =>
            {
                Exigir(ConfigurarEscenaEjercicio.LeerSeleccion().Nombre == PerfilLargo &&
                    TextoInicio("Ejercicio seleccionado").text == PerfilLargo &&
                    TextoInicio("Familia del ejercicio").text == $"Familia: {FamiliaLarga}" &&
                    EventSystem.current.currentSelectedGameObject == selector.gameObject,
                    "Elegir la opción con el teclado no actualizó familia, ejercicio, preferencia y foco.");
                VerificarDisposicionInicio("perfil largo");
                MoverFoco(MoveDirection.Down, Carga());
                SometerFoco(Carga());
                var condiciones = VerificarListaInicio(Carga()).content.GetComponentsInChildren<Toggle>();
                MoverFoco(MoveDirection.Down, condiciones[1]);
                SometerFoco(condiciones[1]);
                Siguiente(Menu, () =>
                {
                    Exigir(Carga().captionText.text == "Sin carga externa" &&
                        ConfigurarEscenaEjercicio.SinCargaExterna(ConfigurarEscenaEjercicio.LeerSeleccion()),
                        "La condición de carga no quedó visible o no se aplicó.");
                    SometerFoco(Carga());
                    var actual = EventSystem.current.currentSelectedGameObject;
                    Exigir(ExecuteEvents.Execute(actual, new BaseEventData(EventSystem.current), ExecuteEvents.cancelHandler) &&
                        EventSystem.current.currentSelectedGameObject == Carga().gameObject && Carga().value == 1,
                        "Cancelar la lista debe conservar la condición y devolver el foco.");
                    Debug.Log("[H-021] PASS perfil, condición, foco, scroll y geometría de Inicio");
                    if (TamanoOverlay == null) VerificarVariantes(0);
                    else
                    {
                        PrepararTeclado();
                        var modo = VerificarBotonVentana();
                        VerificarContrasteBoton(preparar, new Color32(16, 29, 43, 255));
                        ProbarRecorridoTab(new Selectable[] { selector, Carga(), preparar, comparar, probar,
                            GameObject.Find("Historial").GetComponent<Button>(), modo, salir },
                            () =>
                            {
                                InputSystem.RemoveDevice(tecladoCaptura);
                                Application.runInBackground = ejecucionEnSegundoPlano;
                                Carga().Select();
                                NavegarDesdeOverlay();
                            },
                            () => ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(Application.dataPath),
                                "..", $"inicio-foco-{TamanoOverlay}.png")));
                    }
                });
            });
        });
    }

    private static TMP_Text TextoInicio(string nombre) => GameObject.Find(nombre).GetComponent<TMP_Text>();

    private static void PrepararOverlay()
    {
        Exigir(!Application.isBatchMode, "El batch conserva Screen en 640x480. Usa el escritorio aislado del banco.");
        resolucionOverlay = TamanoOverlay switch
        {
            "640x480" => new Vector2Int(640, 480),
            "1536x864" => new Vector2Int(1536, 864),
            "3840x1080" => new Vector2Int(3840, 1080),
            _ => throw new ArgumentException($"Resolución no prevista: {TamanoOverlay}.")
        };
        const BindingFlags instancia = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        const BindingFlags estatico = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        var editor = typeof(EditorWindow).Assembly;
        var tipoVista = editor.GetType("UnityEditor.GameView", true);
        var tipoTamanos = editor.GetType("UnityEditor.GameViewSizes", true);
        var tamanos = tipoTamanos.BaseType.GetProperty("instance", estatico).GetValue(null);
        var grupo = tipoTamanos.GetProperty("currentGroup", instancia).GetValue(tamanos);
        var tipoGrupo = grupo.GetType();
        var tipoTamano = editor.GetType("UnityEditor.GameViewSize", true);
        var fijo = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType", true), "FixedResolution");
        var tamano = Activator.CreateInstance(tipoTamano, instancia, null,
            new object[] { fijo, resolucionOverlay.x, resolucionOverlay.y, $"MoCap {TamanoOverlay}" }, null);
        int indice = (int)tipoGrupo.GetMethod("GetTotalCount", instancia).Invoke(grupo, null);
        // No llamar SaveToHDD: el tamaño personalizado solo vive en este proceso de prueba.
        tipoGrupo.GetMethod("AddCustomSize", instancia).Invoke(grupo, new[] { tamano });
        var vista = EditorWindow.GetWindow(tipoVista, false, null, true);
        tipoVista.GetMethod("SizeSelectionCallback", instancia).Invoke(vista, new object[] { indice, null });
        vista.Repaint();
        Siguiente(Menu, GuiaAngularH065 ? ProbarGuiaAngularH065 : HistorialH064 ? IniciarHistorial :
            OverlayComparacion ? AbrirComparacionH024 : OverlayCaptura ? ProbarOverlayCaptura : Inicio);
    }

    private static bool VerificarOverlayReal(Canvas canvas, string etiqueta)
    {
        Exigir(canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.worldCamera == null,
            "La escena debe conservar el Canvas Overlay real, sin una cámara asignada.");
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)canvas.transform;
        var esperado = new Rect(Vector2.zero, resolucionOverlay);
        Rect pantalla = RectEnPantalla(rect);
        if (Screen.width != resolucionOverlay.x || Screen.height != resolucionOverlay.y ||
            canvas.pixelRect != esperado || Vector2.Distance(pantalla.min, esperado.min) > 0.5f ||
            Vector2.Distance(pantalla.max, esperado.max) > 0.5f)
        {
            Exigir(!overlayComprobado && EditorApplication.timeSinceStartup < limite,
                $"Overlay {TamanoOverlay}: Screen={Screen.width}x{Screen.height}, pixelRect={canvas.pixelRect}, rect en pantalla={pantalla}.");
            return false;
        }
        overlayComprobado = true;
        Debug.Log($"{etiqueta} Overlay real: Screen={Screen.width}x{Screen.height}, pixelRect={canvas.pixelRect}, " +
            $"Canvas rect={rect.rect}, escala={canvas.scaleFactor}, esquinas en pantalla={pantalla}");
        return true;
    }

    private static void NavegarDesdeOverlay()
    {
        var preparar = GameObject.Find("Preparar captura").GetComponent<Button>();
        MoverFoco(MoveDirection.Down, preparar);
        SometerFoco(preparar);
        Siguiente(Captura, () =>
        {
            Exigir(Buscar<GestorConfiguracionInicial>().PerfilAplicado.Nombre == PerfilLargo &&
                Buscar<GrabadorDatosCSV>().SinCargaExterna, "El CTA no abrió Captura con el perfil y la carga seleccionados.");
            Pulsar("IrAlMenuPrincipal");
            Siguiente(Menu, () =>
            {
                var carga = Carga();
                var captura = GameObject.Find("Preparar captura").GetComponent<Button>();
                var comparar = GameObject.Find("Comparar archivos").GetComponent<Button>();
                Exigir(TextoInicio("Ejercicio seleccionado").text == PerfilLargo &&
                    carga.captionText.text == "Sin carga externa", "Inicio no recuperó el perfil y su condición.");
                MoverFoco(MoveDirection.Down, carga);
                MoverFoco(MoveDirection.Down, captura);
                MoverFoco(MoveDirection.Right, comparar);
                VerificarPuntero(comparar);
                SometerFoco(comparar);
                Siguiente(Comparacion, () =>
                {
                    var comparador = Buscar<ComparadorSesionesMoCap>();
                    var perfil = ConfigurarEscenaEjercicio.LeerSeleccion();
                    Exigir(comparador.inputArchivoBase.text == perfil.referenciaCsv.name + ".csv" &&
                        string.IsNullOrEmpty(comparador.inputArchivoComparar.text),
                        "Comparar archivos no abrió una selección nueva con la referencia vigente.");
                    Debug.Log($"[H-021] PASS Overlay {TamanoOverlay}: raycasts, foco, selección, cancelación, Captura y Comparación");
                    comparador.IrAlMenuPrincipal();
                    Siguiente(Menu, () => ProbarDemostracion(perfil));
                });
            });
        });
    }

    private static void ProbarDemostracion(PerfilEjercicio perfil)
    {
        var probar = GameObject.Find("Probar sin sensores").GetComponent<Button>();
        probar.Select();
        SometerFoco(probar);
        Siguiente(Comparacion, () =>
        {
            var comparador = Buscar<ComparadorSesionesMoCap>();
            string referencia = comparador.inputArchivoBase.text;
            string evaluada = comparador.inputArchivoComparar.text;
            var origenRef = TextoInicio("Procedencia de Referencia");
            var origenEval = TextoInicio("Procedencia de Sesión evaluada");
            Exigir(referencia == "Ejemplo sintetico - Press banca.csv" &&
                evaluada == "Demo evaluada - Press banca.csv" &&
                origenRef.text.Contains("demostración") && origenEval.text.Contains("demostración"),
                "Faltan los archivos distintos de la demo o sus procedencias.");
            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(Application.dataPath), "..",
                $"demo-archivos-{TamanoOverlay}.png"));
            Siguiente(Comparacion, ProbarCambios);

            void ProbarCambios()
            {
                comparador.SeleccionarArchivoBaseUI();
                comparador.SeleccionarArchivoCompararUI();
                Exigir(comparador.inputArchivoBase.text == referencia && comparador.inputArchivoComparar.text == evaluada &&
                    origenRef.text.Contains("demostración") && origenEval.text.Contains("demostración"),
                    "Cancelar el selector perdió la selección o la procedencia de demo.");
                comparador.inputArchivoComparar.text = "Toma propia.csv";
                Exigir(origenRef.text.Contains("demostración") && origenEval.text == "Ruta escrita",
                    "Sustituir un CSV de demo cambió la procedencia equivocada.");
                comparador.inputArchivoBase.text = "";
                comparador.inputArchivoBase.text = referencia;
                Exigir(origenRef.text == "Ruta escrita", "El nombre por sí solo no debe recuperar la demo.");
                comparador.IrAlMenuPrincipal();
                Siguiente(Menu, () =>
                {
                    Exigir(ConfigurarEscenaEjercicio.LeerSeleccion() == perfil &&
                        ConfigurarEscenaEjercicio.SinCargaExterna(perfil) && Carga().value == 1,
                        "La demo cambió el perfil o la condición de la sesión.");
                    GameObject.Find("Comparar archivos").GetComponent<Button>().onClick.Invoke();
                    Siguiente(Comparacion, () =>
                    {
                        var manual = Buscar<ComparadorSesionesMoCap>();
                        Exigir(manual.inputArchivoBase.text == perfil.referenciaCsv.name + ".csv" &&
                            manual.inputArchivoComparar.text == "" &&
                            TextoInicio("Procedencia de Referencia").text.StartsWith("Demo del perfil: ") &&
                            TextoInicio("Procedencia de Sesión evaluada").text == "",
                            "Comparar archivos arrastró la demo anterior.");
                        Debug.Log($"[H-046] PASS Inicio y selección {TamanoOverlay}");
                        Terminar(0);
                    });
                });
            }
        });
    }

    private static void VerificarDisposicionInicio(string estado)
    {
        var selector = Selector();
        var controles = new Selectable[] { selector, Carga(), GameObject.Find("Preparar captura").GetComponent<Button>(),
            GameObject.Find("Comparar archivos").GetComponent<Button>(), GameObject.Find("Probar sin sensores").GetComponent<Button>(),
            GameObject.Find("Salir").GetComponent<Button>(), GameObject.Find("Historial").GetComponent<Button>(),
            VerificarBotonVentana() }
            .Where(control => control.isActiveAndEnabled).ToArray();
        var textos = new[] { "Identidad de la aplicación", "Ejercicio seleccionado", "Familia del ejercicio",
                "Ayuda de demostración", "Ayuda de carga" }
            .Where(nombre => GameObject.Find(nombre) != null)
            .Select(TextoInicio).ToArray();
        var zonas = controles.Select(control => (RectTransform)control.transform)
            .Concat(textos.Select(texto => texto.rectTransform)).ToArray();
        Canvas.ForceUpdateCanvases();
        foreach (var texto in textos.Concat(controles.Select(control => control.GetComponentInChildren<TMP_Text>())))
            VerificarTextoInicio(texto);
        VerificarResoluciones(selector.GetComponentInParent<CanvasScaler>(), (resolucion, rect, origen) =>
        {
            Rect pantalla = new Rect(Vector2.zero, resolucion);
            var cajas = zonas.Select(rect).ToArray();
            for (int i = 0; i < cajas.Length; i++)
                Exigir(Contiene(pantalla, cajas[i]) && !cajas.Skip(i + 1).Any(otra => otra.Overlaps(cajas[i])),
                    $"{origen} {resolucion}: {zonas[i].name} fuera de pantalla o solapado.");
            Exigir(Mathf.Abs(cajas[0].center.x - pantalla.center.x) < 0.5f &&
                Mathf.Abs(cajas[0].xMin - rect(textos[1].rectTransform).xMin) < 0.5f,
                $"{origen} {resolucion}: el selector y el encabezado no comparten margen izquierdo.");
            Debug.Log($"[H-021] {origen} {resolucion.x}x{resolucion.y}: Inicio ({estado}) centrado y sin cruces.");
        });
        foreach (var control in controles)
            VerificarPuntero(control);
    }

    private static void VerificarTextoInicio(TMP_Text texto)
    {
        texto.ForceMeshUpdate();
        Exigir(!texto.isTextTruncated && texto.textInfo.characterInfo.Take(texto.textInfo.characterCount).Any(c => c.isVisible) &&
            texto.textBounds.size.x <= texto.rectTransform.rect.width && texto.textBounds.size.y <= texto.rectTransform.rect.height,
            $"Texto truncado o invisible en Inicio: «{texto.text}», " +
            $"límites {texto.textBounds.size}, espacio {texto.rectTransform.rect.size}.");
    }

    private static ScrollRect VerificarListaInicio(TMP_Dropdown selector)
    {
        Canvas.ForceUpdateCanvases();
        var lista = selector.GetComponentsInChildren<ScrollRect>().Single();
        VerificarResoluciones(selector.GetComponentInParent<CanvasScaler>(), (resolucion, rect, origen) =>
        {
            var campo = rect((RectTransform)selector.transform);
            var menu = rect((RectTransform)lista.transform);
            Exigir(Contiene(new Rect(Vector2.zero, resolucion), menu) && campo.yMin > menu.yMax &&
                Contiene(menu, rect(lista.viewport)) && Mathf.Abs(campo.xMin - menu.xMin) < 0.5f,
                $"{origen} {resolucion}: la lista de {selector.name} cruza el selector o rebasa la pantalla.");
            Debug.Log($"[H-021] {origen} {resolucion.x}x{resolucion.y}: lista {selector.name} {menu}.");
        });
        return lista;
    }

    private static void VerificarVariantes(int indice)
    {
        string[] variantes = { "Press banca inclinado", "Press de hombros de pie", "Peso muerto", "Flexión de prueba" };
        if (indice == variantes.Length)
        {
            ProbarBanca();
            return;
        }

        string nombre = variantes[indice];
        Elegir(nombre);
        Exigir(Carga().gameObject.activeSelf == (indice < 3), "La opción de carga debe seguir el asset.");
        var botonCaptura = GameObject.Find("Preparar captura").GetComponent<Button>();
        botonCaptura.Select();
        SometerFoco(botonCaptura);
        Siguiente(Captura, () =>
        {
            VerificarCaptura(indice == 2 ? SlotsSentadilla : SlotsBanca, nombre);
            Pulsar("IrAlMenuPrincipal");
            Siguiente(Menu, () =>
            {
                var referencia = ConfigurarEscenaEjercicio.LeerSeleccion().referenciaCsv;
                var botonComparar = GameObject.Find("Comparar archivos").GetComponent<Button>();
                botonComparar.Select();
                SometerFoco(botonComparar);
                Siguiente(Comparacion, () =>
                {
                    var comparador = Buscar<ComparadorSesionesMoCap>();
                    Exigir(comparador.inputArchivoBase.text == referencia.name + ".csv" &&
                        TextoInicio("Procedencia de Referencia").text.StartsWith("Demo del perfil:"),
                        "No se entregó o etiquetó la referencia.");
                    Pulsar("IrAlMenuPrincipal");
                    Siguiente(Menu, () => VerificarVariantes(indice + 1));
                });
            });
        });
    }

    private static void ProbarBanca()
    {
        Elegir("Press banca plano");
        Carga().value = 1;
        Pulsar("IrATomarDatos");
        Siguiente(Captura, () =>
        {
            VerificarCaptura(SlotsBanca, "Press banca plano");
            var avatar = Buscar<ControladorHuesosMoCap>();
            Exigir(TieneOffset(avatar, HumanBodyBones.LeftUpperArm), "No se recuperó el vínculo de montaje de prueba.");
            Exigir(Buscar<GrabadorDatosCSV>().SinCargaExterna, "No se entregó la condición de la sesión.");
            var conexion = Buscar<Conexion>();
            var slot = conexion.configuracionSensores.ObtenerSensorPorNombre("Brazo Izquierdo");
            InyectarTrama(conexion, slot.MacAddress);
            Exigir(conexion.SensoresActivos[slot.MacAddress] != null, "No entró la trama de prueba.");
            var fila = GameObject.Find("FilaMac_Brazo Izquierdo").GetComponent<FilaConfiguracionSensor>();
            fila.inputFieldMac.text = "02:00:00:00:00:02";
            Pulsar("GuardarCambiosEIniciar");
            Exigir(!TieneOffset(avatar, HumanBodyBones.LeftUpperArm), "El montaje quedó asociado a otra MAC.");
            Siguiente(Captura, DespuesDeGuardarBanca);
        });
    }

    private static void DespuesDeGuardarBanca()
    {
        Exigir(Buscar<GestorUI_MoCap>().contenedorPaneles.childCount == 6, "No se crearon los seis paneles de banca.");
        Exigir(TextoInicio("Paso Captura").text == "Captura" &&
            TextoInicio("Ejercicio de captura").text == "Press banca plano" &&
            TextoInicio("Condición de captura").text == "Sin carga externa",
            "Captura no muestra el paso, el perfil aplicado y su condición de carga.");
        var grabador = Buscar<GrabadorDatosCSV>();
        var conexion = Buscar<Conexion>();
        VerificarAvatarCaptura();
        VerificarFocoVisible(grabador.textoBotonGrabacion.GetComponentInParent<Button>());
        Exigir(TextoInicio("Estado de señal").text == "Sin señal · 0/6", "El estado sin señal no usa las seis asignaciones.");
        string mac = conexion.configuracionSensores.ObtenerSensorPorNombre("Brazo Izquierdo").MacAddress;

        InyectarTrama(conexion, "02:00:00:00:FF:01");
        Pulsar("ToggleGrabacion");
        Exigir(!grabador.estaGrabando && !Directory.GetFiles(Registros(), "SesionMoCap_*").Any(),
            "Se permitió grabar con una MAC sin asignar como única fuente de datos.");

        string antebrazo = conexion.configuracionSensores.ObtenerSensorPorNombre("Antebrazo Izquierdo").MacAddress;
        InyectarTrama(conexion, mac);
        InyectarDatosSerie(conexion, $"{{{antebrazo},0.707107,0,0,0.707107}}");
        float inicio = Time.time;
        Pulsar("ToggleGrabacion");
        Exigir(grabador.estaGrabando, "Se rechazaron dos sensores asignados con señal.");
        Exigir(DiagnosticoSerieSimulado.SaturarColaParaDiagnostico(conexion, "02:00:00:00:FF:01"),
            "El hilo de serie no recortó la cola de prueba.");
        Siguiente(Captura, () =>
        {
            Exigir(grabador.textoBotonGrabacion.text == "Detener" &&
                TextoInicio("Estado de señal").text == "Señal parcial · 2/6" &&
                !GameObject.Find("Cambiar EJES").GetComponentInParent<Button>().interactable,
                "La captura activa no muestra Detener y la señal parcial o permitió editar ejes.");
            InyectarTrama(conexion, mac);
            InyectarDatosSerie(conexion, $"{{{antebrazo},0.707107,0,0,0.707107}}");
            float ultimaValida = conexion.UltimaVezVisto[mac];
            float corte = ultimaValida - inicio;
            // Deja que el grabador escriba filas posteriores a la última señal.
            Siguiente(Captura, () =>
            {
                // La trama de recuperación ya está disponible cuando Captura evalúa la brecha.
                InyectarTrama(conexion, mac);
                conexion.UltimaVezVisto[mac] = ultimaValida + 0.251f;
                InyectarDatosSerie(conexion, $"{{{antebrazo},0.707107,0,0,0.707107}}");
                InyectarTrama(conexion, conexion.configuracionSensores.ObtenerSensorPorNombre("Pecho").MacAddress);
                EsperarEnCaptura(() => !grabador.Ocupado, () =>
                {
                    Exigir(!grabador.estaGrabando, "Se siguió grabando tras perder un sensor de la toma.");
                    string ruta = Directory.GetFiles(Registros(), "SesionMoCap_*.csv").Single();
                    var filas = File.ReadAllLines(ruta);
                    var columnas = filas[0].Split(',');
                    Exigir(filas.Length > 1 && columnas.Length == 9 && columnas[1] == "Codo_Izq(deg)" &&
                        columnas[2] == "Brazo_Izquierdo_EulerX(deg)" &&
                        columnas[5] == "Antebrazo_Izquierdo_EulerX(deg)" &&
                        columnas[8] == "SinCargaExterna" && filas.Skip(1).All(fila => fila.EndsWith(",1")),
                        "El CSV incluyó ángulos o sensores ajenos a la toma, o perdió el tramo válido.");
                    var cultura = System.Globalization.CultureInfo.InvariantCulture;
                    Exigir(filas.Skip(1).All(fila => float.Parse(fila.Split(',')[0], cultura) <= corte + 0.00051f),
                        "Quedaron filas posteriores a la última lectura del segmento perdido.");
                    Exigir(filas.Skip(1).Select(fila => fila.Split(',')).Any(valores =>
                        valores.Skip(5).Take(3).Any(valor => Mathf.Abs(float.Parse(valor, cultura)) > 1f)),
                        "Se perdió el Euler no nulo de una orientación válida.");
                    Exigir(CompararCaptura().isActiveAndEnabled && TextoGuardado().Contains("Tramo guardado") &&
                        TextoGuardado().Contains("Falta: Brazo Izquierdo") &&
                        TextoInicio("Estado de señal").text == "Señal parcial · 3/6",
                        "Una muestra fresca ocultó el corte de un segmento que ya había perdido señal.");
                    var diagnostico = LeerDiagnostico(ruta, conexion.portName, "Falta: Brazo Izquierdo");
                    var descartes = diagnostico.descartesPlayer;
                    Exigir(diagnostico.filasRecortadas > 0 && diagnostico.sensores.Length == 2 &&
                        Aceptadas(diagnostico, "Brazo Izquierdo", mac) == 2 &&
                        Aceptadas(diagnostico, "Antebrazo Izquierdo", antebrazo) == 2 &&
                        descartes.lineasExcedidas == 2 && descartes.lineasPorSaturacion == 113 &&
                        descartes.rechazosDecodificador == 1 && descartes.rechazosCuaternion == 1 &&
                        descartes.excepcionesProcesamiento == 1 &&
                        descartes.lineasPorReinicio == 0 && descartes.lineasAlCerrar == 0 && descartes.fragmentosAlCerrar == 0,
                        "El sidecar no distinguió pérdida selectiva, avisos, ensamblado, cola y rechazos.");
                    Debug.Log("[H-053] PASS perdida selectiva y descartes diferenciados");
                    conexion.UltimaVezVisto.Clear();
                    Pulsar("ToggleGrabacion");
                    VerificarIntentoFallido("Sin señal", () => ProbarSinMuestras(conexion, mac));
                }, "publicación asíncrona del tramo recortado");
            });
        });
    }

    private static void ProbarSinMuestras(Conexion conexion, string mac)
    {
        InyectarTrama(conexion, mac);
        Pulsar("ToggleGrabacion");
        Pulsar("ToggleGrabacion");
        VerificarIntentoFallido("Sin muestras", () =>
        {
            if (OmitirMontaje)
                ProbarDiagnosticoNominal(conexion, mac, conexion.configuracionSensores.ObtenerSensorPorNombre("Antebrazo Izquierdo").MacAddress);
            else
                ProbarPerdidaOrientacion(conexion, mac);
        });
    }

    private static void ProbarPerdidaOrientacion(Conexion conexion, string mac)
    {
        string clave = $"MoCap_MontajeV1_Brazo Izquierdo_LeftUpperArm_{mac}";
        PlayerPrefs.SetString(clave, MontajeDePrueba);
        Buscar<GestorConfiguracionInicial>().GuardarCambiosEIniciar();
        EsperarEnCaptura(() => TextoInicio("Estado del puerto en captura").text.Contains("abierto"), () =>
        {
            var grabador = Buscar<GrabadorDatosCSV>();
            string antebrazo = conexion.configuracionSensores.ObtenerSensorPorNombre("Antebrazo Izquierdo").MacAddress;
            Exigir(TieneOffset(Buscar<ControladorHuesosMoCap>(), HumanBodyBones.LeftUpperArm),
                "No se cargó el montaje para la prueba de pérdida de orientación.");
            InyectarTrama(conexion, mac);
            InyectarTrama(conexion, antebrazo);
            Pulsar("ToggleGrabacion");
            Siguiente(Captura, () =>
            {
                InyectarTrama(conexion, mac);
                InyectarDatosSerie(conexion, $"{{{antebrazo},0.707107,0,0,0.707107}}");
                Siguiente(Captura, () =>
                {
                    InyectarDatosSerie(conexion, $"{{{mac},516,0,0,0,0,0,0,20,10,30,25}}");
                    InyectarTrama(conexion, antebrazo);
                    EsperarEnCaptura(() => !grabador.Ocupado, () =>
                    {
                        Exigir(!grabador.estaGrabando && File.Exists(grabador.RutaSesionGuardada) &&
                            TextoGuardado().Contains("Sin orientación: Brazo Izquierdo") &&
                            TextoInicio("Estado de señal").text == "Señal parcial · 2/6",
                            "Una trama reciente que el avatar no puede aplicar contaminó la toma.");
                        PlayerPrefs.DeleteKey(clave);
                        Buscar<GestorConfiguracionInicial>().GuardarCambiosEIniciar();
                        EsperarEnCaptura(() => TextoInicio("Estado del puerto en captura").text.Contains("abierto"),
                            () => ProbarDiagnosticoNominal(conexion, mac, antebrazo), "reapertura tras retirar el montaje de prueba");
                    }, "guardado tras perder orientación");
                });
            });
        }, "conexión con montaje de prueba");
    }

    private static void ProbarDiagnosticoNominal(Conexion conexion, string brazo, string antebrazo)
    {
        var grabador = Buscar<GrabadorDatosCSV>();
        InyectarTrama(conexion, brazo);
        InyectarTrama(conexion, antebrazo);
        Pulsar("ToggleGrabacion");
        Siguiente(Captura, () =>
        {
            InyectarTrama(conexion, brazo);
            InyectarTrama(conexion, antebrazo);
            Pulsar("ToggleGrabacion");
            EsperarEnCaptura(() => CompararCaptura().isActiveAndEnabled, () =>
            {
                var diagnostico = LeerDiagnostico(grabador.RutaSesionGuardada, conexion.portName, "Normal");
                var descartes = diagnostico.descartesPlayer;
                Exigir(diagnostico.sensores.Length == 2 && Aceptadas(diagnostico, "Brazo Izquierdo", brazo) == 1 &&
                    Aceptadas(diagnostico, "Antebrazo Izquierdo", antebrazo) == 1 && diagnostico.filasRecortadas == 0 &&
                    descartes.lineasExcedidas == 0 && descartes.fragmentosAlCerrar == 0 &&
                    descartes.lineasPorSaturacion == 0 && descartes.lineasPorReinicio == 0 && descartes.lineasAlCerrar == 0 &&
                    descartes.rechazosDecodificador == 0 && descartes.rechazosCuaternion == 0 && descartes.excepcionesProcesamiento == 0,
                    "La captura nominal contó tramas ajenas, descartó muestras o arrastró descartes de otra toma.");
                Debug.Log("[H-053] PASS nominal sin descartes");
                ProbarPausaCaptura(conexion, brazo, antebrazo);
            }, "guardado del diagnóstico nominal");
        });
    }

    private static void ProbarPausaCaptura(Conexion conexion, string brazo, string antebrazo)
    {
        PuertoSerieSimulado.FlujoContinuo = TramaICM(brazo) + TramaICM(antebrazo);
        EsperarEnCaptura(() => conexion.TryObtenerLecturaReciente(brazo, 0.1f, out _) &&
            conexion.TryObtenerLecturaReciente(antebrazo, 0.1f, out _), () =>
        {
            var grabador = Buscar<GrabadorDatosCSV>();
            Pulsar("ToggleGrabacion");
            Siguiente(Captura, () =>
            {
                Exigir(grabador.estaGrabando, "No se inició la toma para probar la pausa.");
                System.Threading.Thread.Sleep(320);
                EsperarEnCaptura(() => !grabador.Ocupado, () =>
                {
                    PuertoSerieSimulado.FlujoContinuo = null;
                    Exigir(!grabador.estaGrabando && File.Exists(grabador.RutaSesionGuardada) &&
                        TextoGuardado().Contains("Pausa en la captura") && !TextoGuardado().Contains("Falta:"),
                        "Una pausa del hilo principal se confundió con pérdida de los sensores.");
                    Exigir(LeerDiagnostico(grabador.RutaSesionGuardada, conexion.portName, "Pausa en la captura")
                        .duracionObservadaSegundos >= 0.32, "El diagnóstico excluyó la pausa de la ventana.");
                    ProbarFalloDiagnostico(conexion, brazo, antebrazo);
                }, "guardado tras una pausa");
            });
        }, "tráfico continuo para probar una pausa del Editor");
    }

    private static void VerificarIntentoFallido(string estado, Action siguiente)
    {
        Siguiente(Captura, () =>
        {
            var grabador = Buscar<GrabadorDatosCSV>();
            CompararCaptura().onClick.Invoke();
            Exigir(!grabador.estaGrabando && grabador.RutaSesionGuardada == null &&
                !CompararCaptura().gameObject.activeInHierarchy && TextoGuardado().Contains(estado) &&
                Directory.GetFiles(Registros(), "SesionMoCap_*.csv").Length == 1 &&
                Directory.GetFiles(Registros(), "*.diagnostico.json").Length == 1,
                $"Un intento fallido no se aisló de la sesión anterior: {TextoGuardado()}");
            if (estado == "Sin muestras") Debug.Log("[H-053] PASS sin archivos por falta de senal o muestras");
            siguiente();
        });
    }

    private static void ProbarNavegacionDirecta(Conexion conexion, string mac)
    {
        var grabador = Buscar<GrabadorDatosCSV>();
        InyectarTrama(conexion, mac);
        InyectarTrama(conexion, conexion.configuracionSensores.ObtenerSensorPorNombre("Antebrazo Izquierdo").MacAddress);
        Pulsar("ToggleGrabacion");
        Siguiente(Captura, () =>
        {
            Exigir(!CompararCaptura().gameObject.activeInHierarchy, "La acción apareció durante la grabación.");
            CompararCaptura().onClick.Invoke();
            Buscar<Controlador_paneles>().RegresarAConfiguracion();
            Exigir(grabador.estaGrabando && TextoGuardado().StartsWith("Grabando"), "La navegación permitió abandonar una grabación activa.");
            ProbarGuardadoAsincrono(grabador);
        });
    }

    private static void ProbarFalloDiagnostico(Conexion conexion, string brazo, string antebrazo)
    {
        var grabador = Buscar<GrabadorDatosCSV>();
        InyectarTrama(conexion, brazo);
        InyectarTrama(conexion, antebrazo);
        Pulsar("ToggleGrabacion");
        Siguiente(Captura, () =>
        {
            GuardadoCsvSimulado.ColisionarDiagnostico = true;
            Pulsar("ToggleGrabacion");
            EsperarEnCaptura(() => CompararCaptura().isActiveAndEnabled, () =>
            {
                string csv = grabador.RutaSesionGuardada;
                Exigir(File.Exists(csv) && File.ReadAllLines(csv).Length > 1 && !grabador.PuedeReintentarGuardado &&
                    TextoGuardado().Contains("No se pudo guardar el diagnóstico") &&
                    File.ReadAllText(RutaDiagnostico(csv)) == "Diagnostico de otro proceso" &&
                    !Directory.GetFiles(Registros(), "*.tmp").Any(),
                    "La carrera del sidecar alteró el CSV, el diagnóstico ajeno o su disponibilidad en Comparación.");
                Debug.Log("[H-053] PASS fallo auxiliar despues del CSV en una carrera de publicacion");
                ProbarNavegacionDirecta(conexion, brazo);
            }, "CSV comparable tras una colisión al publicar el sidecar");
        });
    }

    private static void ProbarGuardadoAsincrono(GrabadorDatosCSV grabador)
    {
        const BindingFlags privado = BindingFlags.Instance | BindingFlags.NonPublic;
        string id = (string)typeof(GrabadorDatosCSV).GetField("timestampSesionActual", privado).GetValue(grabador);
        var puedeCerrar = typeof(GrabadorDatosCSV).GetMethod("PuedeCerrarAplicacion", privado);
        string baseCsv = Path.Combine(Registros(), $"SesionMoCap_{id}.csv");
        string videos = Directory.CreateDirectory(Path.Combine(Application.dataPath, "../Videos")).FullName;
        string videoPrevio = Path.Combine(videos, $"MoCap_Video_{id}_1.mp4");
        string diagnosticoPrevio = Path.Combine(Registros(), $"SesionMoCap_{id}_2.diagnostico.json");
        string esperado = Path.Combine(Registros(), $"SesionMoCap_{id}_3.csv");
        var conexion = grabador.sistemaConexion;
        string brazo = conexion.configuracionSensores.ObtenerSensorPorNombre("Brazo Izquierdo").MacAddress;
        string antebrazo = conexion.configuracionSensores.ObtenerSensorPorNombre("Antebrazo Izquierdo").MacAddress;
        // Conserva una aceptación anterior al reinicio y cuenta lo descartado al vaciar la cola.
        InyectarTrama(conexion, brazo);
        Exigir(DiagnosticoSerieSimulado.SaturarColaParaDiagnostico(conexion, "02:00:00:00:FF:01"),
            "No se llenó la cola antes de reiniciar recepción.");
        DiagnosticoSerieSimulado.ReiniciarRecepcion(conexion);
        InyectarTrama(conexion, brazo);
        InyectarTrama(conexion, antebrazo);
        GuardadoCsvSimulado.FallarSiguiente = true;
        Pulsar("ToggleGrabacion");
        var desdeDetencion = System.Diagnostics.Stopwatch.StartNew();
        Exigir(!grabador.estaGrabando && grabador.Guardando && grabador.RutaSesionGuardada == null,
            "Detener no devolvió el control con un guardado pendiente.");
        EsperarEnCaptura(() => GuardadoCsvSimulado.Temporal != null, () =>
        {
            string temporal = GuardadoCsvSimulado.Temporal;
            byte[] contenido = File.ReadAllBytes(temporal);
            try
            {
                CompararCaptura().onClick.Invoke();
                Buscar<Controlador_paneles>().RegresarAConfiguracion();
                Exigir(grabador.Guardando && TextoGuardado().Contains("Guardando CSV") &&
                    !grabador.textoBotonGrabacion.GetComponentInParent<Button>().interactable &&
                    !CompararCaptura().isActiveAndEnabled && !(bool)puedeCerrar.Invoke(grabador, null) &&
                    Path.GetDirectoryName(temporal) == Registros() && !File.Exists(baseCsv) && !File.Exists(esperado) &&
                    !File.Exists(RutaDiagnostico(baseCsv)) && !File.Exists(RutaDiagnostico(esperado)),
                    "Se expuso una sesión incompleta o se permitió abandonar la escritura.");
            }
            finally
            {
                GuardadoCsvSimulado.PermitirPublicacion.Set();
            }

            EsperarEnCaptura(() => grabador.PuedeReintentarGuardado, () =>
            {
                var reintentar = grabador.textoBotonGrabacion.GetComponentInParent<Button>();
                Exigir(!File.Exists(temporal) && !File.Exists(baseCsv) && !File.Exists(RutaDiagnostico(baseCsv)) &&
                    grabador.RutaSesionGuardada == null &&
                    !CompararCaptura().isActiveAndEnabled && TextoGuardado().Contains("No se pudo guardar") &&
                    reintentar.interactable && grabador.textoBotonGrabacion.text == "Reintentar CSV" &&
                    GameObject.Find("Descartar CSV") != null && (bool)puedeCerrar.Invoke(grabador, null),
                    "El fallo dejó un CSV parcial, perdió el reintento o bloqueó el cierre.");
                File.WriteAllText(baseCsv, "CSV previo");
                File.WriteAllText(videoPrevio, "Vídeo previo");
                File.WriteAllText(diagnosticoPrevio, "Diagnóstico previo");
                // Estos eventos no se pueden incorporar al reintentar el guardado.
                InyectarTrama(conexion, brazo);
                InyectarDatosSerie(conexion, $"{{{antebrazo},1,2}}");
                System.Threading.Thread.Sleep(400);
                reintentar.Select();
                SometerFoco(reintentar);
                EsperarEnCaptura(() => CompararCaptura().isActiveAndEnabled, () =>
                {
                    Exigir(grabador.RutaSesionGuardada == esperado && contenido.SequenceEqual(File.ReadAllBytes(esperado)) &&
                        File.ReadAllText(baseCsv) == "CSV previo" && File.ReadAllText(videoPrevio) == "Vídeo previo" &&
                        GuardadoCsvSimulado.IdVideo == id + "_3" && File.ReadAllText(diagnosticoPrevio) == "Diagnóstico previo" &&
                        !Directory.GetFiles(Registros(), "*.tmp").Any(),
                        "Se modificaron los datos en el reintento, se pisó otro archivo o el vídeo recibió otro identificador.");
                    var diagnostico = LeerDiagnostico(esperado, conexion.portName, "Normal");
                    Exigir(diagnostico.filasRecortadas == 0 && Aceptadas(diagnostico, "Brazo Izquierdo", brazo) == 2 &&
                        Aceptadas(diagnostico, "Antebrazo Izquierdo", antebrazo) == 1 &&
                        diagnostico.descartesPlayer.lineasExcedidas == 2 &&
                        diagnostico.descartesPlayer.lineasPorSaturacion == 113 &&
                        diagnostico.descartesPlayer.lineasPorReinicio == 50 &&
                        diagnostico.descartesPlayer.rechazosDecodificador == 0 &&
                        diagnostico.duracionObservadaSegundos < desdeDetencion.Elapsed.TotalSeconds,
                        "El reintento incluyó actividad posterior, perdió contadores del reinicio o cambió la toma nominal.");
                    Debug.Log("[H-053] PASS reintento y colisiones con diagnostico nominal fijado al detener");
                    ProbarDisponibilidadCsv(esperado);
                }, "Comparar tras reintentar el guardado");
            }, "estado de fallo recuperable del CSV");
        }, "temporal completo sin publicar");
    }

    private static void ProbarDisponibilidadCsv(string ruta)
    {
        string retirada = Path.ChangeExtension(ruta, ".retirado");
        File.Move(ruta, retirada);
        EsperarEnCaptura(() => !CompararCaptura().isActiveAndEnabled && TextoGuardado().Contains("ya no está disponible"), () =>
        {
            Exigir(Buscar<GrabadorDatosCSV>().RutaSesionGuardada == ruta,
                "Retirar temporalmente el archivo perdió el vínculo con la sesión.");
            File.Move(retirada, ruta);
            EsperarEnCaptura(() => CompararCaptura().isActiveAndEnabled, () =>
            {
                Exigir(TextoGuardado().Contains("Sesión guardada") && TextoGuardado().Contains(Path.GetFileName(ruta)),
                    "Restaurar el CSV no recuperó el estado de la sesión.");
                Debug.Log("[H-029] PASS guardado, fallo, reintento, colisiones y disponibilidad del CSV.");
                ProbarCierreDeVideo(ruta);
            }, "Comparar después de restaurar el CSV");
        }, "ocultación de Comparar y aviso sin pulsar tras retirar el CSV");
    }

    private static void ProbarCierreDeVideo(string ruta)
    {
        Exigir(File.Exists(ruta) && ruta.Contains("Proyecto MoCap"), "No se escribió la sesión en la ruta con espacios.");
        var video = Buscar<GrabadorVideoMoCap>();
        var calibrar = GameObject.Find("Calibrar montaje (C)").GetComponent<Button>();
        var resultadoMontaje = TextoInicio("Resultado de montaje");
        string antes = resultadoMontaje.text;
        // Ejercita la espera real del grabador con un proceso sin vídeo ni acceso a sensores.
        var inicio = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/d /c more > nul")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true
        };
        var proceso = System.Diagnostics.Process.Start(inicio);
        string temporalVideo = Path.Combine(Registros(), "h031-temporal.mp4");
        string destinoVideo = Path.Combine(Registros(), "h031-existente.mp4");
        File.WriteAllText(temporalVideo, "toma nueva");
        File.WriteAllText(destinoVideo, "toma anterior");
        var espera = (IEnumerator)typeof(GrabadorVideoMoCap)
            .GetMethod("EsperarProcesoYRestaurarBoton", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(video, new object[] { proceso, temporalVideo, destinoVideo });
        video.StartCoroutine(espera);
        Siguiente(Captura, () =>
        {
            try
            {
                Exigir(video.Ocupado && !CompararCaptura().gameObject.activeInHierarchy &&
                    TextoGuardado().Contains("Finalizando vídeo"), "Comparación se ofrece antes del cierre del vídeo.");
                if (!OmitirMontaje)
                {
                    Exigir(!calibrar.interactable, "Calibrar montaje siguió habilitado durante el cierre del vídeo.");
                    calibrar.onClick.Invoke();
                }
                CompararCaptura().onClick.Invoke();
                Buscar<Controlador_paneles>().RegresarAConfiguracion();
            }
            finally
            {
                proceso.StandardInput.Close();
            }
            Siguiente(Captura, DespuesDelVideo);
        });

        void DespuesDelVideo()
        {
            if (video.Ocupado)
            {
                paso = DespuesDelVideo;
                return;
            }
            var boton = CompararCaptura();
            Exigir(File.ReadAllText(destinoVideo) == "toma anterior" &&
                File.ReadAllText(temporalVideo) == "toma nueva", "La publicación de vídeo sobrescribió o perdió una toma.");
            if (!OmitirMontaje)
                Exigir(resultadoMontaje.text == antes, "La calibración solicitada mientras finalizaba vídeo se ejecutó.");
            Exigir(boton.isActiveAndEnabled && boton.IsInteractable() &&
                TextoGuardado().Contains("Sesión guardada") && TextoGuardado().Contains(Path.GetFileName(ruta)),
                "El CSV guardado no habilitó la acción después del vídeo.");
            VerificarDisposicionCaptura(boton);
            Exigir(EventSystem.current.currentSelectedGameObject == boton.gameObject, "El botón disponible no recibió foco.");

            var capturado = Buscar<GestorConfiguracionInicial>().PerfilAplicado;
            var otroPerfil = ConfigurarEscenaEjercicio.CargarCatalogo().Single(perfil => perfil.Nombre == "Sentadilla");
            ConfigurarEscenaEjercicio.GuardarSeleccion(otroPerfil);
            ExecuteEvents.Execute(boton.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            Siguiente(Comparacion, () => VerificarComparacionDirecta(ruta, capturado, otroPerfil));
        }
    }

    private static void VerificarComparacionDirecta(string ruta, PerfilEjercicio perfil, PerfilEjercicio seleccionGlobal)
    {
        var comparador = Buscar<ComparadorSesionesMoCap>();
        string nombreReferencia = perfil.referenciaCsv.name + ".csv";
        Exigir(comparador.archivoComparar == ruta && comparador.inputArchivoComparar.text == ruta &&
            comparador.inputArchivoBase.text == nombreReferencia &&
            ConfigurarEscenaEjercicio.LeerSeleccion() == seleccionGlobal &&
            TextoInicio("Archivo de Sesión evaluada").text == Path.GetFileName(ruta) &&
            TextoInicio("Procedencia de Sesión evaluada").text == "Grabada en esta sesión" &&
            TextoInicio("Procedencia de Referencia").text == "Demo del perfil: " + perfil.Nombre,
            "La comparación confundió la sesión capturada, su referencia o la selección global.");
        Exigir(LeerDiagnostico(ruta, PuertoSerieSimulado.Alternativo, "Normal").csv == Path.GetFileName(comparador.archivoComparar),
            "El diagnóstico no acompaña al CSV exacto del traspaso.");
        Debug.Log("[H-053] PASS handoff exacto");
        VerificarHistorial.ComprobarCaptura(ruta, perfil.name, false);
        Exigir(!Buscar<GraficoSimilitudMoCap>().transform.Find("Codo Izq").gameObject.activeSelf,
            "El recorrido directo analizó automáticamente.");
        VerificarDisposicionComparacion(comparador, false);
        ElegirCsv("Elegir referencia", null);
        ElegirCsv("Elegir sesión evaluada", null);
        Exigir(comparador.inputArchivoBase.text == nombreReferencia && comparador.inputArchivoComparar.text == ruta,
            "Cancelar un selector cambió la precarga.");

        comparador.inputArchivoComparar.text = "";
        ElegirCsv("Elegir sesión evaluada", null);
        SometerComparacion("Iniciar comparación");
        Siguiente(Comparacion, VerificarSinEvaluado);

        void VerificarSinEvaluado()
        {
            Exigir(comparador.inputArchivoComparar.text == "" && comparador.archivoComparar == "" &&
                comparador.inputArchivoBase.text == nombreReferencia &&
                comparador.textResultados.text.Contains("Selecciona un CSV evaluado") &&
                GameObject.Find("Aviso sintético") != null &&
                TextoInicio("Procedencia de Sesión evaluada").text == "" &&
                TextoInicio("Error de Sesión evaluada").text == "Selecciona un CSV." &&
                EventSystem.current.currentSelectedGameObject == comparador.inputArchivoComparar.gameObject &&
                !Buscar<GraficoSimilitudMoCap>().transform.Find("Codo Izq").gameObject.activeSelf,
                "Borrar el evaluado no detuvo el análisis o alteró la referencia.");
            ElegirCsv("Elegir sesión evaluada", ruta);
            comparador.inputArchivoBase.text = "   ";
            ElegirCsv("Elegir referencia", null);
            Pulsar("ActivarAccionComparacion");
            Siguiente(Comparacion, VerificarSinReferencia);
        }

        void VerificarSinReferencia()
        {
            Exigir(string.IsNullOrWhiteSpace(comparador.inputArchivoBase.text) && comparador.archivoBase == "" &&
                comparador.inputArchivoComparar.text == ruta && comparador.archivoComparar == ruta &&
                comparador.textResultados.text.Contains("Selecciona un CSV de referencia") &&
                GameObject.Find("Aviso sintético") == null &&
                TextoInicio("Procedencia de Sesión evaluada").text == "Archivo elegido" &&
                TextoInicio("Error de Referencia").text == "Selecciona un CSV." &&
                EventSystem.current.currentSelectedGameObject == comparador.inputArchivoBase.gameObject &&
                !Buscar<GraficoSimilitudMoCap>().transform.Find("Codo Izq").gameObject.activeSelf,
                "Borrar la referencia no detuvo el análisis, dejó su aviso sintético o cambió la ruta evaluada.");
            comparador.inputArchivoComparar.text = "";
            Pulsar("ActivarAccionComparacion");
            Exigir(comparador.textResultados.text.Contains("Selecciona los CSV de referencia y evaluado"),
                "Si faltan ambos archivos, deben identificarse ambos campos.");
            comparador.inputArchivoComparar.text = ruta;
            comparador.inputArchivoBase.text = nombreReferencia;
            Exigir(GameObject.Find("Aviso sintético") != null, "No volvió el aviso al elegir el CSV del perfil.");
            SometerComparacion("Iniciar comparación");
            EsperarAnalisis(VerificarResultadoDirecto);
        }

        void VerificarResultadoDirecto()
        {
            VerificarHistorial.ComprobarCaptura(ruta, perfil.name, true);
            Exigir(Buscar<GraficoSimilitudMoCap>().transform.Find("Codo Izq").gameObject.activeSelf &&
                comparador.textResultados.text.Contains("Referencia sintética de demostración") &&
                comparador.textResultados.text.Contains($"{File.ReadLines(ruta).Count() - 1} de la sesión evaluada."),
                $"No se analizó la captura exacta con la referencia del perfil: {comparador.textResultados.text}");
            VerificarDisposicionComparacion(comparador, true);
            VerificarDesplazamientoReporte(comparador);
            VerificarFilasSimilitud();
            Exigir(EventSystem.current.currentSelectedGameObject.name == "Cambiar archivos",
                "El foco no pasó a una acción visible en los resultados.");
            SometerComparacion("Cambiar archivos");
            Exigir(comparador.inputArchivoBase.isActiveAndEnabled && comparador.inputArchivoBase.text == nombreReferencia &&
                comparador.inputArchivoComparar.text == ruta && EventSystem.current.currentSelectedGameObject.name == "Iniciar comparación",
                "Cambiar archivos perdió las selecciones o el foco.");
            string carpeta = Directory.CreateDirectory(Path.Combine(Registros(), "Archivos sustitutos")).FullName;
            string otraReferencia = Path.Combine(carpeta, nombreReferencia);
            string otroEvaluado = Path.Combine(carpeta, Path.GetFileName(ruta));
            // Misma base en directorios distintos. Una referencia con solo codo distingue los CSV alternativos.
            const string sustituto = "Tiempo(s),Codo_Izq(deg)\n0.00,15\n0.10,25\n0.20,45\n0.30,35\n";
            File.WriteAllText(otraReferencia, sustituto);
            File.WriteAllText(otroEvaluado, sustituto);
            ElegirCsv("Elegir referencia", otraReferencia);
            ElegirCsv("Elegir sesión evaluada", otroEvaluado);
            ElegirCsv("Elegir referencia", null);
            ElegirCsv("Elegir sesión evaluada", null);
            Exigir(comparador.inputArchivoBase.text == otraReferencia && comparador.inputArchivoComparar.text == otroEvaluado &&
                GameObject.Find("Aviso sintético") == null &&
                TextoInicio("Procedencia de Referencia").text == "Archivo elegido" &&
                TextoInicio("Procedencia de Sesión evaluada").text == "Archivo elegido",
                "El selector perdió una ruta absoluta o confundió la referencia real con el ejemplo de igual nombre.");
            Pulsar("ActivarAccionComparacion");
            EsperarAnalisis(VerificarSustitutos);
        }

        void VerificarSustitutos()
        {
            var grafico = Buscar<GraficoSimilitudMoCap>().transform;
            var porcentaje = grafico.Find("Codo Izq/Porcentaje").GetComponent<TMP_Text>();
            Exigir(grafico.Find("Codo Izq").gameObject.activeSelf &&
                !grafico.Find("Hombro Izq").gameObject.activeSelf &&
                comparador.textResultados.text.Contains("100.00% de parecido") &&
                 TextoInicio("Origen de la referencia").text == "Archivo elegido" &&
                !comparador.textResultados.text.Contains("Referencia sintética") && GameObject.Find("Aviso sintético") == null &&
                porcentaje.text == $"{100f:F1}%" && porcentaje.alignment == TextAlignmentOptions.MidlineRight,
                $"No se usaron las rutas sustitutas de igual nombre: {comparador.textResultados.text}");
            VerificarHistorial.ComprobarCaptura(ruta, perfil.name, true);
            SometerComparacion("Cambiar archivos");
            comparador.inputArchivoComparar.text = Path.GetFileName(ruta);
            Pulsar("ActivarAccionComparacion");
            EsperarAnalisis(VerificarNombreSinCarpeta);
        }

        void VerificarNombreSinCarpeta()
        {
            Exigir(Buscar<GraficoSimilitudMoCap>().transform.Find("Codo Izq").gameObject.activeSelf &&
                !comparador.textResultados.text.Contains("100.00% de parecido"),
                "El nombre sin carpeta debe elegir el CSV de Registros_MoCap, no el sustituto con el mismo nombre.");
            VerificarHistorial.ComprobarCaptura(ruta, perfil.name, true);
            Debug.Log("[H-064] PASS ficha de captura y comparación local");
            Debug.Log("[H-014] PASS deselección, cancelación, reselección y reemplazo de CSV");
            Debug.Log("[H-016] PASS geometría, aviso sintético, foco, porcentajes y scroll del reporte");
            SceneManager.LoadScene(Comparacion);
            Siguiente(Comparacion, VerificarConsumo);
        }

        void VerificarConsumo()
        {
            Exigir(string.IsNullOrEmpty(Buscar<ComparadorSesionesMoCap>().inputArchivoComparar.text),
                "Volver a cargar Comparación reutilizó el enlace ya consumido.");
            Pulsar("IrAlMenuPrincipal");
            Siguiente(Menu, () =>
            {
                var prepararEnlace = typeof(ConfigurarEscenaEjercicio).GetMethod("PrepararComparacion",
                    BindingFlags.Static | BindingFlags.NonPublic);
                prepararEnlace.Invoke(null, new object[] { ruta, perfil });
                var boton = GameObject.Find("Comparar archivos").GetComponent<Button>();
                boton.Select();
                SometerFoco(boton);
                Siguiente(Comparacion, VerificarComparacionDesdeInicio);
            });
        }

        void VerificarComparacionDesdeInicio()
        {
            var desdeInicio = Buscar<ComparadorSesionesMoCap>();
            Exigir(string.IsNullOrEmpty(desdeInicio.inputArchivoComparar.text) &&
                desdeInicio.archivoComparar != ruta &&
                desdeInicio.inputArchivoBase.text == seleccionGlobal.referenciaCsv.name + ".csv",
                "Desde Inicio se reutilizó la captura o el perfil del enlace anterior.");
            Debug.Log("[H-013] PASS captura, comparación directa y entrada manual");
            SometerComparacion("Volver al inicio");
            Siguiente(Menu, () =>
            {
                Elegir("Press banca plano");
                Carga().value = 1;
                Pulsar("IrATomarDatos");
                Siguiente(Captura, () =>
                {
                    Pulsar("GuardarCambiosEIniciar");
                    Siguiente(Captura, VerificarEdicionBanca);
                });
            });
        }
    }

    private static void ElegirCsv(string nombreBoton, string ruta)
    {
        Environment.SetEnvironmentVariable("MOCAP_TEST_CSV", ruta);
        try { SometerComparacion(nombreBoton); }
        finally { Environment.SetEnvironmentVariable("MOCAP_TEST_CSV", null); }
    }

    private static void SometerComparacion(string nombre)
    {
        var boton = GameObject.Find(nombre).GetComponent<Button>();
        boton.Select();
        SometerFoco(boton);
    }

    private static void SometerFoco(Selectable control)
    {
        Exigir(EventSystem.current.currentSelectedGameObject == control.gameObject &&
            ExecuteEvents.Execute(control.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler),
            $"No se pudo activar {control.name} mediante foco y submit.");
    }

    private static void MoverFoco(MoveDirection direccion, Selectable esperado)
    {
        var eventos = EventSystem.current;
        ExecuteEvents.Execute(eventos.currentSelectedGameObject, new AxisEventData(eventos) { moveDir = direccion },
            ExecuteEvents.moveHandler);
        Exigir(eventos.currentSelectedGameObject == esperado.gameObject, $"La navegación no alcanza {esperado.name}.");
    }

    private static void VerificarDisposicionComparacion(ComparadorSesionesMoCap comparador, bool resultados)
    {
        Canvas.ForceUpdateCanvases();
        var aviso = resultados ? TextoInicio("Origen de la referencia") :
            GameObject.Find("Aviso sintético")?.GetComponentInChildren<TMP_Text>();
        Exigir(aviso != null && aviso.text.Contains("Referencia sintética"),
            "No hay un aviso sintético visible en la vista actual.");
        var vuelta = GameObject.Find("Volver al inicio").GetComponent<Button>();
        var selectores = resultados ? new Selectable[] { vuelta, GameObject.Find("Cambiar archivos").GetComponent<Button>(),
                GameObject.Find("Exportar informe").GetComponent<Button>() } :
            new Selectable[] { vuelta, comparador.inputArchivoBase, comparador.inputArchivoComparar,
                GameObject.Find("Elegir referencia").GetComponent<Button>(),
                GameObject.Find("Elegir sesión evaluada").GetComponent<Button>(),
                GameObject.Find("Iniciar comparación").GetComponent<Button>() };
        var etiquetas = resultados ? new[] { "Identidad", "Título de la vista", "Resumen de comparación", "Panel del reporte",
                "Estado del informe" } :
            new[] { "Identidad", "Título de la vista", "Aviso sintético", "Referencia", "Sesión evaluada",
                "Archivo de Referencia", "Archivo de Sesión evaluada", "Carpeta de Referencia", "Carpeta de Sesión evaluada",
                "Procedencia de Referencia", "Procedencia de Sesión evaluada", "Error de Referencia", "Error de Sesión evaluada",
                "Estado de la selección" };
        var rotulos = etiquetas.Select(nombre => GameObject.Find(nombre).GetComponent<RectTransform>()).ToArray();
        var modoPantalla = VerificarBotonVentana();
        var zonas = selectores.Append(modoPantalla).Select(c => (RectTransform)c.transform).Concat(rotulos).ToArray();

        VerificarResoluciones(vuelta.GetComponentInParent<CanvasScaler>(), (resolucion, obtenerRect, origen) =>
        {
            Rect pantalla = new Rect(Vector2.zero, resolucion);
            Rect[] rects = zonas.Select(obtenerRect).ToArray();
            for (int i = 0; i < rects.Length; i++)
            {
                Exigir(Contiene(pantalla, rects[i]) && !rects.Skip(i + 1).Any(otra => otra.Overlaps(rects[i])),
                    $"{origen} {resolucion}: {zonas[i].name} fuera de pantalla o solapado.");
            }
            if (!resultados)
            {
                Rect campoRef = obtenerRect((RectTransform)comparador.inputArchivoBase.transform);
                Rect campoEvaluado = obtenerRect((RectTransform)comparador.inputArchivoComparar.transform);
                Rect botonRef = obtenerRect((RectTransform)selectores[3].transform);
                Rect botonEvaluado = obtenerRect((RectTransform)selectores[4].transform);
                Exigir(campoRef.yMin > campoEvaluado.yMax && Mathf.Abs(campoRef.center.y - botonRef.center.y) < 0.5f &&
                    Mathf.Abs(campoEvaluado.center.y - botonEvaluado.center.y) < 0.5f &&
                    obtenerRect(rotulos.Single(rotulo => rotulo.name == "Referencia")).yMin > campoRef.yMax &&
                    obtenerRect(rotulos.Single(rotulo => rotulo.name == "Sesión evaluada")).yMin > campoEvaluado.yMax,
                    $"{origen} {resolucion}: no se distinguen las dos filas de selección.");
            }
            Debug.Log($"[H-016] {origen} {resolucion.x}x{resolucion.y}: {(resultados ? "resultados" : "selección")} sin cruces.");
        });
        foreach (var control in selectores)
            VerificarPuntero(control);
        if (resultados)
        {
            var ayuda = TextoInicio("Ayuda de similitud");
            VerificarTextoVisible(ayuda);
            Exigir(ayuda.text.Contains("ángulos alineados") && ayuda.text.Contains("ritmo, la técnica ni la seguridad") &&
                ayuda.textBounds.size.x <= ayuda.rectTransform.rect.width &&
                !RectEnPantalla(ayuda.rectTransform).Overlaps(RectEnPantalla(aviso.GetComponent<RectTransform>())),
                "La ayuda de resultados no cabe, omite el alcance o tapa el aviso sintético.");
        }
        if (!resultados)
        {
            comparador.inputArchivoBase.Select();
            MoverFoco(MoveDirection.Right, selectores[3]);
            MoverFoco(MoveDirection.Down, selectores[4]);
            MoverFoco(MoveDirection.Left, comparador.inputArchivoComparar);
        }

    }

    private static void VerificarDesplazamientoReporte(ComparadorSesionesMoCap comparador)
    {
        var reporte = comparador.textResultados.GetComponentInParent<ScrollRect>();
        Exigir(reporte != null && reporte.verticalScrollbar.IsActive() &&
            reporte.content.rect.height > reporte.viewport.rect.height && reporte.verticalNormalizedPosition > 0.99f,
            "El reporte largo no abrió arriba con la barra de desplazamiento disponible.");
        var puntero = new PointerEventData(EventSystem.current)
            { position = RectEnPantalla(reporte.viewport).center, scrollDelta = new Vector2(0f, -4f) };
        var impactos = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(puntero, impactos);
        var blanco = impactos.FirstOrDefault().gameObject;
        Exigir(blanco != null && blanco.transform.IsChildOf(reporte.transform) &&
            ExecuteEvents.ExecuteHierarchy(blanco, puntero, ExecuteEvents.scrollHandler) == reporte.gameObject &&
            reporte.verticalNormalizedPosition < 0.99f, "La rueda no desplaza el reporte a través del EventSystem.");
    }

    private static void VerificarFilasSimilitud()
    {
        var grafico = Buscar<GraficoSimilitudMoCap>();
        var filas = grafico.transform.Cast<RectTransform>().Where(fila => fila.Find("Porcentaje") != null).ToArray();
        Exigir(filas.Length == 11, "Faltan articulaciones en la gráfica.");
        var datos = filas.ToDictionary(fila => $"{fila.name.Replace(' ', '_')}(deg)", _ => 73.2f);
        grafico.Mostrar(datos, new[] { "Codo_Izq(deg)" });
        Canvas.ForceUpdateCanvases();
        var leyenda = (RectTransform)grafico.transform.Find("Leyenda");
        foreach (var texto in grafico.GetComponentsInChildren<TMP_Text>())
        {
            texto.ForceMeshUpdate();
            Exigir(texto.textInfo.characterInfo.Take(texto.textInfo.characterCount).Any(c => c.isVisible) &&
                texto.textBounds.size.x <= texto.rectTransform.rect.width,
                $"No se alcanza a leer «{texto.text}» en la gráfica.");
        }
        VerificarResoluciones(grafico.GetComponentInParent<CanvasScaler>(), (resolucion, obtenerRect, origen) =>
        {
            var panel = obtenerRect((RectTransform)grafico.transform);
            Rect limite = obtenerRect(leyenda);
            foreach (var fila in filas.Reverse())
            {
                Rect rect = obtenerRect(fila);
                Rect etiqueta = obtenerRect((RectTransform)fila.Find("Etiqueta"));
                Rect pista = obtenerRect((RectTransform)fila.Find("Pista"));
                Rect valor = obtenerRect((RectTransform)fila.Find("Porcentaje"));
                Exigir(Contiene(panel, rect) && rect.yMin > limite.yMax && etiqueta.xMax < pista.xMin && pista.xMax < valor.xMin,
                    $"{origen} {resolucion}: se cruzan la leyenda, la etiqueta, la barra o el porcentaje de {fila.name}.");
                limite = rect;
            }
        });
    }

    private static Button CompararCaptura() => UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include)
        .Single(boton => boton.name == AccionComparar);

    private static string TextoGuardado() => GameObject.Find("Estado de guardado").GetComponent<TMP_Text>().text;

    private static void VerificarDisposicionCaptura(Button boton)
    {
        Canvas.ForceUpdateCanvases();
        var accion = (RectTransform)boton.transform;
        var tarjeta = (RectTransform)accion.parent;
        var estado = GameObject.Find("Estado de guardado").GetComponent<RectTransform>();
        var controles = new[]
        {
            GameObject.Find("Guardar datos").GetComponent<RectTransform>(),
            GameObject.Find("BotonReiniciar").GetComponent<RectTransform>(),
            GameObject.Find("Cambiar EJES").GetComponentInParent<Button>().GetComponent<RectTransform>()
        };

        if (OverlayCaptura)
            VerificarRectangulos(new Vector2(Screen.width, Screen.height), RectEnPantalla, "Game View");
        else
            VerificarResoluciones(tarjeta.GetComponentInParent<CanvasScaler>(), VerificarRectangulos);
        foreach (var control in controles.Append(accion))
            VerificarPuntero(control.GetComponent<Button>());

        void VerificarRectangulos(Vector2 resolucion, Func<RectTransform, Rect> obtenerRect, string origen)
        {
            Rect pantalla = new Rect(Vector2.zero, resolucion);
            Rect tarjetaRect = obtenerRect(tarjeta);
            Rect accionRect = obtenerRect(accion);
            Rect[] zonas = controles.Append(estado).Append(accion).Select(obtenerRect).ToArray();
            Exigir(zonas.All(zona => Contiene(tarjetaRect, zona)),
                $"{origen} {resolucion}: acción {accionRect} fuera de su zona en {tarjetaRect}.");
            for (int i = 0; i < zonas.Length; i++)
            {
                Exigir(Contiene(pantalla, zonas[i]) && !zonas.Skip(i + 1).Any(otra => otra.Overlaps(zonas[i])),
                    $"{origen} {resolucion}: controles fuera de pantalla o solapados: {string.Join(", ", zonas.AsEnumerable())}.");
            }
            Debug.Log($"[H-014] {origen} {resolucion.x}x{resolucion.y}: " +
                $"Grabar {zonas[0]}, Reiniciar {zonas[1]}, Cambiar EJES {zonas[2]}, resumen {tarjetaRect}, acción {accionRect}.");
        }
    }

    private static void VerificarDisposicionEjes()
    {
        Canvas.ForceUpdateCanvases();
        var gestor = Buscar<GestorConfiguracionInicial>();
        var selectores = new[] { gestor.dropdownGlobalMapX, gestor.dropdownGlobalMapY, gestor.dropdownGlobalMapZ };
        var cabecera = (RectTransform)selectores[0].transform.parent;
        var etiquetas = new[] { "EJE X", "EJE Y", "EJE Z" }
            .Select(nombre => (RectTransform)cabecera.Find(nombre)).ToArray();
        var aplicar = cabecera.GetComponentsInChildren<Button>().Single();

        VerificarResoluciones(cabecera.GetComponentInParent<CanvasScaler>(), (resolucion, obtenerRect, origen) =>
        {
            var pantalla = new Rect(Vector2.zero, resolucion);
            var cajas = selectores.Select(selector => obtenerRect((RectTransform)selector.transform)).ToArray();
            var rotulos = etiquetas.Select(obtenerRect).ToArray();
            var zonas = cajas.Concat(rotulos).Append(obtenerRect((RectTransform)aplicar.transform)).ToArray();
            for (int i = 0; i < zonas.Length; i++)
            {
                Exigir(Contiene(pantalla, zonas[i]) && !zonas.Skip(i + 1).Any(otra => otra.Overlaps(zonas[i])),
                    $"{origen} {resolucion}: controles globales solapados o fuera de pantalla: {string.Join(", ", zonas.AsEnumerable())}.");
            }
            for (int i = 0; i < selectores.Length; i++)
            {
                float espacio = rotulos[i].yMin - cajas[i].yMax;
                Exigir(Mathf.Abs(rotulos[i].center.x - cajas[i].center.x) < 0.5f &&
                    rotulos[i].xMin >= cajas[i].xMin && rotulos[i].xMax <= cajas[i].xMax &&
                    espacio >= 0 && espacio < cajas[i].height,
                    $"{origen} {resolucion}: {etiquetas[i].name} {rotulos[i]} no se alinea con {selectores[i].name} {cajas[i]}.");
            }
            Debug.Log($"[H-014] {origen} {resolucion.x}x{resolucion.y} ejes globales: " +
                $"centros X/Y/Z {string.Join(", ", cajas.Select(caja => caja.center.x.ToString("F2")))}; etiquetas alineadas.");
        });
        foreach (var control in selectores.Cast<Selectable>().Append(aplicar))
            VerificarPuntero(control);
    }

    private static void VerificarPuntero(Selectable control)
    {
        var rayos = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current)
            { position = RectEnPantalla((RectTransform)control.transform).center }, rayos);
        Exigir(control.isActiveAndEnabled && control.IsInteractable() &&
            rayos.FirstOrDefault().gameObject?.GetComponentInParent<Selectable>() == control,
            $"El puntero no alcanza {control.name}.");
    }

    private static void VerificarResoluciones(CanvasScaler scaler, Action<Vector2, Func<RectTransform, Rect>, string> verificar)
    {
        verificar(new Vector2(Screen.width, Screen.height), RectEnPantalla, "Game View");
        foreach (var resolucion in new[] { new Vector2(640, 480), new Vector2(1536, 864), new Vector2(3840, 1080) })
        {
            var escalaPorEje = resolucion / scaler.referenceResolution;
            float escala = scaler.screenMatchMode switch
            {
                CanvasScaler.ScreenMatchMode.Expand => Mathf.Min(escalaPorEje.x, escalaPorEje.y),
                CanvasScaler.ScreenMatchMode.Shrink => Mathf.Max(escalaPorEje.x, escalaPorEje.y),
                _ => Mathf.Exp(Mathf.Lerp(Mathf.Log(escalaPorEje.x), Mathf.Log(escalaPorEje.y), scaler.matchWidthOrHeight))
            };
            verificar(resolucion, control => Proyectar(control, (RectTransform)scaler.transform,
                new Rect(Vector2.zero, resolucion), escala), "proyección");
        }
    }

    private static bool Contiene(Rect exterior, Rect interior) =>
        interior.width > 0 && interior.height > 0 && interior.xMin >= exterior.xMin && interior.xMax <= exterior.xMax &&
        interior.yMin >= exterior.yMin && interior.yMax <= exterior.yMax;

    private static Rect Proyectar(RectTransform control, RectTransform canvas, Rect pantalla, float escala)
    {
        if (control == canvas) return pantalla;
        Exigir(control.localRotation == Quaternion.identity && (control.parent == canvas || control.parent.localScale == Vector3.one),
            $"La proyección de {control.name} supone que no hay rotación ni escala adicional en sus ancestros.");
        var padre = Proyectar((RectTransform)control.parent, canvas, pantalla, escala);
        var minimo = padre.min + Vector2.Scale(padre.size, control.anchorMin) + control.offsetMin * escala;
        var maximo = padre.min + Vector2.Scale(padre.size, control.anchorMax) + control.offsetMax * escala;
        // Los dropdowns globales están escalados respecto a su pivote; sus anclajes conservan la posición.
        var aumento = Vector2.Scale(maximo - minimo, (Vector2)control.localScale - Vector2.one);
        minimo -= Vector2.Scale(aumento, control.pivot);
        maximo += Vector2.Scale(aumento, Vector2.one - control.pivot);
        return Rect.MinMaxRect(minimo.x, minimo.y, maximo.x, maximo.y);
    }

    private static Rect RectEnPantalla(RectTransform control)
    {
        var esquinas = new Vector3[4];
        control.GetWorldCorners(esquinas);
        Vector2 inferior = RectTransformUtility.WorldToScreenPoint(null, esquinas[0]);
        Vector2 superior = RectTransformUtility.WorldToScreenPoint(null, esquinas[2]);
        return Rect.MinMaxRect(inferior.x, inferior.y, superior.x, superior.y);
    }

    private static void InyectarTrama(Conexion conexion, string mac, int giro = 0) =>
        InyectarDatosSerie(conexion, $"{{{mac},500,0,0,1,{giro},0,0,20,10,30,25}}");

    private static void InyectarDatosSerie(Conexion conexion, string trama)
    {
        typeof(Conexion).GetMethod("ProcessData", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(conexion, new object[] { trama });
    }

    private static void VerificarEdicionBanca()
    {
        Pulsar("TogglePanelCambioEjes");
        Siguiente(Captura, () =>
        {
            VerificarDisposicionEjes();
            EditarEjePecho("-x");
            Exigir(PlayerPrefs.GetString("MoCap_Perfil_Press banca plano_MapX_Pecho") == "-x" &&
                PlayerPrefs.GetString("MoCap_MapX_Pecho") == "-x", "El mapa del perfil se guardó en el espacio incorrecto.");
            Pulsar("RegresarAConfiguracion");
            Siguiente(Captura, CambiarASentadilla);
        });
    }

    private static void CambiarASentadilla()
    {
        Pulsar("IrAlMenuPrincipal");
        Siguiente(Menu, () =>
        {
            Exigir(TextoInicio("Ejercicio seleccionado").text == "Press banca plano" &&
                Selector().options[Selector().value].text == "Empuje · Press banca plano", "El menú olvidó el perfil.");
            Exigir(Carga().value == 1 && Carga().captionText.text == "Sin carga externa",
                "La condición se perdió al regresar al menú.");
            Elegir("Sentadilla");
            Exigir(Carga().value == 0, "Se trasladó la condición a otro perfil.");
            Pulsar("IrATomarDatos");
            Siguiente(Captura, () =>
            {
                VerificarCaptura(SlotsSentadilla, "Sentadilla");
                Exigir(!TieneOffset(Buscar<ControladorHuesosMoCap>(), HumanBodyBones.LeftUpperLeg),
                    "El montaje se trasladó con la MAC a otro slot/hueso.");
                Pulsar("IrAlMenuPrincipal");
                Siguiente(Menu, () =>
                {
                    Selector().value = 0;
                    Pulsar("IrATomarDatos");
                    Siguiente(Captura, VerificarManual);
                });
            });
        });
    }

    private static void VerificarManual()
    {
        var gestor = Buscar<GestorConfiguracionInicial>();
        VerificarPreparacion(13);
        var cadera = gestor.configuracionSensores.ObtenerSensorPorNombre("Cadera");
        Exigir(gestor.PerfilAplicado == null && gestor.configuracionSensores.sensores.Count == 13 &&
            cadera.MacAddress == MacManual && cadera.mapX == "-z", "Se alteró la configuración manual.");
        Exigir(PlayerPrefs.GetString(ClaveMontaje) == MontajeDePrueba, "El cambio de perfil alteró el montaje de prueba.");
        Exigir(gestor.configuracionSensores.ObtenerSensorPorNombre("Pecho").mapX == "-x", "No se restauró el mapa manual.");
        Pulsar("GuardarCambiosEIniciar");
        Pulsar("TogglePanelCambioEjes");
        Siguiente(Captura, () =>
        {
            EditarEjePecho("x");
            Exigir(PlayerPrefs.GetString("MoCap_MapX_Pecho") == "x", "No se guardó la edición manual.");
            Pulsar("RegresarAConfiguracion");
            Siguiente(Captura, VolverAlPerfil);
        });
    }

    private static void VolverAlPerfil()
    {
        Exigir(Buscar<GestorConfiguracionInicial>().configuracionSensores.ObtenerSensorPorNombre("Pecho").mapX == "x",
            "El mapa manual no se restauró al reabrir Captura.");
        Pulsar("GuardarCambiosEIniciar");
        var conexion = Buscar<Conexion>();
        InyectarTrama(conexion, MacManual);
        Pulsar("ToggleGrabacion");
        Siguiente(Captura, () =>
        {
            Pulsar("ToggleGrabacion");
            EsperarEnCaptura(() => !Buscar<GrabadorDatosCSV>().Ocupado, () =>
            {
                string telemetria = Buscar<GrabadorDatosCSV>().RutaSesionGuardada;
                Exigir(File.Exists(telemetria) && File.ReadLines(telemetria).First() ==
                    "Tiempo(s),Cadera_EulerX(deg),Cadera_EulerY(deg),Cadera_EulerZ(deg)" &&
                    !CompararCaptura().isActiveAndEnabled && TextoGuardado().Contains("Solo telemetría"),
                    "Un solo sensor debe guardar telemetría sin inventar ángulos ni ofrecer Comparar.");
                InyectarTrama(conexion, MacManual);
                InyectarTrama(conexion, conexion.configuracionSensores.ObtenerSensorPorNombre("Muslo Izquierdo").MacAddress);
                Pulsar("ToggleGrabacion");
                Siguiente(Captura, GuardarConAngulo);
            }, "guardado de telemetría manual");
        });

        void GuardarConAngulo()
        {
            Pulsar("ToggleGrabacion");
            EsperarEnCaptura(() => !Buscar<GrabadorDatosCSV>().Ocupado, () =>
            {
                string rutaManual = Buscar<GrabadorDatosCSV>().RutaSesionGuardada;
                Exigir(File.Exists(rutaManual) && File.ReadLines(rutaManual).First().Split(',')[1] == "Cadera_Izq(deg)",
                    "Cadera con un solo muslo respaldado debe registrar el lado medido.");
                ConfigurarEscenaEjercicio.GuardarSeleccion(ConfigurarEscenaEjercicio.CargarCatalogo()
                    .Single(perfil => perfil.Nombre == "Sentadilla"));
                var boton = CompararCaptura();
                Exigir(File.Exists(rutaManual) && boton.isActiveAndEnabled && boton.IsInteractable(),
                    "Captura manual no habilitó el enlace.");
                boton.onClick.Invoke();
                Siguiente(Comparacion, () =>
                {
                    var comparador = Buscar<ComparadorSesionesMoCap>();
                    Exigir(comparador.inputArchivoComparar.text == rutaManual &&
                        string.IsNullOrEmpty(comparador.inputArchivoBase.text) &&
                        comparador.textResultados.text.Contains("Selecciona un CSV de referencia"),
                        "Captura manual mostró una referencia que correspondía a otro perfil.");
                    Pulsar("IrAlMenuPrincipal");
                    Siguiente(Menu, () =>
                    {
                        Elegir("Press banca plano");
                        Terminar(0);
                    });
                });
            }, "guardado manual con ángulo");
        }
    }

    private static void Reabrir()
    {
        Exigir(Selector().options[Selector().value].text == "Empuje · Press banca plano" &&
            TextoInicio("Ejercicio seleccionado").text == "Press banca plano" &&
            TextoInicio("Familia del ejercicio").text == "Familia: Empuje" &&
            EventSystem.current.currentSelectedGameObject == Selector().gameObject,
            "La selección no sobrevivió a otro proceso de Unity.");
        Exigir(Carga().value == 0 && Carga().captionText.text == "Carga externa: sin indicar",
            "La condición de sesión no debe guardarse como preferencia.");
        VerificarDisposicionInicio("perfil restaurado");
        MoverFoco(MoveDirection.Down, Carga());
        var boton = GameObject.Find("Preparar captura").GetComponent<Button>();
        MoverFoco(MoveDirection.Down, boton);
        SometerFoco(boton);
        Siguiente(Captura, () =>
        {
            VerificarCaptura(SlotsBanca, "Press banca plano", "-x");
            var slot = Buscar<Conexion>().configuracionSensores.ObtenerSensorPorNombre("Brazo Izquierdo");
            Exigir(slot.MacAddress == "02:00:00:00:00:02", "El ajuste guardado en Captura no se restauró.");
            Exigir(PlayerPrefs.GetString("MoCap_MapX_Pecho") == "x", "Se alteró el ajuste manual al restaurar el perfil.");
            Pulsar("IrAlMenuPrincipal");
            Siguiente(Menu, () =>
            {
                Pulsar("IrAComparacion");
                Siguiente(Comparacion, Comparar);
            });
        });
    }

    private static void Comparar()
    {
        var comparador = Buscar<ComparadorSesionesMoCap>();
        var referencia = ConfigurarEscenaEjercicio.LeerSeleccion().referenciaCsv;
        Exigir(comparador.inputArchivoBase.text == referencia.name + ".csv", "Comparación no precargó la referencia.");
        File.WriteAllBytes(Path.Combine(Registros(), ArchivoEvaluado), referencia.bytes);
        comparador.inputArchivoComparar.text = ArchivoEvaluado;
        Pulsar("ActivarAccionComparacion");
        EsperarAnalisis(VerificarResultado);

        void VerificarResultado()
        {
            var grafico = Buscar<GraficoSimilitudMoCap>();
            var codo = grafico.transform.Find("Codo Izq");
            var hombro = grafico.transform.Find("Hombro Izq");
            Exigir(codo.gameObject.activeSelf && hombro.gameObject.activeSelf &&
                codo.Find("Pista/Barra").GetComponent<Image>().color != hombro.Find("Pista/Barra").GetComponent<Image>().color,
                $"No se dibujaron las articulaciones y el resaltado: {comparador.textResultados.text}");
            Exigir(!grafico.transform.Find("Rodilla Izq").gameObject.activeSelf,
                "La gráfica incluyó una articulación ausente.");
            Exigir(comparador.textResultados.text.Contains("Referencia sintética") &&
                !comparador.textResultados.text.Contains("RPM"), "El reporte no identifica correctamente el ejemplo.");
            SometerComparacion("Volver al inicio");
            Siguiente(Menu, () =>
            {
                var invalido = ConfigurarEscenaEjercicio.CargarCatalogo().Single(perfil => perfil.Nombre == PerfilSinCsv);
                ConfigurarEscenaEjercicio.GuardarSeleccion(invalido);
                Pulsar("IrAComparacion");
                Siguiente(Comparacion, () =>
                {
                    var sinReferencia = Buscar<ComparadorSesionesMoCap>();
                    string aviso = sinReferencia.textResultados.text;
                    Exigir(aviso.Contains(PerfilSinCsv) && aviso.Contains("CSV de referencia") && aviso.Contains("manualmente"),
                        "Comparación no explicó la referencia faltante.");
                    Pulsar("ActivarAccionComparacion");
                    Exigir(sinReferencia.textResultados.text.Contains("Selecciona los CSV de referencia y evaluado"),
                        "Los campos vacíos no deberían permitir iniciar con los nombres genéricos.");
                    sinReferencia.inputArchivoComparar.text = ArchivoEvaluado;
                    Pulsar("ActivarAccionComparacion");
                    Exigir(sinReferencia.textResultados.text.Contains("Selecciona un CSV de referencia") &&
                        sinReferencia.inputArchivoComparar.text == ArchivoEvaluado,
                        "Una referencia faltante debe identificarse sin cambiar el evaluado.");
                    SometerComparacion("Volver al inicio");
                    Siguiente(Menu, () =>
                    {
                        var salir = GameObject.Find("Salir").GetComponent<Button>();
                        MoverFoco(MoveDirection.Up, salir);
                        SessionState.SetBool("H021 salir", true);
                        SometerFoco(salir);
                        Siguiente(Menu, () => Exigir(false, "Salir no detuvo Play Mode."));
                    });
                });
            });
        }
    }

    private static void EditarEjePecho(string nuevoMapa)
    {
        var paneles = Buscar<Controlador_paneles>();
        Exigir(paneles.panelDeCambioEjes.activeInHierarchy && !paneles.panelCapturaDatos.activeInHierarchy,
            "Cambiar EJES no abrió el panel.");
        var gestor = Buscar<GestorConfiguracionInicial>();
        var fila = gestor.contenedorFilasEjes.Find("FilaEje_Pecho").GetComponent<FilaConfiguracionSensor>();
        var selector = fila.dropdownMapX;
        int indice = selector.options.FindIndex(opcion => opcion.text == nuevoMapa);
        Exigir(selector.isActiveAndEnabled && indice >= 0 && selector.value != indice, "No se puede editar el mapa de Pecho.");
        selector.value = indice;
        Pulsar("GuardarEjesYVolver");
        Exigir(!paneles.panelDeCambioEjes.activeInHierarchy && paneles.panelCapturaDatos.activeInHierarchy &&
            gestor.configuracionSensores.ObtenerSensorPorNombre("Pecho").mapX == nuevoMapa,
            "Guardar ejes y volver no aplicó el mapa o no restauró Captura.");
    }

    private static void VerificarCaptura(string[] slots, string nombre, string mapaPecho = "x")
    {
        var gestor = Buscar<GestorConfiguracionInicial>();
        var configuracion = gestor.configuracionSensores;
        var paneles = Buscar<GestorUI_MoCap>();
        var perfil = gestor.PerfilAplicado;
        Exigir(perfil != null && perfil.Nombre == nombre, "No se aplicó el perfil.");
        var preparacion = TextoInicio("Ejercicio de preparación");
        Exigir(TextoInicio("Paso Preparación").text == "Preparar captura" && preparacion.text == nombre &&
            !RectEnPantalla(preparacion.rectTransform).Overlaps(RectEnPantalla((RectTransform)gestor.inputPuertoCOM.transform)),
            "El ejercicio de Preparación falta o tapa el puerto.");
        VerificarPreparacion(6);
        Exigir(configuracion.sensores.Select(slot => slot.Nombre).SequenceEqual(slots) &&
            configuracion.sensores.Select(slot => slot.MacAddress).Distinct().Count() == 6 &&
            configuracion.sensores.All(slot => slot.mapX == (slot.Nombre == "Pecho" ? mapaPecho : "x") &&
                slot.mapY == "z" && slot.mapZ == "-y"),
            "No se aplicaron los seis slots, MACs o mapas.");
        Exigir(Buscar<Conexion>().configuracionSensores == configuracion &&
            Buscar<ControladorHuesosMoCap>().configuracionSensores == configuracion &&
            Buscar<GrabadorDatosCSV>().configuracionSensores == configuracion &&
            paneles.configuracionSensores == configuracion && gestor.contenedorFilas.childCount == 6,
            "La configuración no llegó a todos los consumidores de Captura.");
        var camara = Buscar<ControladorVistaCamara>();
        Exigir(Mathf.Approximately(camara.distancia, perfil.distanciaCamara) &&
            Mathf.Approximately(camara.alturaOffset, perfil.alturaCamara), "La cámara no aplicó el perfil.");
    }

    private static bool TieneOffset(ControladorHuesosMoCap avatar, HumanBodyBones hueso)
    {
        var vinculos = (IDictionary)typeof(ControladorHuesosMoCap)
            .GetField("vinculos", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(avatar);
        var vinculo = vinculos[hueso];
        return vinculo?.GetType().GetField("offset").GetValue(vinculo) != null;
    }

    private static string Registros() => Path.GetFullPath(Path.Combine(Application.dataPath, "../Registros_MoCap"));

    [Serializable]
    private sealed class DiagnosticoPublicado
    {
        public int versionEsquema, filasPublicadas, filasRecortadas;
        public string csv, versionSinco, versionUnity, puertoAlInicio, motivoCorte, alcance;
        public double duracionObservadaSegundos;
        public SensorPublicado[] sensores;
        public DescartesPublicados descartesPlayer;
    }

    [Serializable]
    private sealed class SensorPublicado
    {
        public string slot, mac;
        public long tramasAceptadas;
    }

    [Serializable]
    private sealed class DescartesPublicados
    {
        public long lineasExcedidas, fragmentosAlCerrar, lineasPorSaturacion, lineasPorReinicio, lineasAlCerrar;
        public long rechazosDecodificador, rechazosCuaternion, excepcionesProcesamiento;
    }

    private static string RutaDiagnostico(string csv) => Path.ChangeExtension(csv, ".diagnostico.json");

    private static DiagnosticoPublicado LeerDiagnostico(string csv, string puerto, string motivo)
    {
        var datos = JsonUtility.FromJson<DiagnosticoPublicado>(File.ReadAllText(RutaDiagnostico(csv)));
        Exigir(datos.versionEsquema == 1 && datos.csv == Path.GetFileName(csv) &&
            datos.versionSinco == Application.version && datos.versionUnity == Application.unityVersion &&
            datos.puertoAlInicio == puerto && datos.motivoCorte == motivo && datos.duracionObservadaSegundos > 0 &&
            datos.filasPublicadas == File.ReadAllLines(csv).Length - 1 &&
            datos.alcance.Contains("no miden pérdidas de radio, firmware, USB ni driver"),
            $"Metadatos inesperados del diagnóstico de {csv}.");
        return datos;
    }

    private static long Aceptadas(DiagnosticoPublicado datos, string slot, string mac) =>
        datos.sensores.Single(sensor => sensor.mac == mac && sensor.slot == slot).tramasAceptadas;

    private static void VerificarEmpaquetado()
    {
        string raiz = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Application.productName)).FullName;
        string fuente = Path.GetFullPath(Path.Combine(Application.dataPath, "../codigos python"));
        string registros = Directory.CreateDirectory(Registros()).FullName;
        File.WriteAllText(Path.Combine(registros, "AnalisisPedaleo_prueba.csv"), "ejemplo aislado");
        File.WriteAllText(Path.Combine(fuente, "comparar_sesiones.exe"), "binario legado simulado");
        string destino = Directory.CreateDirectory(Path.Combine(raiz, "codigos python")).FullName;
        File.WriteAllText(Path.Combine(destino, "comparar_sesiones.exe"), "paquete anterior simulado");
        MoCapBuildPostProcessor.OnPostprocessBuild(BuildTarget.StandaloneWindows64, Path.Combine(raiz, "Tesis.exe"));
        Exigir(File.Exists(Path.Combine(destino, ComparadorSesionesMoCap.NombreScript)) &&
            !File.Exists(Path.Combine(destino, "comparar_sesiones.exe")) &&
            !File.Exists(Path.Combine(raiz, "Registros_MoCap", "AnalisisPedaleo_prueba.csv")),
            "El empaquetado incluyó un auxiliar obsoleto o una grabación de trabajo.");
    }

    private static TMP_Dropdown Selector() => GameObject.Find("Selector de perfil de ejercicio").GetComponent<TMP_Dropdown>();
    private static TMP_Dropdown Carga() => UnityEngine.Object.FindObjectsByType<TMP_Dropdown>(FindObjectsInactive.Include)
        .Single(control => control.name == "Carga externa de sesión");
    private static void Elegir(string nombre)
    {
        int indice = Selector().options.FindIndex(opcion => opcion.text.EndsWith($" · {nombre}", StringComparison.Ordinal));
        Exigir(indice > 0, $"No existe la opción {nombre}.");
        Selector().value = indice;
    }

    private static T Buscar<T>() where T : Component => UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

    private static void Pulsar(string metodo)
    {
        var botones = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include)
            .Where(control => Enumerable.Range(0, control.onClick.GetPersistentEventCount())
                .Any(i => control.onClick.GetPersistentMethodName(i) == metodo)).ToArray();
        var boton = botones.FirstOrDefault(control => control.isActiveAndEnabled && control.IsInteractable());
        Exigir(boton != null, $"No hay botón activo para {metodo}: {string.Join(", ", botones.Select(control => control.name))}.");
        boton.onClick.Invoke();
    }

    private static void Siguiente(string esperada, Action siguiente)
    {
        escena = esperada;
        paso = siguiente;
        desdeFrame = Time.frameCount + 6;
        limite = EditorApplication.timeSinceStartup + 75;
    }

    private static void EsperarAnalisis(Action siguiente)
    {
        Siguiente(Comparacion, Comprobar);
        void Comprobar()
        {
            if (GameObject.Find("Cancelar análisis") != null || VerificarHistorial.Guardando) paso = Comprobar;
            else siguiente();
        }
    }

    private static void Avanzar()
    {
        try
        {
            bool listo = paso != null && Time.frameCount >= desdeFrame && SceneManager.GetActiveScene().name == escena;
            if (listo && resolucionOverlay.x != 0 && escena == Menu &&
                !VerificarOverlayReal(GameObject.Find("Canvas").GetComponent<Canvas>(), "[H-021]")) return;
            Exigir(EditorApplication.timeSinceStartup < limite, $"Se agotó la espera en {escena}.");
            if (!listo) return;
            var ejecutar = paso;
            paso = null;
            ejecutar();
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Terminar(1);
        }
    }

    private static void Exigir(bool cierto, string mensaje)
    {
        if (!cierto) throw new InvalidOperationException(mensaje);
    }

    private static void Terminar(int codigo)
    {
        if (codigo == 0)
        {
            Debug.Log("[H-009] PASS flujo de perfiles");
            if (Environment.GetCommandLineArgs().Contains("-mocapPerfilReabrir"))
                PlayerPrefs.DeleteAll();
        }
        SessionState.EraseBool("H009");
        PlayerPrefs.Save();
        EditorApplication.update -= Avanzar;
        EditorApplication.Exit(codigo);
    }
}
