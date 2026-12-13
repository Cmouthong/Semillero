using System;
using UnityEngine;

// Prueba focal de la política extraída en H-040. No carga escenas ni usa el
// puerto: recibe timestamps uint en ms y llegadas float en segundos.
public static class VerificarPoliticaIntervaloMuestra
{
    public static void Ejecutar()
    {
        VerificarTimestamp();
        VerificarRespaldoPorLlegada();
        VerificarEstadosIndependientes();
        Debug.Log("[H-040] PASS politica de intervalo sin escena");
    }

    private static void VerificarTimestamp()
    {
        var estado = new EstadoIntervaloMuestra();
        Exigir(Cerca(Calcular(ref estado, 500u), PoliticaIntervaloMuestra.IntervaloNominal),
            "La primera muestra con timestamp debe usar el intervalo nominal.");
        Exigir(Cerca(Calcular(ref estado, 516u), 0.016f), "16 ms deben dar 0,016 s.");
        Exigir(Cerca(Calcular(ref estado, 533u), 0.017f), "17 ms deben dar 0,017 s.");
        Exigir(Cerca(Calcular(ref estado, 533u), PoliticaIntervaloMuestra.IntervaloMismoTick),
            "Dos paquetes con el mismo timestamp deben dar 4 ms.");
        Exigir(Cerca(Calcular(ref estado, 534u), PoliticaIntervaloMuestra.IntervaloTimestampMinimo),
            "1 ms se acota al mínimo de 3 ms.");
        Exigir(Cerca(Calcular(ref estado, 536u), PoliticaIntervaloMuestra.IntervaloTimestampMinimo),
            "2 ms se acotan al mínimo de 3 ms.");
        Exigir(Cerca(Calcular(ref estado, 571u), PoliticaIntervaloMuestra.IntervaloTimestampMaximo),
            "35 ms deben dar el máximo de 35 ms.");
        Exigir(Cerca(Calcular(ref estado, 607u), PoliticaIntervaloMuestra.IntervaloTimestampMaximo),
            "36 ms se acotan al máximo de 35 ms.");
        Exigir(Cerca(Calcular(ref estado, 756u), PoliticaIntervaloMuestra.IntervaloTimestampMaximo),
            "149 ms se acotan al máximo de 35 ms.");
        Exigir(Cerca(Calcular(ref estado, 906u), PoliticaIntervaloMuestra.IntervaloTimestampMaximo),
            "150 ms deben dar el máximo de 35 ms.");
        Exigir(Cerca(Calcular(ref estado, 1057u), PoliticaIntervaloMuestra.IntervaloNominal),
            "151 ms deben caer al intervalo nominal.");
        Exigir(Cerca(Calcular(ref estado, 1000u), PoliticaIntervaloMuestra.IntervaloNominal),
            "Un timestamp anterior (desorden o cruce) debe caer al intervalo nominal.");

        var cruce = new EstadoIntervaloMuestra();
        Exigir(Cerca(Calcular(ref cruce, uint.MaxValue), PoliticaIntervaloMuestra.IntervaloNominal),
            "La primera muestra cerca de uint.MaxValue debe usar el nominal.");
        Exigir(Cerca(Calcular(ref cruce, 0u), PoliticaIntervaloMuestra.IntervaloNominal),
            "El cruce de uint debe caer al intervalo nominal.");

        var trasCruce = new EstadoIntervaloMuestra();
        Calcular(ref trasCruce, 0u);
        Exigir(Cerca(Calcular(ref trasCruce, 16u), 0.016f),
            "Después del cruce vuelve a medir deltas pequeños.");
    }

    private static void VerificarRespaldoPorLlegada()
    {
        var estado = new EstadoIntervaloMuestra();
        Exigir(Cerca(CalcularLlegada(ref estado, 0f), PoliticaIntervaloMuestra.IntervaloNominal),
            "La primera llegada sin timestamp debe usar el nominal.");
        for (int i = 1; i < 60; i++) CalcularLlegada(ref estado, i / 60f);
        float alSegundo = CalcularLlegada(ref estado, 1f);
        Exigir(Cerca(alSegundo, 1f / 61f), "La ventana de 1 s debe dividir entre 61 llegadas.");
        Exigir(Cerca(CalcularLlegada(ref estado, 1.5f), alSegundo),
            "Antes de cerrar otra ventana se conserva el intervalo estimado.");
        for (int i = 1; i < 60; i++) CalcularLlegada(ref estado, 1f + i / 60f);
        float alSegundoSiguiente = CalcularLlegada(ref estado, 2f);
        Exigir(Cerca(alSegundoSiguiente, 1f / 61f), "La segunda ventana debe reiniciar el contador.");

        var maximo = new EstadoIntervaloMuestra();
        CalcularLlegada(ref maximo, 0f);
        for (int i = 1; i < 5; i++) CalcularLlegada(ref maximo, i * 0.25f);
        Exigir(Cerca(CalcularLlegada(ref maximo, 1f), PoliticaIntervaloMuestra.IntervaloEstimadoMaximo),
            "Pocas llegadas en 1 s deben acotarse a 100 ms.");

        var minimo = new EstadoIntervaloMuestra();
        CalcularLlegada(ref minimo, 0f);
        for (int i = 1; i < 1000; i++) CalcularLlegada(ref minimo, i / 1000f);
        Exigir(Cerca(CalcularLlegada(ref minimo, 1f), PoliticaIntervaloMuestra.IntervaloEstimadoMinimo),
            "Muchas llegadas en 1 s deben acotarse a 2 ms.");
    }

    private static void VerificarEstadosIndependientes()
    {
        var estado = new EstadoIntervaloMuestra();
        Calcular(ref estado, 100u);
        CalcularLlegada(ref estado, 0.5f);
        Exigir(Cerca(Calcular(ref estado, 116u), 0.016f),
            "La llegada sin timestamp no debe alterar el delta del timestamp.");
        Exigir(Cerca(CalcularLlegada(ref estado, 1.5f), PoliticaIntervaloMuestra.IntervaloEstimadoMaximo),
            "La ventana de llegada continúa desde su propio inicio.");

        var soloLlegada = new EstadoIntervaloMuestra();
        CalcularLlegada(ref soloLlegada, 4f);
        Exigir(Cerca(Calcular(ref soloLlegada, 700u), PoliticaIntervaloMuestra.IntervaloNominal),
            "La primera muestra con timestamp después de solo llegadas usa el nominal.");
        Exigir(Cerca(Calcular(ref soloLlegada, 716u), 0.016f),
            "Después del primer timestamp se mide el delta normal.");
    }

    private static float Calcular(ref EstadoIntervaloMuestra estado, uint timestamp) =>
        PoliticaIntervaloMuestra.Calcular(timestamp, 0f, ref estado);

    private static float CalcularLlegada(ref EstadoIntervaloMuestra estado, float ahora) =>
        PoliticaIntervaloMuestra.Calcular(null, ahora, ref estado);

    private static bool Cerca(float actual, float esperado) => Math.Abs(actual - esperado) <= 0.000001f;

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }
}
