using System;
using UnityEngine;

// Prueba focal de la política extraída en H-040. No carga escenas ni usa el
// puerto: recibe timestamps uint en ms y llegadas float en segundos.
public static class VerificarPoliticaIntervaloMuestra
{
    public static void Ejecutar()
    {
        VerificarTimestamp();
        VerificarCruceYDesorden();
        VerificarReanclaje();
        VerificarRespaldoPorLlegada();
        VerificarEstadosIndependientes();
        Debug.Log("[H-040] PASS politica de intervalo sin escena");
    }

    private static void VerificarTimestamp()
    {
        foreach (uint inicio in new[] { 500u, 8u * 3600000u, 24u * 3600000u, uint.MaxValue - 1000u })
        {
            var estado = new EstadoIntervaloMuestra();
            VerificarMuestra(ref estado, inicio, PoliticaIntervaloMuestra.IntervaloNominal, "Primera muestra");
            uint actual = inicio;
            foreach (var (delta, esperado) in new[]
            {
                (16u, 0.016f), (17u, 0.017f), (0u, 0.004f), (1u, 0.003f), (2u, 0.003f),
                (34u, 0.034f), (35u, 0.035f), (36u, 0.035f), (149u, 0.035f), (150u, 0.035f),
                (151u, PoliticaIntervaloMuestra.IntervaloNominal), (16u, 0.016f)
            })
            {
                actual += delta;
                VerificarMuestra(ref estado, actual, esperado, $"Avance de {delta} ms desde la base {inicio}");
            }
        }
    }

    private static void VerificarCruceYDesorden()
    {
        var cruce = new EstadoIntervaloMuestra();
        Calcular(ref cruce, uint.MaxValue - 16u);
        VerificarMuestra(ref cruce, uint.MaxValue, 0.016f, "Último avance antes del cruce");
        VerificarMuestra(ref cruce, 0u, 0.003f, "Cruce de 1 ms");
        VerificarMuestra(ref cruce, uint.MaxValue - 149u, PoliticaIntervaloMuestra.IntervaloNominal,
            "Paquete anterior al cruce atrasado 150 ms");
        VerificarMuestra(ref cruce, 17u, 0.017f, "Avance desde cero sin reanclar al paquete atrasado");
        VerificarMuestra(ref cruce, 16u, PoliticaIntervaloMuestra.IntervaloNominal, "Retroceso de 1 ms tras el cruce");
        VerificarMuestra(ref cruce, 17u, 0.004f, "Mismo tick tras descartar un paquete atrasado");
        VerificarMuestra(ref cruce, 33u, 0.016f, "Avance normal tras el desorden");

        var antesCruce = new EstadoIntervaloMuestra();
        Calcular(ref antesCruce, uint.MaxValue - 10u);
        VerificarMuestra(ref antesCruce, uint.MaxValue - 12u, PoliticaIntervaloMuestra.IntervaloNominal,
            "Paquete atrasado antes del cruce");
        VerificarMuestra(ref antesCruce, 5u, 0.016f, "Cruce de 16 ms desde la referencia conservada");
    }

    private static void VerificarReanclaje()
    {
        var estado = new EstadoIntervaloMuestra();
        Calcular(ref estado, 1000u);
        VerificarMuestra(ref estado, 849u, PoliticaIntervaloMuestra.IntervaloNominal, "Retroceso de 151 ms");
        VerificarMuestra(ref estado, 866u, 0.017f, "Avance desde el retroceso fuera de ventana");
        VerificarMuestra(ref estado, 60866u, PoliticaIntervaloMuestra.IntervaloNominal, "Hueco de 60 s");
        VerificarMuestra(ref estado, 60882u, 0.016f, "Avance tras el hueco");
        VerificarMuestra(ref estado, 0u, PoliticaIntervaloMuestra.IntervaloNominal, "Reinicio evidente");
        VerificarMuestra(ref estado, 17u, 0.017f, "Avance desde el primer tick del contador reiniciado");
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
        var segundoSensor = new EstadoIntervaloMuestra();
        Calcular(ref estado, 100u);
        CalcularLlegada(ref estado, 0f);
        VerificarMuestra(ref segundoSensor, 700u, PoliticaIntervaloMuestra.IntervaloNominal,
            "La primera muestra de otro sensor tiene su propia referencia");
        for (int i = 1; i < 60; i++) CalcularLlegada(ref estado, i / 60f);
        Exigir(Cerca(PoliticaIntervaloMuestra.Calcular(116u, 1f, ref estado), 0.016f),
            "Las llegadas sin timestamp no deben alterar el delta del timestamp.");
        VerificarMuestra(ref segundoSensor, 717u, 0.017f, "El primer sensor no altera la referencia del segundo");
        Exigir(Cerca(CalcularLlegada(ref estado, 1f), 1f / 61f),
            "Los paquetes con timestamp no cuentan ni cierran la ventana de llegada.");
        Exigir(Cerca(CalcularLlegada(ref segundoSensor, 1f), PoliticaIntervaloMuestra.IntervaloNominal),
            "La ventana de llegada pertenece a un solo sensor.");

        var soloLlegada = new EstadoIntervaloMuestra();
        CalcularLlegada(ref soloLlegada, 4f);
        Exigir(Cerca(Calcular(ref soloLlegada, 700u), PoliticaIntervaloMuestra.IntervaloNominal),
            "La primera muestra con timestamp después de solo llegadas usa el nominal.");
        Exigir(Cerca(Calcular(ref soloLlegada, 716u), 0.016f),
            "Después del primer timestamp se mide el delta normal.");
    }

    private static void VerificarMuestra(ref EstadoIntervaloMuestra estado, uint timestamp, float esperado, string caso)
    {
        float intervalo = Calcular(ref estado, timestamp);
        Exigir(Cerca(intervalo, esperado), $"{caso} (tick {timestamp}): esperado {esperado} s, obtenido {intervalo} s.");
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
