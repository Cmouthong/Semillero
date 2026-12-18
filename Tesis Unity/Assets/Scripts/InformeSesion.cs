using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;

internal static class InformeSesion
{
    internal const string Carpeta = "Informes";
    private const string NoDisponible = "No disponible";
    private static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

    internal static string Exportar(string registros, string html)
    {
        string carpeta = Directory.CreateDirectory(Path.Combine(registros, Carpeta)).FullName;
        string nombre = $"Informe_{DateTime.Now.ToString("yyyy-MM-dd", Cultura)}_{Guid.NewGuid():N}";
        string temporal = Path.Combine(carpeta, nombre + ".tmp");
        string destino = Path.Combine(carpeta, nombre + ".html");
        bool pendiente = false;
        try
        {
            using (var archivo = new FileStream(temporal, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                pendiente = true;
                using var escritor = new StreamWriter(archivo, new UTF8Encoding(false));
                escritor.Write(html);
            }
            File.Move(temporal, destino); // En la misma carpeta y sin reemplazo.
            pendiente = false;
            return destino;
        }
        finally
        {
            if (pendiente) File.Delete(temporal);
        }
    }

    internal static string CrearHtml(ResultadoComparacion resultado, (string tipo, bool sintetica) referencia,
        (string tipo, bool sintetica) evaluada, string perfil)
    {
        var html = new StringBuilder(@"<!doctype html>
<html lang=""es"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1"">
<meta http-equiv=""Content-Security-Policy"" content=""default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'"">
<title>SINCO · Informe de sesión</title>
<style>
body { font: 1rem/1.5 system-ui, sans-serif; max-width: 50rem; margin: 2rem auto; padding: 0 1rem; color: #172636; overflow-wrap: anywhere; }
h1, h2, h3, dt { line-height: 1.25; }
h2 { border-bottom: 1px solid #8795a3; margin-top: 1.5em; padding-bottom: .25em; }
dt { font-weight: bold; margin-top: .5em; }
dd { margin-left: 0; }
pre { white-space: pre-wrap; font: inherit; }
.aviso { border: 1px solid; padding: .5em .75em; }
@media print {
  body { font-size: 11pt; color: #000; margin: 0; max-width: none; }
  h1, h2, h3, dt { break-after: avoid; }
  li { break-inside: avoid; }
}
</style>
</head>
<body>
<main>
<h1>SINCO · Informe de sesión</h1>
");

        if (referencia.sintetica && evaluada.sintetica)
            Aviso(html, "Demostración completa: ambas sesiones son sintéticas.");
        else if (referencia.sintetica)
            Aviso(html, "Referencia sintética de demostración. La sesión evaluada no es la demo incluida.");
        else if (evaluada.sintetica)
            Aviso(html, "Sesión evaluada sintética de demostración. Se usó otra referencia.");

        html.AppendLine("<h2>Procedencia</h2><dl>");
        Campo(html, "Referencia", $"{NombreCsv(resultado.RutaReferencia)} · {referencia.tipo}");
        Campo(html, "Sesión evaluada", $"{NombreCsv(resultado.RutaEvaluado)} · {evaluada.tipo}");
        Campo(html, "Perfil del análisis", NombreVisible(perfil) ?? NoDisponible);
        html.AppendLine("</dl>");

        html.AppendLine("<h2>Comparación angular (DTW)</h2><dl>");
        Campo(html, "Similitud angular", resultado.SimilitudAngular is double porcentaje
            ? porcentaje.ToString("0.##", Cultura) + " %" : NoDisponible);
        Campo(html, "Series comparadas de la referencia", resultado.Cobertura is { } cobertura
            ? $"{cobertura.comparadas} de {cobertura.total} series angulares" : NoDisponible);
        Campo(html, "Duración registrada de la referencia", resultado.DuracionReferencia ?? NoDisponible);
        Campo(html, "Duración registrada de la sesión evaluada", resultado.DuracionEvaluada ?? NoDisponible);
        html.AppendLine("</dl>");
        if (resultado.Cobertura is { } series && series.comparadas < series.total)
            Aviso(html, "Cobertura parcial: la similitud solo describe las series comparadas.");
        html.AppendLine("<p>DTW compara ángulos de series comunes con datos utilizables y mide su parecido tras alinearlas. " +
            "No mide el ritmo ni evalúa la técnica o la seguridad.</p>");

        var columnas = ContratoSesion.ColumnasAngulos.Where(columna => resultado.Importancias != null &&
            resultado.Importancias.TryGetValue(columna, out float valor) && valor is >= 0f and <= 100f).ToArray();
        if (columnas.Length > 0)
        {
            // Solo las claves del contrato: el diccionario legado puede contener texto libre.
            html.AppendLine("<h3>Similitud por serie</h3><dl>");
            foreach (string columna in columnas)
                Campo(html, columna, resultado.Importancias[columna].ToString("0.##", Cultura) + " %");
            html.AppendLine("</dl>");
            if (columnas.Contains("Cadera(deg)"))
                html.AppendLine("<p>La serie Cadera(deg) es un promedio bilateral y no representa un lado.</p>");
        }

        AgregarTempo(html, resultado.Repeticiones);
        html.Append("<h2>").Append(Escapar(MovimientoSesion.TituloInforme)).AppendLine("</h2>");
        if (resultado.InformeMovimiento is string movimiento)
        {
            // El lector construye este bloque con números y vocabulario fijo después de validarlo entero.
            html.Append("<pre>").Append(Escapar(movimiento)).AppendLine("</pre>");
        }
        else
            html.AppendLine("<p>Métricas no disponibles en la salida del analizador.</p>");
        return html.AppendLine("</main>").AppendLine("</body>").AppendLine("</html>").ToString();
    }

    private static void AgregarTempo(StringBuilder html, RepeticionesSesion tempo)
    {
        html.Append("<h2>").Append(Escapar(RepeticionesSesion.TituloInforme)).AppendLine("</h2>");
        if (tempo == null)
        {
            html.AppendLine("<p>Métricas no disponibles en la salida del analizador.</p>");
            return;
        }

        if (tempo.Principal != null)
        {
            string origen = tempo.Origen == "promedio_bilateral" ? " · promedio de ambos lados" : "";
            html.Append("<p>Serie principal: ").Append(Escapar(tempo.Principal + origen)).AppendLine(".</p>");
        }
        if (tempo.Completas == null)
        {
            html.Append("<p>Cobertura insuficiente: ").Append(Escapar(MotivoTempo(tempo.MotivoCoberturaInsuficiente)))
                .AppendLine(".</p>");
            return;
        }

        html.Append("<p>Cobertura disponible para la serie principal. Repeticiones completas: ")
            .Append(tempo.Completas.Count).AppendLine(".</p>");
        if (tempo.ParcialInicial == true) html.AppendLine("<p>Trayectoria parcial inicial excluida.</p>");
        if (tempo.ParcialFinal == true) html.AppendLine("<p>Trayectoria parcial final excluida.</p>");
        if (tempo.Completas.Count > 0)
        {
            html.AppendLine("<ol>");
            foreach (var ciclo in tempo.Completas)
            {
                string formato = ciclo.Fases.Any(fase => fase.Tiempo.Duracion < .001) ? "G" : "F3";
                string Tiempo(double valor) => valor.ToString(formato, Cultura);
                // Los tipos de fase están validados; sus etiquetas libres pueden contener rutas.
                string fases = string.Join(" · ", ciclo.Fases.Select(fase =>
                    $"{NombreFase(fase.Tipo)} {Tiempo(fase.Tiempo.Duracion)} s"));
                html.Append("<li>").Append(Escapar(
                    $"{Tiempo(ciclo.Tiempo.Inicio)}–{Tiempo(ciclo.Tiempo.Fin)} s ({Tiempo(ciclo.Tiempo.Duracion)} s): {fases}."))
                    .AppendLine("</li>");
            }
            html.AppendLine("</ol>");
        }
        html.AppendLine("<p>Métricas descriptivas de una serie angular del avatar.</p>");
    }

    private static string NombreFase(string tipo) => tipo switch
    {
        "ida" => "Ida",
        "vuelta" => "Vuelta",
        _ => "Pausa"
    };

    private static string MotivoTempo(string motivo) => motivo switch
    {
        "sin_definicion" => "no hay perfil con articulación y fases declaradas",
        "definicion_invalida" => "la definición del perfil no es válida",
        "tiempo_ausente_o_invalido" => "falta tiempo de sesión utilizable",
        "brecha_tiempo" => "el tiempo de sesión contiene una brecha superior a 0.25 s",
        "principal_ausente" => "falta la serie principal declarada",
        "principal_incompleta" => "la serie principal tiene muestras ausentes o inválidas",
        "fila_desborda_cabecera" => "hay filas con más campos que la cabecera",
        "sin_base" => "no se observó la posición base declarada",
        "csv_no_legible" => "no se pudo leer la señal para segmentar",
        "limite_salida" => "el detalle excede el tamaño de reporte del auxiliar",
        _ => "motivo no disponible"
    };

    private static string NombreCsv(string ruta)
    {
        string nombre = ruta?.Substring(Math.Max(ruta.LastIndexOf('/'), ruta.LastIndexOf('\\')) + 1);
        return NombreVisible(nombre) ?? NoDisponible;
    }

    // Los nombres del catálogo no necesitan separadores de ruta, URI ni caracteres de control.
    private static string NombreVisible(string valor) =>
        string.IsNullOrWhiteSpace(valor) || valor.Any(c => c is '/' or '\\' or ':' || char.IsControl(c)) ? null : valor;

    private static void Campo(StringBuilder html, string etiqueta, string texto) =>
        html.Append("<dt>").Append(Escapar(etiqueta)).Append("</dt><dd>").Append(Escapar(texto)).AppendLine("</dd>");

    private static void Aviso(StringBuilder html, string texto) =>
        html.Append("<p class=\"aviso\">").Append(Escapar(texto)).AppendLine("</p>");

    private static string Escapar(string texto) => WebUtility.HtmlEncode(texto);
}
