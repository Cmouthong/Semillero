using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Stopwatch = System.Diagnostics.Stopwatch;

[DefaultExecutionOrder(-32000)]
internal sealed class MedirCapturaH039 : MonoBehaviour
{
    private const int Nodos = 6;
    private const int Hz = 60;
    private const int Duracion = 60;
    private const int Ancho = 1536;
    private const int Alto = 864;
    private static MedirCapturaH039 banco;

    private sealed class Muestra
    {
        public int id, tramaMs, nodo, motivoRechazo, framePose;
        public long prevista, oferta, leida, encolada, descarteCola, procesada, resuelta, aceptada, sobrescrita, aplicada;
        public string chunk;
        public bool corte;
    }

    // Solo se escribe el estado de cada muestra desde la etapa que lo posee.
    // Los índices de contenido son inmutables antes de habilitar al productor.
    private readonly Dictionary<string, Muestra> porLinea = new Dictionary<string, Muestra>(StringComparer.Ordinal);
    private readonly Dictionary<string, Muestra> porChunk = new Dictionary<string, Muestra>(StringComparer.Ordinal);
    private readonly Dictionary<string, int> nodoPorMac = new Dictionary<string, int>(StringComparer.Ordinal);
    private readonly Muestra[] ultimaAceptada = new Muestra[Nodos];
    private HumanBodyBones[] huesos;
    private Muestra actual;
    private long inicio, fin, inicioGrabacion, finGrabacion, finDrenaje;
    private readonly List<(int frame, long tick, bool foco, float unityMs)> frames = new List<(int, long, bool, float)>(5000);
    private readonly List<(long tick, long unity, long reserva, long managed, int gc0, long privada, long residente)> memoria =
        new List<(long, long, long, long, int, long, long)>(70);
    private Muestra[] carga;
    private Thread productor;
    private volatile bool cancelar;
    private Exception errorProductor;
    private int tramasNoIdentificadas;
    private int calentamiento = 5;

    private static long Ahora => Stopwatch.GetTimestamp();
    private static long Segundos(int segundos) => segundos * Stopwatch.Frequency;
    private static double Ms(long ticks) => ticks * 1000d / Stopwatch.Frequency;
    private static string F(FormattableString texto) => texto.ToString(CultureInfo.InvariantCulture);
    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Ejecutar()
    {
        string[] args = Environment.GetCommandLineArgs();
        int opcion = Array.IndexOf(args, "-sincoH039");
        if (opcion < 0) return;
        if (opcion + 1 >= args.Length || !Application.productName.StartsWith("SINCO_H039_", StringComparison.Ordinal))
        {
            Application.Quit(3);
            return;
        }
        PuertoSerieSimulado.Instalar();
        var host = new GameObject(nameof(MedirCapturaH039));
        DontDestroyOnLoad(host);
        banco = host.AddComponent<MedirCapturaH039>();
        int opcionCalentamiento = Array.IndexOf(args, "-calentamientoH039");
        if (opcionCalentamiento >= 0)
        {
            if (opcionCalentamiento + 1 >= args.Length ||
                !int.TryParse(args[opcionCalentamiento + 1], out banco.calentamiento) ||
                banco.calentamiento < 5 || banco.calentamiento > 10)
            {
                Application.Quit(3);
                return;
            }
        }
        banco.StartCoroutine(banco.Vigilar(banco.Medir(args[opcion + 1], args.Contains("-cortesH039"))));
    }

