using System;

// Una evaluación por revisión, en el orden de los sensores fijados al iniciar la toma.
internal struct ContinuidadToma
{
    internal const float MaxEdadMuestra = 0.25f;

    private int perdidos;
    private string nombrePrimero;
    private bool primeroSinOrientacion;
    private float corte;

    internal bool HayPausa { get; }

    internal ContinuidadToma(double ahoraReal, double ultimoFotograma)
    {
        this = default;
        HayPausa = ahoraReal - ultimoFotograma >= MaxEdadMuestra;
        corte = float.PositiveInfinity;
    }

    internal void RegistrarUltimaMuestraEnPausa(float ultimaMuestra)
    {
        corte = Math.Min(corte, ultimaMuestra);
    }

    // Devuelve si el grabador debe avanzar la lectura aceptada de este sensor.
    internal bool RevisarSensor(string nombre, float ultimaMuestra, bool conSenal, float instante, bool sinOrientacion)
    {
        bool brecha = conSenal && instante - ultimaMuestra >= MaxEdadMuestra;
        if (conSenal && !brecha && !sinOrientacion) return true;

        perdidos++;
        if (ultimaMuestra < corte)
        {
            corte = ultimaMuestra;
            nombrePrimero = nombre;
            primeroSinOrientacion = sinOrientacion && !brecha;
        }
        return false;
    }

    internal (bool Continuar, string Motivo, float Corte) ObtenerDecision()
    {
        if (HayPausa) return (false, "Pausa en la captura", corte);
        if (perdidos == 0) return (true, null, default);

        string razon = primeroSinOrientacion ? "Sin orientación" : "Falta";
        string primero = $"{razon}: {nombrePrimero}";
        return (false, perdidos == 1 ? primero : $"{primero} y {perdidos - 1} más", corte);
    }
}
