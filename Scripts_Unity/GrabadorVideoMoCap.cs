using UnityEngine;
using System.IO;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

/// <summary>
/// Componente de captura y grabación de video MP4 del modelo 3D.
/// Se ejecuta de forma síncrona con el botón "Iniciar Grabación" para generar un archivo de video
/// apareado con el archivo CSV de datos biomecánicos en la carpeta Registros_MoCap.
/// Optimizado con escritura asíncrona en segundo plano para evitar caídas de FPS en el hilo principal.
/// </summary>
public class GrabadorVideoMoCap : MonoBehaviour
{
    public static GrabadorVideoMoCap Instancia { get; private set; }

    [Header("Configuración de Cámara y Video")]
    [Tooltip("Cámara que enfoca al modelo 3D para la captura de video")]
    public Camera camaraGrabacion;

    [Tooltip("Tasa de cuadros por segundo para la grabación de video")]
    public int fpsGrabacion = 30;

    [Tooltip("Ancho de la resolución del video (ej. 1280)")]
    public int anchoVideo = 1280;

    [Tooltip("Alto de la resolución del video (ej. 720)")]
    public int altoVideo = 720;

    [Header("Estado")]
    public bool estaGrabandoVideo = false;

    private RenderTexture renderTextureCaptura;
    private Texture2D texturaFrameTemp;
    private Rect rectFrame;

    private string carpetaDestino;
    private string carpetaVideos;
    private string carpetaFramesTemp;
    private string timestampActual;
    private int contadorFrames = 0;
    private float proximoFrameTime = 0f;
    private Coroutine corutinaCaptura;

    // Cola asíncrona de escritura en disco para no bloquear el hilo principal de Unity
    private struct FramePendiente
    {
        public string ruta;
        public byte[] bytes;
    }
    private readonly ConcurrentQueue<FramePendiente> colaEscrituraDisco = new ConcurrentQueue<FramePendiente>();
    private int escriturasPendientes = 0;
    private int hiloEscritorActivo = 0;

