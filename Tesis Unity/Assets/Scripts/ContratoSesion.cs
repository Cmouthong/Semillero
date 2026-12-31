using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// Contrato de sesión y análisis, versión 1. Sin dependencias de Unity.
/// </summary>
public static class ContratoSesion
{
    public const int Version = 1;
    public const int VersionDiagnostico = 1;
    public const string MarcaSinCargaExterna = "SinCargaExterna";
    public const string MarcaContinuidad = "ContinuidadV1";
    public const string ColumnaIdContinuidad = "IdContinuidad";

    internal static bool EsIdContinuidad(string valor) =>
        Guid.TryParseExact(valor, "N", out var id) && id.ToString("N") == valor;

    // Orden exacto de COLUMNAS_SESION en calcular_dtw.py.
    public static readonly IReadOnlyList<string> ColumnasSesion = Array.AsReadOnly(new[]
    {
        "Tiempo(s)",
        "Cadera(deg)",
        "Cadera_Izq(deg)",
        "Cadera_Der(deg)",
        "Rodilla_Izq(deg)",
        "Tobillo_Izq(deg)",
        "Rodilla_Der(deg)",
        "Tobillo_Der(deg)",
        "Hombro_Izq(deg)",
        "Codo_Izq(deg)",
        "Hombro_Der(deg)",
        "Codo_Der(deg)"
    });

    public static readonly IReadOnlyList<string> ColumnasAngulos = Array.AsReadOnly(new[]
    {
        "Cadera(deg)",
        "Cadera_Izq(deg)",
        "Cadera_Der(deg)",
        "Rodilla_Izq(deg)",
        "Tobillo_Izq(deg)",
        "Rodilla_Der(deg)",
        "Tobillo_Der(deg)",
        "Hombro_Izq(deg)",
        "Codo_Izq(deg)",
        "Hombro_Der(deg)",
        "Codo_Der(deg)"
    });

    public static readonly IReadOnlyList<string> CamposJsonAnalizador = Array.AsReadOnly(new[]
    {
        "similitud",
        "nombre_sesion",
        "carpeta_graficos",
        "importancias"
    });
}

/// <summary>
/// Huesos que participan en la planificación de columnas angulares.
/// </summary>
public enum HuesoEsquema
{
    Pelvis,
    Espalda,
    MusloIzquierdo,
    PiernaIzquierda,
    PieIzquierdo,
    DedosIzquierdos,
    MusloDerecho,
    PiernaDerecha,
    PieDerecho,
    DedosDerechos,
    BrazoIzquierdo,
    AntebrazoIzquierdo,
    ManoIzquierda,
    BrazoDerecho,
    AntebrazoDerecho,
    ManoDerecha
}

/// <summary>
/// Identifica una columna angular en el orden de ContratoSesion.ColumnasAngulos.
/// </summary>
public enum ColumnaAngular
{
    CaderaPromedio,
    CaderaIzquierda,
    CaderaDerecha,
    RodillaIzquierda,
    TobilloIzquierda,
    RodillaDerecha,
    TobilloDerecha,
    HombroIzquierda,
    CodoIzquierda,
    HombroDerecha,
    CodoDerecha
}

public readonly struct ColumnaAngularPlan
{
    public ColumnaAngular Columna { get; }
    public string Nombre { get; }
    internal int HuesosRequeridos { get; }

    internal ColumnaAngularPlan(ColumnaAngular columna, string nombre, int huesosRequeridos)
    {
        Columna = columna;
        Nombre = nombre;
        HuesosRequeridos = huesosRequeridos;
    }
}

/// <summary>
/// Reglas puras del plan de columnas angulares de una toma.
/// </summary>
public static class EsquemaAngulos
{
    public static IReadOnlyList<ColumnaAngularPlan> Planificar(
        ICollection<HuesoEsquema> conSenal,
        ICollection<HuesoEsquema> existentes) =>
        Planificar((conSenal, existentes),
            (huesos, hueso) => huesos.conSenal?.Contains(hueso) == true,
            (huesos, hueso) => huesos.existentes?.Contains(hueso) == true);

    public static IReadOnlyList<ColumnaAngularPlan> Planificar<T>(
        T contexto, Func<T, HuesoEsquema, bool> tieneSenal, Func<T, HuesoEsquema, bool> existe)
    {
        var plan = new List<ColumnaAngularPlan>();
        Evaluar(contexto, tieneSenal, existe, plan);
        return plan;
    }

    public static int Contar<T>(
        T contexto, Func<T, HuesoEsquema, bool> tieneSenal, Func<T, HuesoEsquema, bool> existe) =>
        Evaluar(contexto, tieneSenal, existe, null);

