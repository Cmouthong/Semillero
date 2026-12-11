using UnityEngine;
using System.IO;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Componente de captura y grabación de video MP4 del modelo 3D.
/// Se ejecuta de forma síncrona con el botón "Iniciar Grabación" para generar un archivo de video
/// apareado con el CSV de datos biomecánicos por su identificador de sesión.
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
    public bool Ocupado => estaGrabandoVideo || codificando;
    private bool codificando;
    private bool capturaPendiente;

    private RenderTexture renderTextureCaptura;
    private Texture2D texturaFrameTemp;
    private Rect rectFrame;

    private string carpetaVideos;
    private string carpetaFramesTemp;
    private string timestampActual;
    private int contadorFrames = 0;
    private float proximoFrameTime = 0f;
    private Coroutine corutinaCaptura;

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
    }

    void Start()
    {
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
        string carpetaDestino = RutasMoCap.Registros;
        carpetaVideos = RutasMoCap.Videos;
        Directory.CreateDirectory(carpetaVideos);
        carpetaFramesTemp = Path.Combine(carpetaDestino, $"TempFrames_{timestampActual}_{System.Guid.NewGuid():N}");
        Directory.CreateDirectory(carpetaFramesTemp);
    }

    /// <summary>
    /// Inicia la captura de video síncrona del avatar 3D.
    /// </summary>
    public void IniciarGrabacionVideo(string timestamp = null)
    {
#if SINCO_DISTRIBUCION && !UNITY_EDITOR
        // El instalador beta no incluye un codificador MP4.
        return;
#else
        if (Ocupado || capturaPendiente) return;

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
        
        try
        {
            GarantizarCarpetaDestino();
        }
        catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
        {
            Debug.LogWarning($"[VIDEO] No se pudo preparar la carpeta de vídeo: {e.Message}");
            return;
        }

        renderTextureCaptura = new RenderTexture(anchoVideo, altoVideo, 24, RenderTextureFormat.ARGB32);
        texturaFrameTemp = new Texture2D(anchoVideo, altoVideo, TextureFormat.RGB24, false);
        rectFrame = new Rect(0, 0, anchoVideo, altoVideo);

        estaGrabandoVideo = true;
        contadorFrames = 0;
        proximoFrameTime = Time.time;

        corutinaCaptura = StartCoroutine(RutinaCapturaFrames());
        Debug.Log($"<color=red>● [VIDEO]</color> Grabación de video del modelo 3D INICIADA. Destino: {carpetaFramesTemp}");
#endif
    }

    /// <summary>
    /// Detiene la captura de video y compila la secuencia final a MP4.
    /// </summary>
    public void DetenerGrabacionVideo()
    {
        DetenerCapturaVideo();
        FinalizarVideo(timestampActual);
    }

    internal void DetenerCapturaVideo()
    {
        if (!estaGrabandoVideo) return;

        estaGrabandoVideo = false;
        capturaPendiente = true;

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
    }

    // La captura ya está detenida; el CSV decide el nombre compartido al publicarse.
    internal void FinalizarVideo(string idSesion)
    {
        if (!capturaPendiente) return;
        capturaPendiente = false;
        timestampActual = idSesion;
        CompilarFramesAMp4();
    }

    private void CompilarFramesAMp4()
    {
        try
        {
            string rutaCodigosPython = RutasMoCap.Auxiliares;
            string rutaExe = Path.Combine(rutaCodigosPython, "compilar_video.exe");
            string rutaScriptPy = Path.Combine(rutaCodigosPython, "compilar_video.py");
            string rutaMp4Salida = Path.Combine(carpetaVideos, $"MoCap_Video_{timestampActual}.mp4");
            // El auxiliar no controla colisiones; el movimiento final nunca reemplaza un MP4.
            string rutaTemporal = Path.Combine(carpetaVideos, $".video-{System.Guid.NewGuid():N}.mp4");

            // 1. Intentar ejecutar el compilador standalone .exe (Cero dependencias)
            if (File.Exists(rutaExe))
            {
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = rutaExe;
                psi.Arguments = $"\"{carpetaFramesTemp}\" \"{rutaTemporal}\"";
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;

                var proc = System.Diagnostics.Process.Start(psi);
                if (proc != null)
                {
                    Debug.Log($"<color=cyan>[VIDEO ENCODER]</color> Iniciando compilador EXE independiente en segundo plano: <b>compilar_video.exe</b>");
                    StartCoroutine(EsperarProcesoYRestaurarBoton(proc, rutaTemporal, rutaMp4Salida));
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
                        psi.Arguments = $"\"{rutaScriptPy}\" \"{carpetaFramesTemp}\" \"{rutaTemporal}\"";
                        psi.CreateNoWindow = true;
                        psi.UseShellExecute = false;
                        psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;

                        var proc = System.Diagnostics.Process.Start(psi);
                        if (proc != null)
                        {
                            iniciado = true;
                            Debug.Log($"<color=cyan>[VIDEO ENCODER]</color> Fallback: Ejecutando script con '{pyCmd}' para: <b>MoCap_Video_{timestampActual}.mp4</b>");
                            StartCoroutine(EsperarProcesoYRestaurarBoton(proc, rutaTemporal, rutaMp4Salida));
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

    private IEnumerator EsperarProcesoYRestaurarBoton(System.Diagnostics.Process proc, string temporal, string destino)
    {
        codificando = true;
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
                yield return new WaitForSecondsRealtime(0.2f);
            }
        }

        try
        {
            if (proc.ExitCode != 0 || !File.Exists(temporal) || new FileInfo(temporal).Length == 0)
                throw new IOException("El codificador no devolvió un MP4.");
            File.Move(temporal, destino);
            Debug.Log($"[VIDEO ENCODER] MP4 guardado: {destino}");
        }
        catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException ||
            e is System.InvalidOperationException)
        {
            Debug.LogWarning($"[VIDEO ENCODER] {e.Message} Revisa {carpetaFramesTemp} o {temporal}.");
        }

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
        proc.Dispose();
        codificando = false;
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
        float intervaloFrame = 1.0f / fpsGrabacion;

        while (estaGrabandoVideo)
        {
            yield return new WaitForEndOfFrame();

            if (Time.time >= proximoFrameTime)
            {
                proximoFrameTime = Time.time + intervaloFrame;
                CapturarCuadroActual();
            }
        }
    }

    private void CapturarCuadroActual()
    {
        if (camaraGrabacion == null || renderTextureCaptura == null) return;

        RenderTexture prevTarget = camaraGrabacion.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        camaraGrabacion.targetTexture = renderTextureCaptura;
        camaraGrabacion.Render();

        RenderTexture.active = renderTextureCaptura;
        texturaFrameTemp.ReadPixels(rectFrame, 0, 0);
        texturaFrameTemp.Apply();

        camaraGrabacion.targetTexture = prevTarget;
        RenderTexture.active = prevActive;

        byte[] bytesJPG = texturaFrameTemp.EncodeToJPG(85);
        string filenameFrame = Path.Combine(carpetaFramesTemp, $"frame_{contadorFrames:D5}.jpg");
        File.WriteAllBytes(filenameFrame, bytesJPG);

        contadorFrames++;
    }

    void OnDestroy()
    {
        if (estaGrabandoVideo)
        {
            DetenerGrabacionVideo();
        }
    }
}
