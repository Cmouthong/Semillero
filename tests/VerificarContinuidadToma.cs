using System;

public static class VerificarContinuidadToma
{
    public static void Ejecutar()
    {
        VerificarPausa();
        VerificarBrecha();
        VerificarPerdidaDeOrientacion();
        VerificarPerdidaSelectiva();
        VerificarPerdidaSimultanea();
        VerificarEmpate();
        const string resultado = "[H-037] PASS continuidad de la toma sin escena";
#if UNITY_EDITOR
        UnityEngine.Debug.Log(resultado);
#else
        Console.WriteLine(resultado);
#endif
    }

#if !UNITY_EDITOR
    public static void Main() => Ejecutar();
#endif

    private static void VerificarPausa()
    {
        double antesDelLimite = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(0.25) - 1);
        var continua = new ContinuidadToma(antesDelLimite, 0.0);
        Exigir(!continua.HayPausa, "El double inmediatamente anterior a 250 ms no es pausa.");
        ExigirContinua(continua);

        var pausa = new ContinuidadToma(1048576.25, 1048576.0);
        Exigir(pausa.HayPausa, "Una pausa de 250 ms exactos interrumpe la toma.");
        pausa.RegistrarUltimaMuestraEnPausa(12.5f);
        pausa.RegistrarUltimaMuestraEnPausa(12.25f);
        pausa.RegistrarUltimaMuestraEnPausa(12.375f);
        ExigirCorte(pausa, "Pausa en la captura", 12.25f);
    }

    private static void VerificarBrecha()
    {
        float antesDelLimite = BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(0.25f) - 1);
        var continua = new ContinuidadToma(0.125, 0.0);
        Exigir(continua.RevisarSensor("Pecho", 0f, true, antesDelLimite, false),
            "El float inmediatamente anterior a 250 ms permite avanzar la lectura.");
        ExigirContinua(continua);

        var corta = new ContinuidadToma(0.125, 0.0);
        Exigir(!corta.RevisarSensor("Pecho", 2f, true, 2.25f, false),
            "Una lectura vigente tras una brecha de 250 ms no puede avanzar.");
        ExigirCorte(corta, "Falta: Pecho", 2f);

        var sinOrientacion = new ContinuidadToma(0.125, 0.0);
        Exigir(!sinOrientacion.RevisarSensor("Pecho", 2f, true, 2.25f, true),
            "Una lectura sin orientación tras una brecha tampoco puede avanzar.");
        ExigirCorte(sinOrientacion, "Falta: Pecho", 2f);
    }

    private static void VerificarPerdidaDeOrientacion()
    {
        var revision = new ContinuidadToma(1.125, 1.0);
        Exigir(!revision.RevisarSensor("Cadera", 2f, true, 2.125f, true),
            "Sin orientación no se acepta una lectura vigente.");
        ExigirCorte(revision, "Sin orientación: Cadera", 2f);
    }

    private static void VerificarPerdidaSelectiva()
    {
        var revision = new ContinuidadToma(1.125, 1.0);
        Exigir(revision.RevisarSensor("Cadera", 2f, true, 2.125f, false),
            "Un sensor válido previo a la pérdida avanza su lectura.");
        Exigir(!revision.RevisarSensor("Pecho", 2.125f, false, 2.125f, false),
            "Un sensor sin lectura vigente no avanza.");
        Exigir(revision.RevisarSensor("Muslo Izquierdo", 2.125f, true, 2.25f, false),
            "Un sensor válido posterior a la pérdida también avanza su lectura.");
        ExigirCorte(revision, "Falta: Pecho", 2.125f);
    }

    private static void VerificarPerdidaSimultanea()
    {
        var revision = new ContinuidadToma(1.125, 1.0);
        Exigir(!revision.RevisarSensor("Pecho", 2.125f, false, 2.125f, false), "Pecho sin lectura.");
        Exigir(!revision.RevisarSensor("Cadera", 2f, true, 2.125f, true), "Cadera sin orientación.");
        Exigir(!revision.RevisarSensor("Brazo Derecho", 2.25f, true, 2.5f, false), "Brazo con brecha.");
        ExigirCorte(revision, "Sin orientación: Cadera y 2 más", 2f);
    }

    private static void VerificarEmpate()
    {
        var revision = new ContinuidadToma(1.125, 1.0);
        Exigir(!revision.RevisarSensor("Pecho", 2f, false, 2f, false), "Pecho sin lectura.");
        Exigir(!revision.RevisarSensor("Cadera", 2f, true, 2.125f, true), "Cadera sin orientación.");
        ExigirCorte(revision, "Falta: Pecho y 1 más", 2f);
    }

    private static void ExigirContinua(ContinuidadToma revision)
    {
        var (continuar, motivo, _) = revision.ObtenerDecision();
        Exigir(continuar && motivo == null, "Se esperaba continuar sin motivo de interrupción.");
    }

    private static void ExigirCorte(ContinuidadToma revision, string motivoEsperado, float corteEsperado)
    {
        var (continuar, motivo, corte) = revision.ObtenerDecision();
        Exigir(!continuar && motivo == motivoEsperado && corte == corteEsperado,
            $"Corte esperado: «{motivoEsperado}» en {corteEsperado}; actual: «{motivo}» en {corte} (continuar: {continuar}).");
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }
}
