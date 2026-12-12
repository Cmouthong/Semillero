#if SINCO_PRUEBA_SERIE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Solo en la copia de ensayo del Player. Se invoca con -sincoPruebaBeta <CSV externo>.
internal sealed class VerificarPlayerBeta : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Ejecutar()
    {
        var argumentos = Environment.GetCommandLineArgs();
        int indice = Array.IndexOf(argumentos, "-sincoPruebaBeta");
        if (indice < 0) return;
        if (indice + 1 >= argumentos.Length ||
            !Application.productName.StartsWith("SINCO_H031_", StringComparison.Ordinal))
        {
            Application.Quit(3);
            return;
        }
        PuertoSerieSimulado.Instalar();
        var host = new GameObject(nameof(VerificarPlayerBeta));
        DontDestroyOnLoad(host);
        host.AddComponent<VerificarPlayerBeta>().StartCoroutine(Vigilar(Verificar(argumentos[indice + 1])));
    }

    private static IEnumerator Vigilar(IEnumerator flujo)
    {
        float limite = Time.realtimeSinceStartup + 120f;
        while (Time.realtimeSinceStartup < limite)
        {
            try
            {
                if (!flujo.MoveNext())
                {
                    Debug.Log("[H-031] PASS Player beta: menú, CSV, sesión anterior y DTW integrado.");
                    Application.Quit();
                    yield break;
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Application.Quit(1);
                yield break;
            }
            yield return flujo.Current;
        }
        Debug.LogError("[H-031] Tiempo de espera agotado.");
        Application.Quit(2);
    }

    private static IEnumerator Verificar(string antiguo)
    {
        Application.runInBackground = true;
        yield return null;
        Exigir(SceneManager.GetActiveScene().name == "MenuPrincipal", "La escena inicial no es Inicio.");
        var perfil = GameObject.Find("Selector de perfil de ejercicio").GetComponent<TMP_Dropdown>();
        perfil.value = perfil.options.FindIndex(opcion => opcion.text.EndsWith(" · Press banca plano", StringComparison.Ordinal));
        PlayerPrefs.SetString("MoCap_COM", PuertoSerieSimulado.Alternativo);
        UnityEngine.Object.FindAnyObjectByType<GestorMenuPrincipal>().IrATomarDatos();
        while (SceneManager.GetActiveScene().name != "EscenaCapturaMoCap") yield return null;
        yield return null;

        var paneles = UnityEngine.Object.FindAnyObjectByType<Controlador_paneles>();
        var grabador = UnityEngine.Object.FindAnyObjectByType<GrabadorDatosCSV>(FindObjectsInactive.Include);
        var conexion = paneles.sistemaConexion;
        Exigir(grabador.animator.isHuman && grabador.animator.GetBoneTransform(HumanBodyBones.LeftHand) != null,
            "El avatar restaurado no tiene su rig humanoide.");
        paneles.ActivarSensores();

        var sensores = new[] { "Brazo Izquierdo", "Antebrazo Izquierdo" };
        var macs = sensores.Select(slot => conexion.configuracionSensores.ObtenerSensorPorNombre(slot).MacAddress).ToArray();
        void Emitir(int cuadro)
        {
            PuertoSerieSimulado.FlujoContinuo = $"{{{macs[0]},{500 + cuadro * 17},0,0,1,0,0,0,20,10,30,25}}\n" +
                $"{{{macs[1]},{500 + cuadro * 17},0,0,1,30,0,0,20,10,30,25}}\n";
        }

        conexion.AsegurarPuerto(PuertoSerieSimulado.Alternativo);
        Emitir(0);
        while (!macs.All(mac => conexion.TryObtenerLecturaReciente(mac, 0.25f, out _))) yield return null;
        for (int cuadro = 0; cuadro < 75; cuadro++)
        {
            Emitir(cuadro);
            if (cuadro == 15)
            {
                grabador.ToggleGrabacion();
                Exigir(grabador.estaGrabando, grabador.EstadoGrabacion);
            }
            yield return null;
        }
        grabador.ToggleGrabacion();
        while (grabador.Guardando) yield return null;
        string csv = grabador.RutaSesionGuardada;
        string registros = Path.GetFullPath(Path.Combine(Application.persistentDataPath, "Registros_MoCap"));
        Exigir(csv != null && Path.GetDirectoryName(csv) == registros && File.ReadLines(csv).Count() > 10,
            "La sesión no se guardó en el directorio de usuario.");
        Exigir(File.ReadLines(csv).First().Contains("Codo_Izq(deg)"), "Falta el ángulo de codo.");
        Exigir(!Directory.Exists(RutasMoCap.Videos) &&
            !Directory.EnumerateDirectories(registros, "TempFrames_*").Any(), "La beta generó fotogramas de vídeo.");
        Debug.Log($"[H-031] CSV sintético: {csv}");

        // Ejecutar la acción del panel que lleva consigo la ruta exacta de la sesión.
        while (!paneles.Vista.Comparar.isActiveAndEnabled) yield return null;
        paneles.Vista.Comparar.onClick.Invoke();
        while (SceneManager.GetActiveScene().name != "EscenaComparacion") yield return null;
        yield return null;
        var comparador = UnityEngine.Object.FindAnyObjectByType<ComparadorSesionesMoCap>();
        PuertoSerieSimulado.FlujoContinuo = null;
        Exigir(comparador.archivoComparar == csv, "Comparación no recibió la sesión recién guardada.");
        if (comparador.inputArchivoBase != null) comparador.inputArchivoBase.SetTextWithoutNotify(antiguo);
        else comparador.archivoBase = antiguo;
        comparador.EjecutarComparacion();
        while (!comparador.textResultados.text.Contains("Similitud angular (DTW):")) yield return null;
        Exigir(comparador.textResultados.text.Contains(Path.GetFullPath(antiguo)) &&
            comparador.textResultados.text.Contains(Path.GetFullPath(csv)),
            "El informe no identifica los CSV usados.");
        Exigir(Directory.EnumerateFiles(Path.Combine(registros, "Graficos"), "comparacion_biomecanica.png",
            SearchOption.AllDirectories).Any(), "Falta el PNG en el directorio de usuario.");
        Debug.Log(comparador.textResultados.text);
        comparador.IrAlMenuPrincipal();
        while (SceneManager.GetActiveScene().name != "MenuPrincipal") yield return null;
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }
}
#endif
