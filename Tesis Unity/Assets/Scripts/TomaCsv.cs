using System.Collections.Generic;
using System.Globalization;
using System.IO;

/// <summary>
/// Almacén numérico de una toma y su formato CSV. Sin dependencias de Unity.
/// </summary>
public sealed class TomaCsv
{
    private const int FilasPorBloque = 256;

    private readonly List<float[]> bloques = new List<float[]>();
    private readonly int ancho;
    private readonly string cabecera;
    private readonly bool sinCarga;

    public int Filas { get; private set; }
    public string Cabecera => cabecera;
    public bool SinCargaExterna => sinCarga;

    public TomaCsv(int valores, string cabecera, bool sinCarga)
    {
        ancho = 2 + valores; // Instante absoluto para el recorte, tiempo relativo para el CSV.
        this.cabecera = cabecera;
        this.sinCarga = sinCarga;
    }

    public float[] AgregarFila(out int offset)
    {
        int bloque = Filas / FilasPorBloque;
        if (bloque == bloques.Count) bloques.Add(new float[FilasPorBloque * ancho]);
        offset = (Filas % FilasPorBloque) * ancho;
        Filas++;
        return bloques[bloque];
    }

    public void Recortar(float corte)
    {
        while (Filas > 0)
        {
            int ultima = Filas - 1;
            if (bloques[ultima / FilasPorBloque][(ultima % FilasPorBloque) * ancho] <= corte) break;
            Filas--;
        }
    }

    public void Escribir(TextWriter salida)
    {
        salida.WriteLine(cabecera);
        for (int i = 0; i < Filas; i++)
        {
            float[] bloque = bloques[i / FilasPorBloque];
            int offset = (i % FilasPorBloque) * ancho;
            salida.Write(bloque[offset + 1].ToString("F3", CultureInfo.InvariantCulture));
            for (int j = 2; j < ancho; j++)
            {
                salida.Write(',');
                salida.Write(bloque[offset + j].ToString("F2", CultureInfo.InvariantCulture));
            }
            if (sinCarga) salida.Write(",1");
            salida.WriteLine();
        }
    }
}
