using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

internal sealed class ResultadoComparacion
{
    public string RutaReferencia { get; }
    public string RutaEvaluado { get; }
    public string ErrorReferencia { get; }
    public string ErrorEvaluado { get; }
    public string Error { get; }
    public string Reporte { get; }
    public IReadOnlyDictionary<string, float> Importancias { get; }
    public double? SimilitudAngular { get; }
    public (int comparadas, int total)? Cobertura { get; }
    public string DuracionReferencia { get; }
    public string DuracionEvaluada { get; }
    public RepeticionesSesion Repeticiones { get; }
    public string InformeMovimiento { get; }
    public bool TieneInformeMovimiento => InformeMovimiento != null;
    public MediaMovimiento[] Medias { get; }
    public bool Cancelado { get; }

    public ResultadoComparacion(string rutaReferencia = null, string rutaEvaluado = null, string error = null,
        string errorReferencia = null, string errorEvaluado = null, string reporte = null,
        IReadOnlyDictionary<string, float> importancias = null, bool cancelado = false,
        double? similitudAngular = null, (int comparadas, int total)? cobertura = null,
        string duracionReferencia = null, string duracionEvaluada = null, RepeticionesSesion repeticiones = null,
        string informeMovimiento = null, MediaMovimiento[] medias = null)
    {
        RutaReferencia = rutaReferencia;
        RutaEvaluado = rutaEvaluado;
        Error = error;
        ErrorReferencia = errorReferencia;
        ErrorEvaluado = errorEvaluado;
        Reporte = reporte;
        Importancias = importancias;
        SimilitudAngular = similitudAngular;
        Cobertura = cobertura;
        DuracionReferencia = duracionReferencia;
        DuracionEvaluada = duracionEvaluada;
        Repeticiones = repeticiones;
        InformeMovimiento = informeMovimiento;
        Medias = medias;
        Cancelado = cancelado;
    }
}

internal static class SalidaAnalizadorDtw
{
    private const string PrefijoJson = "__JSON_DATA__:";
    private const string Decimal = @"[0-9]+(?:\.[0-9]+)?";
    private const string Duracion = "(" + Decimal + @" s|<0\.01 s|no disponible)";
    private static readonly Regex SimilitudInforme = new Regex(
        @"(?m)^Similitud angular \(DTW\): (" + Decimal + @")%\r?$");
    private static readonly Regex CoberturaInforme = new Regex(
        @"(?m)^Cobertura de la referencia: ([0-9]+) de ([0-9]+) series angulares\.\r?$");
    private static readonly Regex DuracionesInforme = new Regex(
        @"(?m)^Duración registrada: referencia " + Duracion + "; evaluada " + Duracion + @"\.\r?$");

    // Un auxiliar que declara un resultado pero entrega importancias inválidas
    // produce un error de reporte, igual que antes (sin volver a ejecutar en Python).
    public static ResultadoComparacion Interpretar(uint codigo, string salida, string errores, string comando,
        string referencia, string evaluado, Action<string> advertir)
    {
        if (codigo == 0 && salida.Contains(PrefijoJson))
            return LeerReporte(salida, referencia, evaluado, advertir);

        advertir?.Invoke($"[COMPARADOR] {comando} terminó con código {codigo}.\nstdout:\n{salida}\nstderr:\n{errores}");
        string error = null;
        string errorReferencia = null;
        string errorEvaluado = null;
        foreach (string linea in salida.Split('\n'))
        {
            if (linea.StartsWith("Error: la sesión referencia ", StringComparison.Ordinal))
                errorReferencia = "Revisa las muestras y los ángulos.";
            else if (linea.StartsWith("Error: la sesión evaluada ", StringComparison.Ordinal))
                errorEvaluado = "Revisa las muestras y los ángulos.";
            else if (linea.StartsWith("Error: No se encontraron columnas biomecánicas", StringComparison.Ordinal))
                error = "Los CSV no tienen columnas de ángulos en común. Elige dos sesiones compatibles.";
            else if (linea.StartsWith("Error: No hay series biomecánicas comunes con muestras observadas", StringComparison.Ordinal))
                error = "Los CSV no tienen muestras observadas en una misma serie angular. Elige otras tomas.";
        }
        if (errorReferencia != null || errorEvaluado != null ||
            errores.Contains("pandas.errors.ParserError") || errores.Contains("pandas.errors.EmptyDataError"))
            error = "No se pudieron leer los datos. Revisa las muestras y los ángulos o elige otro CSV.";

        // Sin error de datos que mostrar, se puede intentar el siguiente auxiliar.
        return error == null ? null : new ResultadoComparacion(referencia, evaluado, error, errorReferencia, errorEvaluado);
    }

