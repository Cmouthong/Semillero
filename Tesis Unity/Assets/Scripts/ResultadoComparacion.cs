using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

internal sealed class ResultadoComparacion
{
    public string RutaReferencia { get; }
    public string RutaEvaluado { get; }
    public string ErrorReferencia { get; }
    public string ErrorEvaluado { get; }
    public string Error { get; }
    public string Reporte { get; }
    public IReadOnlyDictionary<string, float> Importancias { get; }
    public bool Cancelado { get; }

    public ResultadoComparacion(string rutaReferencia = null, string rutaEvaluado = null, string error = null,
        string errorReferencia = null, string errorEvaluado = null, string reporte = null,
        IReadOnlyDictionary<string, float> importancias = null, bool cancelado = false)
    {
        RutaReferencia = rutaReferencia;
        RutaEvaluado = rutaEvaluado;
        Error = error;
        ErrorReferencia = errorReferencia;
        ErrorEvaluado = errorEvaluado;
        Reporte = reporte;
        Importancias = importancias;
        Cancelado = cancelado;
    }
}

internal static class SalidaAnalizadorDtw
{
    private const string PrefijoJson = "__JSON_DATA__:";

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
        string json = null;
        foreach (string texto in salida.Split('\n'))
        {
            string linea = texto.Trim();
            if (linea.StartsWith(PrefijoJson, StringComparison.Ordinal))
                json = linea.Substring(PrefijoJson.Length).Trim();
            else if (!linea.StartsWith("======") && !linea.StartsWith("------"))
                reporte.AppendLine(linea);
        }

        var importancias = ParsearImportancias(json, advertir);
        if (importancias.Count == 0)
        {
            advertir?.Invoke($"[COMPARADOR] Reporte sin similitudes: {json}");
            return new ResultadoComparacion(referencia, evaluado,
                "El analizador no devolvió resultados válidos. Comprueba el auxiliar y vuelve a intentar.");
        }
        return new ResultadoComparacion(referencia, evaluado, reporte: reporte.ToString().Trim(),
            importancias: new ReadOnlyDictionary<string, float>(importancias));
    }

    private static Dictionary<string, float> ParsearImportancias(string json, Action<string> advertir)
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
