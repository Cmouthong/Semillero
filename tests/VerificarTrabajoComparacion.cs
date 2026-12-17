using System;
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

            const string referenciaPerfil = "Referencia del perfil.v2 á.CSV";
            resultado = Analizar(referenciaPerfil, evaluado, Encoding.UTF8.GetBytes(csv));
            string temporalPerfil = Path.GetDirectoryName(resultado.RutaReferencia);
            Exigir(resultado.Error == null && resultado.Importancias["Codo_Izq(deg)"] == 100f &&
                Path.GetFileName(resultado.RutaReferencia) == referenciaPerfil &&
                Path.GetDirectoryName(temporalPerfil) == temporales && !Directory.Exists(temporalPerfil),
                "La referencia embebida no se analizó o dejó su carpeta temporal.");

            var perfil = Resources.Load<PerfilEjercicio>("PerfilesEjercicio/Press banca plano");
            Exigir(perfil != null, "Falta el perfil de prueba.");
            const string ciclo = "Tiempo(s),Codo_Izq(deg)\n0,10\n0.125,50\n0.25,50\n0.375,50\n0.5,10\n";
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
            resultado = Analizar(referencia, evaluado, definicion: "{}");
            Exigir(resultado.Error == null && resultado.Repeticiones?.MotivoCoberturaInsuficiente == "sin_definicion" &&
                resultado.SimilitudAngular == legado.SimilitudAngular &&
                resultado.Reporte.Contains("Cobertura insuficiente: no hay perfil"),
                "El modo sin definición no mantuvo DTW y su aviso de cobertura.");
            Debug.Log("[H-062] PASS respaldo con el perfil serializado, sin definición y DTW idéntico");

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

        ResultadoComparacion LeerTempo(string carga, string seccion = titulo) =>
            Leer(detalle + seccion, "{" + extension + carga + "," + importancias + ",\"similitud\":80.125}");

        static ResultadoComparacion Leer(string informe, string json) =>
            SalidaAnalizadorDtw.Interpretar(0, informe + "\n__JSON_DATA__:" + json, "",
                "auxiliar", "ref.csv", "eval.csv", null);
    }

    private static void Exigir(bool condicion, string error)
    {
        if (!condicion) throw new InvalidOperationException(error);
    }
}
