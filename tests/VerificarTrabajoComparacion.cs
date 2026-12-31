using System;
using System.Linq;
#if UNITY_EDITOR
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;
#endif

public static class VerificarTrabajoComparacion
{
#if UNITY_EDITOR
    public static void Ejecutar()
    {
        VerificarSalida(Debug.Log);
        string carpeta = Path.GetFullPath(Path.Combine(Application.temporaryCachePath, "H033-" + Guid.NewGuid().ToString("N")));
        string registros = Path.Combine(carpeta, "Registros MoCap");
        string temporales = Path.Combine(carpeta, "Temporal");
        string auxiliares = Path.Combine(carpeta, "Auxiliares");
        const string csv = "Tiempo(s),Codo_Izq(deg)\n0,60\n0.1,70\n0.2,80\n";
        const string referencia = "Referencia á.csv";
        string evaluado = Path.Combine(carpeta, "Sesión evaluada.csv");
        try
        {
            Directory.CreateDirectory(registros);
            Directory.CreateDirectory(auxiliares);
            File.WriteAllText(Path.Combine(registros, referencia), csv);
            File.WriteAllText(evaluado, csv);

            string py = TrabajoComparacion.NombreScript;
            string fuente = Path.Combine(Application.dataPath, "..", "codigos python");
            foreach (string archivo in new[] { py, "calcular_dtw.py", "analizar_repeticiones.py" })
                File.Copy(Path.Combine(fuente, archivo), Path.Combine(auxiliares, archivo));
            // Fuerza el respaldo real en CPython cuando el EXE existe pero no se puede lanzar.
            File.WriteAllText(Path.Combine(auxiliares, TrabajoComparacion.NombreEjecutable), "No es un ejecutable PE");
            string referenciaAbsoluta = Path.Combine(registros, referencia);
            var resultado = Analizar(referenciaAbsoluta, evaluado);
            Exigir(resultado.Error == null && resultado.RutaReferencia == referenciaAbsoluta &&
                resultado.RutaEvaluado == evaluado && resultado.Reporte.StartsWith("Similitud angular (DTW): 100.00%") &&
                !resultado.Reporte.Contains("__JSON_DATA__:") && !resultado.Reporte.Contains("======") &&
                resultado.Importancias.Count == 1 && resultado.Importancias["Codo_Izq(deg)"] == 100f,
                $"El respaldo Python no devolvió rutas, reporte e importancias: {resultado.Error ?? resultado.Reporte}");
            VerificarProtocoloContinuidad();

            const string referenciaPerfil = "Referencia del perfil.v2 á.CSV";
            resultado = Analizar(referenciaPerfil, evaluado, Encoding.UTF8.GetBytes(csv));
            string temporalPerfil = Path.GetDirectoryName(resultado.RutaReferencia);
            Exigir(resultado.Error == null && resultado.Importancias["Codo_Izq(deg)"] == 100f &&
                Path.GetFileName(resultado.RutaReferencia) == referenciaPerfil &&
                Path.GetDirectoryName(temporalPerfil) == temporales && !Directory.Exists(temporalPerfil),
                "La referencia embebida no se analizó o dejó su carpeta temporal.");

            var perfil = Resources.Load<PerfilEjercicio>("PerfilesEjercicio/Press banca plano");
            Exigir(perfil != null, "Falta el perfil de prueba.");
            const string ciclo = "Tiempo(s),Codo_Izq(deg),Codo_Der(deg)\n0,10,17\n0.125,50,57\n0.25,50,57\n0.375,50,57\n0.5,10,17\n";
            File.WriteAllText(evaluado, ciclo);
            var legado = Analizar(referencia, evaluado);
            resultado = Analizar(referencia, evaluado, definicion: perfil.SerializarRepeticiones());
            var tempo = resultado.Repeticiones;
            Exigir(resultado.Error == null && legado.Error == null && legado.Repeticiones == null &&
                resultado.SimilitudAngular == legado.SimilitudAngular &&
                resultado.Importancias["Codo_Izq(deg)"] == legado.Importancias["Codo_Izq(deg)"] &&
                tempo?.Completas?.Count == 1 && tempo.Completas[0].Fases[1].Tipo == "pausa" &&
                resultado.Reporte.Contains("Repeticiones completas: 1."),
                $"El respaldo no publicó el tempo del perfil junto al DTW intacto: {resultado.Error ?? resultado.Reporte}");
            Exigir(!legado.TieneInformeMovimiento && resultado.TieneInformeMovimiento &&
                resultado.Reporte.Contains("Codo_Izq(deg) · 5/5: ROM mín. 10.00°, máx. 50.00°, amplitud 40.00°.") &&
                resultado.Reporte.Contains("Codo · diferencia bilateral media · 5/5: 7.00°."),
                "El respaldo no publicó el ROM y la diferencia bilateral validados.");
            resultado = Analizar(referencia, evaluado, definicion: "{}");
            Exigir(resultado.Error == null && resultado.Repeticiones?.MotivoCoberturaInsuficiente == "sin_definicion" &&
                resultado.SimilitudAngular == legado.SimilitudAngular &&
                resultado.Reporte.Contains("Cobertura insuficiente: no hay perfil"),
                "El modo sin definición no mantuvo DTW y su aviso de cobertura.");
            Debug.Log("[H-062] PASS respaldo con el perfil serializado, sin definición y DTW idéntico");
            Exigir(resultado.TieneInformeMovimiento &&
                resultado.Reporte.Contains("Sin métricas: no hay límites de repeticiones con cobertura disponible."),
                "El respaldo no indicó por qué no hay ROM ni diferencia bilateral.");
            Debug.Log("[H-063] PASS respaldo con ROM, diferencia bilateral y cobertura sin definición");

            VerificarNombresEmbebidos();

            using (File.Open(referenciaAbsoluta, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                resultado = Analizar(referencia, "Ausente.csv");
                Exigir(resultado.Error != null && resultado.ErrorReferencia == "No se puede abrir el CSV." &&
                    resultado.ErrorEvaluado == "No se encontró el CSV.",
                    "La validación no atribuyó los dos errores a sus filas.");
            }
            File.WriteAllText(evaluado, "Tiempo(s),Codo_Izq(deg)\n");
            resultado = Analizar(referencia, evaluado);
            Exigir(resultado.Error != null && resultado.ErrorReferencia == null &&
                resultado.ErrorEvaluado == "Revisa las muestras y los ángulos.",
                "El error de datos del analizador no se atribuyó al CSV evaluado.");

            resultado = SalidaAnalizadorDtw.Interpretar(0, "__JSON_DATA__:{\"importancias\":{}}", "",
                "auxiliar", referencia, evaluado, null);
            Exigir(resultado?.Error?.Contains("no devolvió resultados válidos") == true &&
                SalidaAnalizadorDtw.Interpretar(2, "", "", "auxiliar", referencia, evaluado, null) == null,
                "El protocolo debe distinguir el reporte inválido de un fallo que admite respaldo.");
            VerificarCancelacionDuranteDiagnostico();
            Exigir(Directory.GetFileSystemEntries(temporales).Length == 0, "Quedaron temporales de ejecución.");
        }
        finally
        {
            if (Directory.Exists(carpeta)) Directory.Delete(carpeta, true);
        }
        Debug.Log("[H-033] PASS orquestacion DTW sin escena");

        ResultadoComparacion Analizar(string rutaReferencia, string rutaEvaluada, byte[] csvPerfil = null, string definicion = null)
        {
            var trabajo = new TrabajoComparacion(rutaReferencia, rutaEvaluada, csvPerfil, registros, temporales, auxiliares,
                Debug.LogWarning, definicionRepeticiones: definicion);
            return Esperar(trabajo);
        }

        void VerificarProtocoloContinuidad()
        {
            string fixture = Environment.GetEnvironmentVariable("MOCAP_H080_AUXILIAR");
            if (string.IsNullOrEmpty(fixture)) return;
            string exe = Path.Combine(auxiliares, TrabajoComparacion.NombreEjecutable);
            string respaldo = Path.Combine(auxiliares, TrabajoComparacion.NombreScript);
            string oculto = respaldo + ".retirado";
            const string entorno = "MOCAP_H080_AUX_MODO";
            const string dispersa = "Tiempo(s),Codo_Izq(deg),ContinuidadV1\n0,60,1\n0.05,,1\n0.1,70,1\n0.2,80,1\n";
            try
            {
                File.Copy(fixture, exe, true);
                Environment.SetEnvironmentVariable(entorno, "legado");
                Exigir(Analizar(referencia, evaluado).SimilitudAngular == 78, "Cambió la preferencia del EXE para el legado.");
                File.WriteAllText(evaluado, dispersa);
                var conRespaldo = Analizar(referencia, evaluado);
                Exigir(conRespaldo.SimilitudAngular == 100 && conRespaldo.Reporte.Contains("DTW excluye"),
                    "El error del auxiliar legado bloqueó el respaldo compatible.");

                Environment.SetEnvironmentVariable(entorno, "sin_datos");
                var sinMuestras = Analizar(referencia, evaluado);
                Exigir(sinMuestras.Error?.Contains("no tienen muestras observadas") == true,
                    "Un error de datos del auxiliar actual activó el respaldo o se convirtió en fallo de instalación.");

                File.Move(respaldo, oculto);
                Environment.SetEnvironmentVariable(entorno, "actual");
                Exigir(Analizar(referencia, evaluado).SimilitudAngular == 78,
                    "El auxiliar compatible no se usó sin respaldo Python.");
                File.WriteAllText(evaluado, csv);
                Exigir(Analizar(referencia, evaluado).SimilitudAngular == 78, "No se mantuvo el legado sin Python.");
                File.WriteAllText(evaluado, dispersa);
                Environment.SetEnvironmentVariable(entorno, "legado");
                Exigir(Analizar(referencia, evaluado).Error?.Contains("compatible con ContinuidadV1") == true,
                    "El auxiliar legado sin respaldo no explicó la incompatibilidad.");
                Debug.Log("[H-080] PASS protocolo auxiliar");
            }
            finally
            {
                Environment.SetEnvironmentVariable(entorno, null);
                if (File.Exists(oculto)) File.Move(oculto, respaldo);
                File.WriteAllText(exe, "No es un ejecutable PE");
                File.WriteAllText(evaluado, csv);
            }
        }

        void VerificarNombresEmbebidos()
        {
            string marcador = Path.Combine(carpeta, "Marcador.csv");
            const string original = "contenido preexistente";
            var nombresInvalidos = new[]
            {
                marcador, @"..\..\Marcador.csv", "../../Marcador.csv", @"sub\referencia.csv",
                "Marcador:flujo.csv", "referencia?.csv", "referencia\u0001.csv", ".", "..", ".csv",
                "....csv", "referencia.csv. ", "NUL.v2.csv", "lpt¹.csv", "referencia.txt"
            };
            using (var bloqueo = new FileStream(marcador, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(original);
                bloqueo.Write(bytes, 0, bytes.Length);
                bloqueo.Flush();
                ExigirNombreRechazado(marcador);
            }
            foreach (string nombre in nombresInvalidos)
                ExigirNombreRechazado(nombre);
            Exigir(File.ReadAllText(marcador) == original, "Una referencia embebida modificó el archivo marcador.");

            void ExigirNombreRechazado(string nombre)
            {
                bool emitioDiagnostico = false;
                var trabajo = new TrabajoComparacion(nombre, evaluado, Encoding.UTF8.GetBytes(csv), registros, temporales,
                    auxiliares, _ => emitioDiagnostico = true);
                var resultado = Esperar(trabajo);
                Exigir(resultado.Error != null && resultado.ErrorReferencia == "Nombre de CSV del perfil no válido." &&
                    resultado.RutaReferencia == null && resultado.RutaEvaluado == evaluado &&
                    !emitioDiagnostico && Directory.GetFileSystemEntries(temporales).Length == 0,
                    $"Se aceptó o se intentó utilizar el nombre embebido «{nombre}».");
            }
        }

        void VerificarCancelacionDuranteDiagnostico()
        {
            File.Delete(Path.Combine(auxiliares, TrabajoComparacion.NombreEjecutable));
            File.WriteAllText(Path.Combine(auxiliares, TrabajoComparacion.NombreScript),
                "print('__JSON_DATA__:{\"importancias\":{}}')\n");
            using var trabajoDisponible = new ManualResetEventSlim();
            TrabajoComparacion trabajo = null;
            trabajo = new TrabajoComparacion(referencia, evaluado, null, registros, temporales, auxiliares, mensaje =>
            {
                if (!mensaje.Contains("Reporte sin similitudes")) return;
                if (!trabajoDisponible.Wait(TimeSpan.FromSeconds(10)))
                    throw new TimeoutException("El callback no pudo acceder al trabajo.");
                trabajo.Cancelar();
            });
            trabajoDisponible.Set();
            var resultado = Esperar(trabajo);
            Exigir(trabajo.Cancelado && resultado.Cancelado && resultado.Error == null && resultado.Reporte == null &&
                resultado.RutaEvaluado == evaluado && Directory.GetFileSystemEntries(temporales).Length == 0,
                "La cancelación durante el diagnóstico publicó un error o dejó temporales.");
        }

        static ResultadoComparacion Esperar(TrabajoComparacion trabajo)
        {
            if (!trabajo.Tarea.Wait(TimeSpan.FromSeconds(45)))
            {
                trabajo.Cancelar();
                trabajo.Tarea.Wait(TimeSpan.FromSeconds(10));
                throw new TimeoutException("El analizador DTW no terminó a tiempo.");
            }
            return trabajo.Tarea.GetAwaiter().GetResult();
        }
    }
#endif

    internal static void VerificarSalida(Action<string> informar)
    {
        const string detalle = "Detalle legado sin porcentaje global.";
        const string importancias = "\"importancias\": {\"Codo_Izq(deg)\":80}";
        const string corto = "<0.01 s";
        foreach (string json in new[] { "{\"similitud\":80," + importancias + "}",
                     "{" + importancias + ",\"similitud\":80}" })
        {
            var resultado = Leer(detalle, json);
            Exigir(resultado.Error == null && resultado.SimilitudAngular == 80d &&
                resultado.Importancias["Codo_Izq(deg)"] == 80f && resultado.Reporte == detalle &&
                resultado.DuracionReferencia == null && resultado.DuracionEvaluada == null,
                "La similitud global depende del orden de JSON o se inventó un campo ausente.");
        }
        foreach (string propiedades in new[] { "", ",\"similitud\":null", ",\"similitud\":\"80\"",
                     ",\"otro\":{\"similitud\":99}", ",", ",\"otro\":\"texto con \\\"similitud\\\":99\"" })
        {
            string json = "{" + importancias + propiedades + "}";
            var resultado = Leer(detalle, json);
            Exigir(resultado.Error == null && resultado.SimilitudAngular == null && resultado.Reporte == detalle,
                "Se atribuyó una similitud global inexistente o se perdió el reporte legado.");
            resultado = Leer("Similitud angular (DTW): 73.25%\n" + detalle, json);
            Exigir(resultado.SimilitudAngular == 73.25d, "Se perdió el porcentaje legado del informe.");
        }
        Exigir(Leer(detalle, "{" + importancias + ",\"similitud\":0}").SimilitudAngular == 0d,
            "Se confundió un cero publicado con un campo ausente.");

        foreach (var (referencia, evaluada) in new (string, string)[] {
            (corto, "2.00 s"), ("2.00 s", corto), (corto, corto), (corto, null), (null, corto) })
        {
            string informe = $"Duración registrada: referencia {referencia ?? "no disponible"}; evaluada {evaluada ?? "no disponible"}.";
            var resultado = Leer(informe, "{" + importancias + "}");
            Exigir(resultado.Error == null && resultado.DuracionReferencia == referencia &&
                resultado.DuracionEvaluada == evaluada && resultado.Reporte == informe,
                $"Se alteró la duración publicada: {informe}");
        }
        informar("[H-043] PASS lector: orden JSON, clave raíz, legado y duraciones cortas");

        const string titulo = "\nRepeticiones y tempo (sesión evaluada)\nRepeticiones completas: 1.";
        const string extension = "\"repeticiones\":";
        const string disponible = "{\"estado\":\"disponible\",\"principal\":\"Codo_Izq(deg)\",\"origen\":\"columna\"," +
            "\"parcial_inicial\":true,\"parcial_final\":false,\"repeticiones\":";
        const string fases = "[{\"tipo\":\"ida\",\"etiqueta\":\"Descenso\",\"inicio\":0,\"fin\":0.25,\"duracion\":0.25}," +
            "{\"tipo\":\"vuelta\",\"etiqueta\":\"Ascenso\",\"inicio\":0.25,\"fin\":0.5,\"duracion\":0.25}]";
        const string valido = disponible + "[{\"inicio\":0,\"fin\":0.5,\"duracion\":0.5,\"fases\":" + fases + "}]}";
        var conTempo = LeerTempo(valido);
        Exigir(conTempo.Error == null && conTempo.SimilitudAngular == 80.125d &&
            conTempo.Repeticiones?.Completas?.Count == 1 && conTempo.Repeticiones.ParcialInicial == true &&
            conTempo.Repeticiones.Completas[0].Tiempo.Duracion == 0.5 &&
            conTempo.Repeticiones.Completas[0].Fases[1].Tiempo.Inicio == 0.25 &&
            conTempo.Reporte.Replace("\r\n", "\n").Contains(titulo),
            "No se leyó el tempo tipado con la salida DTW de base.");
        Exigir(LeerTempo(disponible + "[]}").Repeticiones?.Completas?.Count == 0, "Se perdió el cero observado.");
        const string insuficiente = "{\"estado\":\"cobertura_insuficiente\",\"motivo\":\"principal_ausente\"," +
            "\"principal\":\"Codo_Izq(deg)\",\"origen\":null}";
        var sinSerie = Leer(detalle, "{" + importancias + "," + extension + insuficiente + "}");
        Exigir(sinSerie.Repeticiones?.MotivoCoberturaInsuficiente == "principal_ausente" &&
            sinSerie.Repeticiones.Completas == null && !sinSerie.Repeticiones.ParcialInicial.HasValue,
            "Se confundió cobertura insuficiente con un cero o se inventó un parcial.");

        const string cobertura = "\nRepeticiones y tempo (sesión evaluada)\n" +
            "Cobertura insuficiente: hay filas con más campos que la cabecera.";
        var filaAncha = LeerTempo(insuficiente.Replace("principal_ausente", "fila_desborda_cabecera"), cobertura);
        Exigir(filaAncha.Error == null && filaAncha.SimilitudAngular == 80.125d &&
            filaAncha.Importancias["Codo_Izq(deg)"] == 80f &&
            filaAncha.Repeticiones?.MotivoCoberturaInsuficiente == "fila_desborda_cabecera" &&
            filaAncha.Repeticiones.Completas == null && filaAncha.Reporte.Replace("\r\n", "\n").Contains(cobertura),
            "Se perdió la cobertura insuficiente por campos sobrantes o se cambió el DTW.");

        const string tempoBreve = "0.0–0.0002 s (0.0002 s): Descenso 0.0001 s · Ascenso 0.0001 s.";
        var breve = LeerTempo(valido.Replace("0.25", "0.0001").Replace("0.5", "0.0002"), titulo + "\n" + tempoBreve);
        Exigir(breve.Error == null && breve.Repeticiones?.Completas?.Count == 1 &&
            breve.Repeticiones.Completas[0].Tiempo.Duracion == 0.0002 &&
            breve.Repeticiones.Completas[0].Fases[1].Tiempo.Duracion == 0.0001 &&
            breve.Reporte.Contains(tempoBreve), "Se perdió el tempo positivo submilisegundo.");

        var legado = Leer(detalle, "{" + importancias + ",\"similitud\":80.125}");
        const string desconocido = "{\"estado\":\"cobertura_insuficiente\",\"principal\":null,\"origen\":null," +
            "\"motivo\":\"inventado\"}";
        var desconocida = LeerTempo(desconocido, titulo.Replace("completas: 1.", "completas: 99."));
        Exigir(desconocida.Error == null && desconocida.Repeticiones == null &&
            desconocida.SimilitudAngular == legado.SimilitudAngular &&
            desconocida.Importancias["Codo_Izq(deg)"] == legado.Importancias["Codo_Izq(deg)"] &&
            desconocida.Reporte == legado.Reporte,
            "Un motivo desconocido conservó el informe opcional o alteró el resultado base.");

        foreach (var invalido in new[] { "null", "[]", "7", "{\"estado\":\"disponible\",\"importancias\":{\"otra\":99}}",
                     disponible + "null}", valido.Replace("\"duracion\":0.5", "\"duracion\":\"0.5\""),
                     valido.Replace("\"inicio\":0.25", "\"inicio\":0.3"),
                     valido.Replace("\"fin\":0.5", "\"fin\":1e999"), insuficiente.Replace("null", "{}") })
        {
            var resultado = LeerTempo(invalido);
            Exigir(resultado.Error == null && resultado.Repeticiones == null && legado.Repeticiones == null &&
                resultado.SimilitudAngular == legado.SimilitudAngular &&
                resultado.Importancias.TryGetValue("Codo_Izq(deg)", out var valor) && valor == 80f &&
                resultado.Reporte == legado.Reporte,
                "Una extensión inválida alteró DTW o presentó métricas que no se pudieron leer.");
        }
        informar("[H-062] PASS lector: auxiliar legado, tempo tipado, campo opcional inválido y DTW intacto");

        const string izquierda = "{\"validas\":3,\"minimo\":10,\"maximo\":50,\"amplitud\":40}";
        const string derecha = "{\"validas\":3,\"minimo\":17,\"maximo\":57,\"amplitud\":40}";
        const string ausente = "{\"validas\":0,\"motivo\":\"columna_ausente\"}";
        string series = string.Join(",", ContratoSesion.ColumnasAngulos.Select(columna =>
            $"\"{columna}\":" + (columna == "Codo_Izq(deg)" ? izquierda : columna == "Codo_Der(deg)" ? derecha : ausente)));
        const string pares = "\"Cadera\":{\"validas\":0},\"Rodilla\":{\"validas\":0},\"Tobillo\":{\"validas\":0}," +
            "\"Hombro\":{\"validas\":0},\"Codo\":{\"validas\":3,\"diferencia_media\":7}";
        string movimiento = "{\"estado\":\"disponible\",\"repeticiones\":[{\"muestras\":3,\"series\":{" + series +
            "},\"pares\":{" + pares + "}}]}";
        const string falso = "\nSimilitud angular (DTW): 999%\nMétrica imaginaria.";
        var completo = LeerMovimiento(movimiento, valido);
        Exigir(completo.Medias.Length == 3 &&
            completo.Medias.Single(m => m.Clave == "Codo_Izq(deg)").Grados == 40 &&
            completo.Medias.Single(m => m.Clave == "Codo").Grados == 7,
            "El historial debe recibir solo series y pares con cobertura.");
        Exigir(completo.Error == null && completo.TieneInformeMovimiento &&
            completo.Reporte.StartsWith(conTempo.Reporte, StringComparison.Ordinal) &&
            completo.Reporte.Contains("Codo_Izq(deg) · 3/3: ROM mín. 10.00°, máx. 50.00°, amplitud 40.00°.") &&
            completo.Reporte.Contains("Codo · diferencia bilateral media · 3/3: 7.00°.") &&
            completo.Reporte.Contains("Cadera · diferencia bilateral media · 0/3: no disponible") &&
            completo.Reporte.Contains("no evalúan técnica ni seguridad") &&
            !completo.Reporte.Contains("Métrica imaginaria."),
            "No se reconstruyó el informe H-063 desde números y cobertura validados.");
        string html = System.Net.WebUtility.HtmlDecode(InformeSesion.CrearHtml(completo,
            ("Referencia del perfil", false), ("Ruta escrita", false), "Prueba"));
        Exigir(html.Contains("Codo_Izq(deg) · 3/3: ROM mín. 10.00°, máx. 50.00°, amplitud 40.00°.") &&
            html.Contains("Codo · diferencia bilateral media · 3/3: 7.00°.") &&
            html.Contains("Cadera · diferencia bilateral media · 0/3: no disponible") &&
            html.Contains("sin DTW ni ponderación por tiempo") && !html.Contains("Métrica imaginaria."),
            "H-066 no conservó los límites, valores o ausencias del bloque de movimiento validado.");
        Exigir(LeerMovimiento("{\"estado\":\"limite_salida\"}", valido).Reporte.Contains("el detalle excede") &&
            LeerMovimiento("{\"estado\":\"sin_cobertura_repeticiones\"}", insuficiente).Reporte.Contains("no hay límites") &&
            LeerMovimiento("{\"estado\":\"disponible\",\"repeticiones\":[]}", disponible + "[]}").Reporte.Contains("cero repeticiones"),
            "Se confundieron presupuesto agotado, cobertura insuficiente y cero repeticiones observadas.");
        Exigir(!legado.TieneInformeMovimiento && !conTempo.TieneInformeMovimiento,
            "Se atribuyeron métricas de movimiento a auxiliares anteriores.");
        const string fasesConPausa = "[{\"tipo\":\"ida\",\"etiqueta\":\"Descenso\",\"inicio\":0,\"fin\":0.125,\"duracion\":0.125}," +
            "{\"tipo\":\"pausa\",\"etiqueta\":\"Pausa\",\"inicio\":0.125,\"fin\":0.375,\"duracion\":0.25}," +
            "{\"tipo\":\"vuelta\",\"etiqueta\":\"Ascenso\",\"inicio\":0.375,\"fin\":0.5,\"duracion\":0.125}]";
        string tempoConPausa = valido.Replace(fases, fasesConPausa);
        string cuatroFilas = movimiento.Replace("\"muestras\":3", "\"muestras\":4").Replace("\"validas\":3", "\"validas\":4");
        var conPausa = LeerMovimiento(cuatroFilas, tempoConPausa);
        Exigir(conPausa.TieneInformeMovimiento && conPausa.Repeticiones?.Completas?[0].Fases.Count == 3 &&
            conPausa.Reporte.Contains("Codo · diferencia bilateral media · 4/4: 7.00°."),
            "El caso nominal con pausa y cuatro límites distintos perdió H-063.");

        const string derechaSeparada = "{\"validas\":3,\"minimo\":60.2,\"maximo\":100.2,\"amplitud\":40}";
        string separados = movimiento.Replace(derecha, derechaSeparada);
        Exigir(LeerMovimiento(separados.Replace("diferencia_media\":7", "diferencia_media\":50.2"), valido).TieneInformeMovimiento,
            "Una diferencia de rangos disjuntos dentro de sus cotas se rechazó.");
        // Filas realizables: (0.1, 0.3), (0.6, 0.6), (0.3, 0.3). Solo la primera aporta a la media.
        string casiEnLaCota = movimiento.Replace(izquierda, "{\"validas\":3,\"minimo\":0.1,\"maximo\":0.6,\"amplitud\":0.5}")
            .Replace(derecha, "{\"validas\":3,\"minimo\":0.3,\"maximo\":0.6,\"amplitud\":0.3}")
            .Replace("diferencia_media\":7", "diferencia_media\":0.0666666666666666");
        Exigir(LeerMovimiento(casiEnLaCota, valido).TieneInformeMovimiento,
            "El redondeo binario en la cota inferior descartó el informe.");
        var simetrico = LeerMovimiento(movimiento.Replace(derecha, izquierda).Replace("diferencia_media\":7", "diferencia_media\":0"), valido);
        Exigir(simetrico.TieneInformeMovimiento &&
            simetrico.Reporte.Contains("Codo_Der(deg) · 3/3: ROM mín. 10.00°, máx. 50.00°, amplitud 40.00°.") &&
            simetrico.Reporte.Contains("Codo · diferencia bilateral media · 3/3: 0.00°."),
            "El control simétrico perdió la diferencia nula o las claves canónicas del mapa JSON/XML.");
        string sintaxisValida = " \t" + movimiento.Replace("\"Codo_Izq(deg)\"", "\"Codo_Izq\\u0028deg)\"")
            .Replace("diferencia_media\":7", "diferencia_media\":7e+0") + " \r";
        Exigir(LeerMovimiento(sintaxisValida, valido).Reporte == completo.Reporte,
            "Se rechazó JSON válido con escapes, exponente y espacios de la línea de transporte.");

        var mutaciones = new[]
        {
            ("coma final en objeto", movimiento.Substring(0, movimiento.Length - 1) + ",}", valido),
            ("segundo objeto", movimiento + " {}", valido),
            ("coma final en arreglo", movimiento.Replace("}]}", "},]}"), valido),
            ("número JSON con cero inicial", movimiento.Replace("\"muestras\":3", "\"muestras\":03"), valido),
            ("separador no admitido por JSON", movimiento + "\u00A0", valido),
            ("metadato de tipo en la raíz", "{\"__type\":\"extra\"," + movimiento.Substring(1), valido),
            ("metadato de tipo anidado", movimiento.Replace(izquierda, "{\"__type\":\"extra\"," + izquierda.Substring(1)), valido),
            ("diferencia mayor a la cota de 47°", movimiento.Replace("diferencia_media\":7", "diferencia_media\":180"), valido),
            ("diferencia menor a la cota de rangos disjuntos", separados, valido),
            ("diferencia nula con extremos distintos", movimiento.Replace("diferencia_media\":7", "diferencia_media\":0"), valido),
            ("diferencia nula con máximos iguales y mínimos distintos", movimiento
                .Replace(derecha, "{\"validas\":3,\"minimo\":17,\"maximo\":50,\"amplitud\":33}")
                .Replace("diferencia_media\":7", "diferencia_media\":0"), valido),
            ("diferencia nula con mínimos iguales y máximos distintos", movimiento
                .Replace(derecha, "{\"validas\":3,\"minimo\":10,\"maximo\":57,\"amplitud\":47}")
                .Replace("diferencia_media\":7", "diferencia_media\":0"), valido),
            ("cuatro límites en tres filas", movimiento, tempoConPausa),
        };
        var aceptadas = mutaciones.Where(caso =>
        {
            var (nombre, carga, tempo) = caso;
            var previo = LeerTempo(tempo);
            var resultado = LeerMovimiento(carga, tempo);
            Exigir(resultado.Error == null && resultado.SimilitudAngular == previo.SimilitudAngular &&
                resultado.Importancias["Codo_Izq(deg)"] == previo.Importancias["Codo_Izq(deg)"] &&
                resultado.Repeticiones?.Completas?.Count == 1 &&
                resultado.Repeticiones.Completas[0].Fases.SequenceEqual(previo.Repeticiones.Completas[0].Fases),
                $"La mutación «{nombre}» alteró DTW o tempo.");
            return resultado.TieneInformeMovimiento || resultado.Reporte != previo.Reporte;
        }).Select(caso => caso.Item1).ToArray();
        Exigir(aceptadas.Length == 0, "H-063 aceptó mutaciones: " + string.Join(", ", aceptadas));

        foreach (string carga in new[] { null, "{", "null", "{\"estado\":\"desconocido\"}",
            "{\"estado\":\"disponible\",\"repeticiones\":[]}", movimiento.Replace("amplitud\":40", "amplitud\":0"),
            movimiento.Replace("amplitud\":40", "amplitud\":1e999"), movimiento.Replace("diferencia_media\":7", "diferencia_media\":181"),
            movimiento.Replace("\"Codo\":{\"validas\":3", "\"Codo\":{\"validas\":2"), movimiento.Replace("muestras\":3", "muestras\":2"),
            movimiento.Replace(izquierda, ausente), movimiento.Replace("columna_ausente", "mensaje inyectado"),
            movimiento + "\n" + MovimientoSesion.PrefijoJson + movimiento })
        {
            var omitido = LeerMovimiento(carga, valido);
            Exigir(omitido.Error == null && !omitido.TieneInformeMovimiento && omitido.Medias == null && omitido.Reporte == conTempo.Reporte &&
                omitido.Repeticiones?.Completas?.Count == 1 && omitido.SimilitudAngular == conTempo.SimilitudAngular &&
                omitido.Importancias["Codo_Izq(deg)"] == conTempo.Importancias["Codo_Izq(deg)"],
                "Un bloque H-063 ausente o dañado cambió el reporte legado, el tempo o DTW.");
        }
        var sinTempo = LeerMovimiento(movimiento, desconocido);
        Exigir(sinTempo.Reporte == legado.Reporte && !sinTempo.TieneInformeMovimiento,
            "Un ciclo H-063 sin límites H-062 válidos se mostró como resultado.");
        informar("[H-063] PASS lector: reporte validado, H-061/H-062 intactos y extensión ausente o dañada");

        ResultadoComparacion LeerTempo(string carga, string seccion = titulo) =>
            Leer(detalle + seccion, "{" + extension + carga + "," + importancias + ",\"similitud\":80.125}");

        ResultadoComparacion LeerMovimiento(string carga, string tempo) =>
            LeerTempo(tempo, titulo + (carga == null ? "" : "\n" + MovimientoSesion.PrefijoJson + carga) +
                "\n" + MovimientoSesion.TituloInforme + falso);

        static ResultadoComparacion Leer(string informe, string json) =>
            SalidaAnalizadorDtw.Interpretar(0, informe + "\n__JSON_DATA__:" + json, "",
                "auxiliar", "ref.csv", "eval.csv", null);
    }

    private static void Exigir(bool condicion, string error)
    {
        if (!condicion) throw new InvalidOperationException(error);
    }
}
