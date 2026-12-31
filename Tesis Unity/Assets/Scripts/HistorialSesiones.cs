using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

[DataContract]
internal sealed class MediaMovimiento
{
    [DataMember] public string Clave;
    [DataMember] public double Grados;
    [DataMember] public int Ciclos;
}

[DataContract]
internal sealed class FichaSesion
{
    [DataMember] public int Version = 1;
    [DataMember] public string Csv, Fecha, Perfil, Nombre;
    [DataMember] public bool SinCargaExterna;
    [DataMember] public double? Duracion, Similitud;
    [DataMember] public int? Comparadas, Total, Repeticiones;
    [DataMember] public MediaMovimiento[] Medias;
    [DataMember] public long Bytes, ModificadoUtc, Revision;
    public string Aviso;

    internal bool Valida()
    {
        return Version == 1 && !string.IsNullOrEmpty(Csv) && Csv.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
            && Csv.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && !Csv.Contains('\\') && !Csv.Contains('/')
            && Perfil != null && Nombre != null && Fecha == HistorialSesiones.Fecha(Csv)
            && (Duracion == null || (Duracion > 0 && double.IsFinite(Duracion.Value)))
            && (Similitud == null || Similitud is >= 0 and <= 100)
            && ((Total == null && Comparadas == null) || (Total > 0 && Comparadas >= 0 && Comparadas <= Total))
            && !(Repeticiones < 0) && (Medias == null || Medias.All(m => m != null && m.Ciclos > 0 &&
                m.Ciclos <= Repeticiones && m.Grados is >= 0 and <= 180 && !string.IsNullOrEmpty(m.Clave)));
    }
}

// La ficha es la copia independiente de lo que no se puede deducir del CSV.
internal static class HistorialSesiones
{
    [DataContract]
    private sealed class Indice
    {
        [DataMember] public int Version = 1;
        [DataMember] public List<FichaSesion> Sesiones;
    }

    private static readonly object Cola = new object();
    private static Task ultima = Task.CompletedTask;
    private static readonly StringComparer Nombres = Path.DirectorySeparatorChar == '\\'
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    internal static string Fecha(string csv)
    {
        var marca = Regex.Match(csv, @"\d{4}-\d\d-\d\d_\d\d-\d\d-\d\d(?:-\d{3})?");
        return DateTime.TryParseExact(marca.Value, new[] { "yyyy-MM-dd_HH-mm-ss-fff", "yyyy-MM-dd_HH-mm-ss" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha)
            ? fecha.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) : "";
    }

    // El candado solo protege el orden de admisión, nunca la E/S. No se captura el contexto de Unity.
    private static Task<List<FichaSesion>> Encolar(string registros, string ruta, Action<FichaSesion> editar,
        Action<string> advertir, bool nueva = false)
    {
        lock (Cola)
        {
            var siguiente = ultima.ContinueWith(_ => Procesar(registros, ruta, editar, advertir, nueva),
                TaskScheduler.Default);
            ultima = siguiente;
            return siguiente;
        }
    }

    internal static Task Pendiente { get { lock (Cola) return ultima; } }

    internal static Task<List<FichaSesion>> Leer(string registros, Action<string> advertir) =>
        Encolar(registros, null, null, advertir);

    internal static void Registrar(string registros, string ruta, string perfil, string nombre, Action<string> advertir) =>
        Encolar(registros, ruta, f =>
        {
            f.Perfil = perfil;
            f.Nombre = nombre;
        }, advertir, nueva: true).GetAwaiter().GetResult(); // El grabador ya está en su tarea de guardado.