    private IEnumerator Vigilar(IEnumerator flujo)
    {
        long limite = Ahora + Segundos(130);
        while (Ahora < limite)
        {
            try
            {
                if (!flujo.MoveNext())
                {
                    Debug.Log("[H-039] PASS");
                    Application.Quit();
                    yield break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Application.Quit(1);
                yield break;
            }
            yield return flujo.Current;
        }
        Debug.LogError("[H-039] Tiempo agotado.");
        Application.Quit(2);
    }

    private IEnumerator Medir(string salida, bool conCortes)
    {
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        Screen.SetResolution(Ancho, Alto, FullScreenMode.Windowed);
        yield return null;
        Exigir(SceneManager.GetActiveScene().name == "MenuPrincipal", "Falta Inicio.");
        var perfil = GameObject.Find("Selector de perfil de ejercicio").GetComponent<TMP_Dropdown>();
        int opcion = perfil.options.FindIndex(p => p.text.EndsWith(" · Press banca plano", StringComparison.Ordinal));
        Exigir(opcion >= 0, "Falta el perfil Press banca plano.");
        perfil.value = opcion;
        string nombrePerfil = perfil.options[opcion].text;
        PlayerPrefs.SetString("MoCap_COM", PuertoSerieSimulado.Alternativo);
        FindAnyObjectByType<GestorMenuPrincipal>().IrATomarDatos();
        while (SceneManager.GetActiveScene().name != "EscenaCapturaMoCap") yield return null;
        yield return null;

        var paneles = FindAnyObjectByType<Controlador_paneles>();
        var conexion = paneles.sistemaConexion;
        var grabador = FindAnyObjectByType<GrabadorDatosCSV>(FindObjectsInactive.Include);
        paneles.ActivarSensores();
        conexion.AsegurarPuerto(PuertoSerieSimulado.Alternativo);
        while (conexion.Estado != Conexion.EstadoPuerto.Abierto) yield return null;
        var slots = conexion.configuracionSensores.sensores.Where(s => !string.IsNullOrWhiteSpace(s.MacAddress)).ToArray();
        Exigir(slots.Length == Nodos && grabador.animator.isHuman, "Se requieren seis slots y un avatar humanoide.");
        huesos = slots.Select(s => s.HuesoAsociado == HumanBodyBones.LastBone
            ? ControladorHuesosMoCap.MapearNombreAHueso(s.Nombre) : s.HuesoAsociado).ToArray();
        Exigir(huesos.Distinct().Count() == Nodos &&
            huesos.All(h => h != HumanBodyBones.LastBone && grabador.animator.GetBoneTransform(h) != null),
            "Los slots deben tener seis huesos distintos presentes.");
        for (int nodo = 0; nodo < Nodos; nodo++) nodoPorMac.Add(slots[nodo].MacAddress, nodo);
        CrearCarga(slots, conCortes);
        Exigir(Screen.width == Ancho && Screen.height == Alto && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null,
            "No se obtuvo el Player gráfico de 1536x864.");
        Debug.Log($"[H-039] Unity {Application.unityVersion}; {SystemInfo.graphicsDeviceType} / {SystemInfo.graphicsDeviceName}; " +
            $"{Screen.width}x{Screen.height} {Screen.fullScreenMode}, pantalla {Screen.currentResolution}; " +
            $"calidad {QualitySettings.names[QualitySettings.GetQualityLevel()]}, vSync={QualitySettings.vSyncCount}, " +
            $"límite={Application.targetFrameRate}; Stopwatch={Stopwatch.Frequency} ticks/s; " +
            $"escena={SceneManager.GetActiveScene().name}; perfil={nombrePerfil}");

        inicio = Ahora + Segundos(calentamiento + 1);
        fin = inicio + Segundos(Duracion);
        productor = new Thread(OfrecerCarga) { IsBackground = true, Name = "H039 emisor sintético" };
        productor.Start();
        while (Ahora < inicio) yield return null;
        Exigir(slots.All(s => conexion.TryObtenerLecturaReciente(s.MacAddress, 0.1f, out _)),
            "El calentamiento no dejó seis lecturas recientes.");
        grabador.ToggleGrabacion();
        inicioGrabacion = Ahora;
        Exigir(grabador.estaGrabando, grabador.EstadoGrabacion);

        long siguienteMemoria = inicio;
        using var proceso = System.Diagnostics.Process.GetCurrentProcess();
        while (Ahora < fin)
        {
            if (Ahora >= siguienteMemoria)
            {
                proceso.Refresh();
                memoria.Add((Ahora, Profiler.GetTotalAllocatedMemoryLong(), Profiler.GetTotalReservedMemoryLong(),
                    GC.GetTotalMemory(false), GC.CollectionCount(0), proceso.PrivateMemorySize64, proceso.WorkingSet64));
                siguienteMemoria += Segundos(1);
            }
            yield return null;
        }

        Exigir(grabador.estaGrabando, grabador.EstadoGrabacion);
        finGrabacion = Ahora;
        grabador.ToggleGrabacion();
        while (productor.IsAlive || grabador.Guardando || Ahora < fin + Segundos(1)) yield return null;
        finDrenaje = Ahora;
        Exigir(errorProductor == null, $"Productor: {errorProductor}");
        string csv = grabador.RutaSesionGuardada;
        Exigir(csv != null && File.Exists(csv) && grabador.EstadoGrabacion.StartsWith("Sesión guardada", StringComparison.Ordinal),
            grabador.EstadoGrabacion);
        File.Copy(csv, Path.Combine(salida, "sesion.csv"));
        if (conCortes)
        {
            string directorio = Path.GetDirectoryName(csv);
            string nombre = Path.GetFileNameWithoutExtension(csv);
            foreach (string archivo in Directory.GetFiles(directorio, nombre + ".*"))
                File.Copy(archivo, Path.Combine(salida, Path.GetFileName(archivo)));
        }
        yield return new WaitForEndOfFrame();
        Texture2D imagen = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(salida, "captura.png"), imagen.EncodeToPNG());
        Destroy(imagen);
        EscribirEvidencia(salida, slots);
    }

