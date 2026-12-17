using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

internal sealed class RepeticionesSesion
{
    internal const string TituloInforme = "Repeticiones y tempo (sesión evaluada)";

    public string Principal { get; }
    public string Origen { get; }
    public string MotivoCoberturaInsuficiente { get; }
    public bool? ParcialInicial { get; }
    public bool? ParcialFinal { get; }
    public IReadOnlyList<Repeticion> Completas { get; }

    public readonly struct Intervalo
    {
        public readonly double Inicio, Fin, Duracion;
        public Intervalo(double inicio, double fin, double duracion) =>
            (Inicio, Fin, Duracion) = (inicio, fin, duracion);
    }

    public readonly struct Fase
    {
        public readonly string Tipo, Etiqueta;
        public readonly Intervalo Tiempo;
        public Fase(string tipo, string etiqueta, Intervalo tiempo) =>
            (Tipo, Etiqueta, Tiempo) = (tipo, etiqueta, tiempo);
    }

    public readonly struct Repeticion
    {
        public readonly Intervalo Tiempo;
        public readonly IReadOnlyList<Fase> Fases;
        public Repeticion(Intervalo tiempo, IReadOnlyList<Fase> fases) => (Tiempo, Fases) = (tiempo, fases);
    }

    private RepeticionesSesion(string principal, string origen, string motivo = null,
        bool? parcialInicial = null, bool? parcialFinal = null, IReadOnlyList<Repeticion> completas = null)
    {
        Principal = principal;
        Origen = origen;
        MotivoCoberturaInsuficiente = motivo;
        ParcialInicial = parcialInicial;
        ParcialFinal = parcialFinal;
        Completas = completas;
    }

    internal static RepeticionesSesion Leer(XElement datos)
    {
        if (TipoJson(datos) != "object") return null;
        var campoPrincipal = datos.Element("principal");
        var campoOrigen = datos.Element("origen");
        if (!(TipoJson(campoPrincipal) is "string" or "null") || !(TipoJson(campoOrigen) is "string" or "null"))
            return null;
        string principal = Texto(campoPrincipal);
        string origen = Texto(campoOrigen);
        if (principal != null && !ContratoSesion.ColumnasAngulos.Contains(principal)) return null;
        if (origen != null && (principal == null ||
            (origen != "columna" && !(origen == "promedio_bilateral" && principal == "Cadera(deg)"))))
            return null;
        string estado = Texto(datos.Element("estado"));
        if (estado == "cobertura_insuficiente")
        {
            string motivo = Texto(datos.Element("motivo"));
            bool motivoReconocido = motivo is "sin_definicion" or "definicion_invalida" or "tiempo_ausente_o_invalido"
                or "brecha_tiempo" or "principal_ausente" or "principal_incompleta" or "fila_desborda_cabecera"
                or "sin_base" or "csv_no_legible" or "limite_salida";
            return !motivoReconocido || datos.Element("repeticiones") != null ||
                datos.Element("parcial_inicial") != null || datos.Element("parcial_final") != null
                ? null : new RepeticionesSesion(principal, origen, motivo);
        }

        var lista = datos.Element("repeticiones");
        bool? inicial = Booleano(datos.Element("parcial_inicial"));
        bool? final = Booleano(datos.Element("parcial_final"));
        if (estado != "disponible" || principal == null || origen == null || !inicial.HasValue || !final.HasValue ||
            TipoJson(lista) != "array") return null;

        var completas = new List<Repeticion>();
        double finAnterior = 0;
        foreach (var elemento in lista.Elements())
        {
            var tiempo = LeerIntervalo(elemento);
            if (!tiempo.HasValue || tiempo.Value.Inicio < finAnterior) return null;
            var fases = LeerFases(elemento.Element("fases"), tiempo.Value);
            if (fases == null) return null;
            completas.Add(new Repeticion(tiempo.Value, fases));
            finAnterior = tiempo.Value.Fin;
        }
        return new RepeticionesSesion(principal, origen, parcialInicial: inicial, parcialFinal: final,
            completas: completas.AsReadOnly());
    }

    private static IReadOnlyList<Fase> LeerFases(XElement lista, Intervalo repeticion)
    {
        if (TipoJson(lista) != "array") return null;
        var elementos = lista.Elements().ToArray();
        if (elementos.Length != 2 && elementos.Length != 3) return null;

        var fases = new Fase[elementos.Length];
        double limite = repeticion.Inicio;
        for (int i = 0; i < elementos.Length; i++)
        {
            var elemento = elementos[i];
            string tipo = Texto(elemento.Element("tipo"));
            string esperado = i == 0 ? "ida" : i == elementos.Length - 1 ? "vuelta" : "pausa";
            string etiqueta = Texto(elemento.Element("etiqueta"));
            var tiempo = LeerIntervalo(elemento);
            if (tipo != esperado || string.IsNullOrWhiteSpace(etiqueta) ||
                !tiempo.HasValue || tiempo.Value.Inicio != limite) return null;
            fases[i] = new Fase(tipo, etiqueta, tiempo.Value);
            limite = tiempo.Value.Fin;
        }
        return limite == repeticion.Fin ? Array.AsReadOnly(fases) : null;
    }

    private static Intervalo? LeerIntervalo(XElement objeto)
    {
        if (TipoJson(objeto) != "object") return null;
        double? inicio = SalidaAnalizadorDtw.NumeroJson(objeto.Element("inicio"));
        double? fin = SalidaAnalizadorDtw.NumeroJson(objeto.Element("fin"));
        double? duracion = SalidaAnalizadorDtw.NumeroJson(objeto.Element("duracion"));
        if (!(inicio is >= 0d && fin > inicio && duracion is > 0d)) return null;
        return Math.Abs((fin.Value - inicio.Value) - duracion.Value) <= 1e-9 * duracion.Value
            ? new Intervalo(inicio.Value, fin.Value, duracion.Value) : null;
    }

    private static string TipoJson(XElement elemento) => (string)elemento?.Attribute("type");
    private static string Texto(XElement elemento) => TipoJson(elemento) == "string" ? elemento.Value : null;
    private static bool? Booleano(XElement elemento) =>
        TipoJson(elemento) == "boolean" && bool.TryParse(elemento.Value, out bool valor) ? valor : null;
}
