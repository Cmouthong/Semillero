using System;
using UnityEngine;

// Prueba focal de H-041 sin escena ni puerto: fija la regla textual del estado
// del segmento y el formato del detalle técnico. El plegado y el foco se
// comprueban en el banco de Captura con la UI real.
public static class VerificarPresentacionSensores
{
    public static void Ejecutar()
    {
        VerificarTituloYEstado();
        VerificarCuaterniones();
        VerificarTemperatura();
        Debug.Log("[H-041] PASS estado y detalle sin escena");
    }

    private static void VerificarTituloYEstado()
    {
        Exigir(EstadoSegmentoMoCap.Titulo(4, "Cadera") == "#4 · Cadera",
            "El título compacto debe empezar por #N · Nombre.");
        Exigir(EstadoSegmentoMoCap.Titulo(0, "Cadera") == "Cadera",
            "Un sensor sin número no debe mostrar un # vacío.");
        Exigir(EstadoSegmentoMoCap.Titulo(2, null) == "#2 · Desconocido",
            "Un nombre ausente debe conservar el número y un texto legible.");
        Exigir(!EstadoSegmentoMoCap.Titulo(4, "Cadera").Contains(":"),
            "El título compacto no debe incluir la MAC.");

        Exigir(EstadoSegmentoMoCap.DescribirEstado(true, false) == EstadoSegmentoMoCap.EnLinea,
            "Una lectura fresca debe describirse como En línea.");
        Exigir(EstadoSegmentoMoCap.DescribirEstado(false, true) == EstadoSegmentoMoCap.SinSenal,
            "Una MAC vista con lectura vencida debe describirse como Sin señal.");
        Exigir(EstadoSegmentoMoCap.DescribirEstado(false, false) == EstadoSegmentoMoCap.FueraDeLinea,
            "Una MAC sin tramas en la sesión debe describirse como Fuera de línea.");

        string[] estados =
        {
            EstadoSegmentoMoCap.EnLinea, EstadoSegmentoMoCap.SinSenal, EstadoSegmentoMoCap.FueraDeLinea
        };
        foreach (string estado in estados)
        {
            Exigir(!string.IsNullOrWhiteSpace(estado) && estado.Trim() == estado,
                "Cada estado debe ser un texto propio, no un color ni un punto.");
            Exigir(Array.FindAll(estados, otro => otro == estado).Length == 1,
                "Los tres estados deben ser distinguibles por su texto.");
        }
    }

    private static void VerificarCuaterniones()
    {
        string texto = EstadoSegmentoMoCap.DescribirCuaterniones(0.94f, -0.12f, 1.04f, 0.5f);
        string esperado = $"QW {0.94f:F1}  QX {-0.12f:F1}\nQY {1.04f:F1}  QZ {0.5f:F1}";
        Exigir(texto == esperado,
            $"El detalle debe conservar los cuaterniones con un decimal: {texto}");
    }

    private static void VerificarTemperatura()
    {
        string sinDelta = EstadoSegmentoMoCap.DescribirTemperatura(28f, 25f, out bool bajo);
        Exigir(!bajo && sinDelta == $"Temperatura {28f:F1} °C" && !sinDelta.Contains("#FF8A78"),
            "Un Δ menor de 4 °C no debe marcar alerta ni color.");

        string delta = EstadoSegmentoMoCap.DescribirTemperatura(30f, 25f, out bool alto);
        string deltaEsperado = $"(Δ{5f:+0.0;-0.0} °C)";
        Exigir(alto && delta.Contains($"Temperatura {30f:F1} °C") && delta.Contains(deltaEsperado) &&
            delta.Contains(EstadoSegmentoMoCap.ColorAlertaHtml),
            $"Un Δ de 5 °C debe ser coral y textual: {delta}");

        EstadoSegmentoMoCap.DescribirTemperatura(21f, 25f, out bool negativo);
        Exigir(negativo, "El umbral debe ser simétrico: -4 °C también alerta.");
        EstadoSegmentoMoCap.DescribirTemperatura(21.1f, 25f, out bool casi);
        Exigir(!casi, "Un Δ de 3,9 °C no debe alertar.");

        string sinDatos = EstadoSegmentoMoCap.DescribirTemperatura(0f, 25f, out bool vacio);
        Exigir(!vacio && sinDatos == "Temperatura N/A",
            "Sin lectura la temperatura debe ser N/A, sin delta.");
        EstadoSegmentoMoCap.DescribirTemperatura(30f, null, out bool sinReferencia);
        Exigir(!sinReferencia, "Sin referencia térmica no se inventa un delta.");
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }
}
