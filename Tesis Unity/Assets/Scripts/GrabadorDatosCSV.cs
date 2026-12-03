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

    private bool TieneSensorConfigurado(HumanBodyBones bone, string palabraClave)
    {
        if (configuracionSensores == null || configuracionSensores.sensores == null || configuracionSensores.sensores.Count == 0)
        {
            return true;
        }

        foreach (var slot in configuracionSensores.sensores)
        {
            if (ObtenerMacDelSensor(slot, bone, palabraClave) != null) return true;
        }
        return false;
    }

    public bool TieneSensorActivoYTransmitiendo(HumanBodyBones bone, string palabraClave)
    {
        if (configuracionSensores?.sensores == null || sistemaConexion == null) return false;

        foreach (var slot in configuracionSensores.sensores)
        {
            string mac = ObtenerMacDelSensor(slot, bone, palabraClave);
            if (mac != null &&
                sistemaConexion.SensoresActivos.TryGetValue(mac, out IMUData datos) && datos != null &&
                sistemaConexion.UltimaVezVisto.TryGetValue(mac, out float ultimaVez) &&
                Time.time - ultimaVez < 5f)
            {
                return true;
            }
        }
        return false;
    }

    private static string ObtenerMacDelSensor(SensorSlot slot, HumanBodyBones bone, string palabraClave)
    {
        string mac = slot?.MacAddress?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(mac) || mac.Contains("INGRESE") || mac.Contains("MAC")) return null;

        bool coincide = slot.HuesoAsociado == bone ||
            (slot.HuesoAsociado == HumanBodyBones.LastBone &&
             !string.IsNullOrEmpty(slot.Nombre) &&
             slot.Nombre.IndexOf(palabraClave, System.StringComparison.OrdinalIgnoreCase) >= 0);
        return coincide ? mac : null;
    }

    public void IniciarGrabacion()
    {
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

        // 1. Filtrar dinámicamente y agregar solo las articulaciones que tengan sensores asociados
        bool tieneCadera = TieneSensorConfigurado(HumanBodyBones.Hips, "cadera") || TieneSensorConfigurado(HumanBodyBones.Hips, "cintura") || TieneSensorConfigurado(HumanBodyBones.Hips, "pelvis") || TieneSensorConfigurado(HumanBodyBones.LeftUpperLeg, "muslo") || TieneSensorConfigurado(HumanBodyBones.RightUpperLeg, "muslo");
        if (tieneCadera)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Cadera(deg)",
                calcular = () => {
                    float cI = CalcularAnguloCadera(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg);
                    float cD = CalcularAnguloCadera(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg);
                    return (cI + cD) / 2.0f;
                }
            });
        }

        if (TieneSensorConfigurado(HumanBodyBones.LeftUpperLeg, "muslo i") || TieneSensorConfigurado(HumanBodyBones.LeftLowerLeg, "pierna i"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Rodilla_Izq(deg)",
                calcular = () => CalcularAnguloRodilla(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot)
            });
        }

        if (TieneSensorConfigurado(HumanBodyBones.LeftLowerLeg, "pierna i") || TieneSensorConfigurado(HumanBodyBones.LeftFoot, "pie i"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Tobillo_Izq(deg)",
                calcular = () => CalcularAnguloTobillo(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes)
            });
        }

        if (TieneSensorConfigurado(HumanBodyBones.RightUpperLeg, "muslo d") || TieneSensorConfigurado(HumanBodyBones.RightLowerLeg, "pierna d"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Rodilla_Der(deg)",
                calcular = () => CalcularAnguloRodilla(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot)
            });
        }

        if (TieneSensorConfigurado(HumanBodyBones.RightLowerLeg, "pierna d") || TieneSensorConfigurado(HumanBodyBones.RightFoot, "pie d"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Tobillo_Der(deg)",
                calcular = () => CalcularAnguloTobillo(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes)
            });
        }

        if (TieneSensorConfigurado(HumanBodyBones.LeftUpperArm, "brazo i") || TieneSensorConfigurado(HumanBodyBones.LeftShoulder, "hombro i"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Hombro_Izq(deg)",
                calcular = () => CalcularAnguloHombro(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm)
            });
        }

        if (TieneSensorConfigurado(HumanBodyBones.LeftUpperArm, "brazo i") || TieneSensorConfigurado(HumanBodyBones.LeftLowerArm, "antebrazo i"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Codo_Izq(deg)",
                calcular = () => CalcularAnguloCodo(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand)
            });
        }

        if (TieneSensorConfigurado(HumanBodyBones.RightUpperArm, "brazo d") || TieneSensorConfigurado(HumanBodyBones.RightShoulder, "hombro d"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Hombro_Der(deg)",
                calcular = () => CalcularAnguloHombro(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm)
            });
        }

        if (TieneSensorConfigurado(HumanBodyBones.RightUpperArm, "brazo d") || TieneSensorConfigurado(HumanBodyBones.RightLowerArm, "antebrazo d"))
        {
            columnasAngulosActivas.Add(new ColumnaAngulo
            {
                nombre = "Codo_Der(deg)",
                calcular = () => CalcularAnguloCodo(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand)
            });
        }

        // Fallback seguro: si no hay sensores identificados pero se desea grabar
        if (columnasAngulosActivas.Count == 0)
        {
            columnasAngulosActivas.Add(new ColumnaAngulo { nombre = "Cadera(deg)", calcular = () => (CalcularAnguloCadera(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg) + CalcularAnguloCadera(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg)) / 2.0f });
            columnasAngulosActivas.Add(new ColumnaAngulo { nombre = "Rodilla_Izq(deg)", calcular = () => CalcularAnguloRodilla(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot) });
            columnasAngulosActivas.Add(new ColumnaAngulo { nombre = "Tobillo_Izq(deg)", calcular = () => CalcularAnguloTobillo(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes) });
            columnasAngulosActivas.Add(new ColumnaAngulo { nombre = "Rodilla_Der(deg)", calcular = () => CalcularAnguloRodilla(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) });
            columnasAngulosActivas.Add(new ColumnaAngulo { nombre = "Tobillo_Der(deg)", calcular = () => CalcularAnguloTobillo(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes) });
            columnasAngulosActivas.Add(new ColumnaAngulo { nombre = "Hombro_Izq(deg)", calcular = () => CalcularAnguloHombro(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm) });
            columnasAngulosActivas.Add(new ColumnaAngulo { nombre = "Codo_Izq(deg)", calcular = () => CalcularAnguloCodo(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand) });
            columnasAngulosActivas.Add(new ColumnaAngulo { nombre = "Hombro_Der(deg)", calcular = () => CalcularAnguloHombro(HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm) });
            columnasAngulosActivas.Add(new ColumnaAngulo { nombre = "Codo_Der(deg)", calcular = () => CalcularAnguloCodo(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand) });
        }

        // 2. Extraer únicamente los sensores físicos que tengan MAC válida asignada
        if (configuracionSensores != null && configuracionSensores.sensores != null)
        {
            foreach (var slot in configuracionSensores.sensores)
            {
                if (slot == null) continue;
                string mac = (slot.MacAddress != null) ? slot.MacAddress.Trim().ToUpper() : "";
                if (!string.IsNullOrEmpty(mac) && !mac.Contains("INGRESE") && !mac.Contains("MAC"))
                {
                    slotsSensoresActivos.Add(slot);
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
        
        string carpetaDestino = Path.Combine(Application.dataPath, "../Registros_MoCap");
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
