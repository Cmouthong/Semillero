using UnityEngine;
using System.Collections.Generic;

public class ControladorHuesosMoCap : MonoBehaviour
{
    [Header("Referencias del Sistema")]
    public Conexion sistemaConexion; // Arrastra el objeto con Conexion.cs
    public SensorConfig configuracionSensores; // Arrastra tu ScriptableObject aquí

    [Header("Configuración Sensibilidad")]
    [Tooltip("Sensibilidad de movimiento (1-100%).")]
    [Range(1f, 100f)]
    public float sensibilidadFiltro = 50f;

    private Animator animator;
    
    // Diccionario para guardar la relación: Hueso -> MAC asignada
    private Dictionary<HumanBodyBones, string> mapeoHuesoMac = new Dictionary<HumanBodyBones, string>();
    // Diccionario para guardar la referencia al Transform del hueso en el modelo
    private Dictionary<HumanBodyBones, Transform> huesosTransform = new Dictionary<HumanBodyBones, Transform>();
    // NUEVO: Guardar la rotación original perfecta del modelo
    private Dictionary<HumanBodyBones, Quaternion> rotacionesInicialesTPose = new Dictionary<HumanBodyBones, Quaternion>();
    private Dictionary<HumanBodyBones, Vector3> posicionesInicialesTPose = new Dictionary<HumanBodyBones, Vector3>();
    private Dictionary<HumanBodyBones, Quaternion> rotacionesLocalesInicialesTPose = new Dictionary<HumanBodyBones, Quaternion>();
    private Dictionary<HumanBodyBones, Quaternion> sensorRotCalibracion = new Dictionary<HumanBodyBones, Quaternion>();
    private Dictionary<HumanBodyBones, Quaternion> sensorYawCalibracion = new Dictionary<HumanBodyBones, Quaternion>();
    private Dictionary<HumanBodyBones, Vector3> sensorAccelCalibracion = new Dictionary<HumanBodyBones, Vector3>();
    private Dictionary<HumanBodyBones, Vector3> ejesHingeRodillaLocal = new Dictionary<HumanBodyBones, Vector3>();
    private Dictionary<HumanBodyBones, Vector3> ejesHingeCodoLocal = new Dictionary<HumanBodyBones, Vector3>();
    private Dictionary<HumanBodyBones, Vector3> dirHuesoLocal = new Dictionary<HumanBodyBones, Vector3>();
    private Dictionary<HumanBodyBones, Vector3> dirPadreLocal = new Dictionary<HumanBodyBones, Vector3>();
    private Dictionary<HumanBodyBones, Vector3> ejeHingePadreLocal = new Dictionary<HumanBodyBones, Vector3>();
    private Dictionary<HumanBodyBones, float> angulosArticularesFiltrados = new Dictionary<HumanBodyBones, float>();
    private Dictionary<HumanBodyBones, Quaternion> ultimasRotacionesSensorEstables = new Dictionary<HumanBodyBones, Quaternion>();
    private Dictionary<HumanBodyBones, Quaternion> ultimasRotacionesRelativasEstables = new Dictionary<HumanBodyBones, Quaternion>();
    private Dictionary<HumanBodyBones, Quaternion> rotacionesObjetivoEstables = new Dictionary<HumanBodyBones, Quaternion>();

    // NUEVO: Orden jerárquico para evitar que un padre sobrescriba a un hijo
    private readonly HumanBodyBones[] ordenJerarquico = new HumanBodyBones[]
    {
        HumanBodyBones.Hips,
        HumanBodyBones.Spine,
        HumanBodyBones.Chest,
        HumanBodyBones.UpperChest,
        HumanBodyBones.Neck,
        HumanBodyBones.Head,
        HumanBodyBones.LeftShoulder,
        HumanBodyBones.LeftUpperArm,
        HumanBodyBones.LeftLowerArm,
        HumanBodyBones.LeftHand,
        HumanBodyBones.RightShoulder,
        HumanBodyBones.RightUpperArm,
        HumanBodyBones.RightLowerArm,
        HumanBodyBones.RightHand,
        HumanBodyBones.LeftUpperLeg,
        HumanBodyBones.LeftLowerLeg,
        HumanBodyBones.LeftFoot,
        HumanBodyBones.RightUpperLeg,
        HumanBodyBones.RightLowerLeg,
        HumanBodyBones.RightFoot,
    };

    void Start()
    {
        if (sistemaConexion == null)
        {
            sistemaConexion = FindAnyObjectByType<Conexion>();
        }

        animator = GetComponent<Animator>();
        if (animator == null || !animator.isHuman)
        {
            Debug.LogError("[MOCAP] ¡El modelo debe tener un Animator configurado como Humanoid!");
            return;
        }

        // Guardar la T-Pose perfecta original del modelo antes de que los sensores la deformen (Espacio Global)
        foreach (HumanBodyBones bone in System.Enum.GetValues(typeof(HumanBodyBones)))
        {
            if (bone != HumanBodyBones.LastBone)
            {
                Transform t = animator.GetBoneTransform(bone);
                if (t != null)
                {
                    rotacionesInicialesTPose[bone] = t.rotation;
                    posicionesInicialesTPose[bone] = t.position;
                    rotacionesLocalesInicialesTPose[bone] = t.localRotation;
                }
            }
        }

        CalcularEjesHingeRodillaYCodo();
        CargarConfiguracionDesdeSO();
    }

