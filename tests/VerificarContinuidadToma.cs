using System;

public static class VerificarContinuidadToma
{
    public static void Ejecutar()
    {
        var brazo = new ContinuidadToma();
        var cadera = new ContinuidadToma();
        Exigir(!brazo.TieneSenal(0), "No hay lecturas vigentes antes de la primera entrega.");
        Exigir(!brazo.Recibir(0.125, 100), "Una demora inicial breve no activa el aviso.");
        Exigir(brazo.Huecos[0] == (0d, 0.125), "La demora inicial queda delimitada.");
        Exigir(brazo.TieneSenal(0.374999) && !brazo.TieneSenal(0.375), "Límite exacto de vigencia.");
        cadera.Recibir(0, 100);
        for (int i = 1; i <= 4; i++) cadera.Recibir(i * 0.125, (uint)(100 + i * 125));
        Exigir(brazo.Recibir(0.5, 475) && brazo.Huecos[1] == (0.125, 0.5),
            "La recuperación delimita la pérdida selectiva.");
        Exigir(cadera.Huecos.Count == 0 && cadera.TieneSenal(0.5), "El otro módulo siguió entregando.");
        brazo.Cerrar(0.75);
        cadera.Recibir(0.625, 725);
        cadera.Cerrar(0.75);
        Exigir(brazo.Huecos[2] == (0.5, 0.75) && cadera.Huecos.Count == 0, "Cierra solo la pérdida pendiente.");
        var ausente = new ContinuidadToma();
        ausente.Cerrar(0.75);
        Exigir(ausente.Huecos[0] == (0d, 0.75), "Un módulo que nunca llegó cubre la ventana completa.");

        var lote = new ContinuidadToma();
        lote.Recibir(0.5, uint.MaxValue - 124);
        Exigir(lote.Recibir(0.5, 125) && lote.CortesReceptor[0] == (0.5, 0.5, uint.MaxValue - 124, 125u),
            "Dos tramas del mismo bloque conservan el corte observado por el reloj del receptor, incluido wrap.");
        Exigir(lote.Huecos.Count == 1 && lote.Huecos[0] == (0d, 0.5), "El corte de receptor no inventa tiempos de PC.");
        Exigir(!lote.Recibir(0.51, 120), "El retroceso del reloj no inventa un corte.");

        var agrupado = new ContinuidadToma();
        agrupado.Recibir(0.10, 100);
        agrupado.Recibir(1.35, 700);
        agrupado.Recibir(1.35, 1300);
        agrupado.Recibir(1.35, 1900);
        Exigir(agrupado.Huecos.Count == 2 && agrupado.Huecos[0] == (0d, 0.10) &&
            agrupado.Huecos[1] == (0.10, 1.35) && agrupado.CortesReceptor.Count == 3 &&
            agrupado.CortesReceptor[2] == (1.35, 1.35, 1300u, 1900u),
            "Los intervalos de otro lote no pueden cubrir una entrega ya observada a 0.10 s.");
        agrupado.Recibir(1.36, 80000, epoca: 1);
        Exigir(agrupado.CortesReceptor.Count == 3, "No se resta el reloj del receptor a través de una reapertura.");

        var registro = new RegistroLecturaToma(100, 1000);
        registro.Registrar("previa", 99, 0);
        registro.Registrar("primera", 100, 0);
        registro.Sondear(140);
        registro.OmitirPose("primera", 100, "saturacion");
        registro.Sondear(510);
        registro.Registrar("pendiente", 600, 0);
        registro.OmitirPose("pendiente", 600, "pendiente_al_detener");
        registro.Cerrar(600);
        registro.Registrar("posterior", 601, 0);
        Exigir(registro.Lineas.Count == 2 && registro.Lineas[0].Texto == "primera" &&
            registro.Lineas[1].Texto == "pendiente" && registro.OmitidasPose.Count == 2 &&
            registro.SinLectura.Count == 1 && registro.SinLectura[0] == (140L, 510L),
            "El cierre debe conservar las líneas admitidas, incluso si la cola de pose no las entregó.");
        Exigir(registro.HuboSondeoContinuo(100, 140) && registro.HuboSondeoContinuo(510, 600) &&
            !registro.HuboSondeoContinuo(139, 141) && !registro.HuboSondeoContinuo(300, 400),
            "Una pérdida no se atribuye al módulo si su intervalo coincide con un corte de lectura.");

        var registroConSaturacion = new RegistroLecturaToma(0, 1000);
        registroConSaturacion.Sondear(150);
        registroConSaturacion.Registrar("módulo activo", 150, 1);
        registroConSaturacion.OmitirPose("módulo activo", 150, "saturacion");
        registroConSaturacion.Sondear(300);
        Exigir(!registroConSaturacion.HuboCorteModulo(0, 300, 1, texto => texto == "módulo activo") &&
            registroConSaturacion.HuboCorteModulo(0, 300, 1, texto => texto == "módulo interrumpido"),
            "La saturación de pose no puede ocultar una entrega intermedia ni simular un corte de módulo.");

        const string resultado = "[H-080] PASS continuidad de la toma sin escena";
#if UNITY_EDITOR
        UnityEngine.Debug.Log(resultado);
#else
        Console.WriteLine(resultado);
#endif
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }
}
