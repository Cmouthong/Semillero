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
        Exigir(GameObject.Find("Paso Captura").GetComponent<TMP_Text>().text.Contains("2. Captura\nPress banca plano · Sin carga externa"),
            "Captura no muestra el paso, el perfil aplicado y su condición de carga.");
        var grabador = Buscar<GrabadorDatosCSV>();
        var conexion = Buscar<Conexion>();
        string mac = conexion.configuracionSensores.ObtenerSensorPorNombre("Brazo Izquierdo").MacAddress;

        InyectarTrama(conexion, "02:00:00:00:FF:01");
        Pulsar("ToggleGrabacion");
        Exigir(!grabador.estaGrabando && !Directory.GetFiles(Registros(), "SesionMoCap_*.csv").Any(),
            "Se permitió grabar con una MAC sin asignar como única fuente de datos.");

        InyectarTrama(conexion, mac);
        Pulsar("ToggleGrabacion");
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
                Exigir(CompararCaptura().isActiveAndEnabled && TextoGuardado().Contains("Tramo guardado"),
                    "No se ofreció el tramo guardado tras perder la señal.");
                Pulsar("ToggleGrabacion");
                VerificarIntentoFallido("Sin señal", () => ProbarSinMuestras(conexion, mac));
            });
        });
    }

    private static void ProbarSinMuestras(Conexion conexion, string mac)
    {
        InyectarTrama(conexion, mac);
        Pulsar("ToggleGrabacion");
        Pulsar("ToggleGrabacion");
        VerificarIntentoFallido("Sin muestras", () => ProbarErrorDeDisco(conexion, mac));
    }

    private static void ProbarErrorDeDisco(Conexion conexion, string mac)
    {
        InyectarTrama(conexion, mac);
        Pulsar("ToggleGrabacion");
        Siguiente(Captura, () =>
        {
            var grabador = Buscar<GrabadorDatosCSV>();
            string timestamp = (string)typeof(GrabadorDatosCSV)
                .GetField("timestampSesionActual", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(grabador);
            string destino = Path.Combine(Registros(), $"SesionMoCap_{timestamp}.csv");
            Directory.CreateDirectory(destino);
            try
            {
                Pulsar("ToggleGrabacion");
            }
            finally
            {
                Directory.Delete(destino);
            }
            VerificarIntentoFallido("No se pudo guardar", () => ProbarNavegacionDirecta(conexion, mac));
        });
    }

    private static void VerificarIntentoFallido(string estado, Action siguiente)
    {
        Siguiente(Captura, () =>
        {
            var grabador = Buscar<GrabadorDatosCSV>();
            CompararCaptura().onClick.Invoke();
            Exigir(!grabador.estaGrabando && grabador.RutaSesionGuardada == null &&
                !CompararCaptura().gameObject.activeInHierarchy && TextoGuardado().Contains(estado) &&
                Directory.GetFiles(Registros(), "SesionMoCap_*.csv").Length == 1,
                $"Un intento fallido no se aisló de la sesión anterior: {TextoGuardado()}");
            siguiente();
        });
    }

    private static void ProbarNavegacionDirecta(Conexion conexion, string mac)
    {
        var grabador = Buscar<GrabadorDatosCSV>();
        InyectarTrama(conexion, mac);
        Pulsar("ToggleGrabacion");
        Siguiente(Captura, () =>
        {
            Exigir(!CompararCaptura().gameObject.activeInHierarchy, "La acción apareció durante la grabación.");
            CompararCaptura().onClick.Invoke();
            Buscar<Controlador_paneles>().RegresarAConfiguracion();
            Exigir(grabador.estaGrabando && TextoGuardado() == "Grabando", "La navegación permitió abandonar una grabación activa.");
            Pulsar("ToggleGrabacion");
            ProbarCierreDeVideo(grabador.RutaSesionGuardada);
        });
    }

    private static void ProbarCierreDeVideo(string ruta)
    {
        Exigir(File.Exists(ruta) && ruta.Contains("Proyecto MoCap"), "No se escribió la sesión en la ruta con espacios.");
        var video = Buscar<GrabadorVideoMoCap>();
        // Ejercita la espera real del grabador con un proceso sin vídeo ni acceso a sensores.
        var inicio = new System.Diagnostics.ProcessStartInfo("cmd.exe", "/d /c more > nul")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true
        };
        var proceso = System.Diagnostics.Process.Start(inicio);
        var espera = (IEnumerator)typeof(GrabadorVideoMoCap)
            .GetMethod("EsperarProcesoYRestaurarBoton", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(video, new object[] { proceso });
        video.StartCoroutine(espera);
        Siguiente(Captura, () =>
        {
            try
            {
                Exigir(video.Ocupado && !CompararCaptura().gameObject.activeInHierarchy &&
                    TextoGuardado().Contains("Finalizando vídeo"), "Comparación se ofrece antes del cierre del vídeo.");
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
            comparador.textResultados.text.Contains(perfil.Nombre) &&
            comparador.textResultados.text.Contains("CSV sintético"),
            "La comparación confundió la sesión capturada, su referencia o la selección global.");
        Exigir(!Buscar<GraficoSimilitudMoCap>().transform.Find("Codo Izq").gameObject.activeSelf,
            "El recorrido directo analizó automáticamente.");
        ElegirCsv("SeleccionarArchivoBaseUI", null);
        ElegirCsv("SeleccionarArchivoCompararUI", null);
        Exigir(comparador.inputArchivoBase.text == nombreReferencia && comparador.inputArchivoComparar.text == ruta,
            "Cancelar un selector cambió la precarga.");

        comparador.inputArchivoComparar.text = "";
        ElegirCsv("SeleccionarArchivoCompararUI", null);
        Pulsar("EjecutarComparacion");
        Siguiente(Comparacion, VerificarSinEvaluado);

        void VerificarSinEvaluado()
        {
            Exigir(comparador.inputArchivoComparar.text == "" && comparador.archivoComparar == "" &&
                comparador.inputArchivoBase.text == nombreReferencia &&
                comparador.textResultados.text.Contains("Selecciona un CSV evaluado") &&
                comparador.textResultados.text.Contains("CSV sintético") &&
                !comparador.textResultados.text.Contains("CSV de origen:") &&
                !Buscar<GraficoSimilitudMoCap>().transform.Find("Codo Izq").gameObject.activeSelf,
                "Borrar el evaluado no detuvo el análisis o alteró la referencia.");
            ElegirCsv("SeleccionarArchivoCompararUI", ruta);
            comparador.inputArchivoBase.text = "   ";
            ElegirCsv("SeleccionarArchivoBaseUI", null);
            Pulsar("EjecutarComparacion");
            Siguiente(Comparacion, VerificarSinReferencia);
        }

        void VerificarSinReferencia()
        {
            Exigir(string.IsNullOrWhiteSpace(comparador.inputArchivoBase.text) && comparador.archivoBase == "" &&
                comparador.inputArchivoComparar.text == ruta && comparador.archivoComparar == ruta &&
                comparador.textResultados.text.Contains("Selecciona un CSV de referencia") &&
                !comparador.textResultados.text.Contains("CSV sintético") &&
                !Buscar<GraficoSimilitudMoCap>().transform.Find("Codo Izq").gameObject.activeSelf,
                "Borrar la referencia no detuvo el análisis, dejó su aviso sintético o cambió la ruta evaluada.");
            comparador.inputArchivoComparar.text = "";
            Pulsar("EjecutarComparacion");
            Exigir(comparador.textResultados.text.Contains("Selecciona los CSV de referencia y evaluado"),
                "Si faltan ambos archivos, deben identificarse ambos campos.");
            comparador.inputArchivoComparar.text = ruta;
            comparador.inputArchivoBase.text = nombreReferencia;
            Exigir(comparador.textResultados.text.Contains("CSV sintético"), "No volvió el aviso al elegir el CSV del perfil.");
            Pulsar("EjecutarComparacion");
            Siguiente(Comparacion, VerificarResultadoDirecto);
        }

        void VerificarResultadoDirecto()
        {
            Exigir(Buscar<GraficoSimilitudMoCap>().transform.Find("Codo Izq").gameObject.activeSelf &&
                comparador.textResultados.text.Contains("Referencia sintética de demostración") &&
                comparador.textResultados.text.Contains($"{File.ReadLines(ruta).Count() - 1} muestras a evaluar"),
                $"No se analizó la captura exacta con la referencia del perfil: {comparador.textResultados.text}");
            string carpeta = Directory.CreateDirectory(Path.Combine(Registros(), "Archivos sustitutos")).FullName;
            string otraReferencia = Path.Combine(carpeta, nombreReferencia);
            string otroEvaluado = Path.Combine(carpeta, Path.GetFileName(ruta));
            // Misma base en directorios distintos. Una referencia con solo codo distingue los CSV alternativos.
            const string sustituto = "Tiempo(s),Codo_Izq(deg)\n0.00,15\n0.10,25\n0.20,45\n0.30,35\n";
            File.WriteAllText(otraReferencia, sustituto);
            File.WriteAllText(otroEvaluado, sustituto);
            ElegirCsv("SeleccionarArchivoBaseUI", otraReferencia);
            ElegirCsv("SeleccionarArchivoCompararUI", otroEvaluado);
            ElegirCsv("SeleccionarArchivoBaseUI", null);
            ElegirCsv("SeleccionarArchivoCompararUI", null);
            Exigir(comparador.inputArchivoBase.text == otraReferencia && comparador.inputArchivoComparar.text == otroEvaluado &&
                !comparador.textResultados.text.Contains("CSV sintético"),
                "El selector perdió una ruta absoluta o confundió la referencia real con el ejemplo de igual nombre.");
            Pulsar("EjecutarComparacion");
            Siguiente(Comparacion, VerificarSustitutos);
        }

        void VerificarSustitutos()
        {
            var grafico = Buscar<GraficoSimilitudMoCap>().transform;
            Exigir(grafico.Find("Codo Izq").gameObject.activeSelf &&
                !grafico.Find("Hombro Izq").gameObject.activeSelf &&
                comparador.textResultados.text.Contains("100.00% de parecido") &&
                !comparador.textResultados.text.Contains("Referencia sintética"),
                $"No se usaron las rutas sustitutas de igual nombre: {comparador.textResultados.text}");
            comparador.inputArchivoComparar.text = Path.GetFileName(ruta);
            Pulsar("EjecutarComparacion");
            Siguiente(Comparacion, VerificarNombreSinCarpeta);
        }

        void VerificarNombreSinCarpeta()
        {
            Exigir(Buscar<GraficoSimilitudMoCap>().transform.Find("Codo Izq").gameObject.activeSelf &&
                !comparador.textResultados.text.Contains("100.00% de parecido"),
                "El nombre sin carpeta debe elegir el CSV de Registros_MoCap, no el sustituto con el mismo nombre.");
            Debug.Log("[H-014] PASS deselección, cancelación, reselección y reemplazo de CSV");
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
                Pulsar("IrAComparacion");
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
            Pulsar("IrAlMenuPrincipal");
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

    private static void ElegirCsv(string metodo, string ruta)
    {
        Environment.SetEnvironmentVariable("MOCAP_TEST_CSV", ruta);
        try { Pulsar(metodo); }
        finally { Environment.SetEnvironmentVariable("MOCAP_TEST_CSV", null); }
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

        VerificarResoluciones(tarjeta.GetComponentInParent<CanvasScaler>(), VerificarRectangulos);
        foreach (var control in controles.Append(accion))
            VerificarPuntero(control.GetComponent<Button>());

        void VerificarRectangulos(Vector2 resolucion, Func<RectTransform, Rect> obtenerRect, string origen)
        {
            Rect pantalla = new Rect(Vector2.zero, resolucion);
            Rect tarjetaRect = obtenerRect(tarjeta);
            Rect accionRect = obtenerRect(accion);
            Rect[] zonas = controles.Append(tarjeta).Select(obtenerRect).ToArray();
            Exigir(Contiene(tarjetaRect, accionRect) && !accionRect.Overlaps(obtenerRect(estado)),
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
        Pulsar("GuardarCambiosEIniciar");
        InyectarTrama(Buscar<Conexion>(), MacManual);
        Pulsar("ToggleGrabacion");
        Siguiente(Captura, () =>
        {
            Pulsar("ToggleGrabacion");
            Siguiente(Captura, () =>
            {
                string rutaManual = Buscar<GrabadorDatosCSV>().RutaSesionGuardada;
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
            });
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
                    Exigir(sinReferencia.textResultados.text.Contains("Selecciona los CSV de referencia y evaluado"),
                        "Los campos vacíos no deberían permitir iniciar con los nombres genéricos.");
                    sinReferencia.inputArchivoComparar.text = ArchivoEvaluado;
                    Pulsar("EjecutarComparacion");
                    Exigir(sinReferencia.textResultados.text.Contains("Selecciona un CSV de referencia") &&
                        sinReferencia.inputArchivoComparar.text == ArchivoEvaluado,
                        "Una referencia faltante debe identificarse sin cambiar el evaluado.");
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
        var preparacion = GameObject.Find("Paso Preparación").GetComponent<TMP_Text>();
        Exigir(preparacion.text.StartsWith("1. Preparación", StringComparison.Ordinal) && preparacion.text.Contains(nombre) &&
            !RectEnPantalla(preparacion.rectTransform).Overlaps(RectEnPantalla((RectTransform)gestor.inputPuertoCOM.transform)),
            "El ejercicio de Preparación falta o tapa el puerto.");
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
