using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

public static partial class VerificarPerfilEjercicio
{
    private static void AbrirComparacionH024()
    {
        var perfil = ConfigurarEscenaEjercicio.CargarCatalogo().Single(p => p.Nombre == "Press banca plano");
        ConfigurarEscenaEjercicio.GuardarSeleccion(perfil);
        string evaluado = Path.Combine(Registros(), "Captura de prueba á.csv");
        var filas = perfil.referenciaCsv.text.Trim().Split('\n');
        int codoIzq = Array.IndexOf(filas[0].Trim().Split(','), "Codo_Izq(deg)");
        var cultura = System.Globalization.CultureInfo.InvariantCulture;
        var muestras = filas.Skip(1).Select(fila =>
        {
            var campos = fila.Trim().Split(',');
            double tiempo = double.Parse(campos[0], cultura) * 10;
            return $"{tiempo.ToString(cultura)},{campos[codoIzq]}";
        });
        File.WriteAllLines(evaluado, new[] { "Tiempo(s),Codo_Izq(deg)" }.Concat(muestras));
        var preparar = typeof(ConfigurarEscenaEjercicio).GetMethod("PrepararComparacion",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        preparar.Invoke(null, new object[] { evaluado, perfil });
        UnityEngine.SceneManagement.SceneManager.LoadScene(Comparacion);
        Siguiente(Comparacion, () => ProbarAnalisisH024(evaluado, perfil));
    }

    private static void ProbarAnalisisH024(string evaluado, PerfilEjercicio perfil)
    {
        var comparador = Buscar<ComparadorSesionesMoCap>();
        var canvas = comparador.inputArchivoBase.GetComponentInParent<Canvas>();
        if (!VerificarOverlayReal(canvas, "[H-024]"))
        {
            paso = () => ProbarAnalisisH024(evaluado, perfil);
            return;
        }
        VerificarDisposicionComparacion(comparador, false);
        string referencia = perfil.referenciaCsv.name + ".csv";
        string carpeta = Path.Combine(Application.dataPath, "..", "codigos python");
        string exe = Path.Combine(carpeta, ComparadorSesionesMoCap.NombreEjecutable);
        string py = Path.Combine(carpeta, ComparadorSesionesMoCap.NombreScript);
        string modo = Path.Combine(carpeta, "h024-modo.txt");
        string pids = Path.Combine(carpeta, "h024-procesos.txt");
        string evidencia = Environment.GetEnvironmentVariable("MOCAP_H024_EVIDENCIA");
        string otraRef = Path.Combine(Registros(), "Referencia bloqueada.csv");
        string sinDatos = Path.Combine(Registros(), "Sin muestras.csv");
        const string cancelar = "Cancelar análisis";
        const string iniciar = "Iniciar comparación";

        File.Copy(Environment.GetEnvironmentVariable("MOCAP_H024_FIXTURE"), exe, true);
        File.WriteAllText(modo, "lento");
        File.WriteAllBytes(otraRef, perfil.referenciaCsv.bytes);
        File.WriteAllText(sinDatos, "Tiempo(s),Codo_Izq(deg)\n");
        comparador.inputArchivoComparar.text = evaluado + ".ausente.csv";
        ElegirCsv("Elegir referencia", otraRef);
        var bloqueo = File.Open(otraRef, FileMode.Open, FileAccess.Read, FileShare.None);
        SometerComparacion(iniciar);
        EsperarAnalisis(ArchivosInvalidos);

        void ArchivosInvalidos()
        {
            bloqueo.Dispose();
            var referenciaMarcada = Rotulo("Referencia");
            var evaluadaMarcada = Rotulo("Sesión evaluada");
            referenciaMarcada.ForceMeshUpdate();
            evaluadaMarcada.ForceMeshUpdate();
            string refVisible = referenciaMarcada.GetParsedText();
            string evalVisible = evaluadaMarcada.GetParsedText();
            Exigir(refVisible.Contains("No se puede abrir") && evalVisible.Contains("No se encontró") &&
                !refVisible.Contains("<color") && !evalVisible.Contains("<color") &&
                referenciaMarcada.textBounds.size.x <= referenciaMarcada.rectTransform.rect.width &&
                evaluadaMarcada.textBounds.size.x <= evaluadaMarcada.rectTransform.rect.width,
                $"La UI no atribuyó cada error de archivo a su fila. Referencia: «{refVisible}»; evaluada: «{evalVisible}».");
            ElegirCsv("Elegir sesión evaluada", evaluado);
            comparador.inputArchivoBase.text = referencia;
            LanzarLento((padre, hijo, temporal) =>
            {
                var boton = GameObject.Find(cancelar).GetComponent<Button>();
                var vuelta = GameObject.Find("Volver al inicio").GetComponent<Button>();
                var metodo = Rotulo("Método");
                Rect pantalla = new Rect(Vector2.zero, resolucionOverlay);
                Rect estado = RectEnPantalla(metodo.rectTransform);
                Rect accion = RectEnPantalla((RectTransform)boton.transform);
                metodo.ForceMeshUpdate();
                Exigir(Contiene(pantalla, accion) && Contiene(pantalla, estado) && !accion.Overlaps(estado) &&
                    metodo.text.Contains("Analizando") && !metodo.text.Contains("%") && !metodo.isTextOverflowing,
                    "Estado o acción de espera ilegibles o fuera de pantalla.");
                Exigir(EventSystem.current.currentSelectedGameObject == boton.gameObject &&
                    boton.colors.selectedColor != boton.colors.normalColor &&
                    !comparador.inputArchivoBase.IsInteractable() && !comparador.inputArchivoComparar.IsInteractable() &&
                    !GameObject.Find("Elegir referencia").GetComponent<Button>().IsInteractable() &&
                    !GameObject.Find("Elegir sesión evaluada").GetComponent<Button>().IsInteractable(),
                    "La espera no dejó foco visible en Cancelar o permitió editar las entradas.");
                VerificarPuntero(boton);
                VerificarPuntero(vuelta);
                MoverFoco(MoveDirection.Up, vuelta);
                MoverFoco(MoveDirection.Down, boton);
                ScreenCapture.CaptureScreenshot(Path.Combine(evidencia, $"analizando-{TamanoOverlay}.png"));
                Siguiente(Comparacion, () =>
                {
                    SometerFoco(boton);
                    EsperarAnalisis(() =>
                    {
                        VerificarCierre(padre, hijo, temporal);
                        Exigir(comparador.textResultados.text.Contains("Análisis cancelado") &&
                            comparador.textResultados.text.Contains("CSV sintético") &&
                            comparador.textResultados.text.Contains("CSV de origen:") &&
                            comparador.inputArchivoBase.text == referencia && comparador.inputArchivoComparar.text == evaluado &&
                            EventSystem.current.currentSelectedGameObject.name == iniciar,
                            "Cancelar perdió selección, procedencia o foco.");
                        ScreenCapture.CaptureScreenshot(Path.Combine(evidencia, $"cancelado-{TamanoOverlay}.png"));
                        Siguiente(Comparacion, () => LanzarLento(CambiarDuranteAnalisis));
                    });
                });
            });
        }

        void CambiarDuranteAnalisis(Process padre, Process hijo, string temporal)
        {
            comparador.inputArchivoComparar.text = sinDatos;
            EsperarAnalisis(() =>
            {
                VerificarCierre(padre, hijo, temporal);
                Exigir(comparador.inputArchivoComparar.text == sinDatos && !comparador.textResultados.text.Contains("RESULTADO TARDÍO"),
                    "Un resultado pendiente desplazó la selección nueva.");
                File.Move(py, py + ".guardado");
                File.WriteAllText(modo, "fallo");
                SometerComparacion(iniciar);
                EsperarAnalisis(FalloAuxiliar);
            });
        }

        void FalloAuxiliar()
        {
            Exigir(comparador.textResultados.text.Contains("No se pudo completar el análisis") &&
                !comparador.textResultados.text.Contains("Fallo controlado") &&
                comparador.inputArchivoBase.text == referencia && comparador.inputArchivoComparar.text == sinDatos,
                "El fallo del auxiliar cambió la selección o mostró diagnóstico crudo.");
            File.Delete(exe);
            File.WriteAllText(exe, "No es un ejecutable PE");
            File.Move(py + ".guardado", py);
            SometerComparacion(iniciar);
            EsperarAnalisis(() =>
            {
                Exigir(Rotulo("Sesión evaluada").text.Contains("Revisa las muestras y los ángulos") &&
                    comparador.textResultados.text.Contains("elige otro CSV") &&
                    comparador.inputArchivoComparar.text == sinDatos,
                    $"El respaldo Python no explicó el error de datos: {comparador.textResultados.text}");
                ElegirCsv("Elegir sesión evaluada", evaluado);
                SometerComparacion(iniciar);
                EsperarAnalisis(ResultadoReal);
            });
        }

        void ResultadoReal()
        {
            var grafico = Buscar<GraficoSimilitudMoCap>().transform;
            Exigir(comparador.textResultados.text.Contains("Similitud angular (DTW): 100.00%") &&
                comparador.textResultados.text.Contains("No mide el ritmo.") &&
                comparador.textResultados.text.Contains("Sin comparar de la referencia: Hombro Izq, Hombro Der, Codo Der.") &&
                comparador.textResultados.text.Contains("Referencia sintética de demostración") &&
                comparador.textResultados.text.Contains(evaluado) &&
                grafico.Find("Codo Izq").gameObject.activeSelf && !grafico.Find("Codo Der").gameObject.activeSelf &&
                Directory.GetFiles(Path.Combine(Registros(), "Graficos"), "comparacion_biomecanica.png",
                    SearchOption.AllDirectories).Length > 0 &&
                EventSystem.current.currentSelectedGameObject.name == "Cambiar archivos",
                $"El reintento no mostró el resultado real: {comparador.textResultados.text}");
            VerificarDisposicionComparacion(comparador, true);
            var reporte = comparador.textResultados;
            var visor = RectEnPantalla(reporte.GetComponentInParent<ScrollRect>().viewport);
            // El botón flotante de F11 se dibuja por encima del Canvas.
            // Reservar la mitad superior del visor para el contexto de la puntuación.
            visor.yMin = visor.center.y;
            reporte.ForceMeshUpdate();
            foreach (string detalle in new[] { "Cobertura de la referencia: 1 de 4 series angulares.",
                "Duración registrada: referencia 2.00 s; evaluada 20.00 s." })
            {
                int inicioDetalle = reporte.text.IndexOf(detalle, StringComparison.Ordinal);
                Exigir(inicioDetalle >= 0, $"Falta el contexto del resultado: {detalle}");
                var caracteres = reporte.textInfo.characterInfo.Take(reporte.textInfo.characterCount)
                    .Where(c => c.isVisible && c.index >= inicioDetalle && c.index < inicioDetalle + detalle.Length).ToArray();
                Exigir(caracteres.Length > 0 && caracteres.All(c =>
                    visor.Contains(RectTransformUtility.WorldToScreenPoint(null, reporte.transform.TransformPoint(c.topLeft))) &&
                    visor.Contains(RectTransformUtility.WorldToScreenPoint(null, reporte.transform.TransformPoint(c.bottomRight)))),
                    $"El contexto del resultado no quedó en la parte superior del visor: {detalle}");
            }
            ScreenCapture.CaptureScreenshot(Path.Combine(evidencia, $"resultado-{TamanoOverlay}.png"));
            Siguiente(Comparacion, () =>
            {
                SometerComparacion("Cambiar archivos");
                Exigir(comparador.inputArchivoBase.text == referencia && comparador.inputArchivoComparar.text == evaluado &&
                    EventSystem.current.currentSelectedGameObject.name == iniciar, "Cambiar archivos perdió la selección o el foco.");
                SalirConResultadoPendiente();
            });
        }

        void SalirConResultadoPendiente()
        {
            const BindingFlags privado = BindingFlags.Instance | BindingFlags.NonPublic;
            SometerComparacion(iniciar);
            object trabajo = typeof(ComparadorSesionesMoCap).GetField("trabajo", privado).GetValue(comparador);
            var tarea = (Task)trabajo.GetType().GetProperty("Tarea").GetValue(trabajo);
            // Solo el banco espera en este frame para impedir el Update automático entre la salida
            // real de DTW y el Submit que reproduce la carrera.
            Exigir(tarea.Wait(TimeSpan.FromSeconds(30)), "DTW no terminó a tiempo para reproducir la salida.");
            object resultado = tarea.GetType().GetProperty("Result").GetValue(tarea);
            Exigir(resultado.GetType().GetProperty("Reporte").GetValue(resultado) is string dtw &&
                dtw.Contains("100.00% de parecido") &&
                resultado.GetType().GetProperty("Importancias").GetValue(resultado) is
                    System.Collections.Generic.IReadOnlyDictionary<string, float> similitudes &&
                similitudes.TryGetValue("Codo_Izq(deg)", out float codoIzq) && codoIzq == 100f,
                "La prueba de salida requiere un resultado DTW exitoso y todavía sin consumir.");

            var vuelta = GameObject.Find("Volver al inicio").GetComponent<Button>();
            var codo = Buscar<GraficoSimilitudMoCap>().transform.Find("Codo Izq").gameObject;
            string textoAntes = comparador.textResultados.text;
            int frame = Time.frameCount;
            vuelta.Select();
            SometerFoco(vuelta);
            Exigir(comparador.isActiveAndEnabled && Time.frameCount == frame,
                "La escena se descargó antes de poder reproducir el orden de la carrera.");
            typeof(ComparadorSesionesMoCap).GetMethod("Update", privado).Invoke(comparador, null);
            Exigir(Time.frameCount == frame && comparador.inputArchivoBase.isActiveAndEnabled &&
                GameObject.Find("Cambiar archivos") == null && !codo.activeSelf &&
                comparador.textResultados.text == textoAntes &&
                EventSystem.current.currentSelectedGameObject == vuelta.gameObject,
                "Volver al inicio permitió publicar el resultado o cambiar el foco antes de descargar la escena.");
            Debug.Log($"[H-024] Salida con DTW completo: Submit y Update en frame {frame}, vista y foco intactos ({TamanoOverlay}).");

            Siguiente(Menu, () =>
            {
                Debug.Log($"[H-024] Inicio alcanzado tras descartar DTW pendiente ({TamanoOverlay}).");
                File.Copy(Environment.GetEnvironmentVariable("MOCAP_H024_FIXTURE"), exe, true);
                File.WriteAllText(modo, "lento");
                Pulsar("IrAComparacion");
                Siguiente(Comparacion, () =>
                {
                    comparador = Buscar<ComparadorSesionesMoCap>();
                    ElegirCsv("Elegir sesión evaluada", evaluado);
                    LanzarLento(SalirDuranteAnalisis);
                });
            });
        }

        void SalirDuranteAnalisis(Process padre, Process hijo, string temporal)
        {
            SometerComparacion("Volver al inicio");
            Siguiente(Menu, Comprobar);
            void Comprobar()
            {
                if (!padre.HasExited || !hijo.HasExited || Directory.Exists(temporal))
                {
                    paso = Comprobar;
                    return;
                }
                VerificarCierre(padre, hijo, temporal);
                File.Delete(exe);
                Debug.Log($"[H-024] PASS Overlay {TamanoOverlay}: foco, respuesta, filas, cancelación, salida y reintento DTW");
                Terminar(0);
            }
        }

        void LanzarLento(Action<Process, Process, string> listo)
        {
            File.Delete(pids);
            int fotograma = Time.frameCount;
            SometerComparacion(iniciar);
            comparador.EjecutarComparacion(); // Doble solicitud de inicio por la API pública.
            Siguiente(Comparacion, Comprobar);
            void Comprobar()
            {
                Exigir(GameObject.Find(cancelar) != null, $"La espera terminó antes de cancelar: {comparador.textResultados.text}");
                if (!File.Exists(pids))
                {
                    paso = Comprobar;
                    return;
                }
                string[] valores = File.ReadAllLines(pids);
                if (valores.Length < 3)
                {
                    paso = Comprobar;
                    return;
                }
                Exigir(valores.Length == 3 && Time.frameCount >= fotograma + 6 && valores[0] != valores[1],
                    "No avanzaron frames de Unity o no hubo exactamente un árbol onefile con padre y trabajador.");
                var padre = Process.GetProcessById(int.Parse(valores[0]));
                var hijo = Process.GetProcessById(int.Parse(valores[1]));
                Exigir(padre.Handle != IntPtr.Zero && hijo.Handle != IntPtr.Zero &&
                    padre.ProcessName == "analizador_mocap_dtw" && hijo.ProcessName == padre.ProcessName &&
                    Directory.Exists(valores[2]), "No se observó un árbol PyInstaller activo.");
                listo(padre, hijo, valores[2]);
            }
        }

        TMP_Text Rotulo(string nombre) => GameObject.Find(nombre).GetComponent<TMP_Text>();
    }

    private static void VerificarCierre(Process padre, Process hijo, string temporal)
    {
        using (padre)
        using (hijo)
        {
            Exigir(padre.HasExited && hijo.HasExited && !Directory.Exists(temporal),
                $"Sigue viva la ejecución {padre.Id}/{hijo.Id} o quedó su carpeta {temporal}.");
            Debug.Log($"[H-024] Cerrados padre {padre.Id} y worker {hijo.Id}; temporal eliminado: {temporal}");
        }
    }
}
