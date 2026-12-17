using System;
using System.IO;
using System.Threading.Tasks;

// Opera con rutas, bytes y valores. La escena conserva la procedencia para el reporte visible.
internal sealed class TrabajoComparacion
{
    public const string NombreEjecutable = "analizador_mocap_dtw.exe";
    public const string NombreScript = "comparar_sesiones.py";

    private static readonly char[] CaracteresInvalidosWindows = "<>:\"/\\|?*".ToCharArray();
    private readonly object publicacion = new object();
    private readonly Action<string> advertir;
    private volatile bool cancelado;
    public bool Cancelado => cancelado;
    public Task<ResultadoComparacion> Tarea { get; }
    public (long bytes, long modificadoUtc)? OrigenEvaluado { get; private set; }

    public TrabajoComparacion(string referencia, string evaluado, byte[] csvPerfil,
        string registros, string temporales, string auxiliares, Action<string> advertir = null,
        byte[] csvEvaluado = null, string definicionRepeticiones = null)
    {
        this.advertir = advertir;
        byte[] copiaCsv = csvPerfil == null ? null : (byte[])csvPerfil.Clone();
        byte[] copiaEvaluado = csvEvaluado == null ? null : (byte[])csvEvaluado.Clone();
        var fin = new TaskCompletionSource<ResultadoComparacion>(TaskCreationOptions.RunContinuationsAsynchronously);
        Tarea = fin.Task;
        _ = Task.Run(() =>
        {
            ResultadoComparacion resultado = null;
            Exception error = null;
            try
            {
                resultado = Ejecutar(referencia, evaluado, copiaCsv, copiaEvaluado, registros, temporales, auxiliares,
                    definicionRepeticiones);
            }
            catch (Exception e) { error = e; }

            // Ejecutar ya terminó la limpieza. La cancelación y la publicación
            // se ordenan aquí, incluso si se canceló al leer o diagnosticar stdout.
            lock (publicacion)
            {
                if (Cancelado)
                    fin.SetResult(new ResultadoComparacion(resultado?.RutaReferencia, resultado?.RutaEvaluado, cancelado: true));
                else if (error != null) fin.SetException(error);
                else fin.SetResult(resultado);
            }
        });
    }

    public void Cancelar()
    {
        // La vista también usa la solicitud para descartar un resultado ya publicado.
        lock (publicacion) cancelado = true;
    }

    private ResultadoComparacion Ejecutar(string referencia, string evaluado, byte[] csvPerfil, byte[] csvEvaluado,
        string registros, string temporales, string auxiliares, string definicionRepeticiones)
    {
        string temporal = null;
        string rutaReferencia = null;
        string rutaEvaluado = null;
        try
        {
            if (Cancelado) return null;
            var invalido = ValidarArchivos();
            if (invalido != null) return invalido;
            if (csvEvaluado == null)
            {
                var archivo = new FileInfo(rutaEvaluado);
                if (archivo.Exists) OrigenEvaluado = (archivo.Length, archivo.LastWriteTimeUtc.Ticks);
            }

            temporal = Path.Combine(temporales, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temporal);
            string errorReferencia = ExtraerCsv(temporal, referencia, csvPerfil, ref rutaReferencia);
            string errorEvaluado = ExtraerCsv(temporal, evaluado, csvEvaluado, ref rutaEvaluado);
            if (errorReferencia != null || errorEvaluado != null)
                return new ResultadoComparacion(rutaReferencia, rutaEvaluado,
                    "Selecciona otro CSV o comprueba el acceso a la carpeta temporal.", errorReferencia, errorEvaluado);

            string exe = Path.Combine(auxiliares, NombreEjecutable);
            string py = Path.Combine(auxiliares, NombreScript);
            string argumentos = $"\"{rutaReferencia}\" \"{rutaEvaluado}\"";
            bool tieneExe = File.Exists(exe);
            bool tienePython = File.Exists(py);
            if (tieneExe)
            {
                var resultado = EjecutarAuxiliar(exe, $"\"{exe}\" {argumentos}", temporal, registros, rutaReferencia, rutaEvaluado,
                    definicionRepeticiones);
                if (resultado != null) return resultado;
            }
            if (tienePython && !Cancelado)
            {
                string python = BuscarPythonEnPath();
                if (python == null) advertir?.Invoke("[COMPARADOR] No se encontró python.exe en PATH.");
                else
                {
                    var resultado = EjecutarAuxiliar(python, $"\"{python}\" \"{py}\" {argumentos}", temporal, registros,
                        rutaReferencia, rutaEvaluado, definicionRepeticiones);
                    if (resultado != null) return resultado;
                }
            }

            if (Cancelado) return new ResultadoComparacion(rutaReferencia, rutaEvaluado);
            invalido = ValidarArchivos();
            if (invalido != null) return invalido;

            if (!tieneExe) advertir?.Invoke($"[COMPARADOR] Ausente o inaccesible: {exe}");
            if (!tienePython) advertir?.Invoke($"[COMPARADOR] Ausente o inaccesible: {py}");
#if SINCO_DISTRIBUCION && !UNITY_EDITOR
            const string error = "No se pudo completar el análisis. Comprueba la instalación de SINCO y vuelve a intentar.";
#else
            const string error = "No se pudo completar el análisis. Comprueba el analizador en «codigos python» " +
                "o que Python y sus dependencias estén disponibles. Luego vuelve a intentar.";
#endif
            return new ResultadoComparacion(rutaReferencia, rutaEvaluado, error);
        }
        catch (Exception e)
        {
            advertir?.Invoke($"[COMPARADOR] {e}");
            return new ResultadoComparacion(rutaReferencia, rutaEvaluado,
                "No se pudo preparar el análisis. Comprueba el acceso a la carpeta temporal y vuelve a intentar.");
        }
        finally
        {
            // PyInstaller onefile extrae aquí. Si se termina el árbol, el padre no puede borrar su extracción.
            try { if (Directory.Exists(temporal)) Directory.Delete(temporal, true); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                advertir?.Invoke($"[COMPARADOR] No se pudo retirar la carpeta temporal {temporal}: {e}");
            }
        }
        ResultadoComparacion ValidarArchivos()
        {
            string errorReferencia = csvPerfil != null
                ? (EsNombreCsvEmbebidoValido(referencia) ? null : "Nombre de CSV del perfil no válido.")
                : RevisarCsv(registros, referencia, out rutaReferencia);
            string errorEvaluado = csvEvaluado != null
                ? (EsNombreCsvEmbebidoValido(evaluado) ? null : "Nombre de CSV de demostración no válido.")
                : RevisarCsv(registros, evaluado, out rutaEvaluado);
            if (errorReferencia == null && errorEvaluado == null) return null;
            return new ResultadoComparacion(rutaReferencia, rutaEvaluado,
                "Revisa las filas marcadas y vuelve a iniciar la comparación.", errorReferencia, errorEvaluado);
        }
    }

