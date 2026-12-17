using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

internal static class ProcesoAnalisisWindows
{
    private const uint Infinito = 0xFFFFFFFF;
    private const uint LimiteCerrarJob = 0x2000; // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
    private const uint InicioExtendido = 0x00080000;
    private const uint EntornoUnicode = 0x00000400;
    private const uint SinVentana = 0x08000000;

    public static uint Ejecutar(string exe, string comando, string temporal, string registros, string definicionRepeticiones,
        Func<bool> cancelado, out string salida, out string errores)
    {
        salida = errores = "";
        using var job = CreateJobObject(IntPtr.Zero, null);
        if (job.IsInvalid) throw new Win32Exception();
        var limites = new LimitesJob();
        limites.Basicos.Flags = LimiteCerrarJob;
        if (!SetInformationJobObject(job, 9, ref limites, Marshal.SizeOf<LimitesJob>()))
            throw new Win32Exception();

        CrearPipe(out var leerSalida, out var escribirSalida);
        using var lecturaSalida = leerSalida;
        using var escrituraSalida = escribirSalida;
        CrearPipe(out var leerErrores, out var escribirErrores);
        using var lecturaErrores = leerErrores;
        using var escrituraErrores = escribirErrores;
        CrearPipe(out var leerEntrada, out var escribirEntrada);
        using var lecturaEntrada = leerEntrada;
        using var escrituraEntrada = escribirEntrada;
        if (!SetHandleInformation(lecturaSalida, 1, 0) || !SetHandleInformation(lecturaErrores, 1, 0) ||
            !SetHandleInformation(escrituraEntrada, 1, 0))
            throw new Win32Exception();
        if (cancelado()) return 0;

        using var proceso = Lanzar(exe, comando, temporal, registros, definicionRepeticiones,
            job, lecturaEntrada, escrituraSalida, escrituraErrores);
        escrituraSalida.Dispose();
        escrituraErrores.Dispose();
        escrituraEntrada.Dispose();
        lecturaEntrada.Dispose();

        Task<string> stdout = null, stderr = null;
        uint codigo;
        try
        {
            stdout = Task.Factory.StartNew(() => Drenar(lecturaSalida), CancellationToken.None,
                TaskCreationOptions.LongRunning, TaskScheduler.Default);
            stderr = Task.Factory.StartNew(() => Drenar(lecturaErrores), CancellationToken.None,
                TaskCreationOptions.LongRunning, TaskScheduler.Default);
            bool terminando = false;
            while (ProcesosActivos(job) != 0)
            {
                if (stdout.IsFaulted || stderr.IsFaulted)
                    throw new IOException("Falló la lectura de una salida del analizador.", stdout.Exception ?? stderr.Exception);
                if (!terminando && cancelado())
                {
                    if (!TerminateJobObject(job, 1)) throw new Win32Exception();
                    terminando = true;
                }
                Thread.Sleep(25);
            }
            if (WaitForSingleObject(proceso, Infinito) != 0 || !GetExitCodeProcess(proceso, out codigo))
                throw new Win32Exception();
        }
        finally
        {
            // Ante cualquier excepción, cerrar el job también corta el árbol y permite el EOF de ambos pipes.
            job.Dispose();
            if (stdout != null && stderr != null) Task.WaitAll(stdout, stderr);
            else stdout?.Wait();
        }
        salida = stdout.Result;
        errores = stderr.Result;
        return codigo;
    }

    private static void CrearPipe(out SafeFileHandle lectura, out SafeFileHandle escritura)
    {
        var seguridad = new Seguridad { Tamano = Marshal.SizeOf<Seguridad>(), Heredable = 1 };
        if (!CreatePipe(out lectura, out escritura, ref seguridad, 0)) throw new Win32Exception();
    }

