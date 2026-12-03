using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// Script especializado para calcular y grabar los ángulos articulares críticos del pedaleo.
/// Registra dinámicamente las rotaciones globales en ángulos de Euler de cada sensor inercial activo
/// del traje junto con las columnas articulares para lograr una captura de movimiento de alta fidelidad.
/// Optimizado para cero asignaciones innecesarias por fotograma (StringBuilder reutilizado y caché de Transforms).
/// </summary>
public class GrabadorDatosCSV : MonoBehaviour
{
    [Header("Referencias Biomecánicas")]
    [Tooltip("El Animator del modelo 3D (el Avatar) para leer sus huesos")]
    public Animator animator;
    
    [Tooltip("Texto del botón para indicar si está grabando (Opcional)")]
    public TMPro.TextMeshProUGUI textoBotonGrabacion;

    [Header("Configuración del Traje (Dinámica)")]
    [Tooltip("La configuración de sensores del traje para detectar MACs asignadas")]
    public SensorConfig configuracionSensores;

    [Tooltip("El script de conexión para leer el estado del traje en tiempo real")]
    public Conexion sistemaConexion;

    [Header("Estado de Grabación")]
    public bool estaGrabando = false;
    private float tiempoInicioGrabacion = 0f;
    private string timestampSesionActual = "";
    
    // Lista para almacenar las filas del CSV en memoria RAM (evita stuttering a 60 FPS)
    private readonly List<string> lineasCSV = new List<string>(4096);
    private readonly StringBuilder sbFrame = new StringBuilder(512);
    private readonly Dictionary<HumanBodyBones, Transform> cacheHuesos = new Dictionary<HumanBodyBones, Transform>();
    
    void Start()
    {
        if (animator == null) animator = GetComponent<Animator>();
        AutoDetectarReferencias();
        CachearTransformsHuesos();
    }

    private void CachearTransformsHuesos()
    {
        if (animator == null || !animator.isHuman) return;
        cacheHuesos.Clear();
        foreach (HumanBodyBones bone in System.Enum.GetValues(typeof(HumanBodyBones)))
        {
            if (bone != HumanBodyBones.LastBone)
            {
                Transform t = animator.GetBoneTransform(bone);
                if (t != null) cacheHuesos[bone] = t;
            }
        }
    }

    private Transform ObtenerTransformHueso(HumanBodyBones bone)
    {
        if (cacheHuesos.TryGetValue(bone, out Transform t) && t != null) return t;
        if (animator != null)
        {
            t = animator.GetBoneTransform(bone);
            if (t != null) cacheHuesos[bone] = t;
            return t;
        }
        return null;
    }

    private void AutoDetectarReferencias()
    {
        if (sistemaConexion == null)
        {
            sistemaConexion = FindAnyObjectByType<Conexion>();
        }
        if (sistemaConexion != null)
        {
            if (configuracionSensores == null)
            {
                configuracionSensores = sistemaConexion.configuracionSensores;
            }
        }
    }
    
    /// <summary>
    /// Alterna entre Iniciar y Detener la grabación de datos y gestiona el guardado automático.
    /// </summary>
    public void ToggleGrabacion()
    {
        if (estaGrabando)
        {
            DetenerGrabacion();
        }
        else
        {
            IniciarGrabacion();
        }
    }
    
    private struct ColumnaAngulo
    {
        public string nombre;
        public System.Func<float> calcular;
    }
    private readonly List<ColumnaAngulo> columnasAngulosActivas = new List<ColumnaAngulo>();
    private readonly List<SensorSlot> slotsSensoresActivos = new List<SensorSlot>();
    private readonly List<string> macsSensoresActivos = new List<string>();