    private static ResultadoComparacion LeerReporte(string salida, string referencia, string evaluado, Action<string> advertir)
    {
        var reporte = new StringBuilder();
        var reporteTempo = new StringBuilder();
        bool enTempo = false;
        bool enMovimiento = false;
        int bloquesMovimiento = 0;
        string jsonMovimiento = null;
        string json = null;
        foreach (string texto in salida.Split('\n'))
        {
            string linea = texto.Trim();
            if (linea.StartsWith(PrefijoJson, StringComparison.Ordinal))
            {
                json = linea.Substring(PrefijoJson.Length).Trim();
                enTempo = false;
                enMovimiento = false;
            }
            else if (linea.StartsWith(MovimientoSesion.PrefijoJson, StringComparison.Ordinal))
            {
                enMovimiento = true;
                bloquesMovimiento++;
                jsonMovimiento = texto.TrimStart().Substring(MovimientoSesion.PrefijoJson.Length);
            }
            else if (linea == MovimientoSesion.TituloInforme)
            {
                // La consola muestra el texto. Resultados lo reconstruye a partir de datos validados.
                enMovimiento = true;
            }
            else if (!enMovimiento && !linea.StartsWith("======") && !linea.StartsWith("------"))
            {
                enTempo |= linea == RepeticionesSesion.TituloInforme;
                (enTempo ? reporteTempo : reporte).AppendLine(linea);
            }
        }

        var raiz = LeerJson(json);
        var importancias = raiz == null ? ParsearImportanciasLegadas(json, advertir) : LeerImportancias(raiz);
        if (importancias.Count == 0)
        {
            advertir?.Invoke($"[COMPARADOR] Reporte sin similitudes: {json}");
            return new ResultadoComparacion(referencia, evaluado,
                "El analizador no devolvió resultados válidos. Comprueba el auxiliar y vuelve a intentar.");
        }
        string informe = reporte.ToString().Trim();
        // Los auxiliares sin similitud en JSON pueden anunciarla en el informe.
        double? similitud = NumeroJson(raiz?.Element("similitud"))
            ?? Numero(SimilitudInforme.Match(informe).Groups[1].Value);
        var recuento = CoberturaInforme.Match(informe);
        (int, int)? cobertura = null;
        if (int.TryParse(recuento.Groups[1].Value, out int comparadas) &&
            int.TryParse(recuento.Groups[2].Value, out int total) && comparadas <= total && total > 0)
            cobertura = (comparadas, total);

        var duraciones = DuracionesInforme.Match(informe);
        var repeticiones = RepeticionesSesion.Leer(raiz?.Element("repeticiones"));
        if (repeticiones != null && reporteTempo.Length != 0)
            informe += "\n\n" + reporteTempo.ToString().Trim();
        MediaMovimiento[] medias = null;
        string movimiento = bloquesMovimiento == 1 && jsonMovimiento.Length <= 48 * 1024 &&
            MovimientoSesion.EsObjetoJsonCompleto(jsonMovimiento)
            ? MovimientoSesion.LeerInforme(LeerJson(jsonMovimiento,
                new XmlDictionaryReaderQuotas { MaxDepth = MovimientoSesion.ProfundidadJson }), repeticiones, out medias)
            : null;
        if (movimiento != null)
            informe += $"\n\n{MovimientoSesion.TituloInforme}\n{movimiento}";
        return new ResultadoComparacion(referencia, evaluado, reporte: informe,
            importancias: new ReadOnlyDictionary<string, float>(importancias),
            similitudAngular: similitud is >= 0d and <= 100d ? similitud : null, cobertura: cobertura,
            duracionReferencia: DuracionPublicada(duraciones.Groups[1]),
            duracionEvaluada: DuracionPublicada(duraciones.Groups[2]), repeticiones: repeticiones,
            informeMovimiento: movimiento, medias: medias);
    }

    private static string DuracionPublicada(Group campo) =>
        campo.Success && campo.Value != "no disponible" ? campo.Value : null;

    private static XElement LeerJson(string json, XmlDictionaryReaderQuotas cuotas = null)
    {
        if (string.IsNullOrEmpty(json)) return null;
        try
        {
            using var lector = JsonReaderWriterFactory.CreateJsonReader(Encoding.UTF8.GetBytes(json), cuotas ?? XmlDictionaryReaderQuotas.Max);
            return XElement.Load(lector);
        }
        catch (XmlException)
        {
            // El resumen es opcional: conservar el informe y la lectura legada de importancias.
            return null;
        }
    }

    internal static double? NumeroJson(XElement elemento) =>
        (string)elemento?.Attribute("type") == "number" ? Numero(elemento.Value) : null;

    private static double? Numero(string valor) =>
        double.TryParse(valor, NumberStyles.Float, CultureInfo.InvariantCulture, out double numero) &&
        double.IsFinite(numero) ? numero : null;

    private static Dictionary<string, float> LeerImportancias(XElement raiz)
    {
        var importancias = new Dictionary<string, float>();
        var bloque = raiz.Element("importancias");
        if ((string)bloque?.Attribute("type") != "object") return importancias;
        foreach (var campo in bloque.Elements())
        {
            // El lector XML mapea claves como Codo_Izq(deg) al atributo "item".
            string clave = (string)campo.Attribute("item") ?? campo.Name.LocalName;
            if ((string)campo.Attribute("type") == "number" &&
                float.TryParse(campo.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float valor))
                importancias[clave] = valor;
        }
        return importancias;
    }

    private static Dictionary<string, float> ParsearImportanciasLegadas(string json, Action<string> advertir)
    {
        var importancias = new Dictionary<string, float>();
        if (string.IsNullOrEmpty(json)) return importancias;
        try
        {
            const string tag = "\"importancias\":";
            int indice = json.IndexOf(tag);
            if (indice == -1) return importancias;

            string bloque = json.Substring(indice + tag.Length).Trim();
            int inicio = bloque.IndexOf('{');
            int fin = bloque.IndexOf('}');
            if (inicio == -1 || fin == -1) return importancias;

            foreach (string elemento in bloque.Substring(inicio + 1, fin - inicio - 1).Split(','))
            {
                string[] par = elemento.Split(':');
                if (par.Length != 2) continue;
                string clave = par[0].Replace("\"", "").Trim();
                string valor = par[1].Trim();
                if (float.TryParse(valor, NumberStyles.Any, CultureInfo.InvariantCulture, out float similitud) ||
                    float.TryParse(valor, out similitud))
                    importancias[clave] = similitud;
            }
        }
        catch (Exception e)
        {
            advertir?.Invoke($"[JSON] Error al parsear el JSON de importancias: {e.Message}");
        }
        return importancias;
    }
}
