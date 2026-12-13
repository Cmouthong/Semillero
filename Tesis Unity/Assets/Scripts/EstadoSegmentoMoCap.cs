using UnityEngine;

// Regla textual del segmento y formato del detalle técnico. Sin escena ni estado:
// Mostrar_dato decide la frescura con Conexion y esta clase solo la presenta.
public static class EstadoSegmentoMoCap
{
    public const string EnLinea = "En línea";
    public const string SinSenal = "Sin señal";
    public const string FueraDeLinea = "Fuera de línea";
    public const float UmbralTemperatura = 4f;
    public const string ColorAlertaHtml = "#FF8A78";

    public static string Titulo(int numeroSensor, string nombre)
    {
        string etiqueta = string.IsNullOrEmpty(nombre) ? "Desconocido" : nombre;
        return numeroSensor > 0 ? $"#{numeroSensor} · {etiqueta}" : etiqueta;
    }

    // En línea: lectura fresca. Sin señal: la MAC ya llegó y su lectura venció.
    // Fuera de línea: esta sesión todavía no recibió la MAC.
    public static string DescribirEstado(bool enLinea, bool visto) =>
        enLinea ? EnLinea : visto ? SinSenal : FueraDeLinea;

    public static string DescribirCuaterniones(float qw, float qx, float qy, float qz) =>
        $"QW {qw:F1}  QX {qx:F1}\nQY {qy:F1}  QZ {qz:F1}";

    public static string DescribirTemperatura(float temperatura, float? referencia, out bool alerta)
    {
        alerta = false;
        if (temperatura <= 0f) return "Temperatura N/A";
        string texto = $"Temperatura {temperatura:F1} °C";
        if (!referencia.HasValue) return texto;
        float delta = temperatura - referencia.Value;
        if (Mathf.Abs(delta) < UmbralTemperatura) return texto;
        alerta = true;
        return texto + $" <color={ColorAlertaHtml}>(Δ{delta:+0.0;-0.0} °C)</color>";
    }
}
