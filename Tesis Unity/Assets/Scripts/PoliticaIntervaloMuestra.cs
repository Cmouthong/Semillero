// Intervalo entre muestras de un sensor, sin dependencias de Unity.
// Recibe el timestamp opcional del receptor (uint, ms) y el instante de llegada
// (float, segundos) por parámetro. El estado vive en el consumidor y se pasa por
// referencia para conservar una única regla comprobable sin abrir una escena.
internal struct EstadoIntervaloMuestra
{
    internal bool hayTimestampAnterior;
    internal uint ultimoTimestampMs;
    internal bool hayInicioEstimacion;
    internal float inicioEstimacion;
    internal int paquetesEstimacion;
    internal float intervaloEstimado;
}

internal static class PoliticaIntervaloMuestra
{
    internal const float IntervaloNominal = 0.016667f;
    internal const uint MaximoDeltaTimestampMs = 150u;
    internal const float IntervaloTimestampMinimo = 0.003f;
    internal const float IntervaloTimestampMaximo = 0.035f;
    internal const float IntervaloMismoTick = 0.004f;
    internal const float VentanaEstimacionLlegada = 1f;
    internal const float IntervaloEstimadoMinimo = 0.002f;
    internal const float IntervaloEstimadoMaximo = 0.1f;

    internal static float Calcular(uint? timestamp, float ahora, ref EstadoIntervaloMuestra estado)
    {
        if (timestamp.HasValue)
        {
            uint actual = timestamp.Value;
            if (!estado.hayTimestampAnterior)
            {
                estado.hayTimestampAnterior = true;
                estado.ultimoTimestampMs = actual;
                return IntervaloNominal;
            }

            uint anterior = estado.ultimoTimestampMs;
            uint deltaMs = unchecked(actual - anterior);
            if (deltaMs == 0u) return IntervaloMismoTick;

            // Un retroceso corto se trata como desorden, también alrededor del cruce.
            // Sin un indicador de reinicio o secuencia, un reinicio que dé el mismo
            // delta modular es indistinguible de un avance corto o del desorden.
            if (unchecked(anterior - actual) <= MaximoDeltaTimestampMs)
                return IntervaloNominal;

            estado.ultimoTimestampMs = actual;
            return deltaMs <= MaximoDeltaTimestampMs
                ? Acotar(deltaMs / 1000f, IntervaloTimestampMinimo, IntervaloTimestampMaximo)
                : IntervaloNominal;
        }

        // Sin timestamp del receptor se estima el intervalo con la llegada real.
        if (!estado.hayInicioEstimacion)
        {
            estado.hayInicioEstimacion = true;
            estado.inicioEstimacion = ahora;
            estado.paquetesEstimacion = 0;
            estado.intervaloEstimado = IntervaloNominal;
        }
        estado.paquetesEstimacion++;
        float duracion = ahora - estado.inicioEstimacion;
        if (duracion >= VentanaEstimacionLlegada)
        {
            estado.intervaloEstimado = Acotar(duracion / estado.paquetesEstimacion,
                IntervaloEstimadoMinimo, IntervaloEstimadoMaximo);
            estado.paquetesEstimacion = 0;
            estado.inicioEstimacion = ahora;
        }
        return estado.intervaloEstimado;
    }

    // Equivalente a Mathf.Clamp sin depender de UnityEngine.
    private static float Acotar(float valor, float minimo, float maximo)
    {
        if (valor < minimo) return minimo;
        if (valor > maximo) return maximo;
        return valor;
    }
}
