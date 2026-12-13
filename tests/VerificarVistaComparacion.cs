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
        FileStream bloqueo = null;
        string comun = Path.Combine(Registros(), "nueva carpeta", new string('m', 85));
        string cola = Path.Combine("tomas", new string('c', 65), "Misma toma á.csv");
        string largaRef = Path.Combine(comun, "u0041", cola);
        string largaEval = Path.Combine(comun, "U00000041", cola);

        VerificarOrigenes("Demo del perfil: " + perfil.Nombre, "Grabada en esta sesión");
        ElegirCsv("Elegir referencia", null);
        ElegirCsv("Elegir sesión evaluada", null);
        VerificarOrigenes("Demo del perfil: " + perfil.Nombre, "Grabada en esta sesión");
        Exigir(comparador.inputArchivoBase.text == referencia && comparador.inputArchivoComparar.text == evaluado &&
            EventSystem.current.currentSelectedGameObject.name == "Elegir sesión evaluada",
            "Cancelar el selector no conservó la precarga o el foco.");

        var campoEvaluado = comparador.inputArchivoComparar;
        campoEvaluado.ActivateInputField();
        Siguiente(Comparacion, EditarYCancelar);

        void EditarYCancelar()
        {
            Exigir(campoEvaluado.isFocused, "No empezó la edición de la ruta precargada.");
            campoEvaluado.text = evaluado + ".borrador.csv";
            Exigir(comparador.archivoComparar == evaluado, "El borrador cambió el archivo antes de confirmarlo.");
            VerificarOrigenes("Demo del perfil: " + perfil.Nombre, "Grabada en esta sesión");
            UnityEditor.EditorGUIUtility.QueueGameViewInputEvent(Event.KeyboardEvent("escape"));
            Siguiente(Comparacion, ConfirmarOtraRuta);
        }

        void ConfirmarOtraRuta()
        {
            Exigir(!campoEvaluado.isFocused && campoEvaluado.wasCanceled &&
                campoEvaluado.text == evaluado && comparador.archivoComparar == evaluado,
                "Escape no restauró la ruta de Captura.");
            VerificarOrigenes("Demo del perfil: " + perfil.Nombre, "Grabada en esta sesión");
            campoEvaluado.ActivateInputField();
            Siguiente(Comparacion, () =>
            {
                Exigir(campoEvaluado.isFocused, "No se reactivó la edición después de Escape.");
                string editada = evaluado + ".editada.csv";
                campoEvaluado.text = editada;
                UnityEditor.EditorGUIUtility.QueueGameViewInputEvent(Event.KeyboardEvent("return"));
                Siguiente(Comparacion, () =>
                {
                    Exigir(!campoEvaluado.isFocused && !campoEvaluado.wasCanceled &&
                        campoEvaluado.text == editada && comparador.archivoComparar == editada,
                        "Enter no confirmó la ruta editada.");
                    VerificarOrigenes("Demo del perfil: " + perfil.Nombre, "Ruta escrita");
                    ProbarRutasHomónimas();
                });
            });
        }

        void ProbarRutasHomónimas()
        {
            ElegirCsv("Elegir referencia", largaRef);
            campoEvaluado.text = largaEval;
            VerificarOrigenes("Archivo elegido", "Ruta escrita");
            foreach (string nombre in new[] { "Referencia", "Sesión evaluada" })
                VerificarTextoVisible(Rotulo("Archivo de " + nombre));
            VerificarRuta(comparador.inputArchivoBase, largaRef);
            VerificarRuta(campoEvaluado, largaEval);
            Exigir(Rotulo("Archivo de Referencia").GetParsedText() == "Misma toma á.csv" &&
                Rotulo("Archivo de Sesión evaluada").GetParsedText() == "Misma toma á.csv" &&
                CarpetaVisible("Referencia").Contains("/u0041/tomas/") &&
                CarpetaVisible("Sesión evaluada").Contains("/U00000041/tomas/") &&
                comparador.archivoBase == largaRef && comparador.archivoComparar == largaEval,
                "Las rutas largas ocultaron un nombre o la parte distinta de los directorios, o se alteró la selección.");
            ScreenCapture.CaptureScreenshot(Path.Combine(evidencia, $"archivos-homonimos-{TamanoOverlay}.png"));
            Siguiente(Comparacion, ProbarArchivosInvalidos);
        }

        static void VerificarRuta(TMP_InputField campo, string original)
        {
            campo.textComponent.ForceMeshUpdate();
            string rutaDibujada = campo.textComponent.GetParsedText().TrimEnd('\u200B');
            Exigir(campo.text == original && campo.textComponent.textInfo.lineCount == 1 &&
                rutaDibujada == original.Replace('\\', '/'),
                $"El campo no conservó y mostró la ruta completa: «{rutaDibujada}».");
            const BindingFlags privado = BindingFlags.Instance | BindingFlags.NonPublic;
            campo.ProcessEvent(Event.KeyboardEvent("^a"));
            string paraCopiar = (string)typeof(TMP_InputField).GetMethod("GetSelectedString", privado).Invoke(campo, null);
            Exigir(paraCopiar == original, "La selección que usa Copiar no contiene la ruta original.");
        }

        void ProbarArchivosInvalidos()
        {
            comparador.inputArchivoBase.text = "";
            ElegirCsv("Elegir referencia", null);
            VerificarOrigenes("", "Ruta escrita");
            Exigir(comparador.archivoBase == "" && Rotulo("Archivo de Referencia").text == "Sin archivo" &&
                comparador.inputArchivoComparar.text == largaEval, "Vaciar la referencia alteró la fila evaluada.");
            comparador.inputArchivoComparar.text = "";
            Exigir(Rotulo("Archivo de Sesión evaluada").text == "Sin archivo", "No se vació el evaluado.");

            File.Copy(Environment.GetEnvironmentVariable("MOCAP_H024_FIXTURE"), exe, true);
            File.WriteAllText(modo, "lento");
            File.WriteAllBytes(otraRef, perfil.referenciaCsv.bytes);
            File.WriteAllText(sinDatos, "Tiempo(s),Codo_Izq(deg)\n");
            comparador.inputArchivoComparar.text = evaluado + ".ausente.csv";
            ElegirCsv("Elegir referencia", otraRef);
            bloqueo = File.Open(otraRef, FileMode.Open, FileAccess.Read, FileShare.None);
            SometerComparacion(iniciar);
            EsperarAnalisis(ArchivosInvalidos);
        }

        void ArchivosInvalidos()
        {
            bloqueo.Dispose();
            var referenciaMarcada = Rotulo("Error de Referencia");
            var evaluadaMarcada = Rotulo("Error de Sesión evaluada");
            VerificarTextoVisible(referenciaMarcada);
            VerificarTextoVisible(evaluadaMarcada);
            string refVisible = referenciaMarcada.GetParsedText();
            string evalVisible = evaluadaMarcada.GetParsedText();
            Exigir(refVisible.Contains("No se puede abrir") && evalVisible.Contains("No se encontró") &&
                EventSystem.current.currentSelectedGameObject == comparador.inputArchivoBase.gameObject,
                $"La UI no atribuyó cada error de archivo a su fila. Referencia: «{refVisible}»; evaluada: «{evalVisible}».");
            ElegirCsv("Elegir sesión evaluada", evaluado);
            Exigir(referenciaMarcada.text == refVisible && evaluadaMarcada.text == "",
                "Corregir una fila borró el diagnóstico de la otra.");
            ElegirCsv("Elegir referencia", null);
            Exigir(referenciaMarcada.text == refVisible &&
                EventSystem.current.currentSelectedGameObject.name == "Elegir referencia",
                "Cancelar no conservó el diagnóstico y el foco del selector.");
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
                        VerificarOrigenes("Ruta escrita · Demo del perfil: " + perfil.Nombre, "Archivo elegido");
                        Exigir(comparador.textResultados.text.Contains("Análisis cancelado") &&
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
                Exigir(Rotulo("Error de Sesión evaluada").text.Contains("Revisa las muestras y los ángulos") &&
                    EventSystem.current.currentSelectedGameObject == comparador.inputArchivoComparar.gameObject &&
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
                VerificarOrigenes("Ruta escrita · Demo del perfil: " + perfil.Nombre, "Archivo elegido");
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
                Debug.Log($"[H-042] PASS archivos {TamanoOverlay}: homónimos, edición, procedencia, avisos y foco.");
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

        string CarpetaVisible(string rol)
        {
            var carpeta = Rotulo("Carpeta de " + rol);
            carpeta.ForceMeshUpdate();
            return carpeta.GetParsedText();
        }

        void VerificarOrigenes(string referenciaEsperada, string evaluadaEsperada)
        {
            Exigir(Rotulo("Procedencia de Referencia").text == referenciaEsperada &&
                Rotulo("Procedencia de Sesión evaluada").text == evaluadaEsperada,
                "La procedencia no coincide con la forma de cargar los archivos.");
        }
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
