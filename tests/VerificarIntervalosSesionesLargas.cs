using System;
using System.Globalization;
using UnityEngine;

// Ensayo sintético separado de H-040. Caracteriza el intervalo que calcula
// PoliticaIntervaloMuestra con los timestamps uint del receptor en sesiones
// largas. No cambia el protocolo ni la semántica temporal: solo mide el error
// de convertir ms a float antes de restar, frente al delta entero.
public static class VerificarIntervalosSesionesLargas
{
    private const int Hz = 60;
    private const uint PrimerMsSinPrecision = 16777217u; // 2^24 + 1 ms

    private sealed class ResumenSesion
    {
        public string nombre;
        public long muestras;
        public double mediaAbsMs;
        public double maxAbsMs;
        public long deltasDistintos;
        public long deltasCero;
        public long caidasNominal;
        public long primerDeltaDistintoMs;
        public float deltaMin;
        public float deltaMax;
        public float intervaloMedio;
    }

    public static void Ejecutar()
    {
        VerificarPrecisionFloat();
        VerificarRepetidosYSaltos();
        VerificarRespaldoPorLlegada();
        ResumenSesion ocho = Caracterizar("8h", 8L * 3600 * Hz);
        ResumenSesion veinticuatro = Caracterizar("24h", 24L * 3600 * Hz);
        CaracterizarCruceUint();
        Debug.Log(F($"[H-040] resumen 8h: muestras={ocho.muestras} media_abs_ms={ocho.mediaAbsMs:F4} max_abs_ms={ocho.maxAbsMs:F4} deltas_distintos={ocho.deltasDistintos} ceros={ocho.deltasCero} caidas_nominal={ocho.caidasNominal} primer_delta_distinto_ms={ocho.primerDeltaDistintoMs} delta_float=[{ocho.deltaMin:F1},{ocho.deltaMax:F1}] intervalo_medio_ms={ocho.intervaloMedio * 1000:F3}"));
        Debug.Log(F($"[H-040] resumen 24h: muestras={veinticuatro.muestras} media_abs_ms={veinticuatro.mediaAbsMs:F4} max_abs_ms={veinticuatro.maxAbsMs:F4} deltas_distintos={veinticuatro.deltasDistintos} ceros={veinticuatro.deltasCero} caidas_nominal={veinticuatro.caidasNominal} primer_delta_distinto_ms={veinticuatro.primerDeltaDistintoMs} delta_float=[{veinticuatro.deltaMin:F1},{veinticuatro.deltaMax:F1}] intervalo_medio_ms={veinticuatro.intervaloMedio * 1000:F3}"));

        Exigir(ocho.muestras == 8L * 3600 * Hz - 1, "La sesión de 8 h no recorrió todas las muestras.");
        Exigir(veinticuatro.muestras == 24L * 3600 * Hz - 1, "La sesión de 24 h no recorrió todas las muestras.");
        Exigir(ocho.primerDeltaDistintoMs >= PrimerMsSinPrecision &&
            ocho.primerDeltaDistintoMs < PrimerMsSinPrecision + 100 &&
            veinticuatro.primerDeltaDistintoMs == ocho.primerDeltaDistintoMs,
            "La primera pérdida observada debe estar en el entorno de 2^24 + 1 ms.");
        Exigir(veinticuatro.deltasDistintos > 0 && veinticuatro.maxAbsMs > ocho.maxAbsMs,
            "La sesión de 24 h debe mostrar más error de intervalo que la de 8 h.");
        Debug.Log(F($"[H-040] HALLAZGO: el timestamp uint se convierte a float antes de restar; desde {PrimerMsSinPrecision} ms (≈{PrimerMsSinPrecision / 3600000.0:F2} h) no se representa un incremento exacto de 1 ms. A 8 h el error máximo por intervalo es {ocho.maxAbsMs:F3} ms; a 24 h, {veinticuatro.maxAbsMs:F3} ms, y {veinticuatro.deltasDistintos} de {veinticuatro.muestras} deltas difieren del entero. Se registra como propuesta futura; H-040 conserva la semántica temporal."));
        Debug.Log("[H-040] PASS intervalos de sesiones largas");
    }

    private static void VerificarPrecisionFloat()
    {
        Exigir((float)16777216u != (float)16777215u, "2^24 debe ser el último ms entero representable.");
        Exigir((float)16777217u == (float)16777216u, "2^24 + 1 ms debe colapsar al mismo float.");
        float delta = (float)PrimerMsSinPrecision - (float)(PrimerMsSinPrecision - 1u);
        Exigir(delta == 0f, "El primer delta perdido debe valer 0 ms en float.");
        Debug.Log(F($"[H-040] precision float: primer timestamp sin incremento de 1 ms={PrimerMsSinPrecision} (≈{PrimerMsSinPrecision / 3600000.0:F2} h); delta_float={delta:F1} ms"));
    }

