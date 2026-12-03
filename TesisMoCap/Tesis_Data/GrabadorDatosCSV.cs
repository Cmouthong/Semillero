using UnityEngine;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// Script especializado para calcular y grabar los ángulos articulares críticos del pedaleo.
/// Registra dinámicamente las rotaciones globales en ángulos de Euler de cada sensor inercial activo
/// del traje junto con las 7 columnas originales para lograr una captura de movimiento de alta fidelidad.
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
    private List<string> lineasCSV = new List<string>();
    
    void Start()
    {
        if (animator == null) animator = GetComponent<Animator>();
        AutoDetectarReferencias();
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
    private List<ColumnaAngulo> columnasAngulosActivas = new List<ColumnaAngulo>();
    private List<SensorSlot> slotsSensoresActivos = new List<SensorSlot>();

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
    private bool TieneSensorActivoYTransmitiendo(HumanBodyBones bone, string palabraClave)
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
                // Si el sistema de conexión está presente en la escena, verificar transmisión en vivo
                if (sistemaConexion != null)
                {
                    if (sistemaConexion.SensoresActivos != null &&
                        sistemaConexion.SensoresActivos.TryGetValue(mac, out IMUData datos) &&
                        datos != null)
                    {
                        if (sistemaConexion.UltimaVezVisto != null &&
                            sistemaConexion.UltimaVezVisto.TryGetValue(mac, out float ultimaVez))
                        {
                            // Activo si ha enviado paquetes en los últimos 5 segundos
                            if (Time.time - ultimaVez < 5.0f) return true;
                            else return false;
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
        lineasCSV.Clear(); // Borrar búfer anterior
        columnasAngulosActivas.Clear();
        slotsSensoresActivos.Clear();

        // 1. Filtrar dinámicamente y agregar solo las articulaciones que tengan sus dos sensores componentes activos y transmitiendo
        bool tieneCaderaIzq = TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftUpperLeg, "muslo i");
        if (tieneCaderaIzq)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Cadera_Izq(deg)",
                calcular = () => CalcularAnguloCadera(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg)
            });
        }

        bool tieneCaderaDer = TieneSensorActivoYTransmitiendo(HumanBodyBones.RightUpperLeg, "muslo d");
        if (tieneCaderaDer)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Cadera_Der(deg)",
                calcular = () => CalcularAnguloCadera(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg)
            });
        }

        // Rodilla requiere estrictamente AMBOS sensores: Muslo (UpperLeg) Y Pierna/Tibia (LowerLeg)
        if (TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftUpperLeg, "muslo i") && TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftLowerLeg, "pierna i"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Rodilla_Izq(deg)",
                calcular = () => CalcularAnguloRodilla(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot)
            });
        }

        // Tobillo requiere estrictamente AMBOS sensores: Pierna/Tibia (LowerLeg) Y Pie (Foot)
        if (TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftLowerLeg, "pierna i") && TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftFoot, "pie i"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Tobillo_Izq(deg)",
                calcular = () => CalcularAnguloTobillo(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes)
            });
        }

        if (TieneSensorActivoYTransmitiendo(HumanBodyBones.RightUpperLeg, "muslo d") && TieneSensorActivoYTransmitiendo(HumanBodyBones.RightLowerLeg, "pierna d"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Rodilla_Der(deg)",
                calcular = () => CalcularAnguloRodilla(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot)
            });
        }

        if (TieneSensorActivoYTransmitiendo(HumanBodyBones.RightLowerLeg, "pierna d") && TieneSensorActivoYTransmitiendo(HumanBodyBones.RightFoot, "pie d"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Tobillo_Der(deg)",
                calcular = () => CalcularAnguloTobillo(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes)
            });
        }

        if (TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftUpperArm, "brazo i"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Hombro_Izq(deg)",
                calcular = () => CalcularAnguloHombro(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm)
            });
        }

        // Codo requiere estrictamente AMBOS sensores: Brazo (UpperArm) Y Antebrazo (LowerArm)
        if (TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftUpperArm, "brazo i") && TieneSensorActivoYTransmitiendo(HumanBodyBones.LeftLowerArm, "antebrazo i"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Codo_Izq(deg)",
                calcular = () => CalcularAnguloCodo(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand)
            });
        }

        if (TieneSensorActivoYTransmitiendo(HumanBodyBones.RightUpperArm, "brazo d"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Hombro_Der(deg)",
                calcular = () => CalcularAnguloHombro(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm)
            });
        }

        if (TieneSensorActivoYTransmitiendo(HumanBodyBones.RightUpperArm, "brazo d") && TieneSensorActivoYTransmitiendo(HumanBodyBones.RightLowerArm, "antebrazo d"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Codo_Der(deg)",
                calcular = () => CalcularAnguloCodo(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand)
            });
        }

        // 2. Extraer únicamente los sensores físicos que tengan MAC válida asignada Y que estén transmitiendo activamente
        if (configuracionSensores != null && configuracionSensores.sensores != null)
        {
            foreach (var slot in configuracionSensores.sensores)
            {
                if (slot == null) continue;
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
                                }
                            }
                            else
                            {
                                slotsSensoresActivos.Add(slot);
                            }
                        }
                    }
                    else
                    {
                        slotsSensoresActivos.Add(slot);
                    }
                }
            }
        }

        // 3. Generar la cabecera dinámica
        System.Text.StringBuilder sbCabecera = new System.Text.StringBuilder("Tiempo(s)");
        foreach (var ang in columnasAngulosActivas)
        {
            sbCabecera.Append(",");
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
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append(tiempoActual.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));

        // 1. Agregar únicamente los ángulos de articulaciones con sensores activos
        foreach (var ang in columnasAngulosActivas)
        {
            float valor = ang.calcular();
            sb.Append(",");
            sb.Append(valor.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
        }

        // 2. Agregar rotaciones de Euler únicamente para sensores físicos activos
        foreach (var slot in slotsSensoresActivos)
        {
            string macLimpia = (slot.MacAddress != null) ? slot.MacAddress.Trim().ToUpper() : "";
            float ex = 0f, ey = 0f, ez = 0f;

            if (sistemaConexion != null && sistemaConexion.SensoresActivos.TryGetValue(macLimpia, out IMUData datos) && datos != null)
            {
                Quaternion rotacionSensor = new Quaternion(datos.qx, datos.qy, datos.qz, datos.qw);
                Vector3 euler = rotacionSensor.eulerAngles;
                ex = euler.x;
                ey = euler.y;
                ez = euler.z;
            }

            sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, ",{0:F2},{1:F2},{2:F2}", ex, ey, ez));
        }

        lineasCSV.Add(sb.ToString());
    }
    
    // --- MÉTODOS DE CÁLCULO GEOMÉTRICO TRIDIMENSIONAL VECTORIAL ---

    /// <summary>
    /// Calcula la flexión de rodilla midiendo el ángulo entre el vector del muslo y el vector de la pierna.
    /// </summary>
    private float CalcularAnguloRodilla(HumanBodyBones huesoMuslo, HumanBodyBones huesoPierna, HumanBodyBones huesoPie)
    {
        Transform tMuslo = animator.GetBoneTransform(huesoMuslo);
        Transform tPierna = animator.GetBoneTransform(huesoPierna);
        Transform tPie = animator.GetBoneTransform(huesoPie);
        
        if (tMuslo == null || tPierna == null || tPie == null) return 0f;
        
        // Vectores de dirección en el espacio 3D
        Vector3 vectorMuslo = tPierna.position - tMuslo.position; // De la articulación de cadera a rodilla
        Vector3 vectorPierna = tPie.position - tPierna.position;  // De la rodilla al tobillo
        
        // Retorna el ángulo entre los dos segmentos del esqueleto (cerca de 180 en extensión total)
        return Vector3.Angle(vectorMuslo, vectorPierna);
    }
    
    /// <summary>
    /// Calcula la flexión de cadera (ángulo entre abdomen y pierna superior).
    /// </summary>
    private float CalcularAnguloCadera(HumanBodyBones espalda, HumanBodyBones cadera, HumanBodyBones muslo, HumanBodyBones rodilla)
    {
        Transform tEspalda = animator.GetBoneTransform(espalda);
        Transform tCadera = animator.GetBoneTransform(cadera);
        Transform tMuslo = animator.GetBoneTransform(muslo);
        Transform tRodilla = animator.GetBoneTransform(rodilla);
        
        if (tEspalda == null || tCadera == null || tMuslo == null || tRodilla == null) return 0f;
        
        Vector3 vectorTorso = tCadera.position - tEspalda.position; // Vector que baja a lo largo del abdomen
        Vector3 vectorMuslo = tRodilla.position - tMuslo.position;  // Vector a lo largo del muslo
        
        return Vector3.Angle(vectorTorso, vectorMuslo);
    }

    /// <summary>
    /// Calcula el ángulo de tobillo (flexión entre la espinilla y el pie).
    /// </summary>
    private float CalcularAnguloTobillo(HumanBodyBones pierna, HumanBodyBones pie, HumanBodyBones dedos)
    {
        Transform tPierna = animator.GetBoneTransform(pierna);
        Transform tPie = animator.GetBoneTransform(pie);
        Transform tDedos = animator.GetBoneTransform(dedos);
        
        if (tPierna == null || tPie == null) return 0f;
        
        Vector3 segmentoTibia = tPie.position - tPierna.position; // Vector que baja de la rodilla al tobillo
        
        Vector3 segmentoPie;
        if (tDedos != null)
        {
            segmentoPie = tDedos.position - tPie.position; // Vector del tobillo a la punta del pie
        }
        else
        {
            // Fallback: Si no tiene dedos configurados, usamos la dirección de avance local del pie
            segmentoPie = tPie.forward;
        }
        
        // Ángulo interno del tobillo (típicamente entre 90 y 110 grados en reposo)
        return Vector3.Angle(segmentoTibia, segmentoPie);
    }

    /// <summary>
    /// Calculates the elbow angle (flexion between the upper arm and lower arm).
    /// </summary>
    private float CalcularAnguloCodo(HumanBodyBones upperArm, HumanBodyBones lowerArm, HumanBodyBones hand)
    {
        Transform tUpperArm = animator.GetBoneTransform(upperArm);
        Transform tLowerArm = animator.GetBoneTransform(lowerArm);
        Transform tHand = animator.GetBoneTransform(hand);
        
        if (tUpperArm == null || tLowerArm == null || tHand == null) return 0f;
        
        Vector3 vectorUpperArm = tLowerArm.position - tUpperArm.position;
        Vector3 vectorLowerArm = tHand.position - tLowerArm.position;
        
        return Vector3.Angle(vectorUpperArm, vectorLowerArm);
    }

    /// <summary>
    /// Calculates the shoulder angle (abduction/flexion relative to the spine vertical).
    /// </summary>
    private float CalcularAnguloHombro(HumanBodyBones spine, HumanBodyBones hips, HumanBodyBones upperArm, HumanBodyBones lowerArm)
    {
        Transform tSpine = animator.GetBoneTransform(spine);
        Transform tHips = animator.GetBoneTransform(hips);
        Transform tUpperArm = animator.GetBoneTransform(upperArm);
        Transform tLowerArm = animator.GetBoneTransform(lowerArm);
        
        if (tSpine == null || tHips == null || tUpperArm == null || tLowerArm == null) return 0f;
        
        Vector3 vectorTorso = tSpine.position - tHips.position; // Torso vertical
        Vector3 vectorArm = tLowerArm.position - tUpperArm.position; // Brazo
        
        return Vector3.Angle(vectorTorso, vectorArm);
    }
}