    private HumanBodyBones MapearNombreAHueso(string nombre)
    {
        if (string.IsNullOrEmpty(nombre)) return HumanBodyBones.LastBone;
        nombre = nombre.ToLower().Trim();
        
        if (nombre.Contains("cintura") || nombre.Contains("cadera") || nombre.Contains("pelvis")) return HumanBodyBones.Hips;
        if (nombre.Contains("espalda") || nombre.Contains("columna") || nombre.Contains("lumbares")) return HumanBodyBones.Spine;
        if (nombre.Contains("pecho") || nombre.Contains("torso") || nombre.Contains("esternon")) return HumanBodyBones.Chest;
        if (nombre.Contains("cabeza") || nombre.Contains("craneo") || nombre.Contains("cuello")) return HumanBodyBones.Head;
        
        if (nombre.Contains("antebrazo derecho") || nombre.Contains("antebrazo d") || nombre.Contains("codo d")) return HumanBodyBones.RightLowerArm;
        if (nombre.Contains("antebrazo izquierdo") || nombre.Contains("antebrazo i") || nombre.Contains("codo i")) return HumanBodyBones.LeftLowerArm;

        if (nombre.Contains("brazo derecho") || nombre.Contains("brazo d") || nombre.Contains("hombro d")) return HumanBodyBones.RightUpperArm;
        if (nombre.Contains("brazo izquierdo") || nombre.Contains("brazo i") || nombre.Contains("hombro i")) return HumanBodyBones.LeftUpperArm;

        if (nombre.Contains("mano derecha") || nombre.Contains("mano d") || nombre.Contains("muñeca d")) return HumanBodyBones.RightHand;
        if (nombre.Contains("mano izquierdo") || nombre.Contains("mano i") || nombre.Contains("mano izquierda") || nombre.Contains("muñeca i")) return HumanBodyBones.LeftHand;
        
        if (nombre.Contains("muslo derecho") || nombre.Contains("muslo d") || nombre.Contains("pierna d superior")) return HumanBodyBones.RightUpperLeg;
        if (nombre.Contains("muslo izquierdo") || nombre.Contains("muslo i") || nombre.Contains("pierna i superior")) return HumanBodyBones.LeftUpperLeg;

        if (nombre.Contains("pierna derecha") || nombre.Contains("pierna d") || nombre.Contains("rodilla d") || nombre.Contains("canilla d") || nombre.Contains("tibia d") || nombre.Contains("tivia d") || nombre.Contains("tibia derecha") || nombre.Contains("tivia derecha")) return HumanBodyBones.RightLowerLeg;
        if (nombre.Contains("pierna izquierda") || nombre.Contains("pierna i") || nombre.Contains("rodilla i") || nombre.Contains("canilla i") || nombre.Contains("tibia i") || nombre.Contains("tivia i") || nombre.Contains("tibia izquierda") || nombre.Contains("tivia izquierda")) return HumanBodyBones.LeftLowerLeg;

        if (nombre.Contains("pie derecho") || nombre.Contains("pie d") || nombre.Contains("tobillo d")) return HumanBodyBones.RightFoot;
        if (nombre.Contains("pie izquierdo") || nombre.Contains("pie i") || nombre.Contains("tobillo i")) return HumanBodyBones.LeftFoot;

        return HumanBodyBones.LastBone;
    }