    [ContextMenu("Recargar Configuración")]
    public void CargarConfiguracionDesdeSO()
    {
        if (configuracionSensores == null) return;

        mapeoHuesoMac.Clear();
        huesosTransform.Clear();

        if (animator != null)
        {
            foreach (HumanBodyBones b in System.Enum.GetValues(typeof(HumanBodyBones)))
            {
                if (b != HumanBodyBones.LastBone)
                {
                    Transform tr = animator.GetBoneTransform(b);
                    if (tr != null) huesosTransform[b] = tr;
                }
            }
        }

        int sensoresExitosos = 0;
        foreach (var slot in configuracionSensores.sensores)
        {
            if (string.IsNullOrEmpty(slot.MacAddress)) continue;

            // Prioridad 1: Usar el hueso asignado manualmente en el Inspector
            HumanBodyBones bone = slot.HuesoAsociado;

            // Prioridad 2: Si es "LastBone" (no asignado), intentar mapear por el nombre en español
            if (bone == HumanBodyBones.LastBone)
            {
                bone = MapearNombreAHueso(slot.Nombre);
            }
            
            if (bone != HumanBodyBones.LastBone)
            {
                Transform t = animator.GetBoneTransform(bone);
                if (t != null && !mapeoHuesoMac.ContainsKey(bone))
                {
                    mapeoHuesoMac.Add(bone, slot.MacAddress.ToUpper());
                    huesosTransform[bone] = t;
                    sensoresExitosos++;
                }
            }
        }
        Debug.Log($"<color=cyan>[MOCAP]</color> Configuración cargada: {sensoresExitosos} sensores vinculados al modelo.");
    }

    private bool autocalibradoInicial = false;
    private float tiempoPrimerDato = 0f;
    private bool pendingCalibrarTPose = false;
    private bool pendingCargarConfig = false;

    void Update()
    {
        // Captura inmediata de tecla C (Calibrar T-Pose) y R (Recargar configuración)
#if ENABLE_INPUT_SYSTEM
        try
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.cKey.wasPressedThisFrame) pendingCalibrarTPose = true;
                if (kb.rKey.wasPressedThisFrame) pendingCargarConfig = true;
            }
        }
        catch { }
