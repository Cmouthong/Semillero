using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public static class VerificarHistorial
{
    private const string Csv = "Tiempo(s),Codo_Izq(deg),SinCargaExterna\n1,10,1\n1.25,50,1\n1.5,10,1\n";
    private const string Actual = "SesionMoCap_2026-10-03_08-15-00-123_1.csv";
    private const string Antigua = "SesionMoCap_2020-10-02_08-15-00.csv";

    public static void Preparar(string registros)
    {
        Directory.CreateDirectory(registros);
        File.WriteAllText(Path.Combine(registros, Antigua), "Tiempo(s),Codo_Izq(deg)\n2,15\n5,40\n");
        File.WriteAllText(Path.Combine(registros, "rota.csv"), "cabecera rota");
        File.WriteAllText(Path.Combine(registros, "grafica.png"), "PNG original");
        File.WriteAllText(Path.ChangeExtension(Path.Combine(registros, Actual), ".diagnostico.json"), "{}");
        for (int i = 1; i <= 3; i++)
        {
            string ruta = Path.Combine(registros, Actual.Replace("10-03", "10-0" + i));
            File.WriteAllText(ruta, Csv);
            HistorialSesiones.Registrar(registros, ruta, "banca", "Banca", Fallar);
            var resultado = SalidaAnalizadorDtw.Interpretar(0,
                "__JSON_DATA__:{\"importancias\":{\"Codo_Izq(deg)\":80},\"repeticiones\":{\"estado\":\"disponible\"," +
                "\"principal\":\"Codo_Izq(deg)\",\"origen\":\"columna\",\"parcial_inicial\":false,\"parcial_final\":false," +
                "\"repeticiones\":[{\"inicio\":1,\"fin\":1.5,\"duracion\":0.5,\"fases\":[" +
                "{\"tipo\":\"ida\",\"etiqueta\":\"Descenso\",\"inicio\":1,\"fin\":1.25,\"duracion\":0.25}," +
                "{\"tipo\":\"vuelta\",\"etiqueta\":\"Ascenso\",\"inicio\":1.25,\"fin\":1.5,\"duracion\":0.25}]}]}}",
                "", "prueba", "ref.csv", ruta, Fallar);
            HistorialSesiones.Actualizar(registros, new ResultadoComparacion(rutaEvaluado: ruta,
                similitudAngular: 60 + 10 * i, cobertura: (1, 2), repeticiones: resultado.Repeticiones,
                medias: new[] { new MediaMovimiento { Clave = "Codo_Izq(deg)", Grados = 10 + 10 * i, Ciclos = 1 } }),
                "banca", Fallar).GetAwaiter().GetResult();
        }
    }

    private static void Fallar(string mensaje) => throw new InvalidOperationException(mensaje);

#if UNITY_EDITOR
    public static bool Guardando => !HistorialSesiones.Pendiente.IsCompleted;

    public static void ComprobarCaptura(string ruta, string perfil, bool comparada)
    {
        string copia = Path.Combine(Path.GetDirectoryName(ruta), "Historial", Path.GetFileName(ruta) + ".v1.json");
        using var archivo = new FileStream(copia, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        var ficha = (FichaSesion)new System.Runtime.Serialization.Json.DataContractJsonSerializer(typeof(FichaSesion))
            .ReadObject(archivo);
        if (ficha.Perfil != perfil || ficha.Csv != Path.GetFileName(ruta) || ficha.Similitud.HasValue != comparada ||
            (comparada && (!ficha.Total.HasValue || ficha.Similitud == 100)))
            Fallar("La ficha no corresponde a la captura y su última comparación local.");
    }
#else
    public static void Ejecutar()
    {
        string raiz = Path.Combine(Path.GetTempPath(), "sinco-h064-" + Guid.NewGuid().ToString("N"));
        string registros = Path.Combine(raiz, "Registros_MoCap");
        string historial = Path.Combine(registros, "Historial");
        string indice = Path.Combine(historial, "historial_v1.json");
        string ruta = Path.Combine(registros, Actual);
        try
        {
            Preparar(registros);
            var originales = Directory.GetFiles(registros).ToDictionary(p => p, File.ReadAllBytes);
            File.Delete(indice);
            var lista = Leer();
            var primera = lista[0];
            if (lista.Count != 5 || primera.Csv != Actual || primera.Fecha != "2026-10-03 08:15:00.123" ||
                primera.Perfil != "banca" || !primera.SinCargaExterna || primera.Duracion != 0.5 ||
                primera.Similitud != 90 || primera.Comparadas != 1 || primera.Total != 2 ||
                primera.Repeticiones != 1 || primera.Medias.Single().Grados != 40 ||
                lista[3].Perfil != "" || lista[3].Duracion != 3 || lista[3].Repeticiones != null ||
                lista[4].Aviso != "CSV ilegible") Fallar("Reconstrucción, orden, legado o métricas incorrectos.");
            using (var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(indice)))
                if (json.RootElement.GetProperty("Version").GetInt32() != 1 ||
                    json.RootElement.GetProperty("Sesiones").GetArrayLength() != 5) Fallar("Índice v1 incorrecto.");
            File.WriteAllText(indice, "{");
            string externa = Path.Combine(raiz, Actual);
            File.WriteAllText(externa, Csv);
            foreach (var r in new[] { new ResultadoComparacion(rutaEvaluado: externa),
                new ResultadoComparacion(rutaEvaluado: ruta, cancelado: true),
                new ResultadoComparacion(rutaEvaluado: ruta, error: "fallo") })
                HistorialSesiones.Actualizar(registros, r, "banca", Fallar).GetAwaiter().GetResult();
            if (File.ReadAllText(indice) != "{" || Leer()[0].Similitud != 90)
                Fallar("Se publicó una comparación inválida o se perdió la ficha.");
            File.WriteAllText(Path.Combine(historial, Actual + ".v1.json"), "null");
            if (Leer()[0].Similitud != 90 ||
                originales.Any(par => !File.ReadAllBytes(par.Key).SequenceEqual(par.Value)))
                Fallar("Se perdió una entrada o cambiaron los originales.");
            File.Delete(ruta);
            File.WriteAllText(indice, "null");
            lista = Leer();
            if (lista.Count != 5 || lista[0].Aviso != "CSV ausente" || lista[0].Similitud != 90 ||
                lista[1].Similitud != 80 || Directory.GetFiles(historial, "*.tmp").Any())
                Fallar("Un archivo ausente ocultó el resto o dejó temporales.");
            File.WriteAllText(ruta, "ilegible");
            primera = Leer()[0];
            if (primera.Aviso != "CSV ilegible" || primera.Perfil != "banca" || primera.Similitud != 90)
                Fallar("El CSV ilegible destruyó la ficha anterior.");
            byte[] respaldo = File.ReadAllBytes(Path.Combine(historial, Actual + ".v1.json"));
            const string cabecera = "Tiempo(s),Codo_Izq(deg),SinCargaExterna\n0,10,1\n";
            foreach (string corrupto in new[] { cabecera + "17,roto,1\n", cabecera + "17\n", cabecera + "17,,1\n",
                cabecera + "17,NaN,1\n", cabecera + "17,1e999,1\n", "Codo_Izq(deg)\n10\ntrue\n",
                "Codo_Izq(deg),Codo_Der(deg)\n10,\n,20\n",
                "Tiempo(s),Codo_Izq(deg),Codo_Izq(deg)\n0,10,20\n17,roto,40\n",
                "Codo_Izq(deg),\"Codo_Izq(deg)\",Codo_Der(deg)\n10,20,30\n",
                "Tiempo(s),Tiempo(s),Codo_Der(deg)\n0,0,30\n",
                "SinCargaExterna,Codo_Der(deg),SinCargaExterna\n1,30,1\n",
                "Tiempo(s),Codo_Der(deg)\n0,30,\n", "Tiempo(s),Codo_Der(deg)\n\n  \n",
                "Tiempo(s),Codo_Der(deg),nota\n0,30,\"sin cerrar\n",
                "Codo_Der(deg),nota\n30,\"texto\"extra\n", "Codo_Der(deg)\n\"1,2\"\n",
                "Tiempo(s),desconocida\n0,10\n", "Tiempo(s)\n0\n", "Tiempo(s),Sensor_EulerX(deg)\n0,roto\n",
                 "Tiempo(s),Sensor_EulerX(deg),Sensor_EulerX(deg)\n0,roto,20\n",
                 "Tiempo(s),Codo_Der(deg),S_EulerX(deg),ContinuidadV1\nextra,0,10,0,1\n",
                 "Tiempo(s),Codo_Der(deg),S_EulerX(deg),ContinuidadV1\n0,10,roto,1\n",
                 "Tiempo(s),Codo_Der(deg),S_EulerX(deg),ContinuidadV1\n0,10,0,1\"extra\n",
                 "Tiempo(s),Codo_Der(deg),ContinuidadV1,nota,nota\n0,10,1,a,b\n",
                 "Codo_Der(deg),S_EulerX(deg),ContinuidadV1\n10,0,1\n",
                 "Tiempo(s),Codo_Der(deg),ContinuidadV1\n-0.1,10,1\n",
                 "Tiempo(s),Codo_Der(deg),IdContinuidad,ContinuidadV1\n0,10,1234567890abcdef1234567890abcdef,1\n" +
                 "1,20,0234567890abcdef1234567890abcdef,1\n" })
            {
                File.WriteAllText(ruta, corrupto);
                for (int lectura = 0; lectura < 2; lectura++)
                {
                    if (lectura == 1) File.Delete(indice);
                    primera = Leer()[0];
                    if (primera.Aviso != "CSV ilegible" || primera.Perfil != "banca" || primera.Similitud != 90 ||
                        primera.Duracion != 0.5 || primera.Repeticiones != 1 || primera.Medias.Single().Grados != 40 ||
                        !File.ReadAllBytes(Path.Combine(historial, Actual + ".v1.json")).SequenceEqual(respaldo))
                        Fallar("La sustitución corrupta o ambigua borró la ficha o su aviso: " + corrupto);
                }
            }
            File.WriteAllText(ruta, "Tiempo(s),Codo_Izq(deg)\n0,\"30\"\n7,\"45\"\n");
            primera = Leer()[0];
            if (primera.Duracion != 7 || primera.SinCargaExterna || primera.Aviso != null ||
                primera.Perfil != "" || primera.Nombre != "" || primera.Similitud != null || primera.Total != null ||
                primera.Comparadas != null || primera.Repeticiones != null || primera.Medias != null)
                Fallar("Leer atribuyó al CSV sustituido el perfil o métricas del original.");
            File.Delete(indice);
            if (Leer()[0].Perfil != "") Fallar("La ficha restituyó el perfil anterior al perder el índice.");
            File.WriteAllText(ruta, "Tiempo(s),Codo_Izq(deg)\n0,30\n");
            HistorialSesiones.Registrar(registros, ruta, "", "", Fallar);
            primera = Leer()[0];
            if (primera.Duracion != null || primera.Similitud != null || primera.Perfil != "" ||
                primera.SinCargaExterna || primera.Aviso != null) Fallar("Se heredaron datos en una toma manual de una fila.");
            string legado = Path.Combine(registros, "sin-reloj.csv");
            File.WriteAllText(legado, "Codo_Izq(deg),SinCargaExterna\n10,1\n40,1\n");
            File.WriteAllText(Path.Combine(registros, "parcial.csv"),
                "Codo_Izq(deg),Codo_Der(deg),Sensor_EulerX(deg),SinCargaExterna\n10,,texto,1\n40\n");
            File.WriteAllText(Path.Combine(registros, "telemetria.csv"), "Tiempo(s),Sensor_EulerX(deg)\n0,10\n2,20\n");
            File.WriteAllText(Path.Combine(registros, "continuidad.csv"),
                "Tiempo(s),Codo_Izq(deg),Sensor_EulerX(deg),ContinuidadV1\n0,,,1\n0.5,50,,1\n1,,20,1\n2,,,1\n");
            File.WriteAllText(Path.Combine(registros, "comillas.csv"), "Tiempo(s),Codo_Izq(deg)\n0,\"10\"\n17,\"40\"\n");
            File.WriteAllText(Path.Combine(registros, "multilinea.csv"),
                "\uFEFF\r\n  \r\n\"Tiempo(s)\",\"nota, libre\",\"Codo_Izq(deg)\",\"SinCargaExterna\"\r\n" +
                "\"1\",\"primera, \"\"parte\"\"\r\nsegunda\",\"-2.3e2\",\"1\"\r\n\r\n\"4.5\",\"\",\"+200\",\"1\"");
            File.WriteAllText(Path.Combine(registros, "legado.csv"),
                "Cadera(deg),Rodilla_Izq(deg),Euler_X,SinCargaExterna\n10,40,1,etiqueta\n20,50\n");
            File.WriteAllText(Path.Combine(registros, "sin-tiempo.csv"),
                "\"Cadera_Izq(deg)\",\"Cadera_Der(deg)\",aux,aux\n\"10\",\"50\",a,b\n\"20\",\"60\"\n");
            File.WriteAllText(Path.Combine(registros, "retroceso.csv"),
                "Tiempo(s),Codo_Izq(deg),SinCargaExterna\n4,30,1\n3,35,1\n");
            var compatibles = Leer();
            if (compatibles.Single(f => f.Csv == "continuidad.csv").Duracion != 2)
                Fallar("Historial no leyó las celdas vacías de ContinuidadV1.");
            var comillas = compatibles.Single(f => f.Csv == "comillas.csv");
            var multilinea = compatibles.Single(f => f.Csv == "multilinea.csv");
            var retroceso = compatibles.Single(f => f.Csv == "retroceso.csv");
            if (comillas.Aviso != null || comillas.Duracion != 17 || multilinea.Aviso != null ||
                multilinea.Duracion != 3.5 || !multilinea.SinCargaExterna || retroceso.Aviso != null ||
                retroceso.Duracion != null || !retroceso.SinCargaExterna)
                Fallar("Se perdieron comillas, escala angular, marca o duración del legado.");
            foreach (string archivo in new[] { "legado.csv", "sin-tiempo.csv" })
            {
                var sesion = compatibles.Single(f => f.Csv == archivo);
                if (sesion.Aviso != null || sesion.Duracion != null || sesion.SinCargaExterna)
                    Fallar("Se exigió reloj o una columna auxiliar a " + archivo);
            }
            Console.WriteLine("[H-064] PASS duplicadas, comillas, multilinea, filas y escala legada");
            var parcial = compatibles.Single(f => f.Csv == "parcial.csv");
            var telemetria = compatibles.Single(f => f.Csv == "telemetria.csv");
            if (parcial.Aviso != null || parcial.Duracion != null || parcial.SinCargaExterna ||
                telemetria.Aviso != null || telemetria.Duracion != 2)
                Fallar("Se rechazó una serie completa sin reloj, campos opcionales ausentes o una toma de telemetría.");
            Console.WriteLine("[H-064] PASS corrupcion angular, respaldo sin indice y columnas opcionales");
            string otra = Path.Combine(registros, "otro-perfil.csv");
            File.WriteAllText(otra, Csv);
            HistorialSesiones.Registrar(registros, otra, "remo", "Remo", Fallar);
            string banca = Path.Combine(registros, lista[1].Csv);
            var ciclos = SalidaAnalizadorDtw.Interpretar(0, "__JSON_DATA__:{\"importancias\":{\"Codo_Izq(deg)\":80}," +
                "\"repeticiones\":{\"estado\":\"disponible\",\"principal\":\"Codo_Izq(deg)\",\"origen\":\"columna\"," +
                "\"parcial_inicial\":false,\"parcial_final\":false,\"repeticiones\":[]}}", "", "prueba", "ref.csv", otra, Fallar);
            if (ciclos.Repeticiones?.Completas?.Count != 0) Fallar("Falta el cero de control.");
            foreach (string csv in new[] { otra, legado })
                HistorialSesiones.Actualizar(registros, new ResultadoComparacion(rutaEvaluado: csv, similitudAngular: 45,
                    cobertura: (2, 4), repeticiones: ciclos.Repeticiones), "banca", Fallar).GetAwaiter().GetResult();
            var sinTiempo = Leer().Single(f => f.Csv == "sin-reloj.csv");
            if (!sinTiempo.SinCargaExterna || sinTiempo.Duracion != null || sinTiempo.Aviso != null ||
                sinTiempo.Perfil != "" || sinTiempo.Repeticiones != null || sinTiempo.Similitud != 45)
                Fallar("El legado sin reloj perdió la marca o heredó ciclos del menú.");
            var remo = Leer().Single(f => f.Perfil == "remo");
            if (remo.Repeticiones != null || remo.Similitud != 45 || remo.Total != 4)
                Fallar("La definición de banca se aplicó a otra captura.");
            foreach (string perfil in new[] { "remo", null })
            {
                HistorialSesiones.Actualizar(registros, new ResultadoComparacion(rutaEvaluado: banca,
                    similitudAngular: perfil == null ? 61 : 62, cobertura: (2, 3),
                    repeticiones: perfil == null ? null : ciclos.Repeticiones), perfil, Fallar).GetAwaiter().GetResult();
                var ficha = Leer().Single(f => f.Csv == Path.GetFileName(banca));
                if (ficha.Similitud != (perfil == null ? 61 : 62) || ficha.Comparadas != 2 || ficha.Total != 3 ||
                    ficha.Repeticiones != 1 || ficha.Medias.Single().Grados != 30 || ficha.Perfil != "banca")
                    Fallar("La reevaluación manual o incompatible cambió ciclos y ROM o dejó DTW obsoleto.");
            }
            VerificarCola(raiz, registros, banca, otra);
            Console.WriteLine("[H-064] PASS indice, fichas, legado, metricas, aislamiento y recuperacion");
        }
        finally { if (Directory.Exists(raiz)) Directory.Delete(raiz, true); }

        System.Collections.Generic.List<FichaSesion> Leer() => HistorialSesiones.Leer(registros, Fallar).GetAwaiter().GetResult();
    }

    private static void VerificarCola(string raiz, string registros, string banca, string otra)
    {
        // Detener una operación de E/S en el aviso de un directorio no escribible, sin depender de tiempos de disco.
        string lento = Directory.CreateDirectory(Path.Combine(raiz, "lento")).FullName;
        File.WriteAllText(Path.Combine(lento, "Historial"), "archivo en lugar de directorio");
        using var dentro = new ManualResetEventSlim();
        using var liberar = new ManualResetEventSlim();
        var lectura = HistorialSesiones.Leer(lento, _ =>
        {
            dentro.Set();
            if (!liberar.Wait(TimeSpan.FromSeconds(10))) Fallar("La publicación bloqueó al llamador.");
        });
        if (!dentro.Wait(TimeSpan.FromSeconds(5))) Fallar("No se alcanzó la operación lenta.");
        var archivo = new FileInfo(otra);
        var origen = (archivo.Length, archivo.LastWriteTimeUtc.Ticks);
        var uno = HistorialSesiones.Actualizar(registros, new ResultadoComparacion(rutaEvaluado: banca,
            similitudAngular: 70), null, Fallar);
        var dos = HistorialSesiones.Actualizar(registros, new ResultadoComparacion(rutaEvaluado: banca,
            similitudAngular: 75), null, Fallar);
        var obsoleto = HistorialSesiones.Actualizar(registros, new ResultadoComparacion(rutaEvaluado: otra,
            similitudAngular: 99), "remo", Fallar, origen);
        var cierre = HistorialSesiones.Pendiente;
        var consulta = HistorialSesiones.Leer(registros, Fallar);
        try
        {
            if (uno.IsCompleted || dos.IsCompleted || cierre.IsCompleted || consulta.IsCompleted)
                Fallar("Se adelantó una operación mientras estaba ocupada la cola.");
            File.WriteAllText(otra, "Tiempo(s),Codo_Izq(deg)\n0,40\n2,50\n");
        }
        finally { liberar.Set(); }
        Task.WaitAll(lectura, uno, dos, obsoleto, cierre, consulta);
        var reemplazo = consulta.Result.Single(f => f.Csv == Path.GetFileName(otra));
        if (consulta.Result.Single(f => f.Csv == Path.GetFileName(banca)).Similitud != 75 ||
            reemplazo.Similitud != null || reemplazo.Perfil != "" || reemplazo.Duracion != 2)
            Fallar("Consulta desordenada o resultado publicado tras sustituir el CSV.");
        Console.WriteLine("[H-064] PASS perfiles, sustitucion, sin reloj, cola con E/S retenida y cierre");
    }
#endif
}