    /// <summary>
    /// Verifica si un hueso tiene un sensor configurado y que dicho sensor esté transmitiendo datos en tiempo real.
    /// Para articulaciones biomecánicas (como rodilla, tobillo y codo), ambos sensores componentes deben estar activos.
    /// </summary>
    public bool TieneSensorActivoYTransmitiendo(HumanBodyBones bone, string palabraClave)
    {
        if (configuracionSensores == null || configuracionSensores.sensores == null || configuracionSensores.sensores.Count == 0)
        {
            return false;
        }

        foreach (var slot in configuracionSensores.sensores)
        {
            if (slot == null) continue;
            string mac = (slot.MacAddress != null) ? slot.MacAddress.Trim().ToUpper() : "";
            if (string.IsNullOrEmpty(mac) || mac.Contains("INGRESE") || mac.Contains("MAC")) continue;

            bool coincide = (slot.HuesoAsociado == bone) ||
                            (slot.HuesoAsociado == HumanBodyBones.LastBone && !string.IsNullOrEmpty(slot.Nombre) && slot.Nombre.ToLower().Contains(palabraClave.ToLower())) ||
                            (!string.IsNullOrEmpty(slot.Nombre) && MapearNombreAHueso(slot.Nombre) == bone);

            if (coincide)
            {
                if (sistemaConexion != null)
                {
                    if (sistemaConexion.SensoresActivos != null &&
                        sistemaConexion.SensoresActivos.TryGetValue(mac, out IMUData datos) &&
                        datos != null)
                    {
                        if (sistemaConexion.UltimaVezVisto != null &&
                            sistemaConexion.UltimaVezVisto.TryGetValue(mac, out float ultimaVez))
                        {
                            return (Time.time - ultimaVez < 5.0f);
                        }
                        return true;
                    }
                    return false;
                }
                return true;
            }
        }
        return false;
    }