    private static SafeFileHandle Lanzar(string exe, string comando, string temporal, string registros, string definicionRepeticiones,
        SafeFileHandle job, SafeFileHandle entrada, SafeFileHandle salida, SafeFileHandle errores)
    {
        IntPtr lista = IntPtr.Zero, jobPtr = IntPtr.Zero, pipes = IntPtr.Zero, entorno = IntPtr.Zero;
        bool listaInicializada = false;
        try
        {
            IntPtr tamano = IntPtr.Zero;
            InitializeProcThreadAttributeList(IntPtr.Zero, 2, 0, ref tamano);
            lista = Marshal.AllocHGlobal(tamano);
            if (!InitializeProcThreadAttributeList(lista, 2, 0, ref tamano)) throw new Win32Exception();
            listaInicializada = true;

            // JOB_LIST asigna antes de ejecutar la primera instrucción. Así el bootloader onefile
            // y su worker nacen dentro del mismo job, sin buscar procesos por nombre ni por PID.
            jobPtr = Marshal.AllocHGlobal(IntPtr.Size);
            Marshal.WriteIntPtr(jobPtr, job.DangerousGetHandle());
            pipes = Marshal.AllocHGlobal(3 * IntPtr.Size);
            Marshal.WriteIntPtr(pipes, 0, entrada.DangerousGetHandle());
            Marshal.WriteIntPtr(pipes, IntPtr.Size, salida.DangerousGetHandle());
            Marshal.WriteIntPtr(pipes, 2 * IntPtr.Size, errores.DangerousGetHandle());
            if (!UpdateProcThreadAttribute(lista, 0, new IntPtr(0x2000D), jobPtr, new IntPtr(IntPtr.Size),
                    IntPtr.Zero, IntPtr.Zero) ||
                !UpdateProcThreadAttribute(lista, 0, new IntPtr(0x20002), pipes, new IntPtr(3 * IntPtr.Size),
                    IntPtr.Zero, IntPtr.Zero))
                throw new Win32Exception();

            var variables = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (DictionaryEntry par in Environment.GetEnvironmentVariables())
                variables[(string)par.Key] = (string)par.Value;
            variables["TEMP"] = variables["TMP"] = temporal;
            variables["PYTHONIOENCODING"] = "utf-8";
            variables["MPLCONFIGDIR"] = temporal;
            variables["SINCO_REGISTROS"] = registros;
            const string variablePerfil = "SINCO_PERFIL_REPETICIONES";
            if (definicionRepeticiones == null) variables.Remove(variablePerfil);
            else variables[variablePerfil] = definicionRepeticiones.Length <= 4096 && !definicionRepeticiones.Contains('\0')
                ? definicionRepeticiones : "[]"; // Definición inválida; el análisis base continúa.
            var bloque = new StringBuilder();
            foreach (var par in variables) bloque.Append(par.Key).Append('=').Append(par.Value).Append('\0');
            entorno = Marshal.StringToHGlobalUni(bloque.ToString());

            var inicio = new InicioExtendidoWin32 { Atributos = lista };
            inicio.Info.Tamano = Marshal.SizeOf<InicioExtendidoWin32>();
            inicio.Info.Flags = 0x100; // STARTF_USESTDHANDLES
            inicio.Info.Entrada = entrada.DangerousGetHandle();
            inicio.Info.Salida = salida.DangerousGetHandle();
            inicio.Info.Errores = errores.DangerousGetHandle();
            if (!CreateProcessW(exe, new StringBuilder(comando), IntPtr.Zero, IntPtr.Zero, true,
                    InicioExtendido | EntornoUnicode | SinVentana, entorno, null, ref inicio, out var info))
                throw new Win32Exception();
            CloseHandle(info.Hilo);
            return new SafeFileHandle(info.Proceso, true);
        }
        finally
        {
            if (listaInicializada) DeleteProcThreadAttributeList(lista);
            Marshal.FreeHGlobal(lista);
            Marshal.FreeHGlobal(jobPtr);
            Marshal.FreeHGlobal(pipes);
            Marshal.FreeHGlobal(entorno);
        }
    }

    private static uint ProcesosActivos(SafeFileHandle job)
    {
        if (!QueryInformationJobObject(job, 1, out var cuentas, Marshal.SizeOf<CuentasJob>(), IntPtr.Zero))
            throw new Win32Exception();
        return cuentas.Activos;
    }

