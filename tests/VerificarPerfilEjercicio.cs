using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ejecutar solo en una copia aislada con run_perfil_ejercicio.ps1.
[InitializeOnLoad]
public static class VerificarPerfilEjercicio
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
    private const string CarpetaPerfiles = "Assets/Resources/PerfilesEjercicio";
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

    static VerificarPerfilEjercicio()
    {
        EditorApplication.playModeStateChanged += estado =>
        {
            if (estado != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("H009", false)) return;
            Siguiente(Menu, Environment.GetCommandLineArgs().Contains("-mocapPerfilReabrir") ? Reabrir : Inicio);
            EditorApplication.update += Avanzar;
        };
    }

    public static void Ejecutar()
    {
        Exigir(Application.productName.StartsWith("MoCapHarnessH009", StringComparison.Ordinal) &&
            Environment.GetCommandLineArgs().Contains("-mocapPerfilTest"), "La prueba requiere una copia aislada sin puerto serie.");
        if (!Environment.GetCommandLineArgs().Contains("-mocapPerfilReabrir"))
        {
            PlayerPrefs.DeleteAll();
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
            AssetDatabase.SaveAssets();
            VerificarEmpaquetado();
        }
        EditorSceneManager.OpenScene($"Assets/Scenes/{Menu}.unity");
        SessionState.SetBool("H009", true);
        EditorApplication.EnterPlaymode();
    }

    private static void Inicio()
    {
        Exigir(Selector().value == 0 && ConfigurarEscenaEjercicio.LeerSeleccion() == null &&
            !Selector().options.Any(opcion => opcion.text.Contains(PerfilSinCsv) ||
                opcion.text.Contains(PerfilSoloCabecera)),
            "El menú debe rechazar los perfiles sin CSV o con solo cabecera y volver a manual.");
        string[] catalogo = Selector().options.Select(opcion => opcion.text).ToArray();
        Exigir(catalogo.Count(opcion => opcion.StartsWith("Empuje · ", StringComparison.Ordinal)) == 3 &&
            catalogo.Contains("Sentadilla · Sentadilla") && catalogo.Contains("Bisagra de cadera · Peso muerto") &&
            catalogo.Contains("Calistenia · Flexión de prueba"), "El catálogo no agrupó o no cargó los perfiles.");
        Exigir(!Carga().gameObject.activeSelf, "El modo manual no debe sugerir una condición de carga.");
        VerificarVariantes(0);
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
        Pulsar("IrATomarDatos");
        Siguiente(Captura, () =>
        {
            VerificarCaptura(indice == 2 ? SlotsSentadilla : SlotsBanca, nombre);
            Pulsar("IrAlMenuPrincipal");
            Siguiente(Menu, () =>
            {
                var referencia = ConfigurarEscenaEjercicio.LeerSeleccion().referenciaCsv;
                Pulsar("IrAComparacion");
                Siguiente(Comparacion, () =>
                {
                    var comparador = Buscar<ComparadorSesionesMoCap>();
                    Exigir(comparador.inputArchivoBase.text == referencia.name + ".csv" &&
                        comparador.textResultados.text.Contains("CSV sintético"), "No se entregó o etiquetó la referencia.");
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
        var grabador = Buscar<GrabadorDatosCSV>();
        var conexion = Buscar<Conexion>();
        string mac = conexion.configuracionSensores.ObtenerSensorPorNombre("Brazo Izquierdo").MacAddress;

        InyectarTrama(conexion, "02:00:00:00:FF:01");
        grabador.IniciarGrabacion();
        Exigir(!grabador.estaGrabando && !Directory.GetFiles(Registros(), "SesionMoCap_*.csv").Any(),
            "Se permitió grabar con una MAC sin asignar como única fuente de datos.");

        InyectarTrama(conexion, mac);
        grabador.IniciarGrabacion();
        Exigir(grabador.estaGrabando, "Se rechazó una trama reciente de un sensor asignado.");
        Siguiente(Captura, () =>
        {
            conexion.UltimaVezVisto[mac] = Time.time - 2f;
            Siguiente(Captura, () =>
            {
                Exigir(!grabador.estaGrabando, "La pérdida de señal no detuvo la grabación.");
                string ruta = Directory.GetFiles(Registros(), "SesionMoCap_*.csv").Single();
                var filas = File.ReadAllLines(ruta);
                Exigir(filas.Length > 1 && filas[0].EndsWith(",SinCargaExterna") &&
                    filas[1].EndsWith(",1") && filas[0].Contains("Codo_Izq(deg)"), "El registro no conservó las muestras con señal.");
                grabador.IniciarGrabacion();
                Exigir(!grabador.estaGrabando, "Una lectura antigua no debe permitir reiniciar la grabación.");
                VerificarEdicionBanca();
            });
        });
    }

    private static void InyectarTrama(Conexion conexion, string mac)
    {
        typeof(Conexion).GetMethod("ProcessData", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(conexion, new object[] { $"{{{mac},500,0,0,1,0,0,0,20,10,30,25}}" });
    }

    private static void VerificarEdicionBanca()
    {
        Pulsar("TogglePanelCambioEjes");
        Siguiente(Captura, () =>
        {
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
            Exigir(Selector().captionText.text.EndsWith("Press banca plano", StringComparison.Ordinal), "El menú olvidó el perfil.");
            Exigir(Carga().value == 1, "La condición se perdió al regresar al menú.");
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
        Pulsar("IrAlMenuPrincipal");
        Siguiente(Menu, () =>
        {
            Elegir("Press banca plano");
            Terminar(0);
        });
    }

    private static void Reabrir()
    {
        Exigir(Selector().captionText.text.EndsWith("Press banca plano", StringComparison.Ordinal),
            "La selección no sobrevivió a otro proceso de Unity.");
        Exigir(Carga().value == 0, "La condición de sesión no debe guardarse como preferencia.");
        Pulsar("IrATomarDatos");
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
        Pulsar("EjecutarComparacion");
        Siguiente(Comparacion, VerificarResultado);

        void VerificarResultado()
        {
            var grafico = Buscar<GraficoSimilitudMoCap>();
            var codo = grafico.transform.Find("Codo Izq");
            var hombro = grafico.transform.Find("Hombro Izq");
            if (!codo.gameObject.activeSelf && comparador.textResultados.text.StartsWith("Iniciando", StringComparison.Ordinal))
            {
                paso = VerificarResultado;
                return;
            }
            Exigir(codo.gameObject.activeSelf && hombro.gameObject.activeSelf &&
                codo.Find("Pista/Barra").GetComponent<Image>().color != hombro.Find("Pista/Barra").GetComponent<Image>().color,
                $"No se dibujaron las articulaciones y el resaltado: {comparador.textResultados.text}");
            Exigir(!grafico.transform.Find("Rodilla Izq").gameObject.activeSelf,
                "La gráfica incluyó una articulación ausente.");
            Exigir(comparador.textResultados.text.Contains("Referencia sintética") &&
                !comparador.textResultados.text.Contains("RPM"), "El reporte no identifica correctamente el ejemplo.");
            Pulsar("IrAlMenuPrincipal");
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
                    Pulsar("EjecutarComparacion");
                    Exigir(sinReferencia.textResultados.text.Contains("Selecciona un archivo base CSV"),
                        "Una referencia faltante no debería permitir iniciar con el nombre genérico.");
                    Terminar(0);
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

    private static void Avanzar()
    {
        try
        {
            Exigir(EditorApplication.timeSinceStartup < limite, $"Se agotó la espera en {escena}.");
            if (paso == null || Time.frameCount < desdeFrame || SceneManager.GetActiveScene().name != escena) return;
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
