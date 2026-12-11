using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class UnityMcpBridge : MonoBehaviour
{
#if !SINCO_DISTRIBUCION || UNITY_EDITOR
    [Header("Configuración del Servidor")]
    [SerializeField] private int port = 8080;
    
    private static UnityMcpBridge activeInstance;
    private static HttpListener activeListener;

    private HttpListener listener;
    private bool isRunning = false;
    
    // Cola segura para procesar comandos en el hilo principal de Unity
    private readonly ConcurrentQueue<string> commandQueue = new ConcurrentQueue<string>();

    [System.Serializable]
    public class McpCommand
    {
        public string action;       // "create_primitive", "clear_scene", "set_light", "adjust_camera", "mocap_init", "mocap_stop"
        public string shape;        // "Cube", "Sphere", "Cylinder", "Plane", "Capsule"
        public string name;
        public float[] position;    // [x, y, z]
        public float[] rotation;    // [x, y, z]
        public float[] scale;       // [x, y, z]
        public float[] color;       // [r, g, b, a]
        public bool add_physics;
    }

    void Start()
    {
        if (activeInstance != null && activeInstance != this)
        {
            enabled = false;
            return;
        }
        activeInstance = this;
        StartServer();
    }

    private void StartServer()
    {
        // Cerrar cualquier listener huérfano de una ejecución previa en el Editor
        if (activeListener != null)
        {
            try
            {
                activeListener.Stop();
                activeListener.Close();
                activeListener.Abort();
            }
            catch { }
            activeListener = null;
        }

        // Intentar el puerto configurado (8080) y hasta 5 puertos alternativos si otro proceso externo lo ocupa
        for (int offset = 0; offset <= 5; offset++)
        {
            int candidatePort = port + offset;
            try
            {
                listener = new HttpListener();
                listener.Prefixes.Add($"http://localhost:{candidatePort}/execute/");
                listener.Start();
                activeListener = listener;
                isRunning = true;
                port = candidatePort;
                Debug.Log($"<color=green>[Unity MCP]</color> Servidor interactivo iniciado en http://localhost:{port}/execute/");

                // Arrancar el hilo de fondo asíncrono para escuchar peticiones de red
                Task.Run(() => ListenForConnections());
                return;
            }
            catch (Exception)
            {
                try { listener?.Close(); } catch { }
                listener = null;
            }
        }

        Debug.LogWarning($"[Unity MCP] Los puertos {port}..{port + 5} están en uso por otro servicio; el puente MCP queda en espera sin afectar el sistema MoCap.");
    }

    private async Task ListenForConnections()
    {
        while (isRunning && listener.IsListening)
        {
            try
            {
                HttpListenerContext context = await listener.GetContextAsync();
                HttpListenerRequest request = context.Request;
                HttpListenerResponse response = context.Response;

                string responseString = "{\"success\": false, \"error\": \"Method not allowed\"}";
                int statusCode = (int)HttpStatusCode.MethodNotAllowed;

                if (request.HttpMethod == "POST")
                {
                    using (StreamReader reader = new StreamReader(request.InputStream, request.ContentEncoding))
                    {
                        string body = await reader.ReadToEndAsync();
                        
                        // Encolamos el JSON del comando para ser procesado por el hilo principal de Unity
                        commandQueue.Enqueue(body);
                        
                        responseString = "{\"success\": true, \"message\": \"Comando encolado correctamente en Unity\"}";
                        statusCode = (int)HttpStatusCode.OK;
                    }
                }

                byte[] buffer = Encoding.UTF8.GetBytes(responseString);
                response.ContentLength64 = buffer.Length;
                response.ContentType = "application/json";
                response.StatusCode = statusCode;
                response.OutputStream.Write(buffer, 0, buffer.Length);
                response.OutputStream.Close();
            }
            catch (ObjectDisposedException)
            {
                // El listener fue cerrado, salimos de forma normal
                break;
            }
            catch (HttpListenerException)
            {
                // El listener se detuvo al salir de Play Mode
                break;
            }
            catch (Exception e)
            {
                if (isRunning) Debug.LogWarning($"[Unity MCP] Excepción en la escucha TCP: {e.Message}");
                break;
            }
        }
    }

    void Update()
    {
        // Desencolar y ejecutar comandos en el hilo principal de Unity (Update)
        while (commandQueue.TryDequeue(out string jsonCommand))
        {
            try
            {
                ProcessCommand(jsonCommand);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Unity MCP] Error al procesar comando: {e.Message}\nJSON: {jsonCommand}");
            }
        }
    }

    private void ProcessCommand(string json)
    {
        McpCommand cmd = JsonUtility.FromJson<McpCommand>(json);
        if (cmd == null || string.IsNullOrEmpty(cmd.action))
        {
            Debug.LogWarning("[Unity MCP] Recibido JSON inválido o vacío.");
            return;
        }

        Debug.Log($"<color=cyan>[Unity MCP]</color> Ejecutando acción: {cmd.action}");

        switch (cmd.action.ToLower())
        {
            case "create_primitive":
                ExecuteCreatePrimitive(cmd);
                break;
                
            case "clear_scene":
                ExecuteClearScene();
                break;
                
            case "adjust_camera":
                ExecuteAdjustCamera(cmd);
                break;
                
            case "set_light":
                ExecuteSetLight(cmd);
                break;
                
            case "mocap_init":
                ExecuteMocapInit();
                break;
                
            case "mocap_stop":
                ExecuteMocapStop();
                break;

            default:
                Debug.LogWarning($"[Unity MCP] Acción desconocida: {cmd.action}");
                break;
        }
    }

    // --- ACCIÓN: Crear Primitivas con Físicas y Color ---
    private void ExecuteCreatePrimitive(McpCommand cmd)
    {
        PrimitiveType type = PrimitiveType.Cube;
        if (!string.IsNullOrEmpty(cmd.shape))
        {
            if (Enum.TryParse(cmd.shape, true, out PrimitiveType parsedType))
            {
                type = parsedType;
            }
        }

        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = string.IsNullOrEmpty(cmd.name) ? $"IA_{type}" : cmd.name;
        obj.tag = "EditorOnly"; // Etiqueta para limpieza rápida

        // Posición
        if (cmd.position != null && cmd.position.Length == 3)
        {
            obj.transform.position = new Vector3(cmd.position[0], cmd.position[1], cmd.position[2]);
        }
        
        // Rotación
        if (cmd.rotation != null && cmd.rotation.Length == 3)
        {
            obj.transform.rotation = Quaternion.Euler(cmd.rotation[0], cmd.rotation[1], cmd.rotation[2]);
        }

        // Escala
        if (cmd.scale != null && cmd.scale.Length == 3)
        {
            obj.transform.localScale = new Vector3(cmd.scale[0], cmd.scale[1], cmd.scale[2]);
        }

        // Físicas (Rigidbody)
        if (cmd.add_physics)
        {
            obj.AddComponent<Rigidbody>();
        }

        // Color del Material
        if (cmd.color != null && cmd.color.Length >= 3)
        {
            Renderer renderer = obj.GetComponent<Renderer>();
            if (renderer != null)
            {
                Color color = new Color(
                    cmd.color[0], 
                    cmd.color[1], 
                    cmd.color[2], 
                    cmd.color.Length == 4 ? cmd.color[3] : 1.0f
                );
                
                // Usamos material duplicado para evitar sobrescribir el material por defecto de Unity
                renderer.material = new Material(Shader.Find("Standard"));
                renderer.material.color = color;
            }
        }
        
        Debug.Log($"[Unity MCP] Creado objeto {obj.name} en {obj.transform.position}");
    }

    // --- ACCIÓN: Limpiar todos los objetos creados por la IA ---
    private void ExecuteClearScene()
    {
        GameObject[] iaObjects = GameObject.FindGameObjectsWithTag("EditorOnly");
        int count = iaObjects.Length;
        
        foreach (GameObject obj in iaObjects)
        {
            Destroy(obj);
        }
        
        Debug.Log($"[Unity MCP] Escena limpia. Eliminados {count} objetos de la IA.");
    }

    // --- ACCIÓN: Ajustar Posición de la Cámara Principal ---
    private void ExecuteAdjustCamera(McpCommand cmd)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[Unity MCP] No se encontró la Cámara Principal ('MainCamera') en la escena.");
            return;
        }

        if (cmd.position != null && cmd.position.Length == 3)
        {
            cam.transform.position = new Vector3(cmd.position[0], cmd.position[1], cmd.position[2]);
        }

        if (cmd.rotation != null && cmd.rotation.Length == 3)
        {
            cam.transform.rotation = Quaternion.Euler(cmd.rotation[0], cmd.rotation[1], cmd.rotation[2]);
        }
        
        Debug.Log($"[Unity MCP] Cámara ajustada a la posición: {cam.transform.position}");
    }

    // --- ACCIÓN: Modificar o crear Luces ---
    private void ExecuteSetLight(McpCommand cmd)
    {
        GameObject lightObj = GameObject.Find("IA_Light");
        Light lightComp;

        if (lightObj == null)
        {
            lightObj = new GameObject("IA_Light");
            lightObj.tag = "EditorOnly";
            lightComp = lightObj.AddComponent<Light>();
            lightComp.type = LightType.Directional;
        }
        else
        {
            lightComp = lightObj.GetComponent<Light>();
        }

        if (cmd.position != null && cmd.position.Length == 3)
            lightObj.transform.position = new Vector3(cmd.position[0], cmd.position[1], cmd.position[2]);

        if (cmd.rotation != null && cmd.rotation.Length == 3)
            lightObj.transform.rotation = Quaternion.Euler(cmd.rotation[0], cmd.rotation[1], cmd.rotation[2]);

        if (cmd.color != null && cmd.color.Length >= 3)
        {
            lightComp.color = new Color(cmd.color[0], cmd.color[1], cmd.color[2]);
        }

        Debug.Log($"[Unity MCP] Luz configurada en la escena.");
    }

    // --- ACCIONES ESPECÍFICAS DE TESIS MOCAP ---
    private void ExecuteMocapInit()
    {
        // Enlazar con el proyecto MoCap (13 sensores, receptor ESP32, etc.)
        Debug.Log("<color=orange>[Tesis MoCap]</color> Solicitud de inicio de captura MoCap recibida.");
        // Intentar invocar dinámicamente un método del script "Conexion" o similar si existe en el proyecto
        GameObject conexionObj = GameObject.Find("Conexion") ?? GameObject.Find("MoCapController") ?? GameObject.Find("ReceptorESP32");
        if (conexionObj != null)
        {
            // Intentar invocar un método 'IniciarConexion' o 'IniciarCaptura' por reflexión
            conexionObj.SendMessage("IniciarConexion", SendMessageOptions.DontRequireReceiver);
            conexionObj.SendMessage("StartCapture", SendMessageOptions.DontRequireReceiver);
            Debug.Log("[Tesis MoCap] Invocados métodos de inicio en el controlador MoCap.");
        }
        else
        {
            Debug.LogWarning("[Tesis MoCap] No se localizó un GameObject controlador del MoCap activo para conectarse.");
        }
    }

    private void ExecuteMocapStop()
    {
        Debug.Log("<color=orange>[Tesis MoCap]</color> Solicitud de parada de captura MoCap recibida.");
        GameObject conexionObj = GameObject.Find("Conexion") ?? GameObject.Find("MoCapController") ?? GameObject.Find("ReceptorESP32");
        if (conexionObj != null)
        {
            conexionObj.SendMessage("DetenerConexion", SendMessageOptions.DontRequireReceiver);
            conexionObj.SendMessage("StopCapture", SendMessageOptions.DontRequireReceiver);
            Debug.Log("[Tesis MoCap] Invocados métodos de detención en el controlador MoCap.");
        }
    }

    private void StopServer()
    {
        isRunning = false;
        if (listener != null)
        {
            try
            {
                listener.Stop();
                listener.Close();
                listener.Abort();
            }
            catch { }
            if (activeListener == listener) activeListener = null;
            listener = null;
        }
        if (activeInstance == this) activeInstance = null;
    }

    void OnDisable()
    {
        StopServer();
    }

    void OnApplicationQuit()
    {
        StopServer();
    }

    void OnDestroy()
    {
        StopServer();
    }
#endif
}
