// Intervalo entre muestras de un sensor, sin dependencias de Unity.
// Recibe el timestamp opcional del receptor (uint, ms) y el instante de llegada
// (float, segundos) por parámetro. El estado vive en el consumidor y se pasa por
// referencia para conservar una única regla comprobable sin abrir una escena.
//
// Los timestamps se convierten a float antes de restar, igual que la línea base
// de H-039. H-040 caracteriza aparte esa pérdida de precisión; este límite no
// cambia el protocolo ni la semántica temporal.
internal struct EstadoIntervaloMuestra
{
    internal bool hayTimestampAnterior;
    internal float ultimoTimestampMs;
    internal bool hayInicioEstimacion;
    internal float inicioEstimacion;
    internal int paquetesEstimacion;
    internal float intervaloEstimado;
}

internal static class PoliticaIntervaloMuestra
{
    internal const float IntervaloNominal = 0.016667f;
    internal const float MaximoDeltaTimestampMs = 150f;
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
            float actual = timestamp.Value;
            bool hayAnterior = estado.hayTimestampAnterior;
            float anterior = estado.ultimoTimestampMs;
            estado.hayTimestampAnterior = true;
            estado.ultimoTimestampMs = actual;
            if (!hayAnterior) return IntervaloNominal;

            float deltaMs = actual - anterior;
            if (deltaMs == 0f) return IntervaloMismoTick;
            if (deltaMs > 0f && deltaMs <= MaximoDeltaTimestampMs)
                return Acotar(deltaMs / 1000f, IntervaloTimestampMinimo, IntervaloTimestampMaximo);
            return IntervaloNominal;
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
