using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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
        string cicloConPausa = Path.Combine(Registros(), "Ciclo sintético con pausa.csv");
        const string avisoMovimientoLegado = "Rango de movimiento y diferencia bilateral: métricas no disponibles";
        string otraRef = Path.Combine(Registros(), "Referencia bloqueada.csv");
        string sinDatos = Path.Combine(Registros(), "Sin muestras.csv");
        const string cancelar = "Cancelar análisis";
        const string iniciar = "Iniciar comparación";
        const string exportar = "Exportar informe";
        string informes = Path.Combine(Registros(), "Informes");
        string graficos = Path.Combine(Registros(), "Graficos");
        FileStream bloqueo = null;
        string comun = Path.Combine(Registros(), "nueva carpeta", new string('m', 85));
        string cola = Path.Combine("tomas", new string('c', 65), "Misma toma á.csv");
        string largaRef = Path.Combine(comun, "u0041", cola);
        string largaEval = Path.Combine(comun, "U00000041", cola);

        var campoEvaluado = comparador.inputArchivoComparar;
        PrepararTeclado();
        var barra = comparador.textResultados.GetComponentInParent<ScrollRect>().verticalScrollbar;
        var modoPantalla = VerificarBotonVentana();
        var volver = GameObject.Find("Volver al inicio").GetComponent<Button>();
        var botonReferencia = GameObject.Find("Elegir referencia").GetComponent<Button>();
        var botonEvaluado = GameObject.Find("Elegir sesión evaluada").GetComponent<Button>();
        var botonIniciar = GameObject.Find(iniciar).GetComponent<Button>();
        VerificarContrasteBoton(botonReferencia, new Color32(24, 41, 58, 255));
        VerificarContrasteBoton(botonIniciar, new Color32(32, 52, 71, 255));
        Exigir(GameObject.Find(exportar) == null, "Se puede exportar sin Resultados aceptados.");
        var campo = comparador.inputArchivoBase;
        Color fondoFoco = campo.targetGraphic.color * campo.colors.selectedColor;
        Contraste("campo con foco", ((TMP_Text)campo.placeholder).color, fondoFoco, 4.5f);
        Contraste("ruta seleccionada", campo.textComponent.color,
            Color.Lerp(fondoFoco, campo.selectionColor, campo.selectionColor.a), 4.5f);
        var ordenArchivos = new Selectable[] { campo, botonReferencia, campoEvaluado, botonEvaluado, botonIniciar,
            barra, modoPantalla, volver }.Where(control => control.isActiveAndEnabled).ToArray();
        ProbarRecorridoTab(ordenArchivos, ProbarSelector, () =>
            ScreenCapture.CaptureScreenshot(Path.Combine(evidencia, $"archivos-foco-{TamanoOverlay}.png")));

        void ProbarSelector()
        {
            Exigir(!campo.isFocused && !campoEvaluado.isFocused, "Tab activó la edición de ruta.");
            VerificarOrigenes("Demo del perfil: " + perfil.Nombre, "Grabada en esta sesión");
            ElegirCsv("Elegir referencia", null);
            ElegirCsv("Elegir sesión evaluada", null);
            VerificarOrigenes("Demo del perfil: " + perfil.Nombre, "Grabada en esta sesión");
            Exigir(campo.text == referencia && campoEvaluado.text == evaluado &&
                EventSystem.current.currentSelectedGameObject.name == "Elegir sesión evaluada",
                "Cancelar el selector no conservó la precarga o el foco.");
            campoEvaluado.ActivateInputField();
            Siguiente(Comparacion, EditarYCancelar);
        }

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
                grafico.Find("Codo Izq").gameObject.activeSelf &&
                new[] { "Hombro Izq", "Hombro Der", "Codo Der" }.All(nombre => !grafico.Find(nombre).gameObject.activeSelf) &&
                Directory.GetFiles(Path.Combine(Registros(), "Graficos"), "comparacion_biomecanica.png",
                    SearchOption.AllDirectories).Length > 0 &&
                EventSystem.current.currentSelectedGameObject.name == "Cambiar archivos",
                $"El reintento no mostró el resultado real: {comparador.textResultados.text}");
            VerificarDisposicionComparacion(comparador, true);
            VerificarResumen("100 %", "1 de 4", "2.00 s", "20.00 s");
            Exigir(comparador.textResultados.text.Contains("Cobertura insuficiente: el tiempo de sesión contiene una brecha") &&
                !comparador.textResultados.text.Contains("Repeticiones completas:"),
                "Resultados no distinguió una brecha temporal de cero repeticiones.");
            var cambiar = GameObject.Find("Cambiar archivos").GetComponent<Button>();
            var botonInforme = GameObject.Find(exportar).GetComponent<Button>();
            var fondo = GameObject.Find("Resumen de comparación").GetComponent<Image>().color;
            Exigir(grafico.Find("Codo Izq/Etiqueta").GetComponent<TMP_Text>().text == "Codo Izq *" &&
                grafico.Find("Leyenda").GetComponent<TMP_Text>().text == "* Destacada en el perfil",
                "El destaque de la barra depende del color.");
            Contraste("similitud grande", Rotulo("Similitud del resultado").color, fondo, 3f);
            Contraste("cobertura normal", Rotulo("Etiqueta de cobertura").color, fondo, 4.5f);
            Contraste("aviso de demo", Rotulo("Origen de la referencia").color, fondo, 4.5f);
            VerificarContrasteBoton(botonInforme, new Color32(16, 29, 43, 255));
            cambiar.Select();
            MoverFoco(MoveDirection.Right, botonInforme);
            MoverFoco(MoveDirection.Left, cambiar);
            ProbarRecorridoTab(new Selectable[] { barra, cambiar, botonInforme, modoPantalla, volver }, () =>
            {
                cambiar.Select();
                ScreenCapture.CaptureScreenshot(Path.Combine(evidencia, $"resultado-{TamanoOverlay}.png"));
                Siguiente(Comparacion, DesplazarReporte);
            });

            void DesplazarReporte()
            {
                var resumen = Rotulo("Similitud del resultado").rectTransform;
                Rect original = RectEnPantalla(resumen);
                Rect posicionModo = RectEnPantalla((RectTransform)modoPantalla.transform);
                VerificarDesplazamientoReporte(comparador);
                var scroll = comparador.textResultados.GetComponentInParent<ScrollRect>();
                scroll.verticalNormalizedPosition = 0f;
                Canvas.ForceUpdateCanvases();
                Exigir(RectEnPantalla(resumen) == original && scroll.verticalNormalizedPosition < .01f,
                    "El resumen se movió junto con el informe.");
                Exigir(!modoPantalla.transform.IsChildOf(scroll.transform) &&
                    RectEnPantalla((RectTransform)modoPantalla.transform) == posicionModo,
                    "Modo de pantalla se movió junto con el informe.");
                string html = VerificarExportacion($"parcial-{TamanoOverlay}", true, evaluado);
                Exigir(html.Contains("1 de 4 series angulares") && html.Contains("100 %") &&
                    html.Contains("2.00 s") && html.Contains("20.00 s") && html.Contains("Cobertura parcial") &&
                    html.Contains("Referencia sintética de demostración") && !html.Contains("Demostración completa") &&
                    html.Contains("brecha superior a 0.25 s") && !html.Contains("Repeticiones completas:"),
                    "El HTML no distinguió un resultado parcial con referencia sintética y tempo insuficiente.");
                ScreenCapture.CaptureScreenshot(Path.Combine(evidencia, $"informe-h066-{TamanoOverlay}.png"));
                Debug.Log($"[H-066] PASS exportación parcial, geometría y foco {TamanoOverlay}");
                ScreenCapture.CaptureScreenshot(Path.Combine(evidencia, $"resultado-final-informe-{TamanoOverlay}.png"));
                Siguiente(Comparacion, ProbarDuracionesCortas);
            }
        }

        void ProbarDuracionesCortas()
        {
            if (TamanoOverlay != "640x480")
            {
                ProbarInformeLegado();
                return;
            }

            string corto = Path.Combine(Registros(), "Tres muestras cortas.csv");
            string largo = Path.Combine(Registros(), "Tres muestras en dos segundos.csv");
            File.WriteAllText(corto, "Tiempo(s),Codo_Izq(deg)\n0,10\n0.0025,20\n0.005,30\n");
            File.WriteAllText(largo, "Tiempo(s),Codo_Izq(deg)\n0,10\n1,20\n2,30\n");
            var casos = new[] {
                (corto, largo, "<0.01 s", "2.00 s"),
                (largo, corto, "2.00 s", "<0.01 s"),
                (corto, corto, "<0.01 s", "<0.01 s")
            };
            Probar(0);

            void Probar(int indice)
            {
                SometerComparacion("Cambiar archivos");
                if (indice == 0) VerificarSeleccionOriginal();
                var (re, ev, tiempoRef, tiempoEval) = casos[indice];
                ElegirCsv("Elegir referencia", re);
                ElegirCsv("Elegir sesión evaluada", ev);
                SometerComparacion(iniciar);
                EsperarAnalisis(() =>
                {
                    VerificarResumen("100 %", "1 de 1", tiempoRef, tiempoEval, "Archivo elegido");
                    Exigir(comparador.textResultados.text.Contains($"referencia {tiempoRef}; evaluada {tiempoEval}."),
                        "El informe de las duraciones cortas cambió.");
                    ScreenCapture.CaptureScreenshot(Path.Combine(evidencia, $"duracion-corta-{indice + 1}-640x480.png"));
                    Siguiente(Comparacion, () =>
                    {
                        if (indice + 1 < casos.Length)
                        {
                            Probar(indice + 1);
                            return;
                        }
                        Debug.Log("[H-043] PASS duraciones cortas 640x480: <0.01 s en referencia, evaluada y ambas.");
                        SometerComparacion("Cambiar archivos");
                        comparador.inputArchivoBase.text = referencia;
                        ProbarTempo();
                    });
                });
            }
        }

        void ProbarTempo(bool usarActual = false)
        {
            File.WriteAllText(cicloConPausa,
                "Tiempo(s),Codo_Izq(deg),Codo_Der(deg)\n0,10,17\n0.125,50,57\n0.25,50,57\n0.375,50,57\n0.5,10,17\n");
            string actual = Environment.GetEnvironmentVariable("MOCAP_H062_AUXILIAR");
            if (usarActual)
            {
                File.Copy(actual, exe, true);
                File.Move(py, py + ".guardado");
            }
            ElegirCsv("Elegir sesión evaluada", cicloConPausa);
            SometerComparacion(iniciar);
            EsperarAnalisis(() =>
            {
                string reporte = comparador.textResultados.text;
                const string encabezado = "Repeticiones y tempo (sesión evaluada)";
                Exigir(reporte.Contains(encabezado) && reporte.IndexOf(encabezado) == reporte.LastIndexOf(encabezado) &&
                    reporte.Contains("Repeticiones completas: 1.") &&
                    reporte.Contains("0.000–0.500 s (0.500 s): Descenso 0.125 s · Pausa 0.250 s · Ascenso 0.125 s."),
                    $"Resultados no mostró un único detalle de tempo: {reporte}");
                const string movimiento = "Rango de movimiento y diferencia bilateral (sesión evaluada)";
                Exigir(reporte.Contains(movimiento) && reporte.IndexOf(movimiento) == reporte.LastIndexOf(movimiento) &&
                    reporte.Contains("Codo_Izq(deg) · 5/5: ROM mín. 10.00°, máx. 50.00°, amplitud 40.00°.") &&
                    reporte.Contains("Codo · diferencia bilateral media · 5/5: 7.00°.") &&
                    reporte.Contains("Cadera · diferencia bilateral media · 0/5: no disponible") &&
                    reporte.Contains("CSV de la sesión evaluada") && reporte.Contains(Path.GetFileName(cicloConPausa)) &&
                    reporte.Contains("no evalúan técnica ni seguridad") && !reporte.Contains("SINCO_MOVIMIENTO_V1"),
                    $"Resultados no presentó ROM, diferencia y límites en el informe: {reporte}");
                VerificarDesplazamientoReporte(comparador);
                string html = VerificarExportacion(usarActual ? "auxiliar-actual" : "respaldo-python", false, cicloConPausa);
                Exigir(html.Contains("Repeticiones completas: 1.") && html.Contains("Pausa 0.250 s") &&
                    html.Contains("Codo_Izq(deg) · 5/5: ROM mín. 10.00°, máx. 50.00°, amplitud 40.00°.") &&
                    html.Contains("Codo · diferencia bilateral media · 5/5: 7.00°.") &&
                    html.Contains("Cadera · diferencia bilateral media · 0/5: no disponible") &&
                    html.Contains("sin DTW ni ponderación por tiempo"),
                    "El informe HTML perdió pausas, ROM, diferencia bilateral, cobertura o condiciones.");
                if (!usarActual) File.WriteAllText(Path.Combine(evidencia, "tempo-h062.txt"), reporte);
                File.WriteAllText(Path.Combine(evidencia, usarActual ? "movimiento-h063-actual.txt" : "movimiento-h063-python.txt"), reporte);
                if (usarActual) File.Move(py + ".guardado", py);
                string rutaAuxiliar = usarActual ? "auxiliar actual" : "respaldo Python";
                Debug.Log($"[H-062] PASS Resultados {rutaAuxiliar}: una repetición, pausa y cobertura de la serie principal");
                Debug.Log($"[H-063] PASS Resultados {rutaAuxiliar}: ROM, diferencia bilateral, cobertura e informe desplazable");
                Debug.Log($"[H-066] PASS informe {rutaAuxiliar}: tempo, ROM, diferencia bilateral y archivos originales");
                SometerComparacion("Cambiar archivos");
                if (!usarActual && !string.IsNullOrEmpty(actual))
                {
                    ProbarTempo(true);
                    return;
                }
                ProbarCsvLegado();
            });
        }

        void ProbarCsvLegado()
        {
            File.Delete(exe);
            string sinTiempo = Path.Combine(Registros(), "Legado á sin tiempo.csv");
            File.WriteAllLines(sinTiempo, File.ReadLines(evaluado).Select(linea => linea.Substring(linea.IndexOf(',') + 1)));
            ElegirCsv("Elegir sesión evaluada", sinTiempo);
            SometerComparacion(iniciar);
            EsperarAnalisis(() =>
            {
                VerificarResumen("100 %", "1 de 4", "2.00 s", "duración no disponible");
                string html = VerificarExportacion("csv-legado", false, sinTiempo);
                Exigir(html.Contains("<dt>Duración registrada de la sesión evaluada</dt><dd>No disponible</dd>") &&
                    html.Contains("falta tiempo de sesión utilizable") &&
                    html.Contains("Sin métricas: no hay límites de repeticiones con cobertura disponible.") &&
                    !html.Contains("Repeticiones completas:"),
                    "Se perdieron las condiciones del CSV legado sin tiempo o se confundieron con cero.");
                Debug.Log("[H-066] PASS CSV legado sin tiempo con respaldo Python");
                SometerComparacion("Cambiar archivos");
                ElegirCsv("Elegir sesión evaluada", evaluado);
                GameObject.Find(iniciar).GetComponent<Button>().Select();
                ProbarInformeLegado();
            });
        }

        void ProbarInformeLegado()
        {
            if (GameObject.Find("Cambiar archivos") != null) SometerComparacion("Cambiar archivos");
            VerificarSeleccionOriginal();
            File.Copy(Environment.GetEnvironmentVariable("MOCAP_H024_FIXTURE"), exe, true);
            File.WriteAllText(modo, "informe-legado");
            SometerComparacion(iniciar);
            EsperarAnalisis(() =>
            {
                VerificarResumen("73.25 %", "No disponible", "duración no disponible", "duración no disponible");
                string informe = comparador.textResultados.text;
                Exigir(informe.Replace("\r\n", "\n").StartsWith(
                        "Similitud angular (DTW): 73.25%\nDetalle legado: se comparó el codo izquierdo.",
                         StringComparison.Ordinal) &&
                      informe.Contains("Repeticiones y tempo: métricas no disponibles") &&
                      informe.Contains(avisoMovimientoLegado) &&
                     !informe.Contains("Repeticiones completas:") &&
                    Buscar<GraficoSimilitudMoCap>().transform.Find("Codo Izq").gameObject.activeSelf,
                    $"El lector perdió el informe o la barra del auxiliar sin campos de resumen en JSON: {informe}");
                string html = VerificarExportacion($"salida-legada-{TamanoOverlay}", false, evaluado);
                Exigir(html.Contains("73.25 %") && html.Contains("<dd>No disponible</dd>") &&
                    html.Contains("Métricas no disponibles") && !html.Contains("Repeticiones completas:") &&
                    !html.Contains("Detalle legado: se comparó"),
                    "El HTML de la salida legada perdió la similitud o publicó texto libre.");
                ScreenCapture.CaptureScreenshot(Path.Combine(evidencia, $"resultado-legado-{TamanoOverlay}.png"));
                Siguiente(Comparacion, ProbarAuxiliarAnterior);
            });
        }

        void VerificarSeleccionOriginal()
        {
            VerificarOrigenes("Ruta escrita · Demo del perfil: " + perfil.Nombre, "Archivo elegido");
            Exigir(comparador.inputArchivoBase.text == referencia && comparador.inputArchivoComparar.text == evaluado &&
                EventSystem.current.currentSelectedGameObject.name == iniciar && GameObject.Find(exportar) == null,
                "Cambiar archivos perdió la selección, el foco o mantuvo la exportación visible.");
        }

        string VerificarExportacion(string caso, bool probarFallo, params string[] csv)
        {
            var boton = GameObject.Find(exportar).GetComponent<Button>();
            var estado = Rotulo("Estado del informe");
            var scroll = comparador.textResultados.GetComponentInParent<ScrollRect>();
            var barras = Buscar<GraficoSimilitudMoCap>().GetComponentsInChildren<TMP_Text>(true);
            var graficoAntes = barras.Select(r => (r.text, r.gameObject.activeInHierarchy)).ToArray();
            string informeAntes = comparador.textResultados.text;
            string referenciaAntes = comparador.inputArchivoBase.text;
            string evaluadaAntes = comparador.inputArchivoComparar.text;
            float scrollAntes = scroll.verticalNormalizedPosition;
            var png = Directory.GetFiles(graficos, "*.png", SearchOption.AllDirectories);
            var originales = csv.Concat(png).ToDictionary(ruta => ruta, File.ReadAllBytes);
            string[] htmlAntes = Directory.Exists(informes) ? Directory.GetFiles(informes) : Array.Empty<string>();
            Exigir(png.Length > 0, "No quedaron artefactos de análisis que cotejar.");
            VerificarPuntero(boton);

            if (probarFallo && TamanoOverlay == "640x480")
            {
                Exigir(!Directory.Exists(informes), "La exportación se adelantó a la acción del usuario.");
                File.WriteAllText(informes, "carpeta bloqueada para H-066");
                try
                {
                    SometerComparacion(exportar);
                    Exigir(estado.text.Contains("No se pudo guardar") &&
                        File.ReadAllText(informes) == "carpeta bloqueada para H-066", "El fallo de escritura no se notificó.");
                    VerificarVistaIntacta();
                }
                finally { File.Delete(informes); }
                Debug.Log("[H-066] PASS fallo de escritura: vista, selección, foco, CSV y PNG intactos");
            }

            SometerComparacion(exportar);
            string[] nuevos = Directory.GetFiles(informes).Except(htmlAntes).ToArray();
            Exigir(nuevos.Length == 1 && Path.GetExtension(nuevos[0]) == ".html" &&
                estado.text.Contains(nuevos[0].Replace('\\', '/')),
                "Exportar no publicó un único HTML o no mostró su ruta local.");
            VerificarVistaIntacta();
            var utf8 = new UTF8Encoding(false, true);
            byte[] evidenciaHtml = File.ReadAllBytes(nuevos[0]);
            string html = utf8.GetString(evidenciaHtml);
            string texto = WebUtility.HtmlDecode(html);
            Exigir(html.Contains("<meta charset=\"utf-8\">") && html.Contains("@media print") &&
                !html.Contains("<script") && !html.Contains("src=") && !html.Contains("href=") &&
                !texto.Contains("Graficos/") && !texto.Contains("__JSON_DATA__") &&
                !texto.Contains("\\") && !texto.Contains(":/") &&
                texto.Contains(Path.GetFileName(referenciaAntes)) && texto.Contains(Path.GetFileName(evaluadaAntes)),
                "El documento perdió los nombres base o incluyó rutas o referencias externas.");
            File.WriteAllBytes(Path.Combine(evidencia, $"informe-h066-{caso}.html"), evidenciaHtml);
            return texto;

            void VerificarVistaIntacta()
            {
                Canvas.ForceUpdateCanvases();
                Exigir(EventSystem.current.currentSelectedGameObject == boton.gameObject && boton.IsInteractable() &&
                    comparador.textResultados.text == informeAntes && comparador.inputArchivoBase.text == referenciaAntes &&
                    comparador.inputArchivoComparar.text == evaluadaAntes &&
                    Mathf.Approximately(scroll.verticalNormalizedPosition, scrollAntes) &&
                    barras.Select(r => (r.text, r.gameObject.activeInHierarchy)).SequenceEqual(graficoAntes),
                    "Exportar cambió la selección, el foco, las barras o el desplazamiento de Resultados.");
                Exigir(originales.All(p => File.ReadAllBytes(p.Key).SequenceEqual(p.Value)) &&
                    png.ToHashSet().SetEquals(Directory.GetFiles(graficos, "*.png", SearchOption.AllDirectories)),
                    "Se alteraron los CSV o PNG originales o se generaron otros PNG.");
                var pantalla = new Rect(Vector2.zero, resolucionOverlay);
                Rect salida = RectEnPantalla(estado.rectTransform);
                Rect accion = RectEnPantalla((RectTransform)boton.transform);
                var ocupados = new[] { "Cambiar archivos", "Modo de pantalla", "Volver al inicio", "Panel del reporte",
                    "Resumen de comparación", "Título de la vista", "Identidad" };
                Exigir(Contiene(pantalla, salida) && Contiene(pantalla, accion) && !salida.Overlaps(accion) &&
                    ocupados.All(nombre =>
                    {
                        Rect otra = RectEnPantalla(GameObject.Find(nombre).GetComponent<RectTransform>());
                        return !salida.Overlaps(otra) && !accion.Overlaps(otra);
                    }), $"El botón o el estado del informe se solapó ({TamanoOverlay}).");
                VerificarTextoVisible(boton.GetComponentInChildren<TMP_Text>());
                VerificarTextoVisible(estado);
                Exigir(!estado.isTextOverflowing, $"La ruta de exportación quedó cortada ({TamanoOverlay}).");
            }
        }

        void ProbarAuxiliarAnterior()
        {
            string anterior = Environment.GetEnvironmentVariable("MOCAP_H043_AUXILIAR");
            SometerComparacion("Cambiar archivos");
            File.Delete(exe);
            if (string.IsNullOrEmpty(anterior) || TamanoOverlay != "640x480")
            {
                SalirConResultadoPendiente();
                return;
            }

            string csvSinTiempo = Path.Combine(Registros(), "Codo izquierdo sin tiempo.csv");
            File.WriteAllLines(csvSinTiempo, File.ReadLines(evaluado).Select(linea => linea.Substring(linea.IndexOf(',') + 1)));
            var anteriores = Directory.GetFiles(graficos, "*.png", SearchOption.AllDirectories);
            File.Copy(anterior, exe);
            File.Move(py, py + ".guardado"); // No permitir que un respaldo simule compatibilidad.
            ElegirCsv("Elegir sesión evaluada", csvSinTiempo);
            SometerComparacion(iniciar);
            EsperarAnalisis(() =>
            {
                VerificarResumen("100 %", "1 de 4", "2.00 s", "duración no disponible");
                var nuevos = Directory.GetFiles(graficos, "*.png", SearchOption.AllDirectories).Except(anteriores).ToArray();
                string informe = comparador.textResultados.text;
                bool tieneTempo = informe.Contains("Cobertura insuficiente: falta tiempo de sesión utilizable.");
                Exigir(nuevos.Length == 2 && nuevos.Any(p => Path.GetFileName(p) == "comparacion_biomecanica.png") &&
                      informe.Contains("Las gráficas usan el número de muestra") && informe.Contains(avisoMovimientoLegado) &&
                      (tieneTempo || informe.Contains("Repeticiones y tempo: métricas no disponibles")) &&
                      !informe.Contains("Repeticiones completas:") &&
                      informe.Contains("Sin comparar de la referencia: Hombro Izq, Hombro Der, Codo Der."),
                    "El auxiliar anterior perdió PNG, reporte o cobertura parcial.");
                var artefactos = Directory.CreateDirectory(Path.Combine(evidencia, "auxiliar-anterior"));
                foreach (string png in nuevos) File.Copy(png, Path.Combine(artefactos.FullName, Path.GetFileName(png)));
                File.Copy(csvSinTiempo, Path.Combine(artefactos.FullName, Path.GetFileName(csvSinTiempo)));
                File.WriteAllText(Path.Combine(artefactos.FullName, "informe.txt"), comparador.textResultados.text);
                ScreenCapture.CaptureScreenshot(Path.Combine(evidencia, "resultado-auxiliar-anterior-640x480.png"));
                Debug.Log("[H-043] PASS auxiliar anterior 640x480: 100 %, 1 de 4, 2.00 s y duración no disponible; dos PNG.");
                Siguiente(Comparacion, () =>
                {
                    SometerComparacion("Cambiar archivos");
                    if (!tieneTempo)
                    {
                        CerrarAuxiliarAnterior("sin extensión de tempo");
                        return;
                    }
                    ElegirCsv("Elegir sesión evaluada", cicloConPausa);
                    SometerComparacion(iniciar);
                    EsperarAnalisis(() =>
                    {
                        string conTempo = comparador.textResultados.text;
                        Exigir(conTempo.Contains("Repeticiones completas: 1.") && conTempo.Contains("Pausa 0.250 s") &&
                            conTempo.Contains(avisoMovimientoLegado) && !conTempo.Contains("ROM mín."),
                            "Un auxiliar con H-062 perdió el tempo o mostró un ROM que no publicó.");
                        File.WriteAllText(Path.Combine(artefactos.FullName, "informe-con-tempo.txt"), conTempo);
                        SometerComparacion("Cambiar archivos");
                        CerrarAuxiliarAnterior("con tempo H-062");
                    });
                });
            });

            void CerrarAuxiliarAnterior(string tipo)
            {
                File.Delete(exe);
                File.Move(py + ".guardado", py);
                Debug.Log($"[H-063] PASS auxiliar anterior {tipo}: métricas nuevas no disponibles; informe conservado");
                ElegirCsv("Elegir sesión evaluada", evaluado);
                SalirConResultadoPendiente();
            }
        }

        void VerificarResumen(string similitud, string cobertura, string tiempoRef, string tiempoEval,
            string origenRef = "Referencia sintética de demostración")
        {
            Canvas.ForceUpdateCanvases();
            var scroll = comparador.textResultados.GetComponentInParent<ScrollRect>();
            var resumen = GameObject.Find("Resumen de comparación").transform;
            Rect banda = RectEnPantalla((RectTransform)resumen);
            Rect pantalla = new Rect(Vector2.zero, resolucionOverlay);
            Exigir(Contiene(pantalla, banda) && banda.yMin > RectEnPantalla(scroll.viewport).yMax &&
                !resumen.IsChildOf(scroll.transform) && scroll.verticalNormalizedPosition > .99f,
                "El resumen no está fijo encima del visor.");
            var textos = resumen.GetComponentsInChildren<TMP_Text>();
            foreach (var texto in textos)
            {
                VerificarTextoVisible(texto);
                Rect renglon = texto.rectTransform.rect;
                // El margen a la izquierda admite el saliente de glifos como la A.
                renglon.xMin -= 2f;
                var caracteres = texto.textInfo.characterInfo.Take(texto.textInfo.characterCount).Where(c => c.isVisible);
                Exigir(texto.textInfo.lineCount == 1 && caracteres.All(c =>
                    renglon.Contains((Vector2)c.topLeft) && renglon.Contains((Vector2)c.bottomRight)),
                    $"El rótulo «{texto.text}» desborda el espacio del resumen.");
            }
            var rects = textos.Select(t => RectEnPantalla(t.rectTransform)).ToArray();
            for (int i = 0; i < rects.Length; i++)
                Exigir(Contiene(banda, rects[i]) && !rects.Skip(i + 1).Any(otro => otro.Overlaps(rects[i])),
                    $"Resumen superpuesto: {textos[i].name} ({banda}, {rects[i]}).");
            Exigir(Rotulo("Similitud del resultado").text == similitud &&
                Rotulo("Cobertura del resultado").text == cobertura &&
                Rotulo("Similitud del resultado").fontSize == Rotulo("Cobertura del resultado").fontSize &&
                Rotulo("Duración de la referencia").text == "Referencia: " + tiempoRef &&
                Rotulo("Duración de la evaluada").text == "Sesión evaluada: " + tiempoEval &&
                Rotulo("Origen de la referencia").text == origenRef &&
                Rotulo("Origen de la evaluada").text == "Archivo elegido",
                $"Resumen incorrecto: {string.Join(" / ", textos.Select(t => t.text))}");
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
            var codo = UnityEngine.Object.FindFirstObjectByType<GraficoSimilitudMoCap>(FindObjectsInactive.Include)
                .transform.Find("Codo Izq").gameObject;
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
                Debug.Log($"[H-043] PASS resumen {TamanoOverlay}: 100 % y 1 de 4, 2.00 s y 20.00 s, informe desplazable, PNG y formato legado.");
                if (TamanoOverlay == "640x480") ProbarDemoCompleta();
                else Terminar(0);
            }
        }

        void ProbarDemoCompleta()
        {
            SometerComparacion("Probar sin sensores");
            Siguiente(Comparacion, () =>
            {
                comparador = Buscar<ComparadorSesionesMoCap>();
                SometerComparacion(iniciar);
                EsperarAnalisis(() =>
                {
                    string html = VerificarExportacion("demo-completa", false);
                    Exigir(html.Contains("Demostración completa: ambas sesiones son sintéticas.") &&
                        html.Contains("Ejemplo sintetico - Press banca.csv") && html.Contains("Demo evaluada - Press banca.csv") &&
                        html.Contains("Sesión sintética de demostración") && !html.Contains("Archivo elegido"),
                        "La demostración completa perdió la procedencia de los dos CSV incluidos.");
                    Debug.Log("[H-066] PASS demostración completa desde Inicio");
                    Terminar(0);
                });
            });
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
