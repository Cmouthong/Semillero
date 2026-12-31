using System.Linq;
using System.Collections.Concurrent;
using System.Reflection;
using System.Threading;

// Solo se compila en la copia del banco de perfiles.
public static class DiagnosticoSerieSimulado
{
    public static bool SaturarColaParaDiagnostico(Conexion conexion, string mac)
    {
        long antes = conexion.MarcarDiagnostico().Descartes.lineasPorSaturacion;
        string valida = $"{{{mac},1,0,0,0}}\n";
        PuertoSerieSimulado.Fragmentos.Enqueue(new string('X', 10001) + "\n" + new string('X', 10001));
        PuertoSerieSimulado.Fragmentos.Enqueue(new string('X', 10001) + "\n" + string.Concat(Enumerable.Repeat(valida, 160)) +
            "[STATS] descartados por cola llena=900\n[OK] Esperando telemetria...\n" +
            $"{{{mac},1,2}}\n{{{mac},1e30,0,0,0}}\n{{{mac},error,0,0,0}}\n");
        // El hilo principal espera a que el de serie recorte la cola y luego la drena en Update.
        return SpinWait.SpinUntil(() => conexion.MarcarDiagnostico().Descartes.lineasPorSaturacion > antes, 100);
    }

    public static void ReiniciarRecepcion(Conexion conexion) => conexion.ReiniciarRecepcion();

    public static bool EsperarEnCola(Conexion conexion, string texto)
    {
        var lectura = typeof(Conexion).GetField("lectura", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(conexion);
        var cola = (ConcurrentQueue<(string Texto, long Llegada)>)lectura.GetType().GetField("lineas").GetValue(lectura);
        return SpinWait.SpinUntil(() => cola.Any(linea => linea.Texto == texto), 1000);
    }

    public static long DescartesPorCierre(Conexion conexion) => conexion.MarcarDiagnostico().Descartes.lineasAlCerrar;
    public static long DescartesPorSaturacion(Conexion conexion) => conexion.MarcarDiagnostico().Descartes.lineasPorSaturacion;
}
