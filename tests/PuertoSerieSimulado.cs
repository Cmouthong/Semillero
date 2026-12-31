using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using UnityEngine;

// Solo se compila en la copia del banco. Nunca abre un puerto del equipo.
public static class PuertoSerieSimulado
{
    public const string Ausente = "COM23";
    public const string Elegible = "COM24";
    public const string Alternativo = "COM25";
    public static volatile bool Ocupado = true;
    public static volatile bool Desconectado;
    public static volatile string FlujoContinuo;
    public static readonly ConcurrentQueue<string> Intentos = new ConcurrentQueue<string>();
    public static readonly ConcurrentQueue<string> Fragmentos = new ConcurrentQueue<string>();
    public static int Abiertos;
    public static volatile bool DemorarSiguienteApertura;
    public static readonly ManualResetEventSlim AperturaIniciada = new ManualResetEventSlim();
    public static readonly ManualResetEventSlim PermitirApertura = new ManualResetEventSlim();
    public static readonly ManualResetEventSlim CierreIniciado = new ManualResetEventSlim();
    public static readonly ManualResetEventSlim PermitirCierre = new ManualResetEventSlim();

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InstalarEnEditor()
    {
        if (Application.productName.StartsWith("MoCapHarnessH009_", StringComparison.Ordinal) &&
            Array.IndexOf(Environment.GetCommandLineArgs(), "-mocapPerfilTest") >= 0)
            Instalar();
    }
#endif

#if UNITY_EDITOR || SINCO_PRUEBA_SERIE
    internal static void Instalar() => Conexion.SustituirPuertoSerieParaPruebas(Enumerar, Abrir);
#endif

    public static string[] Enumerar() => new[] { Alternativo, Elegible };

    public static Func<string> Abrir(string puerto, out Action cerrar)
    {
        Intentos.Enqueue(puerto);
        int recursos = Interlocked.Increment(ref Abiertos);
        cerrar = () => Interlocked.Decrement(ref Abiertos);
        if (recursos != 1) throw new InvalidOperationException("La conexión anterior no se liberó.");
        if (puerto == Ausente) throw new FileNotFoundException("Puerto ausente en el banco.");
        if (puerto == Elegible && Ocupado)
            throw new IOException("Puerto ocupado en el banco.", unchecked((int)0x80070020));

        if (DemorarSiguienteApertura)
        {
            DemorarSiguienteApertura = false;
            cerrar = () =>
            {
                CierreIniciado.Set();
                PermitirCierre.Wait(TimeSpan.FromSeconds(15));
                Interlocked.Decrement(ref Abiertos);
            };
            AperturaIniciada.Set();
            if (!PermitirApertura.Wait(TimeSpan.FromSeconds(15)))
                throw new TimeoutException("El banco no liberó la apertura demorada.");
        }

        var reloj = System.Diagnostics.Stopwatch.StartNew();
        return () =>
        {
            if (Desconectado) throw new IOException("Enlace interrumpido en el banco.");
            if (Fragmentos.TryDequeue(out string fragmento)) return fragmento;
            string flujo = FlujoContinuo;
            if (flujo == null || reloj.ElapsedMilliseconds < 30) return "";
            reloj.Restart();
            return flujo;
        };
    }
}

public static class GuardadoCsvSimulado
{
    public static volatile bool FallarSiguiente;
    public static volatile string Temporal;
    public static readonly ManualResetEventSlim PermitirPublicacion = new ManualResetEventSlim();
    public static string IdVideo;
    public static volatile bool ColisionarDiagnostico;
    public static volatile bool ColisionarCsvBloqueandoContinuidad;
    public static FileStream BloqueoContinuidad;
    public const string CsvRival = "Tiempo(s),Codo_Izq(deg)\n0,10\n";

    public static void AntesDePublicarDiagnostico(string destino)
    {
        if (!ColisionarDiagnostico) return;
        ColisionarDiagnostico = false;
        using (var rival = new StreamWriter(new FileStream(destino, FileMode.CreateNew, FileAccess.Write)))
            rival.Write("Diagnostico de otro proceso");
    }

    public static void AntesDePublicar(string temporal, string ruta, string continuidad)
    {
        if (ColisionarCsvBloqueandoContinuidad)
        {
            ColisionarCsvBloqueandoContinuidad = false;
            File.WriteAllText(ruta, CsvRival);
            BloqueoContinuidad = File.Open(continuidad, FileMode.Open, FileAccess.Read, FileShare.Read);
        }
        if (!FallarSiguiente) return;
        FallarSiguiente = false;
        Temporal = temporal;
        PermitirPublicacion.Wait(TimeSpan.FromSeconds(15));
        throw new IOException("Fallo simulado después de escribir el temporal.");
    }
}
