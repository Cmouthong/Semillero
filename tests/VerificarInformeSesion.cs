using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;

internal static class VerificarInformeSesion
{
    internal static void Ejecutar()
    {
        const string importancias = "\"importancias\":{\"Codo_Izq(deg)\":0,\"/privado/columna.csv\":99}";
        const string resumen = "Cobertura de la referencia: 1 de 4 series angulares.\n" +
            "Duración registrada: referencia <0.01 s; evaluada 0 s.\n" +
            "Debug: /privado/temporal.json, C:\\privado\\salida.png, \\\\privado\\red\\interna.csv";
        const string disponible = "\"estado\":\"disponible\",\"principal\":\"Codo_Izq(deg)\",\"origen\":\"columna\"," +
            "\"parcial_inicial\":true,\"parcial_final\":false,\"repeticiones\":";
        const string ciclo = "{\"inicio\":0,\"fin\":0.5,\"duracion\":0.5,\"fases\":[" +
            "{\"tipo\":\"ida\",\"etiqueta\":\"/privado/fase\",\"inicio\":0,\"fin\":0.25,\"duracion\":0.25}," +
            "{\"tipo\":\"vuelta\",\"etiqueta\":\"<img src='red'>\",\"inicio\":0.25,\"fin\":0.5,\"duracion\":0.25}]}";

        var resultado = Leer(resumen, importancias + ",\"similitud\":0,\"repeticiones\":{" + disponible + "[" + ciclo + "]}");
        string html = Crear(resultado);
        string texto = WebUtility.HtmlDecode(html);
        Exigir(html.Contains("<meta charset=\"utf-8\">") && html.Contains("@media print") &&
            html.Contains("default-src 'none'") && !html.Contains("<script") && !html.Contains("src=") && !html.Contains("href="),
            "El documento perdió las condiciones del HTML autocontenido e imprimible.");
        Exigir(html.Contains("Base &lt;script&gt;&amp;.csv") && html.Contains("Perfil &lt;P&gt;&amp;") &&
            texto.Contains("Toma á.csv") && !texto.Contains("privado") && !texto.Contains("interna.csv") &&
            !texto.Contains("<img") && !texto.Contains("__JSON_DATA__"),
            "Se incorporaron rutas o texto libre, o no se escapó un nombre.");
        Exigir(texto.Contains("Referencia sintética de demostración") && !texto.Contains("Demostración completa") &&
            texto.Contains("Cobertura parcial") && texto.Contains("1 de 4 series angulares") &&
            texto.Contains("<dt>Similitud angular</dt><dd>0 %</dd>") &&
            html.Contains("<dd>&lt;0.01 s</dd>") && html.Contains("<dd>0 s</dd>") &&
            texto.Contains("Repeticiones completas: 1.") && texto.Contains("Trayectoria parcial inicial excluida.") &&
            texto.Contains("0.000–0.500 s (0.500 s): Ida 0.250 s · Vuelta 0.250 s."),
            "Se perdió la distinción de demo, parcial, duración corta o cero.");

        string legado = WebUtility.HtmlDecode(Crear(Leer("Similitud angular (DTW): 73.25%\n" + "Detalle arbitrario.",
            importancias), demoEvaluada: true));
        Exigir(legado.Contains("Demostración completa") && !legado.Contains("Cobertura parcial") &&
            legado.Contains("<dt>Similitud angular</dt><dd>73.25 %</dd>") &&
            legado.Contains("<dt>Series comparadas de la referencia</dt><dd>No disponible</dd>") &&
            legado.Contains("<dt>Duración registrada de la referencia</dt><dd>No disponible</dd>") &&
            legado.Contains("<dt>Duración registrada de la sesión evaluada</dt><dd>No disponible</dd>") &&
            legado.Split(new[] { "Métricas no disponibles en la salida del analizador." }, StringSplitOptions.None).Length == 3 &&
            !legado.Contains("Repeticiones completas:") && !legado.Contains("Detalle arbitrario."),
            "El resultado legado inventó un dato, perdió el porcentaje publicado o incluyó texto libre.");

        string cero = WebUtility.HtmlDecode(Crear(Leer("", importancias + ",\"repeticiones\":{" + disponible + "[]}")));
        Exigir(cero.Contains("<dt>Similitud angular</dt><dd>No disponible</dd>") &&
            cero.Contains("Repeticiones completas: 0."), "Se confundió cero ciclos con similitud ausente.");

        string insuficiente = WebUtility.HtmlDecode(Crear(Leer("", importancias + ",\"repeticiones\":{" +
            "\"estado\":\"cobertura_insuficiente\",\"principal\":null,\"origen\":null,\"motivo\":\"brecha_tiempo\"}"),
            perfil: "C:/privado/perfil"));
        Exigir(insuficiente.Contains("Cobertura insuficiente: el tiempo de sesión contiene una brecha superior a 0.25 s.") &&
            !insuficiente.Contains("Repeticiones completas:") && !insuficiente.Contains("privado"),
            "La cobertura insuficiente se convirtió en cero o el perfil expuso una ruta.");

        VerificarEscritura(html);
        Console.WriteLine("[H-066] PASS informe puro: contenido, privacidad, legado, parciales, cero, publicación y reintento");

        static ResultadoComparacion Leer(string informe, string campos) => SalidaAnalizadorDtw.Interpretar(
            0, informe + "\n__JSON_DATA__:{" + campos + "}", "", "prueba",
            @"C:\privado\referencia\Base <script>&.csv", "/privado/evaluada/Toma á.csv", null);

        static string Crear(ResultadoComparacion resultado, bool demoEvaluada = false, string perfil = "Perfil <P>&") =>
            InformeSesion.CrearHtml(resultado, ("Referencia incluida", true), ("Archivo elegido", demoEvaluada), perfil);
    }

    private static void VerificarEscritura(string html)
    {
        string raiz = Path.Combine(Path.GetTempPath(), "H066-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(raiz);
        try
        {
            string carpeta = Path.Combine(raiz, InformeSesion.Carpeta);
            string csv = Path.Combine(raiz, "Original.csv");
            File.WriteAllText(csv, "Tiempo(s),Codo_Izq(deg)\n0,20\n");
            byte[] original = File.ReadAllBytes(csv);
            File.WriteAllText(carpeta, "Obstrucción");
            bool fallo = false;
            try { InformeSesion.Exportar(raiz, html); }
            catch (IOException) { fallo = true; }
            Exigir(fallo && File.ReadAllText(carpeta) == "Obstrucción" && File.ReadAllBytes(csv).SequenceEqual(original),
                "El fallo no se notificó o alteró los archivos existentes.");
            File.Delete(carpeta);

            string primero = InformeSesion.Exportar(raiz, html);
            string segundo = InformeSesion.Exportar(raiz, html + "\n");
            var utf8 = new UTF8Encoding(false, true);
            Exigir(Path.GetDirectoryName(primero) == carpeta && Path.GetDirectoryName(segundo) == carpeta &&
                primero != segundo && utf8.GetString(File.ReadAllBytes(primero)) == html &&
                utf8.GetString(File.ReadAllBytes(segundo)) == html + "\n" &&
                Directory.GetFiles(carpeta).All(p => Path.GetExtension(p) == ".html") &&
                File.ReadAllBytes(csv).SequenceEqual(original), "El reintento dejó un temporal, sobrescribió o cambió el CSV.");
        }
        finally { Directory.Delete(raiz, true); }
    }

    private static void Exigir(bool condicion, string error)
    {
        if (!condicion) throw new InvalidOperationException(error);
    }
}