    private static int Evaluar<T>(T contexto, Func<T, HuesoEsquema, bool> tieneSenal,
        Func<T, HuesoEsquema, bool> existe, List<ColumnaAngularPlan> plan)
    {
        int cantidad = 0;
        bool? espaldaExiste = null;

        bool HaySenal(HuesoEsquema a, HuesoEsquema b) => tieneSenal(contexto, a) && tieneSenal(contexto, b);
        bool Existe(HuesoEsquema hueso) => existe(contexto, hueso);
        bool ExisteEspalda()
        {
            if (!espaldaExiste.HasValue) espaldaExiste = Existe(HuesoEsquema.Espalda);
            return espaldaExiste.Value;
        }

        void Agregar(ColumnaAngular columna, HuesoEsquema a, HuesoEsquema b, int adicionales = 0)
        {
            cantidad++;
            plan?.Add(new ColumnaAngularPlan(columna, ContratoSesion.ColumnasAngulos[(int)columna],
                (1 << (int)a) | (1 << (int)b) | adicionales));
        }

        bool caderaIzq = HaySenal(HuesoEsquema.Pelvis, HuesoEsquema.MusloIzquierdo) &&
            ExisteEspalda() && Existe(HuesoEsquema.PiernaIzquierda);
        bool caderaDer = HaySenal(HuesoEsquema.Pelvis, HuesoEsquema.MusloDerecho) &&
            ExisteEspalda() && Existe(HuesoEsquema.PiernaDerecha);
        if (caderaIzq && caderaDer)
            Agregar(ColumnaAngular.CaderaPromedio, HuesoEsquema.Pelvis, HuesoEsquema.MusloIzquierdo,
                1 << (int)HuesoEsquema.MusloDerecho);
        else if (caderaIzq) Agregar(ColumnaAngular.CaderaIzquierda, HuesoEsquema.Pelvis, HuesoEsquema.MusloIzquierdo);
        else if (caderaDer) Agregar(ColumnaAngular.CaderaDerecha, HuesoEsquema.Pelvis, HuesoEsquema.MusloDerecho);

        AgregarPierna(HuesoEsquema.MusloIzquierdo, HuesoEsquema.PiernaIzquierda,
            HuesoEsquema.PieIzquierdo, ColumnaAngular.RodillaIzquierda, ColumnaAngular.TobilloIzquierda);
        AgregarPierna(HuesoEsquema.MusloDerecho, HuesoEsquema.PiernaDerecha,
            HuesoEsquema.PieDerecho, ColumnaAngular.RodillaDerecha, ColumnaAngular.TobilloDerecha);
        AgregarBrazo(HuesoEsquema.BrazoIzquierdo, HuesoEsquema.AntebrazoIzquierdo,
            HuesoEsquema.ManoIzquierda, ColumnaAngular.HombroIzquierda, ColumnaAngular.CodoIzquierda);
        AgregarBrazo(HuesoEsquema.BrazoDerecho, HuesoEsquema.AntebrazoDerecho,
            HuesoEsquema.ManoDerecha, ColumnaAngular.HombroDerecha, ColumnaAngular.CodoDerecha);

        return cantidad;

        void AgregarPierna(HuesoEsquema muslo, HuesoEsquema pierna, HuesoEsquema pie,
            ColumnaAngular rodilla, ColumnaAngular tobillo)
        {
            if (HaySenal(muslo, pierna) && Existe(pie))
                Agregar(rodilla, muslo, pierna);
            if (HaySenal(pierna, pie))
                Agregar(tobillo, pierna, pie);
        }

        void AgregarBrazo(HuesoEsquema brazo, HuesoEsquema antebrazo, HuesoEsquema mano,
            ColumnaAngular hombro, ColumnaAngular codo)
        {
            // El vector torso de esta métrica va de Hips a Spine y lo orienta la pelvis.
            if (HaySenal(HuesoEsquema.Pelvis, brazo) && ExisteEspalda() && Existe(antebrazo))
                Agregar(hombro, HuesoEsquema.Pelvis, brazo);
            if (HaySenal(brazo, antebrazo) && Existe(mano))
                Agregar(codo, brazo, antebrazo);
        }
    }
}

/// <summary>
/// Cabecera CSV del escritor. Orden: tiempo, ángulos, un bloque Euler por sensor y la marca de sesión.
/// </summary>
public static class EsquemaSesion
{
    public const string ColumnaTiempo = "Tiempo(s)";
    public const string SufijoSensorEulerX = "_EulerX(deg)";
    public const string SufijoSensorEulerY = "_EulerY(deg)";
    public const string SufijoSensorEulerZ = "_EulerZ(deg)";

    public static string SanitizarNombreSensor(string nombre) =>
        (nombre ?? string.Empty).Trim().Replace(" ", "_").Replace(",", "");

    public static string Cabecera(
        IReadOnlyList<string> columnasAngulos,
        IReadOnlyList<string> nombresSensores,
        bool sinCargaExterna)
    {
        var cabecera = new StringBuilder(ColumnaTiempo);
        if (columnasAngulos != null)
        {
            foreach (string columna in columnasAngulos)
                cabecera.Append(',').Append(columna);
        }
        if (nombresSensores != null)
        {
            foreach (string nombre in nombresSensores)
            {
                string sensor = SanitizarNombreSensor(nombre);
                cabecera.Append(',').Append(sensor).Append(SufijoSensorEulerX)
                    .Append(',').Append(sensor).Append(SufijoSensorEulerY)
                    .Append(',').Append(sensor).Append(SufijoSensorEulerZ);
            }
        }
        if (sinCargaExterna)
            cabecera.Append(',').Append(ContratoSesion.MarcaSinCargaExterna);
        return cabecera.ToString();
    }
}