    private void Update()
    {
        long tick = Ahora;
        if (inicio != 0 && tick >= inicio && tick < fin)
            frames.Add((Time.frameCount, tick, Application.isFocused, Time.unscaledDeltaTime * 1000f));
    }

    private void OnDestroy()
    {
        cancelar = true;
        productor?.Join(1000);
    }

    private void CrearCarga(SensorSlot[] slots, bool conCortes)
    {
        carga = new Muestra[(calentamiento + Duracion) * Hz * Nodos];
        for (int id = 0; id < carga.Length; id++)
        {
            int nodo = id % Nodos;
            int timestamp = 500 + id * 1000 / (Hz * Nodos);
            // Giro siempre por encima de la rama de reposo, con variación periódica.
            double giro = 28 + nodo * 2 + 12 * Math.Sin(id / (double)(Hz * Nodos) * Math.PI);
            string linea = F($"{{{slots[nodo].MacAddress},{timestamp},0,0,1,{giro:F4},7,4,20,10,30,25}}");
            int segundo = id / (Hz * Nodos) - calentamiento;
            bool corte = conCortes && ((nodo == 0 && segundo >= 15 && segundo < 20) ||
                (segundo >= 35 && segundo < 40));
            var muestra = new Muestra { id = id, nodo = nodo, tramaMs = timestamp, chunk = linea + "\n", corte = corte };
            carga[id] = muestra;
            porLinea.Add(linea, muestra);
            porChunk.Add(muestra.chunk, muestra);
        }
    }

    private void OfrecerCarga()
    {
        try
        {
            long primera = inicio - Segundos(calentamiento);
            foreach (Muestra muestra in carga)
            {
                muestra.prevista = primera + muestra.id * Stopwatch.Frequency / (Hz * Nodos);
                if (muestra.corte) continue;
                while (!cancelar)
                {
                    long falta = muestra.prevista - Ahora;
                    if (falta <= 0) break;
                    if (falta > Stopwatch.Frequency / 850) Thread.Sleep(1);
                    else Thread.SpinWait(32);
                }
                if (cancelar) return;
                muestra.oferta = Ahora;
                PuertoSerieSimulado.Fragmentos.Enqueue(muestra.chunk);
            }
        }
        catch (Exception ex) { errorProductor = ex; }
    }

