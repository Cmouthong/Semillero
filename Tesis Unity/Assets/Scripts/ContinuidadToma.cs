using System;
using System.Collections.Generic;

// Intervalos en segundos de pared relativos al inicio de la toma.
internal sealed class ContinuidadToma
{
    internal const float MaxEdadMuestra = 0.25f;

    internal readonly List<(double Inicio, double Fin)> Huecos = new List<(double, double)>();
    internal readonly List<(double Inicio, double Fin, uint ReceptorInicio, uint ReceptorFin)> CortesReceptor =
        new List<(double, double, uint, uint)>();
    internal double UltimaLlegada { get; private set; } = double.NegativeInfinity;
    private uint? ultimoTimestamp;
    private int ultimaEpoca;

    internal bool TieneSenal(double ahora) => ahora - UltimaLlegada < MaxEdadMuestra;

    internal bool Recibir(double llegada, uint? timestamp, int epoca = 0)
    {
        bool primera = double.IsNegativeInfinity(UltimaLlegada);
        double inicio = primera ? 0 : UltimaLlegada;
        double intervalo = llegada - inicio;
        bool corteReceptor = false;
        if (!primera && epoca == ultimaEpoca && timestamp.HasValue && ultimoTimestamp.HasValue)
        {
            uint delta = unchecked(timestamp.Value - ultimoTimestamp.Value);
            corteReceptor = delta >= 1000 * MaxEdadMuestra && delta < 0x80000000u;
            if (corteReceptor)
                CortesReceptor.Add((inicio, llegada, ultimoTimestamp.Value, timestamp.Value));
        }
        // Cualquier demora antes de la primera trama es observable, aunque no
        // alcance todavía el umbral del aviso en directo.
        bool hueco = primera ? intervalo > 0 : intervalo >= MaxEdadMuestra;
        if (hueco) Huecos.Add((inicio, llegada));
        UltimaLlegada = llegada;
        ultimoTimestamp = timestamp;
        ultimaEpoca = epoca;
        return intervalo >= MaxEdadMuestra || corteReceptor;
    }

    internal void Cerrar(double fin)
    {
        if (double.IsNegativeInfinity(UltimaLlegada))
            Huecos.Add((0, fin));
        else if (!TieneSenal(fin))
            Huecos.Add((UltimaLlegada, fin));
    }
}

// El llamador ordena admisión, sondeos y límites de toma con el bloqueo del lector.
internal sealed class RegistroLecturaToma
{
    internal readonly long Inicio;
    internal long Fin { get; private set; }
    internal readonly List<(string Texto, long Llegada, int Epoca)> Lineas = new List<(string, long, int)>();
    internal readonly List<(string Texto, long Llegada, string Motivo)> OmitidasPose = new List<(string, long, string)>();
    internal readonly List<(long Inicio, long Fin)> SinLectura = new List<(long, long)>();
    private readonly double frecuencia;
    private long ultimoSondeo;

    internal RegistroLecturaToma(long inicio, long frecuencia)
    {
        Inicio = ultimoSondeo = inicio;
        this.frecuencia = frecuencia;
    }

    internal void Sondear(long instante)
    {
        if ((instante - ultimoSondeo) / frecuencia >= ContinuidadToma.MaxEdadMuestra)
            SinLectura.Add((ultimoSondeo, instante));
        ultimoSondeo = instante;
    }

    internal void Registrar(string texto, long llegada, int epoca)
    {
        if (llegada >= Inicio && Fin == 0) Lineas.Add((texto, llegada, epoca));
    }

    internal bool HuboSondeoContinuo(long desde, long hasta)
    {
        for (int i = SinLectura.Count - 1; i >= 0; i--)
        {
            var tramo = SinLectura[i];
            if (tramo.Fin <= desde) break;
            if (tramo.Inicio < hasta) return false;
        }
        return true;
    }

    internal bool HuboCorteModulo(long desde, long hasta, int epoca, Predicate<string> esTramaDelModulo)
    {
        if (!HuboSondeoContinuo(desde, hasta)) return false;

        // Las dos entregas de los extremos ya se decodificaron en la cola de
        // pose. Buscar también las intermedias que el lector conservó.
        long siguiente = hasta;
        for (int i = Lineas.Count - 1; i >= 0; i--)
        {
            var linea = Lineas[i];
            if (linea.Llegada <= desde) break;
            if (linea.Llegada >= siguiente || linea.Epoca != epoca || !esTramaDelModulo(linea.Texto)) continue;
            if ((siguiente - linea.Llegada) / frecuencia >= ContinuidadToma.MaxEdadMuestra) return true;
            siguiente = linea.Llegada;
        }
        return (siguiente - desde) / frecuencia >= ContinuidadToma.MaxEdadMuestra;
    }

    internal void OmitirPose(string texto, long llegada, string motivo)
    {
        if (llegada >= Inicio && Fin == 0) OmitidasPose.Add((texto, llegada, motivo));
    }

    internal void Cerrar(long fin)
    {
        Sondear(fin);
        Fin = fin;
    }
}