    private static void VerificarRepetidosYSaltos()
    {
        var estado = new EstadoIntervaloMuestra();
        PoliticaIntervaloMuestra.Calcular(1000u, 0f, ref estado);
        Exigir(Cerca(PoliticaIntervaloMuestra.Calcular(1000u, 0f, ref estado), PoliticaIntervaloMuestra.IntervaloMismoTick),
            "El timestamp repetido debe dar 4 ms.");
        Exigir(Cerca(PoliticaIntervaloMuestra.Calcular(1150u, 0f, ref estado), PoliticaIntervaloMuestra.IntervaloTimestampMaximo),
            "150 ms debe dar el máximo de 35 ms.");
        Exigir(Cerca(PoliticaIntervaloMuestra.Calcular(1301u, 0f, ref estado), PoliticaIntervaloMuestra.IntervaloNominal),
            "151 ms debe caer al nominal.");
        Exigir(Cerca(PoliticaIntervaloMuestra.Calcular(1301u + 60000u, 0f, ref estado), PoliticaIntervaloMuestra.IntervaloNominal),
            "Un salto de 60 s debe caer al nominal.");
        Debug.Log("[H-040] intervalos repetidos y saltos >150 ms: nominal y topes verificados.");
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

    private static ResumenSesion Caracterizar(string nombre, long muestras)
    {
        var resumen = new ResumenSesion
        {
            nombre = nombre,
            primerDeltaDistintoMs = -1,
            deltaMin = float.PositiveInfinity,
            deltaMax = float.NegativeInfinity
        };
        var estado = new EstadoIntervaloMuestra();
        uint anterior = 0;
        long suma = 0;
        double sumaAbs = 0;
        double maxAbs = 0;
        long anomalos = 0;
        for (long n = 0; n < muestras; n++)
        {
            uint actual = (uint)(n * 1000L / Hz);
            float intervalo = PoliticaIntervaloMuestra.Calcular(actual, 0f, ref estado);
            if (n == 0)
            {
                anterior = actual;
                continue;
            }

            long deltaEntero = (long)actual - anterior;
            float deltaFloat = (float)actual - (float)anterior;
            if (deltaEntero != 16 && deltaEntero != 17) anomalos++;
            if (deltaFloat != (float)deltaEntero)
            {
                resumen.deltasDistintos++;
                if (resumen.primerDeltaDistintoMs < 0) resumen.primerDeltaDistintoMs = actual;
            }
            if (deltaFloat == 0f) resumen.deltasCero++;
            if (intervalo == PoliticaIntervaloMuestra.IntervaloNominal && deltaEntero <= 150) resumen.caidasNominal++;
            if (deltaFloat < resumen.deltaMin) resumen.deltaMin = deltaFloat;
            if (deltaFloat > resumen.deltaMax) resumen.deltaMax = deltaFloat;

            double errorMs = intervalo * 1000.0 - deltaEntero;
            double abs = Math.Abs(errorMs);
            suma += deltaEntero;
            sumaAbs += abs;
            if (abs > maxAbs) maxAbs = abs;
            anterior = actual;
        }
        resumen.muestras = muestras - 1;
        resumen.mediaAbsMs = sumaAbs / resumen.muestras;
        resumen.maxAbsMs = maxAbs;
        resumen.intervaloMedio = (float)(suma / 1000.0 / resumen.muestras);
        Exigir(anomalos == 0, $"La carga de {nombre} debe mantener deltas enteros de 16 o 17 ms.");
        return resumen;
    }

    private static void CaracterizarCruceUint()
    {
        const int muestras = 240;
        var estado = new EstadoIntervaloMuestra();
        uint baseMs = uint.MaxValue - 1000u;
        uint anterior = 0;
        int ceros = 0, negativos = 0, grandes = 0, normales = 0;
        for (int n = 0; n < muestras; n++)
        {
            uint actual = unchecked((uint)(baseMs + n * 1000L / Hz));
            float intervalo = PoliticaIntervaloMuestra.Calcular(actual, 0f, ref estado);
            if (n == 0)
            {
                anterior = actual;
                continue;
            }
            float deltaFloat = (float)actual - (float)anterior;
            if (deltaFloat == 0f) ceros++;
            else if (deltaFloat < 0f) negativos++;
            else if (deltaFloat > PoliticaIntervaloMuestra.MaximoDeltaTimestampMs) grandes++;
            else normales++;
            Exigir(intervalo > 0f && intervalo <= PoliticaIntervaloMuestra.IntervaloEstimadoMaximo,
                "El cruce de uint no debe producir un intervalo fuera de rango.");
            anterior = actual;
        }
        Exigir(negativos > 0, "El cruce de uint debe producir al menos un delta negativo.");
        Debug.Log(F($"[H-040] cruce uint: muestras={muestras - 1} delta_float_cero={ceros} negativos={negativos} mayores_de_150ms={grandes} normales={normales}. Un cero devuelve 4 ms; un negativo, el nominal."));
    }

    private static bool Cerca(float actual, float esperado) => Math.Abs(actual - esperado) <= 0.000001f;

    private static string F(FormattableString texto) => texto.ToString(CultureInfo.InvariantCulture);

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }
}
