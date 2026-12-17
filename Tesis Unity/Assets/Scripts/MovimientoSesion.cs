using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

internal static class MovimientoSesion
{
    internal const string TituloInforme = "Rango de movimiento y diferencia bilateral (sesión evaluada)";
    internal const string PrefijoJson = "------SINCO_MOVIMIENTO_V1:";
    internal const int ProfundidadJson = 12;
    private const double ToleranciaGrados = 1e-9;
    private static readonly string[] Pares = { "Cadera", "Rodilla", "Tobillo", "Hombro", "Codo" };
    private static readonly Regex TokenJson = new Regex(@"\G(?:""(?:[^""\\\u0000-\u001F]|\\(?:[""\\/bfnrt]|u[0-9a-fA-F]{4}))*""" +
        @"|-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?|true|false|null|[{}\[\]:,])");

    // El lector JSON/XML puede aceptar comas finales o no consumir lo que sigue al objeto.
    // Valida primero la sintaxis completa de este bloque, con la misma cota de profundidad.
    internal static bool EsObjetoJsonCompleto(string json)
    {
        int posicion = 0;
        char token = LeerToken();
        return token == '{' && LeerValor(1) && token == '\0' && posicion == json.Length;

        char LeerToken()
        {
            while (posicion < json.Length && json[posicion] is ' ' or '\t' or '\r' or '\n')
                posicion++;
            var coincidencia = TokenJson.Match(json, posicion);
            if (!coincidencia.Success) return '\0';
            posicion += coincidencia.Length;
            return json[coincidencia.Index];
        }

        bool Consumir(char esperado)
        {
            if (token != esperado) return false;
            token = LeerToken();
            return true;
        }

        bool LeerValor(int nivel)
        {
            if (nivel > ProfundidadJson) return false;
            return token switch
            {
                '{' => LeerColeccion('}', true, nivel),
                '[' => LeerColeccion(']', false, nivel),
                '\0' or ':' or ',' or '}' or ']' => false,
                _ => Consumir(token)
            };
        }

        bool LeerColeccion(char fin, bool objeto, int nivel)
        {
            token = LeerToken();
            if (Consumir(fin)) return true;
            do
            {
                if (objeto && (!Consumir('"') || !Consumir(':'))) return false;
                if (!LeerValor(nivel + 1)) return false;
            } while (Consumir(','));
            return Consumir(fin);
        }
    }

    private static string Motivo(string codigo) => codigo switch
    {
        "columna_ausente" => "columna ausente",
        "cabecera_ambigua" => "columna repetida en la cabecera",
        "muestras_invalidas" => "faltan muestras o hay valores inválidos (requiere 0–180° finitos)",
        _ => null
    };

    internal static string LeerInforme(XElement datos, RepeticionesSesion tempo, out MediaMovimiento[] medias)
    {
        medias = null;
        var valores = new List<(string clave, double grados)>();
        if (tempo == null || Tipo(datos) != "object") return null;
        // El lector JSON/XML convierte __type en atributo, invisible al recuento de miembros.
        // Solo se admiten los atributos del mapeo normal, incluidos los de nombres como Cadera(deg).
        if (datos.DescendantsAndSelf().Attributes().Any(atributo =>
            !atributo.IsNamespaceDeclaration && atributo.Name != "type" && atributo.Name != "item")) return null;
        var informe = new StringBuilder();
        informe.AppendLine(TituloInforme);
        informe.AppendLine("Origen: CSV de la sesión evaluada. Métricas descriptivas; no evalúan técnica ni seguridad.");
        informe.AppendLine("Se exige cobertura completa por serie o par dentro de cada ciclo. " +
            "La diferencia bilateral promedia |izquierda − derecha| de la misma fila, sin DTW ni ponderación por tiempo. " +
            "El promedio de cadera no sustituye lados.");

        string estado = Texto(datos.Element("estado"));
        if (estado == "sin_cobertura_repeticiones" && tempo.Completas == null && datos.Elements().Count() == 1)
            informe.AppendLine("Sin métricas: no hay límites de repeticiones con cobertura disponible.");
        else if (estado == "limite_salida" && tempo.Completas?.Count > 0 && datos.Elements().Count() == 1)
            informe.AppendLine("Sin métricas: el detalle excede el tamaño de reporte del auxiliar.");
        else if (estado == "disponible" && tempo.Completas != null && datos.Elements().Count() == 2)
        {
            var lista = datos.Element("repeticiones");
            if (Tipo(lista) != "array" || lista.Elements().Count() != tempo.Completas.Count) return null;
            if (tempo.Completas.Count == 0)
                informe.AppendLine("Sin métricas: cero repeticiones completas.");
            int numero = 0;
            foreach (var ciclo in lista.Elements())
                if (!AgregarCiclo(informe, ciclo, ++numero, tempo, valores)) return null;
        }
        else return null;
        // Publicar solo después de validar todo el bloque, sin redondear desde el texto.
        medias = valores.GroupBy(v => v.clave).Select(g => new MediaMovimiento
            { Clave = g.Key, Grados = g.Average(v => v.grados), Ciclos = g.Count() }).ToArray();
        return informe.ToString().TrimEnd();
    }