    internal static Task Actualizar(string registros, ResultadoComparacion resultado, string perfilAnalisis,
        Action<string> advertir, (long bytes, long modificadoUtc)? origen = null)
    {
        if (resultado.Cancelado || resultado.Error != null || string.IsNullOrEmpty(resultado.RutaEvaluado))
            return Task.CompletedTask;
        return Encolar(registros, resultado.RutaEvaluado, f =>
        {
            if (f.Aviso != null || (origen.HasValue && origen.Value != (f.Bytes, f.ModificadoUtc))) return;
            f.Similitud = resultado.SimilitudAngular;
            f.Comparadas = resultado.Cobertura?.comparadas;
            f.Total = resultado.Cobertura?.total;
            if (string.IsNullOrEmpty(perfilAnalisis) || perfilAnalisis != f.Perfil) return;
            f.Repeticiones = resultado.Repeticiones?.Completas?.Count;
            f.Medias = resultado.Medias;
        }, advertir);
    }

    private static List<FichaSesion> Procesar(string registros, string ruta, Action<FichaSesion> editar,
        Action<string> advertir, bool nueva)
    {
        var fichas = new Dictionary<string, FichaSesion>(Nombres);
        try
        {
            string objetivo = Path.GetFileName(ruta);
            if (!Directory.Exists(registros) || (ruta != null &&
                (!Nombres.Equals(Path.GetDirectoryName(Path.GetFullPath(ruta)), Path.GetFullPath(registros).TrimEnd(Path.DirectorySeparatorChar))
                 || !objetivo.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) || !File.Exists(ruta))))
                return new List<FichaSesion>();

            string carpeta = Path.Combine(registros, "Historial");
            string indice = Path.Combine(carpeta, "historial_v1.json");
            var anterior = Cargar<Indice>(indice);
            if (anterior?.Version == 1 && anterior.Sesiones != null)
                foreach (var ficha in anterior.Sesiones)
                    if (ficha?.Valida() == true) fichas[ficha.Csv] = ficha;

            var respaldadas = new HashSet<string>(Nombres);
            if (Directory.Exists(carpeta))
                foreach (string archivo in Directory.GetFiles(carpeta, "*.csv.v1.json"))
                {
                    var ficha = Cargar<FichaSesion>(archivo);
                    if (ficha?.Valida() != true || !Nombres.Equals(ficha.Csv + ".v1.json", Path.GetFileName(archivo)))
                        continue;
                    // Una interrupción o un fallo de permisos puede dejar solo una de las copias actualizada.
                    if (fichas.TryGetValue(ficha.Csv, out var previa) && previa.Revision > ficha.Revision) continue;
                    respaldadas.Add(ficha.Csv);
                    fichas[ficha.Csv] = ficha;
                }

            // El recorrido completo se reserva para Historial; al guardar solo se lee la toma nueva.
            var nombres = ruta == null ? Directory.GetFiles(registros).Where(p =>
                p.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)).Select(Path.GetFileName)
                .Union(fichas.Keys, Nombres).ToArray() : new[] { objetivo };
            foreach (string csv in nombres)
            {
                fichas.TryGetValue(csv, out var previa);
                var ficha = !nueva && previa != null ? previa : SinPerfil(csv, previa);
                try
                {
                    var info = new FileInfo(Path.Combine(registros, csv));
                    if (!info.Exists) ficha.Aviso = "CSV ausente";
                    else if (info.Length != ficha.Bytes || info.LastWriteTimeUtc.Ticks != ficha.ModificadoUtc)
                    {
                        // Validar antes de sustituir: una lectura fallida conserva la última ficha con aviso.
                        var datos = LeerCsv(info);
                        ficha = SinPerfil(csv, previa);
                        ficha.SinCargaExterna = datos.sinCarga;
                        ficha.Duracion = datos.duracion;
                        ficha.Bytes = info.Length;
                        ficha.ModificadoUtc = info.LastWriteTimeUtc.Ticks;
                    }
                }
                catch (Exception) { ficha.Aviso = "CSV ilegible"; }
                editar?.Invoke(ficha);
                fichas[csv] = ficha;
                bool cambio = editar != null || ficha != previa;
                if (cambio) ficha.Revision++;
                if (cambio || !respaldadas.Contains(csv))
                    Guardar(Path.Combine(carpeta, csv + ".v1.json"), ficha, advertir);
            }
            var lista = Ordenar(fichas.Values);
            Guardar(indice, new Indice { Sesiones = lista }, advertir);
            return lista;
        }
        catch (Exception ex) { advertir?.Invoke("[Historial] Lectura incompleta: " + ex.Message); }
        return Ordenar(fichas.Values);
    }

    private static FichaSesion SinPerfil(string csv, FichaSesion previa) => new FichaSesion
        { Csv = csv, Fecha = Fecha(csv), Perfil = "", Nombre = "", Revision = previa?.Revision ?? 0 };

    private static List<FichaSesion> Ordenar(IEnumerable<FichaSesion> fichas) =>
        fichas.OrderByDescending(f => f.Fecha, StringComparer.Ordinal).ThenBy(f => f.Csv, Nombres).ToList();

    private static (bool sinCarga, double? duracion) LeerCsv(FileInfo info)
    {
        using var lector = new StreamReader(info.FullName, new UTF8Encoding(false, true));
        var columnas = LeerRegistro(lector);
        if (columnas == null) throw new InvalidDataException();
        var nombres = new HashSet<string>(StringComparer.Ordinal);
        foreach (string nombre in columnas)
        {
            if ((nombre == EsquemaSesion.ColumnaTiempo || nombre == ContratoSesion.MarcaSinCargaExterna ||
                nombre == ContratoSesion.MarcaContinuidad ||
                ContratoSesion.ColumnasAngulos.Contains(nombre)) && !nombres.Add(nombre))
                throw new InvalidDataException();
        }
        int reloj = Array.IndexOf(columnas, EsquemaSesion.ColumnaTiempo);
        // El legado exige al menos una serie completa. La marca de continuidad
        // autoriza celdas vacías explícitas, pero no filas cortas ni números inválidos.
        var candidatas = Enumerable.Range(0, columnas.Length)
            .Where(i => ContratoSesion.ColumnasAngulos.Contains(columnas[i])).ToList();
        bool telemetria = candidatas.Count == 0;
        int marca = Array.IndexOf(columnas, ContratoSesion.MarcaContinuidad);
        int idContinuidad = Array.IndexOf(columnas, ContratoSesion.ColumnaIdContinuidad);
        string id = null;
        if (marca >= 0 && columnas.Distinct(StringComparer.Ordinal).Count() != columnas.Length)
            throw new InvalidDataException();
        if (telemetria || marca >= 0)
        {
            if (reloj < 0) throw new InvalidDataException();
            var euler = Enumerable.Range(0, columnas.Length).Where(i =>
                columnas[i].EndsWith(EsquemaSesion.SufijoSensorEulerX, StringComparison.Ordinal) ||
                columnas[i].EndsWith(EsquemaSesion.SufijoSensorEulerY, StringComparison.Ordinal) ||
                columnas[i].EndsWith(EsquemaSesion.SufijoSensorEulerZ, StringComparison.Ordinal));
            foreach (int i in euler)
            {
                if (!nombres.Add(columnas[i])) throw new InvalidDataException();
                candidatas.Add(i);
            }
        }
        bool relojValido = reloj >= 0;
        int carga = Array.IndexOf(columnas, ContratoSesion.MarcaSinCargaExterna);
        bool sinCarga = carga >= 0;
        bool hayFilas = false;
        double? inicio = null;
        double ultimo = 0;
        string[] campos;
        while ((campos = LeerRegistro(lector)) != null)
        {
            if (campos.Length > columnas.Length) throw new InvalidDataException();
            if (marca >= 0 && (campos.Length != columnas.Length || campos[marca] != "1"))
                throw new InvalidDataException();
            if (marca >= 0)
            {
                if (carga >= 0 && campos[carga] != "1") throw new InvalidDataException();
                if (idContinuidad >= 0)
                {
                    string actual = campos[idContinuidad];
                    if (!ContratoSesion.EsIdContinuidad(actual) || (id != null && id != actual))
                        throw new InvalidDataException();
                    id = actual;
                }
            }
            for (int i = candidatas.Count - 1; i >= 0; i--)
            {
                int columna = candidatas[i];
                if (marca >= 0 && campos[columna].Length == 0) continue;
                if (columna >= campos.Length ||
                    !double.TryParse(campos[columna], NumberStyles.Float, CultureInfo.InvariantCulture, out double valor) ||
                    !double.IsFinite(valor))
                {
                    if (marca >= 0) throw new InvalidDataException();
                    candidatas.RemoveAt(i);
                }
            }
            if (candidatas.Count == 0) throw new InvalidDataException();
            hayFilas = true;
            sinCarga = sinCarga && carga < campos.Length && campos[carga] == "1";
            if (!relojValido) continue;
            if (reloj >= campos.Length ||
                !double.TryParse(campos[reloj], NumberStyles.Float, CultureInfo.InvariantCulture, out double tiempo) ||
                !double.IsFinite(tiempo) || (marca >= 0 && tiempo < 0) || (inicio.HasValue && tiempo < ultimo))
            {
                relojValido = false;
                continue;
            }
            inicio ??= tiempo;
            ultimo = tiempo;
        }
        if (!hayFilas || ((telemetria || marca >= 0) && !relojValido))
            throw new InvalidDataException();
        double intervalo = ultimo - inicio.GetValueOrDefault();
        return (sinCarga, relojValido && intervalo > 0 && double.IsFinite(intervalo) ? intervalo : null);
    }

    // Lee una fila lógica. Las tomas del grabador no tienen comillas; el legado puede
    // incluir comas, comillas escapadas y saltos de línea dentro de un campo citado.
    internal static string[] LeerRegistro(TextReader lector)
    {
        string linea;
        do
        {
            linea = lector.ReadLine();
            if (linea == null) return null;
        } while (string.IsNullOrWhiteSpace(linea));
        if (linea.IndexOf('\0') >= 0) throw new InvalidDataException();
        if (linea.IndexOf('"') < 0) return linea.Split(',');

        var campos = new List<string>();
        var campo = new StringBuilder();
        int i = 0;
        while (true)
        {
            campo.Clear();
            if (i < linea.Length && linea[i] == '"')
            {
                i++;
                while (true)
                {
                    if (i == linea.Length)
                    {
                        linea = lector.ReadLine();
                        if (linea == null || linea.IndexOf('\0') >= 0) throw new InvalidDataException();
                        campo.Append('\n');
                        i = 0;
                        continue;
                    }
                    char c = linea[i++];
                    if (c == '"')
                    {
                        if (i == linea.Length || linea[i] != '"') break;
                        i++;
                    }
                    campo.Append(c);
                }
            }
            else
            {
                while (i < linea.Length && linea[i] != ',')
                {
                    if (linea[i] == '"') throw new InvalidDataException();
                    campo.Append(linea[i++]);
                }
            }
            campos.Add(campo.ToString());
            if (i == linea.Length) return campos.ToArray();
            if (linea[i++] != ',') throw new InvalidDataException();
        }
    }

    private static T Cargar<T>(string ruta) where T : class
    {
        try
        {
            using var archivo = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(archivo);
        }
        catch (Exception) { return null; }
    }

    private static void Guardar<T>(string ruta, T datos, Action<string> advertir)
    {
        string temporal = Path.Combine(Path.GetDirectoryName(ruta), Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta));
            using (var archivo = new FileStream(temporal, FileMode.CreateNew, FileAccess.Write))
                new DataContractJsonSerializer(typeof(T)).WriteObject(archivo, datos);
            for (int intento = 0; ; intento++)
            {
                try
                {
                    if (File.Exists(ruta)) File.Replace(temporal, ruta, null);
                    else File.Move(temporal, ruta);
                    break;
                }
                catch (IOException) when (intento < 2 && File.Exists(temporal))
                {
                    System.Threading.Thread.Sleep(25 * (intento + 1));
                }
            }
        }
        catch (Exception ex)
        {
            advertir?.Invoke("[Historial] No se pudo guardar: " + ex.Message);
            try { File.Delete(temporal); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