#endif
        try
        {
            if (Input.GetKeyDown(KeyCode.C)) pendingCalibrarTPose = true;
            if (Input.GetKeyDown(KeyCode.R)) pendingCargarConfig = true;
        }
        catch { }
    }

    void LateUpdate()
    {
        if (sistemaConexion == null)
        {
            sistemaConexion = FindAnyObjectByType<Conexion>();
            if (sistemaConexion == null) return;
        }

        // Sincronizar automáticamente la sensibilidad configurada en el sistema
        if (sistemaConexion != null)
        {
            sensibilidadFiltro = sistemaConexion.sensibilidadGlobal;
        }

        // Auto-calibración automática 0.5 segundos después de que los datos comiencen a fluir
        if (!autocalibradoInicial && sistemaConexion.SensoresActivos.Count > 0)
        {
            if (tiempoPrimerDato == 0f) tiempoPrimerDato = Time.time;
            if (Time.time - tiempoPrimerDato > 0.5f)
            {
                CalibrarTPose();
                autocalibradoInicial = true;
            }
        }

        // Procesar solicitudes de calibración y recarga
        if (pendingCalibrarTPose)
        {
            pendingCalibrarTPose = false;
            CalibrarTPose();
        }
        if (pendingCargarConfig)
        {
            pendingCargarConfig = false;
            CargarConfiguracionDesdeSO();
        }

        // Iterar en orden jerárquico ESTRICTO (raíz -> hojas)
        foreach (HumanBodyBones bone in ordenJerarquico)
        {
            bool datosValidos = false;
            if (mapeoHuesoMac.TryGetValue(bone, out string mac))
            {
                if (sistemaConexion != null &&
                    sistemaConexion.SensoresActivos != null &&
                    sistemaConexion.SensoresActivos.TryGetValue(mac, out IMUData datos) &&
                    datos != null)
                {
                    float sqrMag = datos.qx * datos.qx + datos.qy * datos.qy + datos.qz * datos.qz + datos.qw * datos.qw;
                    if (sqrMag >= 0.0001f && !float.IsNaN(sqrMag))
                    {
                        ActualizarRotacionHueso(bone, datos);
                        datosValidos = true;
                    }
                }
            }

            if (!datosValidos)
            {
                if (EsHuesoDependiente(bone))
                {
                    SeguirPadreRigidamente(bone);
                }
                else
                {
                    // Para huesos no dependientes sin sensor activo, mantener la T-Pose neutra
                    if (rotacionesInicialesTPose.TryGetValue(bone, out Quaternion rotBaseGlobal) &&
                        huesosTransform.TryGetValue(bone, out Transform tHueso) && tHueso != null)
                    {
                        tHueso.rotation = rotBaseGlobal;
                        rotacionesObjetivoEstables[bone] = rotBaseGlobal;
                    }
                }
            }
        }
    }

    void ActualizarRotacionHueso(HumanBodyBones bone, IMUData datos)
    {
        // 1. Obtener la rotación del sensor en su espacio local (crudo)
        Quaternion rawSensorRot = new Quaternion(datos.qx, datos.qy, datos.qz, datos.qw);

        // 2. Auto-calibración dinámica para sensores tardíos
        if (!sensorRotCalibracion.ContainsKey(bone))
        {
            sensorRotCalibracion[bone] = rawSensorRot;
            sensorYawCalibracion[bone] = ExtraerYawSensor(rawSensorRot);
            sensorAccelCalibracion[bone] = new Vector3(datos.ax, datos.ay, datos.az);
        }
        else if (!sensorYawCalibracion.ContainsKey(bone))
        {
            sensorYawCalibracion[bone] = ExtraerYawSensor(sensorRotCalibracion[bone]);
        }

        if (!sensorAccelCalibracion.ContainsKey(bone))
        {
            sensorAccelCalibracion[bone] = new Vector3(datos.ax, datos.ay, datos.az);
        }

        if (!rotacionesInicialesTPose.TryGetValue(bone, out Quaternion rotOriginalGlobal))
        {
            rotOriginalGlobal = Quaternion.identity;
        }

        if (!ultimasRotacionesSensorEstables.ContainsKey(bone))
        {
            ultimasRotacionesSensorEstables[bone] = rawSensorRot;
        }

        if (!ultimasRotacionesRelativasEstables.ContainsKey(bone))
        {
            ultimasRotacionesRelativasEstables[bone] = Quaternion.identity;
        }

        // 3. Evaluar umbral estricto de magnitud de movimiento (< 30 se ignora para TODOS los sensores y huesos):
        // Aunque el movimiento sea constante o el sensor vaya subiendo de 1 en 1, si su magnitud instantánea
        // es menor a 30 no se tiene en cuenta y se descarta sin acumularse jamás.
        float umbralMagnitudCuaternion = Mathf.Max(30.0f, 30.0f + (50.0f - sensibilidadFiltro) * 0.1f);

        Quaternion rotAnteriorFrame = ultimasRotacionesSensorEstables[bone];
        ultimasRotacionesSensorEstables[bone] = rawSensorRot;
        float deltaAnguloCuaternion = Quaternion.Angle(rotAnteriorFrame, rawSensorRot);
        float magnitudCuaternion = (Time.deltaTime > 0.0001f) ? (deltaAnguloCuaternion / Time.deltaTime) : 0f;

        float magGyro = Mathf.Sqrt(datos.gx * datos.gx + datos.gy * datos.gy + datos.gz * datos.gz);
        bool gyroValido = (magGyro < 0.001f) || (magGyro >= umbralMagnitudCuaternion);
        bool cuaternionValido = (magnitudCuaternion >= umbralMagnitudCuaternion);
        bool esMovimientoValido = gyroValido && cuaternionValido;

        Quaternion rotEstableActual = rotacionesObjetivoEstables.TryGetValue(bone, out Quaternion rEst) ? rEst : rotOriginalGlobal;

        if (!esMovimientoValido)
        {
            // Mantener la rotación relativa válida congelada bit a bit y absorber cualquier variación (< 30)
            // en sensorRotCalibracion para que, aunque el sensor suba de 1 en 1 constantemente, jamás se acumule.
            Quaternion qRelCongelada = ultimasRotacionesRelativasEstables[bone];
            sensorRotCalibracion[bone] = rawSensorRot * Quaternion.Inverse(qRelCongelada);

            if (EsHuesoDependiente(bone))
            {
                Quaternion relativeRotCongelada = transform.rotation * qRelCongelada * Quaternion.Inverse(transform.rotation);
                Quaternion rotCandidataCongelada = relativeRotCongelada * rotOriginalGlobal;
                Quaternion rotRestringidaCongelada = AplicarRestriccionAnatomica(bone, rotCandidataCongelada);
                rotacionesObjetivoEstables[bone] = rotRestringidaCongelada;
                if (huesosTransform.TryGetValue(bone, out Transform tDepInmovil) && tDepInmovil != null)
                {
                    tDepInmovil.rotation = rotRestringidaCongelada;
                }
            }
            else if (huesosTransform.TryGetValue(bone, out Transform tInmovil) && tInmovil != null)
            {
                tInmovil.rotation = rotEstableActual;
            }
            return;
        }

        // 4. Desacople y cálculo de la orientación instantánea del sensor respecto a la referencia libre de deriva (< 30 descontado)
        Quaternion rawRotCalib = sensorRotCalibracion[bone];
        Quaternion qRelLocal = Quaternion.Inverse(rawRotCalib) * rawSensorRot;
        ultimasRotacionesRelativasEstables[bone] = qRelLocal;
        Quaternion relativeRotGlobal = transform.rotation * qRelLocal * Quaternion.Inverse(transform.rotation);
        Quaternion rotSensorCandidata = relativeRotGlobal * rotOriginalGlobal;

        // 5. Aplicar restricciones anatómicas y biomecánicas estrictas (rodillas, codos, caderas)
        Quaternion rotSensorRestringida = AplicarRestriccionAnatomica(bone, rotSensorCandidata);

        // 5. CÁLCULO DE LA FUERZA VECTORIAL NORMALIZADA ENTRE 0 Y 1 (SIN ACUMULACIÓN):
        // Representa la lectura en vivo directamente mientras se está leyendo.
        // Si varía, aumenta o disminuye, se representa en tiempo real.
        // Si se hace 0, el movimiento es exactamente 0 (retorno fiel a la pose neutral de calibración).

        // A. Deflexión angular respecto a la pose neutral de calibración:
        // Para huesos dependientes (rodillas/codos), la deflexión biomecánica es el ángulo de flexión articular real [0..150°].
        // Para huesos independientes (caderas/hombros), es la deflexión angular del sensor respecto a la T-Pose.
        float anguloDeflexion = (EsHuesoDependiente(bone) && angulosArticularesFiltrados.ContainsKey(bone))
            ? angulosArticularesFiltrados[bone]
            : Quaternion.Angle(Quaternion.identity, qRelLocal);

        // Normalizar deflexión angular: 0° = 0.0, 110° o más = 1.0 (rango fisiológico completo)
        float deflexionNorm = Mathf.Clamp01(anguloDeflexion / 110.0f);

        // B. Magnitud del vector de aceleración respecto al reposo de calibración
        Vector3 accelCalib = sensorAccelCalibracion.ContainsKey(bone) ? sensorAccelCalibracion[bone] : Vector3.zero;
        Vector3 accelActual = new Vector3(datos.ax, datos.ay, datos.az);
        float deltaAccelMag = Vector3.Distance(accelActual, accelCalib);
        // Escalar variación de aceleración (0 mg = 0.0, 1400 mg = 1.0)
        float accelNorm = (accelCalib.sqrMagnitude > 100f) ? Mathf.Clamp01(deltaAccelMag / 1400.0f) : deflexionNorm;

        // C. Fuerza vectorial instantánea pura (sin acumulación temporal)
        float fuerzaVectorial = Mathf.Max(deflexionNorm, accelNorm);

        // D. Umbral de sensibilidad dinámico (1% a 100%):
        // Al 100%: umbral = 0 (sensibilidad máxima, responde a cualquier variación instantánea)
        // A menor porcentaje: filtra micro-temblores espurios cerca del reposo absoluto
        // Al 1%: umbral = 0.15
        float umbralSensibilidad = Mathf.Max(0f, (100f - sensibilidadFiltro) / 100f * 0.15f);

        float fuerzaNormalizada;
        if (fuerzaVectorial <= umbralSensibilidad)
        {
            // SI LA FUERZA ES 0 O MENOR AL UMBRAL, EL MOVIMIENTO ES 0 (REPOSO NEUTRAL)
            fuerzaNormalizada = 0.0f;
        }
        else
        {
            // Escalar linealmente entre [0, 1] donde 1 es el máximo y 0 es reposo
            fuerzaNormalizada = Mathf.Clamp01((fuerzaVectorial - umbralSensibilidad) / (1.0f - umbralSensibilidad));
        }

        // 6. ROTACIÓN ANGULAR INSTANTÁNEA PURA DEL MOMENTO MEDIDO (SIN ACUMULACIÓN):
        // La rotación 3D del hueso representa directamente la orientación angular del sensor en el
        // instante actual de medición, validada de forma suave por los límites biomecánicos humanos.
        // No se acumulan rotaciones pasadas ni se colapsa a la pose base por aceleración.
        Quaternion rotacionFinal = rotSensorRestringida;

        rotacionesObjetivoEstables[bone] = rotacionFinal;

        // 7. Representación en vivo sobre el modelo 3D sin retraso ni acumulación temporal:
        if (huesosTransform.TryGetValue(bone, out Transform tActual) && tActual != null)
        {
            if (sensibilidadFiltro >= 85.0f)
            {
                // Sensibilidad alta: representación instantánea directa del fotograma actual (0 lag)
                tActual.rotation = rotacionFinal;
            }
            else
            {
                // Sensibilidad media: seguimiento de muy alta frecuencia para evitar tirones
                // sin acumular retraso ni arrastrar fotogramas pasados (45 Hz a 90 Hz)
                float velocidadSlerp = Mathf.Lerp(45.0f, 90.0f, sensibilidadFiltro / 100f);
                tActual.rotation = Quaternion.Slerp(tActual.rotation, rotacionFinal, Time.deltaTime * velocidadSlerp);
            }
        }
    }

    private Quaternion ExtraerYawSensor(Quaternion q)
    {
        float mag = Mathf.Sqrt(q.y * q.y + q.w * q.w);
        if (mag < 0.0001f) return Quaternion.identity;
        return new Quaternion(0f, q.y / mag, 0f, q.w / mag);
    }

    public void CalibrarTPose()
    {
        Debug.Log("<color=magenta>[MOCAP ICM-20948]</color> Calibrando sensores ICM y restaurando modelo 3D a su T-Pose original...");

        // 1. Guardar orientaciones de calibración para sensores activos (o limpiar si están apagados)
        foreach (var entry in mapeoHuesoMac)
        {
            if (sistemaConexion != null && sistemaConexion.SensoresActivos.TryGetValue(entry.Value, out IMUData datos) && datos != null)
            {
                float sqrMag = datos.qx * datos.qx + datos.qy * datos.qy + datos.qz * datos.qz + datos.qw * datos.qw;
                if (sqrMag > 0.0001f && !float.IsNaN(sqrMag))
                {
                    // Guardamos la rotación del sensor ICM en el momento exacto de la calibración
                    Quaternion rawRot = new Quaternion(datos.qx, datos.qy, datos.qz, datos.qw);
                    sensorRotCalibracion[entry.Key] = rawRot;
                    ultimasRotacionesSensorEstables[entry.Key] = rawRot;
                    ultimasRotacionesRelativasEstables[entry.Key] = Quaternion.identity;
                    sensorAccelCalibracion[entry.Key] = new Vector3(datos.ax, datos.ay, datos.az);
                }
            }
            else
            {
                // Si el sensor está apagado o fuera de línea, eliminamos la calibración previa
                sensorRotCalibracion.Remove(entry.Key);
                ultimasRotacionesSensorEstables.Remove(entry.Key);
                ultimasRotacionesRelativasEstables.Remove(entry.Key);
                sensorAccelCalibracion.Remove(entry.Key);
            }
        }

        // 2. Recalibrar el offset de giroscopio de los sensores activos a la temperatura actual
        if (sistemaConexion != null)
        {
            sistemaConexion.CalibrarOffsetsGiroscopio();
        }

        // 3. Limpiar ángulos articulares y referencias de estabilidad previas para sincronización instantánea
        angulosArticularesFiltrados.Clear();
        rotacionesObjetivoEstables.Clear();

        // 4. Restaurar físicamente la posición original del hueso raíz (Hips) para realinear al avatar en el espacio
        Transform hipsTransform = (animator != null) ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
        if (hipsTransform != null && posicionesInicialesTPose.TryGetValue(HumanBodyBones.Hips, out Vector3 posOriginal))
        {
            hipsTransform.position = posOriginal;
        }

        // 5. RESTAURAR FÍSICAMENTE TODOS LOS HUESOS DEL MODELO 3D A SU T-POSE ORIGINAL
        // Se itera en el orden jerárquico estricto (de raíz a extremidades) restaurando rotaciones locales y globales
        foreach (HumanBodyBones bone in ordenJerarquico)
        {
            if (animator != null)
            {
                Transform t = animator.GetBoneTransform(bone);
                if (t != null)
                {
                    if (rotacionesLocalesInicialesTPose.TryGetValue(bone, out Quaternion rotLocalInicial))
                    {
                        t.localRotation = rotLocalInicial;
                    }
                    if (rotacionesInicialesTPose.TryGetValue(bone, out Quaternion rotGlobalInicial))
                    {
                        t.rotation = rotGlobalInicial;
                        rotacionesObjetivoEstables[bone] = rotGlobalInicial;
                    }
                }
            }
        }

        // Asegurar cualquier otro hueso humanoid que no esté en la lista ordenJerarquico
        foreach (HumanBodyBones bone in System.Enum.GetValues(typeof(HumanBodyBones)))
        {
            if (bone != HumanBodyBones.LastBone && animator != null)
            {
                Transform t = animator.GetBoneTransform(bone);
                if (t != null)
                {
                    if (rotacionesLocalesInicialesTPose.TryGetValue(bone, out Quaternion rotLocalInicial))
                    {
                        t.localRotation = rotLocalInicial;
                    }
                    if (rotacionesInicialesTPose.TryGetValue(bone, out Quaternion rotGlobalInicial))
                    {
                        t.rotation = rotGlobalInicial;
                        rotacionesObjetivoEstables[bone] = rotGlobalInicial;
                    }
                }
            }
        }

        // 6. Recalcular ejes anatómicos de rodilla y codo con la T-Pose limpia
        CalcularEjesHingeRodillaYCodo();

        Debug.Log("<color=yellow>[MOCAP]</color> T-Pose restaurada completamente. El modelo vuelve a su pose base original.");
    }

    HumanBodyBones MapearNombreAHueso(string nombre)
    {
        nombre = nombre.ToLower().Trim();
        
        if (nombre.Contains("cintura") || nombre.Contains("cadera") || nombre.Contains("pelvis")) return HumanBodyBones.Hips;
        if (nombre.Contains("espalda") || nombre.Contains("columna") || nombre.Contains("lumbares")) return HumanBodyBones.Spine;
        if (nombre.Contains("pecho") || nombre.Contains("torso") || nombre.Contains("esternon")) return HumanBodyBones.Chest;
        if (nombre.Contains("cabeza") || nombre.Contains("craneo") || nombre.Contains("cuello")) return HumanBodyBones.Head;
        
        // Priorizar antebrazo antes que brazo para evitar que "antebrazo derecho" coincida con "brazo d"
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

    #region Cinemática Anatómica y Restricciones Biomecánicas (Rodillas, Codos, Caderas)

    public static HumanBodyBones ObtenerHuesoPadreAnatomico(HumanBodyBones bone)
    {
        switch (bone)
        {
            case HumanBodyBones.LeftFoot: return HumanBodyBones.LeftLowerLeg;
            case HumanBodyBones.RightFoot: return HumanBodyBones.RightLowerLeg;
            case HumanBodyBones.LeftLowerLeg: return HumanBodyBones.LeftUpperLeg;
            case HumanBodyBones.RightLowerLeg: return HumanBodyBones.RightUpperLeg;
            case HumanBodyBones.LeftUpperLeg: return HumanBodyBones.Hips;
            case HumanBodyBones.RightUpperLeg: return HumanBodyBones.Hips;
            case HumanBodyBones.LeftHand: return HumanBodyBones.LeftLowerArm;
            case HumanBodyBones.RightHand: return HumanBodyBones.RightLowerArm;
            case HumanBodyBones.LeftLowerArm: return HumanBodyBones.LeftUpperArm;
            case HumanBodyBones.RightLowerArm: return HumanBodyBones.RightUpperArm;
            case HumanBodyBones.LeftUpperArm: return HumanBodyBones.LeftShoulder;
            case HumanBodyBones.RightUpperArm: return HumanBodyBones.RightShoulder;
            case HumanBodyBones.LeftToes: return HumanBodyBones.LeftFoot;
            case HumanBodyBones.RightToes: return HumanBodyBones.RightFoot;
            case HumanBodyBones.Head: return HumanBodyBones.Neck;
            case HumanBodyBones.Neck: return HumanBodyBones.UpperChest;
            case HumanBodyBones.UpperChest: return HumanBodyBones.Chest;
            case HumanBodyBones.Chest: return HumanBodyBones.Spine;
            case HumanBodyBones.Spine: return HumanBodyBones.Hips;
            default: return HumanBodyBones.LastBone;
        }
    }

    public static bool EsHuesoDependiente(HumanBodyBones bone)
    {
        return bone == HumanBodyBones.LeftLowerLeg || bone == HumanBodyBones.RightLowerLeg ||
               bone == HumanBodyBones.LeftFoot     || bone == HumanBodyBones.RightFoot     ||
               bone == HumanBodyBones.LeftToes     || bone == HumanBodyBones.RightToes     ||
               bone == HumanBodyBones.LeftLowerArm || bone == HumanBodyBones.RightLowerArm ||
               bone == HumanBodyBones.LeftHand     || bone == HumanBodyBones.RightHand;
    }

    public void SeguirPadreRigidamente(HumanBodyBones bone)
    {
        HumanBodyBones parentBone = ObtenerHuesoPadreAnatomico(bone);
        if (parentBone == HumanBodyBones.LastBone) return;

        Transform tPadre = animator != null ? animator.GetBoneTransform(parentBone) : null;
        Transform tHueso = animator != null ? animator.GetBoneTransform(bone) : null;
        if (tPadre == null && !huesosTransform.TryGetValue(parentBone, out tPadre)) return;
        if (tHueso == null && !huesosTransform.TryGetValue(bone, out tHueso)) return;

        if (tPadre != null && tHueso != null &&
            rotacionesInicialesTPose.TryGetValue(parentBone, out Quaternion rotPadreTPose) &&
            rotacionesInicialesTPose.TryGetValue(bone, out Quaternion rotHuesoTPose))
        {
            // Extensión rígida anatómica del padre con 0° de desviación respecto a la T-Pose
            Quaternion rotacionObjetivo = tPadre.rotation * (Quaternion.Inverse(rotPadreTPose) * rotHuesoTPose);
            tHueso.rotation = rotacionObjetivo;
            rotacionesObjetivoEstables[bone] = rotacionObjetivo;
        }
    }

    public void AsegurarSegmentoSiguePadreSiNoTieneSensor(HumanBodyBones bone)
    {
        SeguirPadreRigidamente(bone);
    }

    private void CalcularEjesHingeRodillaYCodo()
    {
        ejesHingeRodillaLocal.Clear();
        ejesHingeCodoLocal.Clear();
        dirHuesoLocal.Clear();
        dirPadreLocal.Clear();
        ejeHingePadreLocal.Clear();

        CalcularGeometriaRodilla(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftFoot);
        CalcularGeometriaRodilla(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightFoot);

        CalcularGeometriaCodo(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftHand);
        CalcularGeometriaCodo(HumanBodyBones.RightLowerArm, HumanBodyBones.RightUpperArm, HumanBodyBones.RightHand);
    }

    private void CalcularGeometriaRodilla(HumanBodyBones boneTibia, HumanBodyBones boneFemur, HumanBodyBones bonePie)
    {
        if (!rotacionesInicialesTPose.TryGetValue(boneFemur, out Quaternion rotFemurTPose) ||
            !rotacionesInicialesTPose.TryGetValue(boneTibia, out Quaternion rotTibiaTPose))
            return;

        // 1. Vector fémur y tibia estrictamente verticales en el marco anatómico del avatar (-transform.up)
        // para garantizar ortogonalidad perfecta (0.000° en T-Pose y 0° de desviación lateral al flexionar)
        Vector3 dirFemurWorld = -transform.up;
        dirPadreLocal[boneTibia] = (Quaternion.Inverse(rotFemurTPose) * dirFemurWorld).normalized;
        dirHuesoLocal[boneFemur] = dirPadreLocal[boneTibia];

        // 2. Vector tibia en T-Pose
        Vector3 dirTibiaWorld = -transform.up;
        dirHuesoLocal[boneTibia] = (Quaternion.Inverse(rotTibiaTPose) * dirTibiaWorld).normalized;

        // 3. Eje de bisagra sagital puro de la rodilla en el mundo (hacia la derecha del avatar)
        Vector3 axisWorld = transform.right;

        ejesHingeRodillaLocal[boneTibia] = (Quaternion.Inverse(rotTibiaTPose) * axisWorld).normalized;
        ejeHingePadreLocal[boneTibia] = (Quaternion.Inverse(rotFemurTPose) * axisWorld).normalized;
    }

    private void CalcularGeometriaCodo(HumanBodyBones boneCodo, HumanBodyBones boneBrazo, HumanBodyBones boneMano)
    {
        if (!rotacionesInicialesTPose.TryGetValue(boneBrazo, out Quaternion rotBrazoTPose) ||
            !rotacionesInicialesTPose.TryGetValue(boneCodo, out Quaternion rotCodoTPose))
            return;

        // 1. Vector brazo y antebrazo estrictamente horizontales en T-Pose
        Vector3 dirBrazoWorld = (boneCodo == HumanBodyBones.LeftLowerArm) ? -transform.right : transform.right;
        dirPadreLocal[boneCodo] = (Quaternion.Inverse(rotBrazoTPose) * dirBrazoWorld).normalized;

        // 2. Vector antebrazo en T-Pose
        Vector3 dirAntebrazoWorld = dirBrazoWorld;
        dirHuesoLocal[boneCodo] = (Quaternion.Inverse(rotCodoTPose) * dirAntebrazoWorld).normalized;

        // 3. Eje de bisagra sagital puro del codo en el mundo
        Vector3 axisWorld = (boneCodo == HumanBodyBones.LeftLowerArm) ? transform.up : -transform.up;

        ejesHingeCodoLocal[boneCodo] = (Quaternion.Inverse(rotCodoTPose) * axisWorld).normalized;
        ejeHingePadreLocal[boneCodo] = (Quaternion.Inverse(rotBrazoTPose) * axisWorld).normalized;
    }

    /// <summary>
    /// Aplica restricciones biomecánicas y dependencia anatómica estricta a las articulaciones:
    /// - Rodillas: dependientes del muslo, 1 DoF hacia atrás, 0 lateral, 0 hiperextensión adelante.
    /// - Codos: dependientes del brazo, 1 DoF hacia adelante/bíceps, 0 lateral, 0 hiperextensión atrás.
    /// </summary>
    private Quaternion AplicarRestriccionAnatomica(HumanBodyBones bone, Quaternion rotCandidata)
    {
        if (bone == HumanBodyBones.LeftLowerLeg || bone == HumanBodyBones.RightLowerLeg)
        {
            return RestringirRodillaAlMuslo(bone, rotCandidata);
        }

        if (bone == HumanBodyBones.LeftLowerArm || bone == HumanBodyBones.RightLowerArm)
        {
            return RestringirCodoAlBrazo(bone, rotCandidata);
        }

        if (bone == HumanBodyBones.LeftUpperLeg || bone == HumanBodyBones.RightUpperLeg)
        {
            return RestringirCaderaAlPelvis(bone, rotCandidata);
        }

        return rotCandidata;
    }

    /// <summary>
    /// Valida la cinemática de la rodilla con respecto al muslo (fémur):
    /// - Respeta 100% la orientación 3D independiente del sensor en flexión fisiológica normal.
    /// - NO esclaviza la tibia al muslo ni desvía la pierna hacia la derecha.
    /// - Bloquea únicamente la hiperextensión antinatural hacia adelante (< -1.5°).
    /// </summary>
    private Quaternion RestringirRodillaAlMuslo(HumanBodyBones bone, Quaternion rotCandidata)
    {
        HumanBodyBones parentBone = (bone == HumanBodyBones.LeftLowerLeg) ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg;

        Transform tPadre = animator != null ? animator.GetBoneTransform(parentBone) : null;
        if (tPadre == null && (!huesosTransform.TryGetValue(parentBone, out tPadre) || tPadre == null))
        {
            return rotCandidata;
        }

        if (!rotacionesInicialesTPose.TryGetValue(parentBone, out Quaternion rotPadreTPose) ||
            !rotacionesInicialesTPose.TryGetValue(bone, out Quaternion rotHuesoTPose))
        {
            return rotCandidata;
        }

        // 1. Orientación neutra de la tibia si estuviese 100% extendida con el fémur (pierna recta)
        Quaternion rotNeutro = tPadre.rotation * (Quaternion.Inverse(rotPadreTPose) * rotHuesoTPose);

        // 2. Rotación relativa entre la orientación candidata del sensor y la extensión neutra
        Quaternion rotRelativa = Quaternion.Inverse(rotNeutro) * rotCandidata;

        // 3. Vector dirección de la tibia en T-Pose (espacio local de la tibia)
        Vector3 vTibiaLocal = dirHuesoLocal.TryGetValue(bone, out Vector3 vTL) ? vTL : (Quaternion.Inverse(rotHuesoTPose) * (-transform.up)).normalized;

        // 4. Vector sagital hacia atrás (flexión de rodilla) en espacio local de la tibia
        Vector3 vAtrasLocal = (Quaternion.Inverse(rotHuesoTPose) * (-transform.forward)).normalized;

        // 5. Rotar el vector local de la tibia según la orientación relativa del sensor
        Vector3 vRotada = rotRelativa * vTibiaLocal;

        // 6. Proyección en el plano sagital local:
        // - y: componente longitudinal (pierna recta = 1.0)
        // - x: componente hacia atrás (flexión rodilla hacia atrás > 0, hiperextensión adelante < 0)
        float y = Vector3.Dot(vRotada, vTibiaLocal);
        float x = Vector3.Dot(vRotada, vAtrasLocal);

        // 7. Ángulo de flexión biomecánico exacto (0° en extensión neutra, positivo hacia atrás)
        float angulo = Mathf.Atan2(x, y) * Mathf.Rad2Deg;

        // Limitar rango fisiológico de la rodilla humana:
        // - Hiperextensión bloqueada a 0°
        // - Flexión fisiológica hacia atrás entre 0° y 150°
        float anguloClamped = Mathf.Clamp(angulo, 0.0f, 150.0f);

        // Registrar ángulo articular para telemetría y gráficos
        angulosArticularesFiltrados[bone] = anguloClamped;

        // 8. BLOQUEO TOTAL DE LA ROTACIÓN SOBRE SU PROPIO EJE (AXIAL TWIST = 0°):
        // La rodilla es una articulación de bisagra de 1 solo grado de libertad (1-DoF).
        // Se aplica ÚNICAMENTE la flexión sagital sobre el eje transversal de la rodilla.
        // Cualquier rotación axial sobre el propio eje longitudinal de la tibia queda 100% bloqueada.
        Vector3 axisHingeLocal = ejesHingeRodillaLocal.TryGetValue(bone, out Vector3 aHinge)
            ? aHinge
            : (Quaternion.Inverse(rotHuesoTPose) * transform.right).normalized;

        Quaternion rotHinge = Quaternion.AngleAxis(anguloClamped, axisHingeLocal);
        return rotNeutro * rotHinge;
    }

    /// <summary>
    /// Valida la cinemática del codo con respecto al brazo (húmero):
    /// - Respeta 100% la orientación 3D independiente del sensor en flexión fisiológica.
    /// - Bloquea únicamente la hiperextensión hacia atrás (< -1.5°).
    /// </summary>
    private Quaternion RestringirCodoAlBrazo(HumanBodyBones bone, Quaternion rotCandidata)
    {
        HumanBodyBones parentBone = (bone == HumanBodyBones.LeftLowerArm) ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm;

        Transform tPadre = animator != null ? animator.GetBoneTransform(parentBone) : null;
        if (tPadre == null && (!huesosTransform.TryGetValue(parentBone, out tPadre) || tPadre == null))
        {
            return rotCandidata;
        }

        if (!rotacionesInicialesTPose.TryGetValue(parentBone, out Quaternion rotPadreTPose) ||
            !rotacionesInicialesTPose.TryGetValue(bone, out Quaternion rotHuesoTPose))
        {
            return rotCandidata;
        }

        // 1. Orientación neutra del antebrazo si estuviese 100% recto con el húmero
        Quaternion rotNeutro = tPadre.rotation * (Quaternion.Inverse(rotPadreTPose) * rotHuesoTPose);

        // 2. Rotación relativa entre la orientación candidata del sensor y la extensión neutra
        Quaternion rotRelativa = Quaternion.Inverse(rotNeutro) * rotCandidata;

        // 3. Vector dirección del antebrazo en T-Pose (espacio local del antebrazo)
        Vector3 vAntebrazoLocal = dirHuesoLocal.TryGetValue(bone, out Vector3 vAL) ? vAL : (Quaternion.Inverse(rotHuesoTPose) * ((bone == HumanBodyBones.LeftLowerArm) ? -transform.right : transform.right)).normalized;

        // 4. Vector sagital hacia adelante (flexión hacia bíceps) en espacio local del antebrazo
        Vector3 vAdelanteLocal = (Quaternion.Inverse(rotHuesoTPose) * transform.forward).normalized;

        // 5. Rotar el vector local del antebrazo según la orientación relativa del sensor
        Vector3 vRotada = rotRelativa * vAntebrazoLocal;

        // 6. Proyección:
        // - y: componente longitudinal (brazo extendido = 1.0)
        // - x: componente hacia el bíceps (flexión > 0, hiperextensión atrás < 0)
        float y = Vector3.Dot(vRotada, vAntebrazoLocal);
        float x = Vector3.Dot(vRotada, vAdelanteLocal);

        float angulo = Mathf.Atan2(x, y) * Mathf.Rad2Deg;
        float anguloClamped = Mathf.Clamp(angulo, 0f, 150f);
        angulosArticularesFiltrados[bone] = anguloClamped;

        Vector3 axisHingeLocal = ejesHingeCodoLocal.TryGetValue(bone, out Vector3 aHinge)
            ? aHinge
            : (Quaternion.Inverse(rotHuesoTPose) * ((bone == HumanBodyBones.LeftLowerArm) ? transform.up : -transform.up)).normalized;

        Quaternion rotHinge = Quaternion.AngleAxis(anguloClamped, axisHingeLocal);
        return rotNeutro * rotHinge;
    }

    /// <summary>
    /// Valida y restringe la cinemática de la cadera (fémur / UpperLeg) con respecto a la pelvis:
    /// - Permite libre movimiento de pedaleo, sentadilla y marcha en el plano sagital (-15° a 135°).
    /// - Bloquea la abducción antinatural hacia los lados (abrir piernas > 30° o cruzar hacia adentro < -10°).
    /// - Bloquea la torsión axial excesiva del fémur sobre su propio eje (máx ±25°).
    /// - Previene completamente que la pierna se abra en ángulo horizontal de 90° o se deforme hacia la espalda/cuello.
    /// </summary>
    private Quaternion RestringirCaderaAlPelvis(HumanBodyBones bone, Quaternion rotCandidata)
    {
        HumanBodyBones parentBone = HumanBodyBones.Hips;

        Transform tPadre = animator != null ? animator.GetBoneTransform(parentBone) : null;
        if (tPadre == null && (!huesosTransform.TryGetValue(parentBone, out tPadre) || tPadre == null))
        {
            tPadre = (animator != null) ? animator.transform : this.transform;
        }

        if (!rotacionesInicialesTPose.TryGetValue(bone, out Quaternion rotFemurTPose))
        {
            return rotCandidata;
        }

        Quaternion rotPadreTPose = rotacionesInicialesTPose.TryGetValue(parentBone, out Quaternion rPT) ? rPT : transform.rotation;

        // 1. Orientación neutra del fémur según la orientación actual de la pelvis
        Quaternion rotNeutro = tPadre.rotation * (Quaternion.Inverse(rotPadreTPose) * rotFemurTPose);

        // 2. Vector longitudinal del fémur en espacio local del hueso
        Vector3 vFemurLocal = dirHuesoLocal.TryGetValue(bone, out Vector3 vFL) ? vFL : (Quaternion.Inverse(rotFemurTPose) * (-transform.up)).normalized;

        // 3. Dirección 3D real del fémur en el mundo generada por la rotación candidata
        Vector3 vFemurWorldCandidato = (rotCandidata * vFemurLocal).normalized;

        // 4. Marco de referencia anatómico del cuerpo/pelvis del avatar (independiente del roll interno del hueso Hips):
        Quaternion rotPelvisRelativa = tPadre.rotation * Quaternion.Inverse(rotPadreTPose);
        Quaternion rotPelvisBodyWorld = rotPelvisRelativa * transform.rotation;

        // Proyección del vector del fémur en el marco anatómico del cuerpo:
        // - y: longitudinal (+1 arriba, -1 abajo hacia el suelo en T-pose)
        // - z: sagital (+1 adelante / flexión hacia el pecho, -1 atrás / hiperextensión)
        // - x: coronal (+1 derecha, -1 izquierda)
        Vector3 vFemurBody = (Quaternion.Inverse(rotPelvisBodyWorld) * vFemurWorldCandidato).normalized;

        // 5. Ángulo de flexión sagital (avance hacia adelante/arriba en pedaleo, marcha o sentadilla):
        // En reposo T-Pose: y = -1, z = 0 -> atan2(0, 1) = 0°
        // Flexión adelante a 90°: y = 0, z = 1 -> atan2(1, 0) = +90°
        float anguloFlexionSagital = Mathf.Atan2(vFemurBody.z, -vFemurBody.y) * Mathf.Rad2Deg;
        float flexClamped = Mathf.Clamp(anguloFlexionSagital, -15.0f, 135.0f);

        // Registrar ángulo para telemetría
        angulosArticularesFiltrados[bone] = Mathf.Clamp(flexClamped, 0f, 135f);

        // 6. Bloqueo de giro lateral hacia izquierda/derecha (abducción/aducción = 0°) y torsión sobre su propio eje (twist = 0°):
        // Se reconstruye la dirección del fémur estrictamente en el plano sagital del cuerpo para evitar
        // que las piernas giren o se crucen hacia la izquierda o derecha.
        float flexClampedRad = flexClamped * Mathf.Deg2Rad;
        Vector3 vFemurBodyClamped = new Vector3(
            0f,
            -Mathf.Cos(flexClampedRad),
            Mathf.Sin(flexClampedRad)
        ).normalized;

        Vector3 vFemurWorldNeutro = (rotNeutro * vFemurLocal).normalized;
        Vector3 vFemurWorldClamped = (rotPelvisBodyWorld * vFemurBodyClamped).normalized;
        Quaternion qSwingClamped = Quaternion.FromToRotation(vFemurWorldNeutro, vFemurWorldClamped);

        return qSwingClamped * rotNeutro;
    }

    #endregion
}