    // Se llama inmediatamente al volver de leer() en el hilo de Conexion.
    internal static void Leida(string chunk)
    {
        long tick = Ahora;
        if (banco.porChunk.TryGetValue(chunk, out Muestra muestra)) muestra.leida = tick;
        else Interlocked.Increment(ref banco.tramasNoIdentificadas);
    }

    internal static void Encolada(string linea) => banco.porLinea[linea].encolada = Ahora;
    internal static void DescartadaCola(string linea) => banco.porLinea[linea].descarteCola = Ahora;
    internal static void Procesada(string linea)
    {
        banco.actual = banco.porLinea[linea];
        banco.actual.procesada = Ahora;
    }

    internal static void Rechazada(int motivo)
    {
        banco.actual.motivoRechazo = motivo;
        banco.actual.resuelta = Ahora;
    }

    // El objeto de SensoresActivos se muta in situ: su referencia no identifica la muestra.
    // Esta marca sigue a la mutación real, en el mismo hilo que busca la última muestra y escribe la pose.
    internal static void Aceptada(string mac)
    {
        Muestra muestra = banco.actual;
        long tick = Ahora;
        Exigir(banco.nodoPorMac[mac] == muestra.nodo, "MAC decodificada no coincide con la línea.");
        Muestra anterior = banco.ultimaAceptada[muestra.nodo];
        if (anterior != null && anterior.aplicada == 0) anterior.sobrescrita = tick;
        muestra.aceptada = muestra.resuelta = tick;
        banco.ultimaAceptada[muestra.nodo] = muestra;
    }

    // Solo escritura de la rotación derivada del sensor, sin la rama de pose congelada.
    internal static void Aplicada(string mac, HumanBodyBones hueso)
    {
        long tick = Ahora;
        int nodo = banco.nodoPorMac[mac];
        Exigir(banco.huesos[nodo] == hueso, "El hueso movido no coincide con el slot.");
        Muestra muestra = banco.ultimaAceptada[nodo];
        if (muestra.aplicada != 0) return;
        muestra.aplicada = tick;
        muestra.framePose = Time.frameCount;
    }

    private static double P95(IEnumerable<double> valores)
    {
        double[] orden = valores.OrderBy(v => v).ToArray();
        return orden[(int)Math.Ceiling(orden.Length * 0.95) - 1];
    }

