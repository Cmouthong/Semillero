using System.IO;
using System.Linq;
using UnityEngine;
using TMPro;

public static partial class VerificarPerfilEjercicio
{
    private static readonly bool VarianteH045 = System.Environment.GetCommandLineArgs().Contains("-mocapVarianteH045");
    private static readonly bool ReabrirH045 = System.Environment.GetCommandLineArgs().Contains("-mocapReabrirH045");
    private const string NombreH045 = "Descenso con apoyo";
    private const string ReferenciaH045 = "Referencia H045.csv";
    private const string EvaluadoH045 = "Evaluado H045.csv";
    private const string MacPerfilH045 = "02:45:00:00:00:09";
    private const string MacManualH045 = "02:45:00:00:00:0A";
    private const string ClaveMacH045 = "MoCap_Perfil_Variante H045_MAC_Cadera";

    private static void PrepararPreferenciasH045()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.SetString("MoCap_COM", PuertoSerieSimulado.Alternativo);
        PlayerPrefs.SetString("MoCap_MAC_Cadera", MacManual);
        PlayerPrefs.SetString("MoCap_MapX_Cadera", "-x");
        PlayerPrefs.Save();
    }

    private static void IniciarH045()
    {
        Exigir(Selector().value == 0 && !Carga().gameObject.activeSelf &&
            Selector().options.Count(opcion => opcion.text == $"Ensayo H-045 · {NombreH045}") == 1,
            "Inicio no descubrió la variante por datos o no conserva el modo manual inicial.");
        Elegir(NombreH045);
        VerificarInicioH045(false);
        Carga().value = 1;
        Pulsar("IrATomarDatos");
        Siguiente(Captura, () =>
        {
            VerificarSlotsH045("02:45:00:00:00:01");
            AsignarCaderaH045(MacPerfilH045);
            Siguiente(Captura, () =>
            {
                Exigir(TextoInicio("Ejercicio de captura").text == NombreH045 &&
                    TextoInicio("Condición de captura").text == "Sin carga externa" &&
                    Buscar<GrabadorDatosCSV>().SinCargaExterna &&
                    Buscar<Conexion>().configuracionSensores.ObtenerSensorPorNombre("Cadera").MacAddress == MacPerfilH045 &&
                    Buscar<GestorUI_MoCap>().contenedorPaneles.childCount == 6 &&
                    PlayerPrefs.GetString(ClaveMacH045) == MacPerfilH045 &&
                    PlayerPrefs.GetString("MoCap_MAC_Cadera") == MacManual,
                    "Captura no aplicó la condición, no guardó la MAC por perfil o alteró la MAC manual.");
                Debug.Log("[H-045] PASS Inicio y Captura: seis slots, MAC editada y Sin carga externa");
                VolverDeCapturaH045(() =>
                {
                    VerificarInicioH045(true);
                    Pulsar("IrAComparacion");
                    Siguiente(Comparacion, CompararH045);
                });
            });
        });
    }

    private static void VerificarInicioH045(bool sinCarga)
    {
        Exigir(TextoInicio("Ejercicio seleccionado").text == NombreH045 &&
            TextoInicio("Familia del ejercicio").text == "Familia: Ensayo H-045" &&
            ConfigurarEscenaEjercicio.LeerSeleccion()?.name == "Variante H045" &&
            Carga().gameObject.activeSelf && Carga().value == (sinCarga ? 1 : 0) &&
            Carga().captionText.text == (sinCarga ? "Sin carga externa" : "Carga externa: sin indicar"),
            "Inicio no muestra la variante o su condición de sesión esperada.");
    }

    private static void VerificarSlotsH045(string macCadera)
    {
        var gestor = Buscar<GestorConfiguracionInicial>();
        var configuracion = gestor.configuracionSensores;
        var slots = configuracion.sensores;
        string[] esperados = { "Cadera", "Muslo Izquierdo", "Pierna Izquierda", "Pie Izquierdo", "Brazo Derecho", "Antebrazo Derecho" };
        HumanBodyBones[] huesos = { HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.LeftFoot, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm };
        VerificarPreparacion(6);
        Exigir(TextoInicio("Ejercicio de preparación").text == NombreH045 && gestor.PerfilAplicado?.Nombre == NombreH045 &&
            slots.Select(slot => slot.Nombre).SequenceEqual(esperados) &&
            slots.Select(slot => slot.HuesoAsociado).SequenceEqual(huesos) &&
            slots.Select(slot => slot.MacAddress).SequenceEqual(new[] { macCadera, "02:45:00:00:00:02",
                "02:45:00:00:00:03", "02:45:00:00:00:04", "02:45:00:00:00:05", "02:45:00:00:00:06" }) &&
            (slots[0].mapX, slots[0].mapY, slots[0].mapZ) == ("-z", "y", "x") &&
            slots.Skip(1).All(slot => (slot.mapX, slot.mapY, slot.mapZ) == ("x", "z", "-y")),
            "La variante no aplicó sus slots, huesos, MAC o mapas exactos.");
        Exigir(Buscar<Conexion>().configuracionSensores == configuracion &&
            Buscar<ControladorHuesosMoCap>().configuracionSensores == configuracion &&
            Buscar<GrabadorDatosCSV>().configuracionSensores == configuracion &&
            Buscar<GestorUI_MoCap>().configuracionSensores == configuracion,
            "La configuración de la variante no llegó a los consumidores de Captura.");
        var camara = Buscar<ControladorVistaCamara>();
        Exigir(Mathf.Approximately(camara.distancia, 7.35f) && Mathf.Approximately(camara.alturaOffset, 2.35f),
            "La variante no aplicó el encuadre del asset.");
    }

    private static void AsignarCaderaH045(string mac)
    {
        var fila = GameObject.Find("FilaMac_Cadera").GetComponent<FilaConfiguracionSensor>();
        fila.inputFieldMac.text = mac;
        Pulsar("GuardarCambiosEIniciar");
    }

    private static void VolverDeCapturaH045(System.Action alVolver)
    {
        Pulsar("RegresarAConfiguracion");
        Siguiente(Captura, () =>
        {
            Pulsar("IrAlMenuPrincipal");
            Siguiente(Menu, alVolver);
        });
    }

    private static void CompararH045()
    {
        var comparador = Buscar<ComparadorSesionesMoCap>();
        Exigir(comparador.inputArchivoBase.text == ReferenciaH045 &&
            TextoInicio("Procedencia de Referencia").text == $"Demo del perfil: {NombreH045}" &&
            string.IsNullOrEmpty(comparador.inputArchivoComparar.text),
            "Comparación no preseleccionó exclusivamente la referencia sintética de la variante.");
        string rutaEvaluado = Path.Combine(Directory.CreateDirectory(Registros()).FullName, EvaluadoH045);
        // Los mismos ángulos con dos muestras repetidas y otra duración; falta Rodilla_Der.
        File.WriteAllText(rutaEvaluado, "Tiempo(s),Rodilla_Izq(deg),Tobillo_Izq(deg)\n" +
            "0,8,2\n0.5,24,6\n0.8,24,6\n1.2,52,19\n1.7,37,12\n2.1,37,12\n2.5,8,2\n");
        comparador.inputArchivoComparar.text = rutaEvaluado;
        Pulsar("ActivarAccionComparacion");
        EsperarAnalisis(VerificarResultadosH045);
    }

    private static void VerificarResultadosH045()
    {
        string reporte = Buscar<ComparadorSesionesMoCap>().textResultados.text;
        Exigir(TextoInicio("Título de la vista").text == "Resultados" &&
            TextoInicio("Similitud del resultado").text == "100 %" &&
            TextoInicio("Cobertura del resultado").text == "2 de 3" &&
            TextoInicio("Duración de la referencia").text == "Referencia: 1.60 s" &&
            TextoInicio("Duración de la evaluada").text == "Sesión evaluada: 2.50 s" &&
            reporte.Contains("5 de referencia y 7 de la sesión evaluada") &&
            reporte.Contains("Referencia sintética de demostración") &&
            reporte.Contains($"{NombreH045} · {ReferenciaH045}") && reporte.Contains(EvaluadoH045),
            $"No se presentó el resultado esperado del DTW: {reporte}");
        var grafico = Buscar<GraficoSimilitudMoCap>();
        Exigir(grafico.gameObject.activeInHierarchy &&
            grafico.transform.Find("Rodilla Izq").gameObject.activeInHierarchy &&
            grafico.transform.Find("Tobillo Izq").gameObject.activeInHierarchy &&
            grafico.transform.Find("Tobillo Izq/Etiqueta").GetComponent<TMP_Text>().text == "Tobillo Izq *" &&
            !grafico.transform.Find("Rodilla Der").gameObject.activeSelf,
            "Resultados no mostró las series comunes y el destacado del perfil.");
        string evidencia = Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
        File.WriteAllText(Path.Combine(evidencia, "resultados.txt"), reporte);
        File.Copy(Path.Combine(Registros(), EvaluadoH045), Path.Combine(evidencia, EvaluadoH045));
        var png = Directory.GetFiles(Path.Combine(Registros(), "Graficos"), "*.png", SearchOption.AllDirectories);
        Exigir(png.Length > 0, "El DTW no publicó sus gráficas.");
        foreach (string ruta in png)
            File.Copy(ruta, Path.Combine(evidencia, Path.GetFileName(ruta)));
        Debug.Log("[H-045] PASS Resultados DTW: 100 %, 2 de 3, Tobillo Izq destacado, reporte y PNG");
        SometerComparacion("Volver al inicio");
        Siguiente(Menu, () =>
        {
            VerificarInicioH045(true);
            Selector().value = 0;
            Exigir(!Carga().gameObject.activeSelf, "El modo manual heredó la opción de carga.");
            Pulsar("IrATomarDatos");
            Siguiente(Captura, VerificarManualH045);
        });
    }

    private static void VerificarManualH045()
    {
        var gestor = Buscar<GestorConfiguracionInicial>();
        var cadera = gestor.configuracionSensores.ObtenerSensorPorNombre("Cadera");
        VerificarPreparacion(13);
        Exigir(gestor.PerfilAplicado == null && cadera.MacAddress == MacManual && cadera.mapX == "-x" &&
            !Buscar<GrabadorDatosCSV>().SinCargaExterna, "La variante alteró la configuración manual.");
        AsignarCaderaH045(MacManualH045);
        Exigir(PlayerPrefs.GetString("MoCap_MAC_Cadera") == MacManualH045 &&
            PlayerPrefs.GetString(ClaveMacH045) == MacPerfilH045,
            "El guardado manual no se conservó separado del perfil.");
        VolverDeCapturaH045(() =>
        {
            Pulsar("IrAComparacion");
            Siguiente(Comparacion, () =>
            {
                var comparador = Buscar<ComparadorSesionesMoCap>();
                Exigir(string.IsNullOrEmpty(comparador.inputArchivoBase.text) &&
                    string.IsNullOrEmpty(comparador.inputArchivoComparar.text),
                    "Comparación manual heredó los archivos de la variante.");
                Pulsar("IrAlMenuPrincipal");
                Siguiente(Menu, () =>
                {
                    Elegir(NombreH045);
                    VerificarInicioH045(false);
                    Carga().value = 1;
                    Debug.Log("[H-045] PASS manual y navegacion: condición reiniciada al cambiar de perfil");
                    Terminar(0);
                });
            });
        });
    }

    private static void VerificarReinicioH045()
    {
        VerificarInicioH045(false);
        Pulsar("IrATomarDatos");
        Siguiente(Captura, () =>
        {
            VerificarSlotsH045(MacPerfilH045);
            Exigir(!Buscar<GrabadorDatosCSV>().SinCargaExterna &&
                PlayerPrefs.GetString("MoCap_MAC_Cadera") == MacManualH045 &&
                PlayerPrefs.GetString("MoCap_MapX_Cadera") == "-x",
                "El reinicio perdió la asignación manual o persistió la condición de sesión.");
            Debug.Log("[H-045] PASS reinicio: perfil y MAC persistidos; manual intacto; carga sin indicar");
            Terminar(0);
        });
    }
}