    private static bool AgregarCiclo(StringBuilder informe, XElement ciclo, int numero, RepeticionesSesion tempo,
        List<(string clave, double grados)> valores)
    {
        int? muestras = Contador(ciclo.Element("muestras"));
        // H-062 valida fases contiguas de duración positiva: inicio y cada fin son filas distintas.
        int minimoFilas = tempo.Completas[numero - 1].Fases.Count + 1;
        var series = LeerMapa(ciclo.Element("series"));
        var pares = LeerMapa(ciclo.Element("pares"));
        if (Tipo(ciclo) != "object" || ciclo.Elements().Count() != 3 || !(muestras >= minimoFilas) ||
            series?.Count != ContratoSesion.ColumnasAngulos.Count || pares?.Count != Pares.Length) return false;

        informe.AppendLine($"Repetición {numero} · {muestras} muestras (inicio y fin incluidos)");
        var coberturas = new Dictionary<string, (int validas, string motivo, (double minimo, double maximo)? extremos)>();
        foreach (string columna in ContratoSesion.ColumnasAngulos)
        {
            if (!series.TryGetValue(columna, out var rango)) return false;
            int? validas = Contador(rango.Element("validas"));
            if (!validas.HasValue || validas > muestras) return false;
            string motivo = Texto(rango.Element("motivo"));
            string detalle;
            (double minimo, double maximo)? extremos = null;
            if (validas == muestras)
            {
                double? minimo = Angulo(rango.Element("minimo"));
                double? maximo = Angulo(rango.Element("maximo"));
                double? amplitud = Angulo(rango.Element("amplitud"));
                if (rango.Elements().Count() != 4 || !minimo.HasValue || !(maximo >= minimo) ||
                    !amplitud.HasValue || Math.Abs(maximo.Value - minimo.Value - amplitud.Value) > ToleranciaGrados) return false;
                extremos = (minimo.Value, maximo.Value);
                valores.Add((columna, amplitud.Value));
                detalle = $"ROM mín. {Grados(minimo.Value)}, máx. {Grados(maximo.Value)}, amplitud {Grados(amplitud.Value)}";
            }
            else
            {
                if (rango.Elements().Count() != 2 || Motivo(motivo) == null ||
                    (motivo != "muestras_invalidas" && validas != 0)) return false;
                detalle = $"sin ROM: {Motivo(motivo)}";
            }
            coberturas.Add(columna, (validas.Value, motivo, extremos));
            string nombre = columna == "Cadera(deg)" && motivo is not ("columna_ausente" or "cabecera_ambigua")
                ? "Cadera(deg) (promedio publicado)" : columna;
            informe.AppendLine($"  {nombre} · {validas}/{muestras}: {detalle}.");
        }
        if (tempo.Origen == "columna" && coberturas[tempo.Principal].validas != muestras) return false;
        if (tempo.Origen == "promedio_bilateral" &&
            (coberturas["Cadera(deg)"].motivo != "columna_ausente" ||
             coberturas["Cadera_Izq(deg)"].validas != muestras || coberturas["Cadera_Der(deg)"].validas != muestras))
            return false;

        foreach (string articulacion in Pares)
        {
            if (!pares.TryGetValue(articulacion, out var par)) return false;
            int? validas = Contador(par.Element("validas"));
            var izq = coberturas[$"{articulacion}_Izq(deg)"];
            var der = coberturas[$"{articulacion}_Der(deg)"];
            if (!validas.HasValue || validas > Math.Min(izq.validas, der.validas) ||
                validas < (long)izq.validas + der.validas - muestras) return false;
            string detalle;
            if (validas == muestras)
            {
                double? diferencia = Angulo(par.Element("diferencia_media"));
                if (par.Elements().Count() != 2 || !diferencia.HasValue ||
                    izq.extremos is not { } izquierda || der.extremos is not { } derecha) return false;
                double minimo = Math.Max(0d, Math.Max(izquierda.minimo - derecha.maximo, derecha.minimo - izquierda.maximo));
                // Alguna fila aporta al menos la diferencia entre mínimos; lo mismo vale para los máximos.
                double diferenciaExtremos = Math.Max(Math.Abs(izquierda.minimo - derecha.minimo),
                    Math.Abs(izquierda.maximo - derecha.maximo));
                minimo = Math.Max(minimo, diferenciaExtremos / validas.Value);
                double maximo = Math.Max(izquierda.maximo - derecha.minimo, derecha.maximo - izquierda.minimo);
                if (diferencia.Value < minimo - ToleranciaGrados || diferencia.Value > maximo + ToleranciaGrados)
                    return false;
                detalle = Grados(diferencia.Value);
                valores.Add((articulacion, diferencia.Value));
            }
            else
            {
                if (par.Elements().Count() != 1) return false;
                var razones = new List<string>(2);
                if (izq.motivo != null) razones.Add("Izq: " + Motivo(izq.motivo));
                if (der.motivo != null) razones.Add("Der: " + Motivo(der.motivo));
                detalle = "no disponible (" + string.Join("; ", razones) + ")";
            }
            informe.AppendLine($"  {articulacion} · diferencia bilateral media · {validas}/{muestras}: {detalle}.");
        }
        return true;
    }

    private static Dictionary<string, XElement> LeerMapa(XElement mapa)
    {
        if (Tipo(mapa) != "object") return null;
        var campos = new Dictionary<string, XElement>(StringComparer.Ordinal);
        foreach (var campo in mapa.Elements())
        {
            string clave = (string)campo.Attribute("item") ?? campo.Name.LocalName;
            if (Tipo(campo) != "object" || !campos.TryAdd(clave, campo)) return null;
        }
        return campos;
    }

    private static string Tipo(XElement elemento) => (string)elemento?.Attribute("type");
    private static string Texto(XElement elemento) => Tipo(elemento) == "string" ? elemento.Value : null;
    private static int? Contador(XElement elemento) =>
        Tipo(elemento) == "number" && int.TryParse(elemento.Value, NumberStyles.None,
            CultureInfo.InvariantCulture, out int valor) ? valor : null;
    private static double? Angulo(XElement elemento) =>
        SalidaAnalizadorDtw.NumeroJson(elemento) is double valor && valor is >= 0d and <= 180d ? valor : null;
    private static string Grados(double valor) => valor.ToString("F2", CultureInfo.InvariantCulture) + "°";
}
