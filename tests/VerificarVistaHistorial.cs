using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public static partial class VerificarPerfilEjercicio
{
    private static readonly bool HistorialH064 = Environment.GetCommandLineArgs().Contains("-mocapHistorial");

    private static void IniciarHistorial()
    {
        VerificarDisposicionInicio("historial");
        var archivos = Directory.GetFiles(Registros()).ToDictionary(p => p, File.ReadAllBytes);
        File.Delete(Path.Combine(Registros(), "Historial", "historial_v1.json"));
        var acceso = GameObject.Find("Historial").GetComponent<Button>();
        MoverFoco(MoveDirection.Up, GameObject.Find("Salir").GetComponent<Button>());
        MoverFoco(MoveDirection.Left, acceso);
        SometerFoco(acceso);
        Siguiente(Menu, Esperar);

        void Esperar()
        {
            if (GameObject.Find("Perfil del historial") == null) { paso = Esperar; return; }
            var filtro = GameObject.Find("Perfil del historial").GetComponent<TMP_Dropdown>();
            var medida = GameObject.Find("Medida del historial").GetComponent<TMP_Dropdown>();
            var antiguas = GameObject.Find("Más antiguas").GetComponent<Button>();
            var volver = GameObject.Find("Volver a Inicio").GetComponent<Button>();
            VerificarFocoVisible(filtro);
            var zona = GameObject.Find("Historial local").transform;
            Canvas.ForceUpdateCanvases();
            var cajas = zona.Cast<RectTransform>().Select(r => RectEnPantalla(r)).ToArray();
            for (int i = 0; i < cajas.Length; i++)
            {
                string nombre = zona.GetChild(i).name;
                Exigir(Contiene(new Rect(Vector2.zero, resolucionOverlay), cajas[i]),
                    $"Historial fuera de pantalla: {nombre} {cajas[i]}");
                for (int j = i + 1; j < cajas.Length; j++)
                    Exigir(!cajas[i].Overlaps(cajas[j]),
                        $"Historial solapado: {nombre} {cajas[i]} y {zona.GetChild(j).name} {cajas[j]}");
            }
            foreach (var texto in zona.GetComponentsInChildren<TMP_Text>().Where(t => t.text.Length > 0))
                VerificarTextoInicio(texto);
            string primera = TextoInicio("Sesión reciente").text;
            string segunda = TextoInicio("Sesión anterior").text;
            Exigir(filtro.captionText.text == "Banca" && medida.captionText.text.Contains("ROM medio") &&
                primera.Contains("90 %") && primera.Contains("1/2") && primera.Contains("40°") &&
                primera.Contains("Repeticiones 1") && primera.Contains("Sin carga externa") &&
                segunda.Contains("80 %") && segunda.Contains("30°"), "Faltan métricas, orden o condición.");
            ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "..", "..", $"historial-{TamanoOverlay}.png"));
            PrepararTeclado();
            ProbarRecorridoTab(new Selectable[] { filtro, medida, antiguas, volver }, () =>
            {
                MoverFoco(MoveDirection.Down, medida);
                MoverFoco(MoveDirection.Down, antiguas);
                SometerFoco(antiguas);
                Exigir(TextoInicio("Sesión anterior").text.Contains("70 %"), "No avanzó la página.");
                filtro.Select();
                SometerFoco(filtro);
                var opciones = VerificarListaInicio(filtro).content.GetComponentsInChildren<Toggle>();
                Exigir(opciones.Length == 2, "Falta el grupo sin perfil.");
                MoverFoco(MoveDirection.Down, opciones[1]);
                SometerFoco(opciones[1]);
                Siguiente(Menu, () =>
                {
                    Exigir(filtro.captionText.text == "Sin perfil" && TextoInicio("Sesión reciente").text.Contains("3 s") &&
                        TextoInicio("Sesión reciente").text.Contains("Similitud —") &&
                        TextoInicio("Sesión anterior").text.Contains("CSV ilegible"), "Legado o CSV corrupto ocultos.");
                    volver.Select();
                    SometerFoco(volver);
                    Siguiente(Menu, () =>
                    {
                        VerificarFocoVisible(acceso);
                        Exigir(Selector().value == 0 && PlayerPrefs.GetString("MoCap_MAC_Cadera") == MacManual &&
                            PlayerPrefs.GetString("MoCap_COM") == PuertoSerieSimulado.Ausente &&
                            archivos.Count == Directory.GetFiles(Registros()).Length &&
                            archivos.All(par => File.ReadAllBytes(par.Key).SequenceEqual(par.Value)),
                            "Se modificaron las preferencias o los CSV, diagnósticos o PNG.");
                        InputSystem.RemoveDevice(tecladoCaptura);
                        Application.runInBackground = ejecucionEnSegundoPlano;
                        Debug.Log($"[H-064] PASS Historial {TamanoOverlay}: filtro, evolución, legado, foco, bytes y preferencias");
                        Terminar(0);
                    });
                });
            });
        }
    }
}