    private string ExtraerCsv(string temporal, string nombre, byte[] bytes, ref string ruta)
    {
        if (bytes == null) return null;
        ruta = Path.Combine(temporal, nombre);
        try
        {
            using var archivo = File.Open(ruta, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            archivo.Write(bytes, 0, bytes.Length);
            return null;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            advertir?.Invoke($"[COMPARADOR] No se pudo extraer «{nombre}»: {e}");
            return "No se pudo preparar el CSV.";
        }
    }

    private static bool EsNombreCsvEmbebidoValido(string nombre)
    {
        const string extension = ".csv";
        if (string.IsNullOrEmpty(nombre) || !nombre.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ||
            nombre.IndexOfAny(CaracteresInvalidosWindows) >= 0 ||
            nombre.Substring(0, nombre.Length - extension.Length).Trim(' ', '.').Length == 0)
            return false;
        foreach (char caracter in nombre)
        {
            if (caracter < ' ') return false;
        }

        // Windows reserva los nombres de dispositivo incluso con extensión.
        string raiz = nombre.Substring(0, nombre.IndexOf('.')).TrimEnd(' ').ToUpperInvariant();
        switch (raiz)
        {
            case "CON":
            case "PRN":
            case "AUX":
            case "NUL":
            case "CONIN$":
            case "CONOUT$":
                return false;
        }
        bool puertoReservado = raiz.Length == 4 && "123456789¹²³".IndexOf(raiz[3]) >= 0 &&
            (raiz.StartsWith("COM", StringComparison.Ordinal) || raiz.StartsWith("LPT", StringComparison.Ordinal));
        return !puertoReservado;
    }

    private static string BuscarPythonEnPath()
    {
        var entradas = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator);
        foreach (string entrada in entradas)
        {
            string carpeta = entrada.Trim().Trim('"');
            if (!Path.IsPathRooted(carpeta)) continue;
            string interprete = Path.Combine(carpeta, "python.exe");
            if (File.Exists(interprete)) return interprete;
        }
        return null;
    }

    private string RevisarCsv(string registros, string nombre, out string ruta)
    {
        ruta = null;
        try
        {
            ruta = Path.GetFullPath(Path.Combine(registros, nombre));
            using var archivo = File.Open(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return null;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
            e is ArgumentException || e is NotSupportedException)
        {
            advertir?.Invoke($"[COMPARADOR] CSV «{nombre}»: {e}");
            return e is FileNotFoundException || e is DirectoryNotFoundException
                ? "No se encontró el CSV." : "No se puede abrir el CSV.";
        }
    }

    private ResultadoComparacion EjecutarAuxiliar(string exe, string comando, string temporal, string registros,
        string referencia, string evaluado, string definicionRepeticiones)
    {
        try
        {
            if (!Cancelado)
            {
                uint codigo = ProcesoAnalisisWindows.Ejecutar(exe, comando, temporal, registros, definicionRepeticiones, () => Cancelado,
                    out string salida, out string errores);
                if (!Cancelado)
                    return SalidaAnalizadorDtw.Interpretar(codigo, salida, errores, comando, referencia, evaluado, advertir);
            }
        }
        catch (Exception e)
        {
            advertir?.Invoke($"[COMPARADOR] {comando}: {e}");
        }
        return null;
    }
}