    public void IniciarGrabacion()
    {
        AutoDetectarReferencias();
        if (cacheHuesos.Count == 0) CachearTransformsHuesos();

        if (animator == null || !animator.isHuman)
        {
            UnityEngine.Debug.LogError("<color=red>[CSV]</color> No se encontró un Animator Humanoid para extraer los huesos.");
            return;
        }

        // Garantizar que GrabadorVideoMoCap exista en la escena de forma 100% automática
        if (GrabadorVideoMoCap.Instancia == null)
        {
            gameObject.AddComponent<GrabadorVideoMoCap>();
        }
        
        estaGrabando = true;
        tiempoInicioGrabacion = Time.time;
        lineasCSV.Clear();
        columnasAngulosActivas.Clear();
        slotsSensoresActivos.Clear();
        macsSensoresActivos.Clear();

        // 1. Filtrar dinámicamente y agregar solo las articulaciones que tengan sus sensores componentes activos y transmitiendo
        bool tieneCaderaIzq = TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftUpperLeg, "muslo i");
        if (tieneCaderaIzq)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo {
                nombre = "Cadera_Izq(deg)",
                calcular = () => CalcularAnguloCadera(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg)
            });
        }

        bool tieneCaderaDer = TieneSensorActivoYTransmitiendo(HumanBodyBones.RightUpperLeg, "muslo d");
        if (tieneCaderaDer)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo {
                nombre = "Cadera_Der(deg)",
                calcular = () => CalcularAnguloCadera(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg)
            });
        }

        bool tieneRodillaIzq = tieneCaderaIzq && TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftLowerLeg, "pierna i");
        if (tieneRodillaIzq)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo {
                nombre = "Rodilla_Izq(deg)",
                calcular = () => CalcularAnguloRodilla(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot)
            });
        }

        bool tieneRodillaDer = tieneCaderaDer && TieneSensorActivoYTransmitiendo(HumanBodyBones.RightLowerLeg, "pierna d");
        if (tieneRodillaDer)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo {
                nombre = "Rodilla_Der(deg)",
                calcular = () => CalcularAnguloRodilla(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot)
            });
        }

        bool tieneTobilloIzq = TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftLowerLeg, "pierna i") &&
                               TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftFoot, "pie i");
        if (tieneTobilloIzq)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo {
                nombre = "Tobillo_Izq(deg)",
                calcular = () => CalcularAnguloTobillo(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes)
            });
        }

        bool tieneTobilloDer = TieneSensorActivoYTransmitiendo(HumanBodyBones.RightLowerLeg, "pierna d") &&
                               TieneSensorActivoYTransmitiendo(HumanBodyBones.RightFoot, "pie d");
        if (tieneTobilloDer)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo {
                nombre = "Tobillo_Der(deg)",
                calcular = () => CalcularAnguloTobillo(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes)
            });
        }

        bool tieneHombroIzq = TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftUpperArm, "brazo i");
        if (tieneHombroIzq)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo {
                nombre = "Hombro_Izq(deg)",
                calcular = () => CalcularAnguloHombro(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm)
            });
        }

        bool tieneHombroDer = TieneSensorActivoYTransmitiendo(HumanBodyBones.RightUpperArm, "brazo d");
        if (tieneHombroDer)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo {
                nombre = "Hombro_Der(deg)",
                calcular = () => CalcularAnguloHombro(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm)
            });
        }

        bool tieneCodoIzq = tieneHombroIzq && TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftLowerArm, "antebrazo i");
        if (tieneCodoIzq)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo {
                nombre = "Codo_Izq(deg)",
                calcular = () => CalcularAnguloCodo(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand)
            });
        }

        bool tieneCodoDer = tieneHombroDer && TieneSensorActivoYTransmitiendo(HumanBodyBones.RightLowerArm, "antebrazo d");
        if (tieneCodoDer)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo {
                nombre = "Codo_Der(deg)",
                calcular = () => CalcularAnguloCodo(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand)
            });
        }

        // 2. Filtrar dinámicamente los sensores físicos que están realmente activos y transmitiendo
        if (configuracionSensores != null && configuracionSensores.sensores != null)
        {
            foreach (var slot in configuracionSensores.sensores)
            {
                if (slot == null || string.IsNullOrEmpty(slot.Nombre)) continue;
                string mac = (slot.MacAddress != null) ? slot.MacAddress.Trim().ToUpper() : "";
                if (!string.IsNullOrEmpty(mac) && !mac.Contains("INGRESE") && !mac.Contains("MAC"))
                {
                    if (sistemaConexion != null)
                    {
                        if (sistemaConexion.SensoresActivos != null &&
                            sistemaConexion.SensoresActivos.TryGetValue(mac, out IMUData d) &&
                            d != null)
                        {
                            if (sistemaConexion.UltimaVezVisto != null &&
                                sistemaConexion.UltimaVezVisto.TryGetValue(mac, out float uVez))
                            {
                                if (Time.time - uVez < 5.0f)
                                {
                                    slotsSensoresActivos.Add(slot);
                                    macsSensoresActivos.Add(mac);
                                }
                            }
                            else
                            {
                                slotsSensoresActivos.Add(slot);
                                macsSensoresActivos.Add(mac);
                            }
                        }
                    }
                    else
                    {
                        slotsSensoresActivos.Add(slot);
                        macsSensoresActivos.Add(mac);
                    }
                }
            }
        }

        // 3. Generar la cabecera dinámica
        StringBuilder sbCabecera = new StringBuilder("Tiempo(s)");
        foreach (var ang in columnasAngulosActivas)
        {
            sbCabecera.Append(',');
            sbCabecera.Append(ang.nombre);
        }
        foreach (var slot in slotsSensoresActivos)
        {
            string nombreSensor = slot.Nombre.Trim().Replace(" ", "_").Replace(",", "");
            sbCabecera.Append($",{nombreSensor}_EulerX(deg),{nombreSensor}_EulerY(deg),{nombreSensor}_EulerZ(deg)");
        }

        lineasCSV.Add(sbCabecera.ToString());
        
        timestampSesionActual = System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");

        // Iniciar simultáneamente la grabación de video del modelo 3D
        if (GrabadorVideoMoCap.Instancia != null)
        {
            GrabadorVideoMoCap.Instancia.IniciarGrabacionVideo(timestampSesionActual);
        }

        if (textoBotonGrabacion != null) textoBotonGrabacion.text = "Detener Grabación";
        UnityEngine.Debug.Log($"<color=red>● [CSV & VIDEO]</color> Grabación INICIADA ({columnasAngulosActivas.Count} articulaciones y {slotsSensoresActivos.Count} sensores físicos detectados)...");
    }
    
    public void DetenerGrabacion()
    {
        if (!estaGrabando) return;

        estaGrabando = false;
        if (textoBotonGrabacion != null)
        {
            textoBotonGrabacion.text = "Creando video...";
            var boton = textoBotonGrabacion.GetComponentInParent<UnityEngine.UI.Button>();
            if (boton != null) boton.interactable = false;
        }
        UnityEngine.Debug.Log("<color=yellow>■ [CSV & VIDEO]</color> Grabación DETENIDA.");

        // Detener la grabación de video
        if (GrabadorVideoMoCap.Instancia != null)
        {
            GrabadorVideoMoCap.Instancia.DetenerGrabacionVideo();
        }

        // Guardar automáticamente a disco al detener la grabación y emitir log explicativo
        GuardarDatosEnCSVInternal();
    }
    
    /// <summary>
    /// Escribe los datos que están en memoria al disco duro de manera pública.
    /// </summary>
    public void GuardarDatosEnCSV()
    {
        if (estaGrabando)
        {
            DetenerGrabacion();
        }
        else
        {
            GuardarDatosEnCSVInternal();
        }
    }

    /// <summary>
    /// Lógica interna para la exportación y validación del archivo CSV en disco.
    /// </summary>
    private void GuardarDatosEnCSVInternal()
    {
        if (lineasCSV.Count <= 1)
        {
            UnityEngine.Debug.LogWarning("<color=red>[CSV]</color> ¡No se pudo crear ni guardar el archivo CSV! Razón: No hay datos suficientes registrados (el búfer está vacío).");
            return;
        }
        
        string carpetaDestino = Path.Combine(Application.dataPath, "../Registros_MoCap/CSV_Referencias");
        carpetaDestino = Path.GetFullPath(carpetaDestino);
        
        try
        {
            if (!Directory.Exists(carpetaDestino))
            {
                Directory.CreateDirectory(carpetaDestino);
            }
            
            string fechaHora = string.IsNullOrEmpty(timestampSesionActual) ? System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") : timestampSesionActual;
            string rutaArchivo = Path.Combine(carpetaDestino, $"AnalisisPedaleo_{fechaHora}.csv");
            
            File.WriteAllLines(rutaArchivo, lineasCSV);
            UnityEngine.Debug.Log($"<color=green>[OK] [CSV]</color> ¡Archivo CSV CREADO y GUARDADO con éxito! Ruta física: <b>{rutaArchivo}</b>");
            
            // Limpiamos la memoria tras guardar exitosamente para no duplicar datos
            lineasCSV.Clear();
        }
        catch (System.Exception e)
        {
            UnityEngine.Debug.LogError($"<color=red>[CSV]</color> ¡No se pudo guardar el archivo CSV en el disco! Error físico: {e.Message}");
        }
    }
    
    void Update()
    {
        if (estaGrabando)
        {
            RegistrarFrame();
        }
    }
    
    private void RegistrarFrame()
    {
        float tiempoActual = Time.time - tiempoInicioGrabacion;
        sbFrame.Clear();
        sbFrame.Append(tiempoActual.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));

        // 1. Agregar únicamente los ángulos de articulaciones con sensores activos
        for (int i = 0; i < columnasAngulosActivas.Count; i++)
        {
            float valor = columnasAngulosActivas[i].calcular();
            sbFrame.Append(',');
            sbFrame.Append(valor.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
        }

        // 2. Agregar rotaciones de Euler únicamente para sensores físicos activos (MACs cacheadas)
        for (int i = 0; i < macsSensoresActivos.Count; i++)
        {
            string macLimpia = macsSensoresActivos[i];
            float ex = 0f, ey = 0f, ez = 0f;

            if (sistemaConexion != null && sistemaConexion.SensoresActivos.TryGetValue(macLimpia, out IMUData datos) && datos != null)
            {
                Quaternion rotacionSensor = new Quaternion(datos.qx, datos.qy, datos.qz, datos.qw);
                Vector3 euler = rotacionSensor.eulerAngles;
                ex = euler.x;
                ey = euler.y;
                ez = euler.z;
            }

            sbFrame.Append(',');
            sbFrame.Append(ex.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            sbFrame.Append(',');
            sbFrame.Append(ey.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            sbFrame.Append(',');
            sbFrame.Append(ez.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
        }

        lineasCSV.Add(sbFrame.ToString());
    }
    
    // --- MÉTODOS DE CÁLCULO GEOMÉTRICO TRIDIMENSIONAL VECTORIAL ---

    private float CalcularAnguloRodilla(HumanBodyBones huesoMuslo, HumanBodyBones huesoPierna, HumanBodyBones huesoPie)
    {
        Transform tMuslo = ObtenerTransformHueso(huesoMuslo);
        Transform tPierna = ObtenerTransformHueso(huesoPierna);
        Transform tPie = ObtenerTransformHueso(huesoPie);
        
        if (tMuslo == null || tPierna == null || tPie == null) return 0f;
        
        Vector3 vectorMuslo = tPierna.position - tMuslo.position;
        Vector3 vectorPierna = tPie.position - tPierna.position;
        
        return Vector3.Angle(vectorMuslo, vectorPierna);
    }
    
    private float CalcularAnguloCadera(HumanBodyBones espalda, HumanBodyBones cadera, HumanBodyBones muslo, HumanBodyBones rodilla)
    {
        Transform tEspalda = ObtenerTransformHueso(espalda);
        Transform tCadera = ObtenerTransformHueso(cadera);
        Transform tMuslo = ObtenerTransformHueso(muslo);
        Transform tRodilla = ObtenerTransformHueso(rodilla);
        
        if (tEspalda == null || tCadera == null || tMuslo == null || tRodilla == null) return 0f;
        
        Vector3 vectorTorso = tCadera.position - tEspalda.position;
        Vector3 vectorMuslo = tRodilla.position - tMuslo.position;
        
        return Vector3.Angle(vectorTorso, vectorMuslo);
    }

    private float CalcularAnguloTobillo(HumanBodyBones pierna, HumanBodyBones pie, HumanBodyBones dedos)
    {
        Transform tPierna = ObtenerTransformHueso(pierna);
        Transform tPie = ObtenerTransformHueso(pie);
        Transform tDedos = ObtenerTransformHueso(dedos);
        
        if (tPierna == null || tPie == null) return 0f;
        
        Vector3 segmentoTibia = tPie.position - tPierna.position;
        Vector3 segmentoPie = (tDedos != null) ? (tDedos.position - tPie.position) : tPie.forward;
        
        return Vector3.Angle(segmentoTibia, segmentoPie);
    }

    private float CalcularAnguloCodo(HumanBodyBones upperArm, HumanBodyBones lowerArm, HumanBodyBones hand)
    {
        Transform tUpperArm = ObtenerTransformHueso(upperArm);
        Transform tLowerArm = ObtenerTransformHueso(lowerArm);
        Transform tHand = ObtenerTransformHueso(hand);
        
        if (tUpperArm == null || tLowerArm == null || tHand == null) return 0f;
        
        Vector3 vectorUpperArm = tLowerArm.position - tUpperArm.position;
        Vector3 vectorLowerArm = tHand.position - tLowerArm.position;
        
        return Vector3.Angle(vectorUpperArm, vectorLowerArm);
    }

    private float CalcularAnguloHombro(HumanBodyBones spine, HumanBodyBones hips, HumanBodyBones upperArm, HumanBodyBones lowerArm)
    {
        Transform tSpine = ObtenerTransformHueso(spine);
        Transform tHips = ObtenerTransformHueso(hips);
        Transform tUpperArm = ObtenerTransformHueso(upperArm);
        Transform tLowerArm = ObtenerTransformHueso(lowerArm);
        
        if (tSpine == null || tHips == null || tUpperArm == null || tLowerArm == null) return 0f;
        
        Vector3 vectorTorso = tSpine.position - tHips.position;
        Vector3 vectorArm = tLowerArm.position - tUpperArm.position;
        
        return Vector3.Angle(vectorTorso, vectorArm);
    }
}
