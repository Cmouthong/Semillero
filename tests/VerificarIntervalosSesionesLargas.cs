using System;
using System.Globalization;
using UnityEngine;

// Ensayo sintético de producción a 60 Hz en sesiones largas y al cruzar uint.
public static class VerificarIntervalosSesionesLargas
{
    private const int Hz = 60;

    public static void Ejecutar()
    {
        MostrarReferenciaHistorica();
        VerificarRespaldoPorLlegada();
        VerificarSesion("8 h", 0u, 8L * 3600 * Hz, cruceEsperado: false);
        VerificarSesion("24 h", 0u, 24L * 3600 * Hz, cruceEsperado: false);
        VerificarSesion("cruce uint", uint.MaxValue - 1000u, 240, cruceEsperado: true);
        Debug.Log("[H-040] PASS intervalos de sesiones largas");
    }

    private static void MostrarReferenciaHistorica()
    {
        uint anterior = 1u << 24;
        uint actual = anterior + 1u;
        float deltaHistorico = (float)actual - (float)anterior;
        Debug.Log(F($"[H-040] referencia histórica (resta de float, fuera de producción): {anterior} → {actual} ms daba {deltaHistorico:F1} ms."));
    }

    private static void VerificarRespaldoPorLlegada()
    {
        var estado = new EstadoIntervaloMuestra();
        float primero = PoliticaIntervaloMuestra.Calcular(null, 0f, ref estado);
        Exigir(Cerca(primero, PoliticaIntervaloMuestra.IntervaloNominal), "La primera llegada debe usar el nominal.");
        float intervalo = primero;
        for (int i = 1; i <= Hz; i++)
            intervalo = PoliticaIntervaloMuestra.Calcular(null, i / (float)Hz, ref estado);
        Exigir(Cerca(intervalo, 1f / 61f), "La primera ventana de 1 s debe dar 1/61 s a 60 Hz.");
        for (int segundo = 1; segundo <= 5; segundo++)
        {
            for (int i = 1; i <= Hz; i++)
                intervalo = PoliticaIntervaloMuestra.Calcular(null, segundo + i / (float)Hz, ref estado);
        }
        Exigir(Cerca(intervalo, 1f / 60f), "Las ventanas siguientes deben dar 1/60 s a 60 Hz.");
        Debug.Log(F($"[H-040] respaldo por llegada: ventana=1 s, intervalo a 60 Hz={intervalo * 1000:F3} ms ({(intervalo / PoliticaIntervaloMuestra.IntervaloNominal - 1) * 100:F2} % respecto al nominal)."));
    }

    private static void VerificarSesion(string nombre, uint baseMs, long muestras, bool cruceEsperado)
    {
        var estado = new EstadoIntervaloMuestra();
        Exigir(Cerca(PoliticaIntervaloMuestra.Calcular(baseMs, 0f, ref estado), PoliticaIntervaloMuestra.IntervaloNominal),
            "La primera muestra debe usar el intervalo nominal.");
        uint anterior = baseMs;
        int cruces = 0;
        for (long n = 1; n < muestras; n++)
        {
            uint actual = unchecked((uint)(baseMs + n * 1000L / Hz));
            // Al truncar n * 1000 / 60, los deltas fuente siguen el patrón 16, 17, 17.
            float esperado = n % 3 == 1 ? 0.016f : 0.017f;
            float intervalo = PoliticaIntervaloMuestra.Calcular(actual, 0f, ref estado);
            if (intervalo != esperado)
                throw new InvalidOperationException(F($"{nombre}, muestra {n}: {anterior} → {actual} ms dio {intervalo} s, esperado {esperado} s."));
            if (actual < anterior) cruces++;
            anterior = actual;
        }
        Exigir(cruces == (cruceEsperado ? 1 : 0), $"Número de cruces inesperado en {nombre}: {cruces}.");
        Debug.Log(F($"[H-052] producción {nombre}: {muestras - 1} intervalos exactos de 16/17 ms, cruces={cruces}."));
    }

    private static bool Cerca(float actual, float esperado) => Math.Abs(actual - esperado) <= 0.000001f;

    private static string F(FormattableString texto) => texto.ToString(CultureInfo.InvariantCulture);

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }
}