    void Awake()
    {
        if (Instancia == null)
        {
            Instancia = this;
        }
        else if (Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        GarantizarCarpetaDestino();
    }

    void Start()
    {
        GarantizarCarpetaDestino();

        if (camaraGrabacion == null)
        {
            camaraGrabacion = Camera.main;
        }

        // Auto-agregar el controlador de vistas de cámara para permitir rotación manual en 4 ángulos
        if (camaraGrabacion != null && camaraGrabacion.GetComponent<ControladorVistaCamara>() == null)
        {
            camaraGrabacion.gameObject.AddComponent<ControladorVistaCamara>();
        }
    }

    private void GarantizarCarpetaDestino()
    {
        if (string.IsNullOrEmpty(carpetaDestino))
        {
            carpetaDestino = Path.GetFullPath(Path.Combine(Application.dataPath, "../Registros_MoCap"));
            if (!Directory.Exists(carpetaDestino))
            {
                Directory.CreateDirectory(carpetaDestino);
            }
        }

        if (string.IsNullOrEmpty(carpetaVideos))
        {
            carpetaVideos = Path.GetFullPath(Path.Combine(Application.dataPath, "../Videos"));
            if (!Directory.Exists(carpetaVideos))
            {
                Directory.CreateDirectory(carpetaVideos);
            }
        }
    }

    /// <summary>
    /// Inicia la captura de video síncrona del avatar 3D.
    /// </summary>
    public void IniciarGrabacionVideo(string timestamp = null)
    {
        if (estaGrabandoVideo) return;

        GarantizarCarpetaDestino();

        if (camaraGrabacion == null)
        {
            camaraGrabacion = Camera.main;
            if (camaraGrabacion == null)
            {
                Debug.LogError("<color=red>[VIDEO]</color> No se encontró ninguna cámara activa para grabar video.");
                return;
            }
        }

        timestampActual = string.IsNullOrEmpty(timestamp) ? System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") : timestamp;
        
        carpetaFramesTemp = Path.Combine(carpetaDestino, $"TempFrames_{timestampActual}");
        if (!Directory.Exists(carpetaFramesTemp))
        {
            Directory.CreateDirectory(carpetaFramesTemp);
        }

        renderTextureCaptura = new RenderTexture(anchoVideo, altoVideo, 16, RenderTextureFormat.ARGB32);
        texturaFrameTemp = new Texture2D(anchoVideo, altoVideo, TextureFormat.RGB24, false);
        rectFrame = new Rect(0, 0, anchoVideo, altoVideo);

        estaGrabandoVideo = true;
        contadorFrames = 0;
        proximoFrameTime = Time.unscaledTime;

        corutinaCaptura = StartCoroutine(RutinaCapturaFrames());
        Debug.Log($"<color=red>● [VIDEO]</color> Grabación de video del modelo 3D INICIADA. Destino: {carpetaFramesTemp}");
    }

    /// <summary>
    /// Detiene la captura de video y compila la secuencia final a MP4.
    /// </summary>
    public void DetenerGrabacionVideo()
    {
        if (!estaGrabandoVideo) return;

        estaGrabandoVideo = false;

        if (corutinaCaptura != null)
        {
            StopCoroutine(corutinaCaptura);
            corutinaCaptura = null;
        }

        // Liberar recursos de render
        if (renderTextureCaptura != null)
        {
            renderTextureCaptura.Release();
            Destroy(renderTextureCaptura);
        }
        if (texturaFrameTemp != null)
        {
            Destroy(texturaFrameTemp);
        }

        Debug.Log($"<color=green>[OK] [VIDEO]</color> ¡Captura de cuadros COMPLETADA! Total de cuadros capturados: <b>{contadorFrames}</b>.");

        // Esperar vaciado de cola en segundo plano antes de invocar el compilador MP4
        StartCoroutine(EsperarEscrituraYCompilar());
    }

    private IEnumerator EsperarEscrituraYCompilar()
    {
        float tLimite = Time.realtimeSinceStartup + 5.0f;
        while (Volatile.Read(ref escriturasPendientes) > 0 && Time.realtimeSinceStartup < tLimite)
        {
            yield return null;
        }
        CompilarFramesAMp4();
    }

    private void CompilarFramesAMp4()
    {
        try
        {
            string rutaCodigosPython = Path.GetFullPath(Path.Combine(Application.dataPath, "../codigos python"));
            string rutaExe = Path.Combine(rutaCodigosPython, "compilar_video.exe");
            string rutaScriptPy = Path.Combine(rutaCodigosPython, "compilar_video.py");
            string rutaMp4Salida = Path.Combine(carpetaVideos, $"MoCap_Video_{timestampActual}.mp4");

            // 1. Intentar ejecutar el compilador standalone .exe (Cero dependencias)
            if (File.Exists(rutaExe))
            {
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = rutaExe;
                psi.Arguments = $"\"{carpetaFramesTemp}\" \"{rutaMp4Salida}\"";
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;

                var proc = System.Diagnostics.Process.Start(psi);
                if (proc != null)
                {
                    Debug.Log($"<color=cyan>[VIDEO ENCODER]</color> Iniciando compilador EXE independiente en segundo plano: <b>compilar_video.exe</b>");
                    StartCoroutine(EsperarProcesoYRestaurarBoton(proc));
                    return; // Terminar con éxito
                }
            }

            // 2. Fallback: Intentar con Python si no hay ejecutable compilado
            if (File.Exists(rutaScriptPy))
            {
                string[] pythonExecs = new string[] { "python", "py", "python3" };
                bool iniciado = false;

                foreach (var pyCmd in pythonExecs)
                {
                    try
                    {
                        System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                        psi.FileName = pyCmd;
                        psi.Arguments = $"\"{rutaScriptPy}\" \"{carpetaFramesTemp}\" \"{rutaMp4Salida}\"";
                        psi.CreateNoWindow = true;
                        psi.UseShellExecute = false;
                        psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;

                        var proc = System.Diagnostics.Process.Start(psi);
                        if (proc != null)
                        {
                            iniciado = true;
                            Debug.Log($"<color=cyan>[VIDEO ENCODER]</color> Fallback: Ejecutando script con '{pyCmd}' para: <b>MoCap_Video_{timestampActual}.mp4</b>");
                            StartCoroutine(EsperarProcesoYRestaurarBoton(proc));
                            break;
                        }
                    }
                    catch { continue; }
                }

                if (!iniciado)
                {
                    Debug.LogWarning($"<color=orange>[VIDEO ENCODER]</color> Se guardaron {contadorFrames} cuadros en {carpetaFramesTemp}. No se encontró compilar_video.exe ni Python.");
                    RestaurarBotonInmediatamente();
                }
            }
            else
            {
                Debug.LogWarning($"<color=yellow>[VIDEO ENCODER]</color> No se encontró 'compilar_video.exe' ni 'compilar_video.py' en {rutaCodigosPython}.");
                RestaurarBotonInmediatamente();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"<color=orange>[VIDEO ENCODER]</color> Cuadros guardados en {carpetaFramesTemp}. Excepción al ensamblar MP4: {e.Message}");
            RestaurarBotonInmediatamente();
        }
    }

    private IEnumerator EsperarProcesoYRestaurarBoton(System.Diagnostics.Process proc)
    {
        // 1. Cambiar el texto del botón en GrabadorDatosCSV a "Creando video..."
        GrabadorDatosCSV grabadorCSV = FindAnyObjectByType<GrabadorDatosCSV>();
        if (grabadorCSV != null && grabadorCSV.textoBotonGrabacion != null)
        {
            grabadorCSV.textoBotonGrabacion.text = "Creando video...";
        }

        // 2. Desactivar todos los botones interactivos de la escena
        UnityEngine.UI.Button[] botones = FindObjectsByType<UnityEngine.UI.Button>();
        List<UnityEngine.UI.Button> botonesDesactivados = new List<UnityEngine.UI.Button>();
        foreach (var b in botones)
        {
            if (b != null && b.interactable)
            {
                b.interactable = false;
                botonesDesactivados.Add(b);
            }
        }

        // 3. Desactivar todos los sliders interactivos de la escena (ej: Sensibilidad)
        UnityEngine.UI.Slider[] sliders = FindObjectsByType<UnityEngine.UI.Slider>();
        List<UnityEngine.UI.Slider> slidersDesactivados = new List<UnityEngine.UI.Slider>();
        foreach (var s in sliders)
        {
            if (s != null && s.interactable)
            {
                s.interactable = false;
                slidersDesactivados.Add(s);
            }
        }

        // 4. Esperar a que el proceso termine en segundo plano de forma no bloqueante y segura
        bool procesoTerminado = false;
        while (!procesoTerminado)
        {
            try
            {
                if (proc == null || proc.HasExited)
                {
                    procesoTerminado = true;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[VIDEO ENCODER] Excepción al monitorear finalización del subproceso: {ex.Message}. Liberando bloqueo preventivo.");
                procesoTerminado = true;
            }

            if (!procesoTerminado)
            {
                yield return new WaitForSeconds(0.2f);
            }
        }

        Debug.Log("<color=green>[VIDEO ENCODER]</color> El proceso de compilación de video ha finalizado.");

        // 5. Restaurar el texto del botón de grabación
        if (grabadorCSV != null && grabadorCSV.textoBotonGrabacion != null)
        {
            grabadorCSV.textoBotonGrabacion.text = "Iniciar Grabación";
        }

        // 6. Reactivar todos los botones previamente desactivados
        foreach (var b in botonesDesactivados)
        {
            if (b != null) b.interactable = true;
        }

        // 7. Reactivar todos los sliders previamente desactivados
        foreach (var s in slidersDesactivados)
        {
            if (s != null) s.interactable = true;
        }
    }

    private void RestaurarBotonInmediatamente()
    {
        GrabadorDatosCSV grabadorCSV = FindAnyObjectByType<GrabadorDatosCSV>();
        if (grabadorCSV != null && grabadorCSV.textoBotonGrabacion != null)
        {
            grabadorCSV.textoBotonGrabacion.text = "Iniciar Grabación";
            var boton = grabadorCSV.textoBotonGrabacion.GetComponentInParent<UnityEngine.UI.Button>();
            if (boton != null) boton.interactable = true;
        }
    }

    private IEnumerator RutinaCapturaFrames()
    {
        float intervaloFrame = 1.0f / Mathf.Max(1, fpsGrabacion);
        WaitForEndOfFrame esperaFinFrame = new WaitForEndOfFrame();

        while (estaGrabandoVideo)
        {
            yield return esperaFinFrame;

            if (Time.unscaledTime >= proximoFrameTime)
            {
                proximoFrameTime = Time.unscaledTime + intervaloFrame;
                CapturarCuadroActual();
            }
        }
    }

    private void CapturarCuadroActual()
    {
        if (camaraGrabacion == null || renderTextureCaptura == null || texturaFrameTemp == null) return;

        // Si el disco está saturado con más de 45 cuadros en cola, saltar un cuadro para no congelar Unity
        if (Volatile.Read(ref escriturasPendientes) > 45) return;

        RenderTexture prevTarget = camaraGrabacion.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        camaraGrabacion.targetTexture = renderTextureCaptura;
        camaraGrabacion.Render();

        RenderTexture.active = renderTextureCaptura;
        // false = no recalcular mipmaps; NO llamamos Apply() porque EncodeToJPG lee de RAM directamente (evita subir 1280x720 de vuelta a la GPU)
        texturaFrameTemp.ReadPixels(rectFrame, 0, 0, false);

        camaraGrabacion.targetTexture = prevTarget;
        RenderTexture.active = prevActive;

        byte[] bytesJPG = texturaFrameTemp.EncodeToJPG(80);
        string filenameFrame = Path.Combine(carpetaFramesTemp, $"frame_{contadorFrames:D5}.jpg");
        contadorFrames++;

        EncolarEscrituraDisco(filenameFrame, bytesJPG);
    }

    private void EncolarEscrituraDisco(string ruta, byte[] bytes)
    {
        Interlocked.Increment(ref escriturasPendientes);
        colaEscrituraDisco.Enqueue(new FramePendiente { ruta = ruta, bytes = bytes });

        if (Interlocked.CompareExchange(ref hiloEscritorActivo, 1, 0) == 0)
        {
            ThreadPool.QueueUserWorkItem(ProcesarColaEscrituraDisco);
        }
    }

    private void ProcesarColaEscrituraDisco(object state)
    {
        try
        {
            while (colaEscrituraDisco.TryDequeue(out FramePendiente item))
            {
                try
                {
                    File.WriteAllBytes(item.ruta, item.bytes);
                }
                catch { }
                finally
                {
                    Interlocked.Decrement(ref escriturasPendientes);
                }
            }
        }
        finally
        {
            Interlocked.Exchange(ref hiloEscritorActivo, 0);
            if (!colaEscrituraDisco.IsEmpty && Interlocked.CompareExchange(ref hiloEscritorActivo, 1, 0) == 0)
            {
                ThreadPool.QueueUserWorkItem(ProcesarColaEscrituraDisco);
            }
        }
    }

    void OnDestroy()
    {
        if (estaGrabandoVideo)
        {
            DetenerGrabacionVideo();
        }
    }
}
