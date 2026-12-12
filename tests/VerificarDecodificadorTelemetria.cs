#if UNITY_EDITOR
using System;
using System.Globalization;
using UnityEngine;

public static class VerificarDecodificadorTelemetria
{
    private const string Mac = "AA:B2:C3:D4:E5:F6";
    private const string JsonMac = "\"mac\":\"aa:b2:c3:d4:e5:f6\"";
    private const string JsonImu = "\"ax\":-1.25,\"ay\":0.5,\"az\":1,\"gx\":1e1,\"gy\":-2,\"gz\":3";
    private const string CsvImu = "-1.25,0.5,1,10,-2,3";
    private const string CsvMag = "20,-10,30";

    public static void Ejecutar()
    {
        var cultura = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
            VerificarJson();
            VerificarCsv();
            VerificarRechazos();
        }
        finally { CultureInfo.CurrentCulture = cultura; }
        Debug.Log("[H-032] PASS decodificacion de telemetria sin escena");
    }

    private static void VerificarJson()
    {
        var datos = Leer($"\t[OK]{{ {JsonMac}, \"id\":\"prueba\", \"c\":-2147483648,\"qw\":-0.5,\"qz\":0.25,\"az\":1 }}\r");
        Exigir(!datos.muestraCruda && datos.qw == -0.5f && datos.qz == 0.25f && datos.qx == 0f &&
            datos.az == 1f && datos.id == "prueba" && datos.c == int.MinValue && !datos.orientacionFija.HasValue,
            "El decodificador no debe mapear el cuaternión ni fusionar cuando viene uno.");

        VerificarImu(Leer($"{{{JsonMac},{JsonImu}}}"), (0f, 0f, 0f), 0f);
        VerificarImu(Leer($"{{{JsonMac},{JsonImu},\"qw\":0,\"mx\":20,\"my\":-10,\"mz\":30,\"temp\":25.5}}"),
            (20f, -10f, 30f), 25.5f);
    }

    private static void VerificarCsv()
    {
        var datos = Leer($"{Mac.ToLowerInvariant()},-0.5,0.125,-0.25,0.75");
        Exigir(!datos.muestraCruda &&
            (datos.qw, datos.qx, datos.qy, datos.qz) == (-0.5f, 0.125f, -0.25f, 0.75f),
            "CSV 5: cuaternión en orden w,x,y,z, sin cambios de signos.");

        VerificarImu(Leer($"{{{Mac},{CsvImu}}}"), (0f, 0f, 0f), 0f);
        var mpu = Leer($"{{{Mac},-1.25,0.5,1,1,-2,3,{CsvMag}}}");
        Exigir(mpu.muestraCruda && (mpu.mx, mpu.my, mpu.mz, mpu.temp) == (20f, -10f, 30f, 0f) &&
            (mpu.gx, mpu.gy, mpu.gz) == (Mathf.Rad2Deg, -2f * Mathf.Rad2Deg, 3f * Mathf.Rad2Deg),
            "CSV 10: el giroscopio legado debe convertirse de rad/s a grados/s.");
        VerificarImu(Leer($"{Mac},{CsvImu},{CsvMag},25.5"), (20f, -10f, 30f), 25.5f);
        VerificarImu(Leer($"{{{Mac},0,{CsvImu},{CsvMag}}}", 0), (20f, -10f, 30f), 0f);
        VerificarImu(Leer($"\t[OK]{{{Mac},0,{CsvImu},{CsvMag},25.5}}\r", 0), (20f, -10f, 30f), 25.5f);
        VerificarImu(Leer($"{{{Mac},4294967295,{CsvImu},{CsvMag},25.5}}", uint.MaxValue), (20f, -10f, 30f), 25.5f);
    }

    private static void VerificarRechazos()
    {
        foreach (string trama in new[]
        {
            "", "\t\r", "[OK] iniciado", $"[INFO]{{{Mac},{CsvImu}}}", $"{{{Mac},{CsvImu}}} basura",
            $"{{{Mac},{CsvImu}\0}}", $"{{ZZ:B2:C3:D4:E5:F6,{CsvImu}}}", $"{Mac},1,2,3,4,5",
            $"{Mac},0,0,0,0", $"{Mac},1,NaN,0,0", $"{Mac},1,0,0,Infinity",
            $"{Mac},0,0,1,3.4e38,0,0,0,0,0",
            $"{{{Mac},-1,{CsvImu},{CsvMag},25}}", $"{{{Mac},4294967296,{CsvImu},{CsvMag},25}}",
            $"{{{Mac},1.5,{CsvImu},{CsvMag},25}}", $"{{{Mac},+1,{CsvImu},{CsvMag},25}}",
            $"{{{JsonMac},\"qw\":0}}", $"{{{JsonMac},\"ax\":0}}", $"{{{JsonMac},{JsonImu},\"mx\":20}}",
            $"{{{JsonMac},{JsonImu},\"temp\":1e50}}", $"{{{JsonMac},\"qw\":NaN}}",
            $"{{{JsonMac},\"qw\":\"1\"}}", $"{{{JsonMac},\"qw\":01}}", $"{{{JsonMac},\"qw\":1,}}",
            $"{{{JsonMac},\"qw\":1,\"qw\":0}}", $"{{{JsonMac},\"qw\":1,\"desconocido\":0}}",
            $"{{{JsonMac},\"qw\":1,\"c\":2147483648}}", $"{{\"qw\":1}}"
        })
            Exigir(DecodificadorTelemetria.Decodificar(trama, out _) == null, $"Se aceptó una trama inválida: {trama}");

        try
        {
            Exigir(DecodificadorTelemetria.Decodificar($"{Mac},1,0,0,1e50", out _) == null,
                "Se aceptó un componente fuera del intervalo de float.");
        }
        catch (OverflowException) { } // Según el runtime, float.Parse puede lanzar o devolver infinito.

        try
        {
            DecodificadorTelemetria.Decodificar($"{Mac},1,basura,0,0", out _);
        }
        catch (FormatException) { return; } // Conexion limita la frecuencia de este diagnóstico.
        throw new InvalidOperationException("Falta el error de formato CSV para el diagnóstico de Conexion.");
    }

    private static IMUData Leer(string trama, uint? timestampEsperado = null)
    {
        var datos = DecodificadorTelemetria.Decodificar(trama, out uint? timestamp);
        Exigir(datos != null && datos.mac == Mac && timestamp == timestampEsperado, $"No se decodificó: {trama}");
        return datos;
    }

    private static void VerificarImu(IMUData datos, (float, float, float) mag, float temperatura)
    {
        Exigir(datos.muestraCruda && !datos.orientacionFija.HasValue && datos.qw == 0f &&
            (datos.ax, datos.ay, datos.az) == (-1.25f, 0.5f, 1f) &&
            (datos.gx, datos.gy, datos.gz) == (10f, -2f, 3f) &&
            (datos.mx, datos.my, datos.mz) == mag && datos.temp == temperatura, "Lectura IMU incorrecta.");
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }
}
#endif