    private static string Drenar(SafeFileHandle lectura)
    {
        const int maximo = 128 * 1024;
        using var almacen = new MemoryStream();
        var bloque = new byte[8192];
        bool truncado = false;
        while (true)
        {
            if (!ReadFile(lectura, bloque, bloque.Length, out int bytes, IntPtr.Zero))
            {
                int error = Marshal.GetLastWin32Error();
                if (error == 109) break; // ERROR_BROKEN_PIPE: todos los escritores han cerrado.
                throw new Win32Exception(error);
            }
            if (bytes == 0) break;
            int guardar = Math.Min(bytes, maximo - (int)almacen.Length);
            almacen.Write(bloque, 0, guardar);
            truncado |= guardar < bytes;
        }
        string texto = Encoding.UTF8.GetString(almacen.GetBuffer(), 0, (int)almacen.Length);
        return truncado ? texto + "\n[Salida truncada]" : texto;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Seguridad { public int Tamano; public IntPtr Descriptor; public int Heredable; }

    [StructLayout(LayoutKind.Sequential)]
    private struct LimitesBasicosJob
    {
        public long TiempoProceso, TiempoJob;
        public uint Flags;
        public UIntPtr Minimo, Maximo;
        public uint LimiteProcesos;
        public UIntPtr Afinidad;
        public uint Prioridad, Scheduling;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LimitesJob
    {
        public LimitesBasicosJob Basicos;
        public ulong Lecturas, Escrituras, Otras, BytesLeidos, BytesEscritos, OtrosBytes;
        public UIntPtr MemoriaProceso, MemoriaJob, PicoProceso, PicoJob;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CuentasJob
    {
        public long Usuario, Kernel, PeriodoUsuario, PeriodoKernel;
        public uint Fallos, Total, Activos, Terminados;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct InicioWin32
    {
        public int Tamano;
        public IntPtr Reservado, Escritorio, Titulo;
        public uint X, Y, Ancho, Alto, Columnas, Filas, Color, Flags;
        public ushort Mostrar, TamanoReservado;
        public IntPtr BytesReservados, Entrada, Salida, Errores;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct InicioExtendidoWin32 { public InicioWin32 Info; public IntPtr Atributos; }

    [StructLayout(LayoutKind.Sequential)]
    private struct InfoProceso { public IntPtr Proceso, Hilo; public uint IdProceso, IdHilo; }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateJobObject(IntPtr seguridad, string nombre);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(SafeFileHandle job, int clase, ref LimitesJob info, int tamano);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool QueryInformationJobObject(SafeFileHandle job, int clase, out CuentasJob info,
        int tamano, IntPtr devuelto);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateJobObject(SafeFileHandle job, uint codigo);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CreatePipe(out SafeFileHandle lectura, out SafeFileHandle escritura,
        ref Seguridad seguridad, int capacidad);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetHandleInformation(SafeFileHandle handle, uint mask, uint flags);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadFile(SafeFileHandle archivo, [Out] byte[] buffer, int capacidad,
        out int leidos, IntPtr solapado);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool InitializeProcThreadAttributeList(IntPtr lista, int cantidad, int flags, ref IntPtr tamano);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool UpdateProcThreadAttribute(IntPtr lista, uint flags, IntPtr atributo,
        IntPtr valor, IntPtr tamano, IntPtr anterior, IntPtr devuelto);
    [DllImport("kernel32.dll")]
    private static extern void DeleteProcThreadAttributeList(IntPtr lista);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool CreateProcessW(string exe, StringBuilder comando, IntPtr seguridadProceso,
        IntPtr seguridadHilo, bool heredar, uint flags, IntPtr entorno, string directorio,
        ref InicioExtendidoWin32 inicio, out InfoProceso info);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(SafeFileHandle handle, uint milisegundos);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetExitCodeProcess(SafeFileHandle proceso, out uint codigo);
}