    private void EscribirEvidencia(string ruta, SensorSlot[] slots)
    {
        var medidas = carga.Skip(calentamiento * Hz * Nodos).ToArray();
        Exigir(tramasNoIdentificadas == 0, "Hay tramas de lectura sin identificar.");
        using (var archivo = File.CreateText(Path.Combine(ruta, "muestras.csv")))
        {
            archivo.WriteLine("id,nodo,mac,hueso,trama_ms,prevista,oferta,leida,encolada,descarte_cola,procesada,resuelta,motivo_rechazo,aceptada,sobrescrita,aplicada,frame_pose,corte_programado");
            foreach (Muestra m in carga)
            {
                archivo.Write(F($"{m.id},{m.nodo},{slots[m.nodo].MacAddress},{huesos[m.nodo]},{m.tramaMs},{m.prevista},"));
                archivo.Write(F($"{m.oferta},{m.leida},{m.encolada},{m.descarteCola},{m.procesada},{m.resuelta},{m.motivoRechazo},"));
                archivo.WriteLine(F($"{m.aceptada},{m.sobrescrita},{m.aplicada},{m.framePose},{m.corte}"));
            }
        }

        using (var archivo = File.CreateText(Path.Combine(ruta, "frames.csv")))
        {
            archivo.WriteLine("frame,tick,foco,unity_ms");
            foreach (var f in frames) archivo.WriteLine(F($"{f.frame},{f.tick},{f.foco},{f.unityMs:F4}"));
        }
        using (var archivo = File.CreateText(Path.Combine(ruta, "memoria.csv")))
        {
            archivo.WriteLine("tick,unity_allocated_bytes,unity_reserved_bytes,managed_bytes,gc0,process_private_bytes,process_working_set_bytes");
            foreach (var m in memoria)
                archivo.WriteLine($"{m.tick},{m.unity},{m.reserva},{m.managed},{m.gc0},{m.privada},{m.residente}");
        }

        string[] csv = File.ReadAllLines(Path.Combine(ruta, "sesion.csv"));
        Exigir(csv.Length > 2 && slots.All(s => csv[0].Contains(s.Nombre.Replace(" ", "_") + "_EulerX(deg)")),
            "El CSV publicado no contiene los seis slots.");
        var tiempos = csv.Skip(1).Select(l => double.Parse(l.Split(',')[0], CultureInfo.InvariantCulture)).ToArray();
        var intervalos = tiempos.Zip(tiempos.Skip(1), (a, b) => (b - a) * 1000).ToArray();
        Exigir(intervalos.All(i => i > 0), "El CSV no tiene tiempos estrictamente crecientes.");
        var tiemposFrame = frames.Zip(frames.Skip(1), (a, b) => Ms(b.tick - a.tick)).ToArray();

        using var resumen = File.CreateText(Path.Combine(ruta, "resumen.txt"));
        resumen.WriteLine(F($"ticks_hz={Stopwatch.Frequency} inicio={inicio} fin={fin} inicio_grabacion={inicioGrabacion} fin_grabacion={finGrabacion} fin_drenaje={finDrenaje}"));
        resumen.WriteLine(F($"grabacion_s={Ms(finGrabacion - inicioGrabacion) / 1000:F3}; CSV filas={tiempos.Length} lapso_s={tiempos.Last() - tiempos[0]:F3} Hz={(tiempos.Length - 1) / (tiempos.Last() - tiempos[0]):F3} intervalo_p95_ms={P95(intervalos):F3}"));
        resumen.WriteLine(F($"frames={frames.Count} sin_foco={frames.Count(f => !f.foco)} Hz={1000 / tiemposFrame.Average():F3} wall_p95_ms={P95(tiemposFrame):F3} wall_max_ms={tiemposFrame.Max():F3}"));
        resumen.WriteLine(F($"unity_p95_ms={P95(frames.Skip(1).Select(f => (double)f.unityMs)):F3}"));
        Exigir(frames.All(f => f.foco), "Player sin foco en la ventana medida.");
        for (int nodo = 0; nodo <= Nodos; nodo++)
        {
            var grupo = nodo == Nodos ? medidas : medidas.Where(m => m.nodo == nodo).ToArray();
            int ofrecidas = grupo.Count(m => m.oferta != 0);
            int leidas = grupo.Count(m => m.leida != 0);
            int encoladas = grupo.Count(m => m.encolada != 0);
            int descartes = grupo.Count(m => m.descarteCola != 0);
            int procesadas = grupo.Count(m => m.procesada != 0);
            int aceptadas = grupo.Count(m => m.aceptada != 0);
            int rechazadas = grupo.Count(m => m.motivoRechazo != 0);
            int aplicadas = grupo.Count(m => m.aplicada != 0);
            int sobrescritas = grupo.Count(m => m.sobrescrita != 0);
            int pendientesCola = encoladas - descartes - procesadas;
            int pendientesPose = aceptadas - aplicadas - sobrescritas;
            int pendientesLecturaCorte = grupo.Count(m => AntesDe(m.oferta, fin) && !AntesDe(m.leida, fin));
            int pendientesColaCorte = grupo.Count(m => AntesDe(m.encolada, fin) &&
                !AntesDe(m.descarteCola, fin) && !AntesDe(m.procesada, fin));
            int pendientesPoseCorte = grupo.Count(m => AntesDe(m.aceptada, fin) &&
                !AntesDe(m.aplicada, fin) && !AntesDe(m.sobrescrita, fin));
            int aceptadasCorte = grupo.Count(m => AntesDe(m.aceptada, fin));
            int leidasCorte = grupo.Count(m => AntesDe(m.leida, fin));
            int cortesProgramados = grupo.Count(m => m.corte);
            Exigir(ofrecidas == grupo.Length - cortesProgramados && grupo.All(m => !m.corte || m.oferta == 0) &&
                leidas <= ofrecidas && encoladas <= leidas &&
                pendientesCola >= 0 && pendientesPose >= 0 && procesadas == aceptadas + rechazadas && aplicadas > 0 &&
                grupo.All(m => m.aplicada == 0 || (m.aplicada >= m.aceptada && m.aceptada >= m.leida &&
                    m.leida > 0 && m.sobrescrita == 0)), "Balance o identidad de muestras inválidos.");
            double latencia = P95(grupo.Where(m => m.aplicada > 0).Select(m => Ms(m.aplicada - m.leida)));
            double ofertaHz = (ofrecidas - 1) * 1000d / Ms(grupo.Last().oferta - grupo[0].oferta);
            string nombre = nodo == Nodos ? "Total" : slots[nodo].Nombre;
            resumen.Write(F($"{nombre}: cortes_programados={cortesProgramados} ofrecidas={ofrecidas} oferta_Hz={ofertaHz:F3} jitter_oferta_p95_ms={P95(grupo.Where(m => m.oferta > 0).Select(m => Ms(m.oferta - m.prevista))):F3} "));
            resumen.Write(F($"leidas={leidas} encoladas={encoladas} leidas_Hz_ventana={leidasCorte / (double)Duracion:F3} aceptadas_Hz_ventana={aceptadasCorte / (double)Duracion:F3} "));
            resumen.Write(F($"descartes_cola={descartes} rechazadas={rechazadas} aceptadas={aceptadas} aplicadas={aplicadas} sobrescritas={sobrescritas} "));
            resumen.Write(F($"pendientes_lectura={ofrecidas - leidas} sin_encolar={leidas - encoladas} pendientes_cola={pendientesCola} "));
            resumen.Write(F($"pendientes_lectura_corte={pendientesLecturaCorte} pendientes_cola_corte={pendientesColaCorte} pendientes_pose_corte={pendientesPoseCorte} "));
            resumen.WriteLine(F($"pendientes_pose_final={pendientesPose} latencia_p95_ms={latencia:F3}"));
        }
        var temprano = memoria.Where(m => m.tick < inicio + Segundos(10)).ToArray();
        var tardio = memoria.Where(m => m.tick >= inicio + Segundos(50)).ToArray();
        Exigir(temprano.Length >= 9 && tardio.Length >= 9, "Ventanas de memoria incompletas.");
        resumen.WriteLine($"Memoria muestras={memoria.Count}; medianas (bytes) Unity temprano/tardío={Mediana(temprano.Select(m => m.unity))}/{Mediana(tardio.Select(m => m.unity))}; " +
            $"reserva={Mediana(temprano.Select(m => m.reserva))}/{Mediana(tardio.Select(m => m.reserva))}; " +
            $"gestionada={Mediana(temprano.Select(m => m.managed))}/{Mediana(tardio.Select(m => m.managed))}; " +
            $"privada_proceso={Mediana(temprano.Select(m => m.privada))}/{Mediana(tardio.Select(m => m.privada))}; " +
            $"working_set={Mediana(temprano.Select(m => m.residente))}/{Mediana(tardio.Select(m => m.residente))}; " +
            $"pico_allocated={memoria.Max(m => m.unity)}; pico_reserved={memoria.Max(m => m.reserva)}; gc0_delta={memoria.Last().gc0 - memoria[0].gc0}");
    }

    private static bool AntesDe(long tick, long corte) => tick > 0 && tick < corte;

    private static long Mediana(IEnumerable<long> valores)
    {
        long[] orden = valores.OrderBy(v => v).ToArray();
        return (orden[(orden.Length - 1) / 2] + orden[orden.Length / 2]) / 2;
    }
}
