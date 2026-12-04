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

    [Header("Estabilización Opcional en Pedaleo")]
    [Tooltip("Si está activo, al detectar que el muslo sube más de 20° multiplica el ángulo lateral por 0.15 (bloqueando el 85% de la apertura lateral cuando el muslo está arriba).")]
    public bool estabilizarAperturaEnPedaleo = false;
    [Tooltip("Mostrar botón en pantalla para activar/desactivar la estabilización lateral en pedaleo.")]
    public bool mostrarBotonEstabilizarPedaleo = true;
    private const string PrefsKeyEstabilizarPedaleo = "MoCap_EstabilizarPedaleo";
    private GUIStyle estiloTogglePedaleoUI;

    private Animator animator;
    
    private sealed class VinculoSensor
    {
        public string mac;
        public string nombre;
        public string claveMontaje;
        public Quaternion huesoReferencia;
        public Quaternion? offset;
        public bool usandoMontaje;
    }

    [System.Serializable]
    private sealed class ReferenciaMontaje
    {
        public Quaternion sensor;
        public Quaternion hueso;
    }

    private Dictionary<HumanBodyBones, VinculoSensor> vinculos = new Dictionary<HumanBodyBones, VinculoSensor>();
    private int sesionOrientacion;
    private Quaternion rotacionAvatarInicial;
    // Diccionario para guardar la referencia al Transform del hueso en el modelo
    private Dictionary<HumanBodyBones, Transform> huesosTransform = new Dictionary<HumanBodyBones, Transform>();
    // Guardar la rotación original perfecta del modelo en T-Pose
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

    // Orden jerárquico para evitar que un padre sobrescriba a un hijo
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

        if (PlayerPrefs.HasKey(PrefsKeyEstabilizarPedaleo))
        {
            estabilizarAperturaEnPedaleo = PlayerPrefs.GetInt(PrefsKeyEstabilizarPedaleo, 0) == 1;
        }

        animator = GetComponent<Animator>();
        if (animator == null || !animator.isHuman)
        {
            Debug.LogError("[MOCAP] ¡El modelo debe tener un Animator configurado como Humanoid!");
            return;
        }

        rotacionAvatarInicial = transform.rotation;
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

        // Desactivar cualquier superposición de arcos o números de ángulos si existiera en el avatar
        var superposicionExistente = GetComponent<SuperposicionAngulosArticulares>();
        if (superposicionExistente != null)
        {
            superposicionExistente.mostrar = false;
            superposicionExistente.mostrarBotonUI = false;
            superposicionExistente.enabled = false;
        }
    }

    public void EstablecerEstabilizarPedaleo(bool activo)
    {
        if (estabilizarAperturaEnPedaleo == activo) return;
        estabilizarAperturaEnPedaleo = activo;
        PlayerPrefs.SetInt(PrefsKeyEstabilizarPedaleo, activo ? 1 : 0);
        PlayerPrefs.Save();
        Debug.Log($"<color=cyan>[MOCAP]</color> Estabilización lateral en pedaleo (>20° -> x0.15): {(activo ? "ACTIVADA" : "DESACTIVADA")}");
    }

    [ContextMenu("Recargar Configuración")]
    public void CargarConfiguracionDesdeSO()
    {
        if (configuracionSensores == null || animator == null || !animator.isHuman) return;

        var anteriores = vinculos;
        vinculos = new Dictionary<HumanBodyBones, VinculoSensor>();
        huesosTransform.Clear();
        int sesion = sistemaConexion != null ? sistemaConexion.SesionOrientacion : 0;
        bool nuevaSesion = sesion != sesionOrientacion;
        if (nuevaSesion)
        {
            sesionOrientacion = sesion;
            autocalibradoInicial = false;
            tiempoPrimerDato = 0f;
        }

        foreach (HumanBodyBones b in System.Enum.GetValues(typeof(HumanBodyBones)))
        {
            if (b != HumanBodyBones.LastBone)
            {
                Transform tr = animator.GetBoneTransform(b);
                if (tr != null) huesosTransform[b] = tr;
            }
        }

        int sensoresExitosos = 0;
        foreach (var slot in configuracionSensores.sensores)
        {
            if (slot == null || string.IsNullOrWhiteSpace(slot.MacAddress)) continue;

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
                if (t != null && !vinculos.ContainsKey(bone))
                {
                    string mac = slot.MacAddress.Trim().ToUpperInvariant();
                    var vinculo = new VinculoSensor
                    {
                        mac = mac,
                        nombre = slot.Nombre,
                        claveMontaje = $"MoCap_MontajeV1_{slot.Nombre}_{bone}_{mac}"
                    };
                    if (!nuevaSesion && anteriores.TryGetValue(bone, out VinculoSensor anterior) &&
                        anterior.claveMontaje == vinculo.claveMontaje)
                    {
                        vinculo = anterior;
                        anteriores.Remove(bone);
                    }
                    CargarReferenciaMontaje(vinculo);
                    vinculos.Add(bone, vinculo);
                    huesosTransform[bone] = t;
                    sensoresExitosos++;
                }
            }
        }
        foreach (var bone in anteriores.Keys) LimpiarEstadoHueso(bone);
        Debug.Log($"<color=cyan>[MOCAP]</color> Configuración cargada: {sensoresExitosos} sensores vinculados al modelo.");
    }

    private static bool NormalizarRotacion(Quaternion rotacion, out Quaternion normalizada)
    {
        float magnitud2 = Quaternion.Dot(rotacion, rotacion);
        normalizada = default;
        if (!float.IsFinite(magnitud2) || magnitud2 < 0.0001f) return false;
        normalizada = rotacion.normalized;
        return true;
    }

    private static void CargarReferenciaMontaje(VinculoSensor vinculo)
    {
        vinculo.offset = null;
        string json = PlayerPrefs.GetString(vinculo.claveMontaje, "");
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            var referencia = JsonUtility.FromJson<ReferenciaMontaje>(json);
            if (referencia != null &&
                NormalizarRotacion(referencia.sensor, out Quaternion sensor) &&
                NormalizarRotacion(referencia.hueso, out Quaternion hueso))
            {
                vinculo.huesoReferencia = hueso;
                vinculo.offset = Quaternion.Inverse(sensor) * hueso;
            }
        }
        catch (System.ArgumentException)
        {
            Debug.LogWarning($"[MOCAP] Referencia de montaje ilegible: {vinculo.claveMontaje}");
        }
    }

    private void LimpiarEstadoHueso(HumanBodyBones bone)
    {
        sensorRotCalibracion.Remove(bone);
        sensorYawCalibracion.Remove(bone);
        sensorAccelCalibracion.Remove(bone);
        angulosArticularesFiltrados.Remove(bone);
        ultimasRotacionesSensorEstables.Remove(bone);
        ultimasRotacionesRelativasEstables.Remove(bone);
        rotacionesObjetivoEstables.Remove(bone);
    }

    private bool ObtenerMuestraActual(VinculoSensor vinculo, out IMUData datos)
    {
        datos = null;
        return sistemaConexion != null &&
            sistemaConexion.UltimaVezVisto.TryGetValue(vinculo.mac, out float ultimaVez) &&
            Time.time - ultimaVez <= 1f &&
            sistemaConexion.SensoresActivos.TryGetValue(vinculo.mac, out datos) && datos != null;
    }

    private bool HaySensoresActivos()
    {
        foreach (var vinculo in vinculos.Values)
            if (ObtenerMuestraActual(vinculo, out _)) return true;
        return false;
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

        if (pendingCargarConfig || sesionOrientacion != sistemaConexion.SesionOrientacion)
        {
            pendingCargarConfig = false;
            CargarConfiguracionDesdeSO();
        }

        // Auto-calibración automática 0.5 segundos después de que los datos comiencen a fluir
        if (!autocalibradoInicial && HaySensoresActivos())
        {
            if (tiempoPrimerDato == 0f) tiempoPrimerDato = Time.time;
            if (Time.time - tiempoPrimerDato > 0.5f)
            {
                AutocalibrarTPose();
                autocalibradoInicial = true;
            }
        }

        // Procesar solicitudes de calibración y recarga
        if (pendingCalibrarTPose)
        {
            pendingCalibrarTPose = false;
            CalibrarTPose();
        }

        // Iterar en orden jerárquico ESTRICTO (raíz -> hojas)
        foreach (HumanBodyBones bone in ordenJerarquico)
        {
            bool datosValidos = false;
            if (vinculos.TryGetValue(bone, out VinculoSensor vinculo))
            {
                if (ObtenerMuestraActual(vinculo, out IMUData datos))
                {
                    Quaternion rotacion = default;
                    bool conMontaje = vinculo.offset.HasValue && datos.muestraCruda;
                    bool orientacionValida = conMontaje
                        ? datos.orientacionFija.HasValue && NormalizarRotacion(datos.orientacionFija.Value, out rotacion)
                        : NormalizarRotacion(new Quaternion(datos.qx, datos.qy, datos.qz, datos.qw), out rotacion);
                    if (orientacionValida)
                    {
                        if (vinculo.usandoMontaje != conMontaje) LimpiarEstadoHueso(bone);
                        vinculo.usandoMontaje = conMontaje;
                        ActualizarRotacionHueso(bone, datos, rotacion, vinculo);
                        datosValidos = true;
                    }
                }
            }

            if (!datosValidos)
            {
                // Al volver en reposo se debe calcular el objetivo desde la primera muestra fija nueva.
                if (vinculo != null && vinculo.usandoMontaje) ultimasRotacionesSensorEstables.Remove(bone);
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

    void ActualizarRotacionHueso(HumanBodyBones bone, IMUData datos, Quaternion rawSensorRot, VinculoSensor vinculo)
    {
        // 2. Auto-calibración dinámica para sensores tardíos
        if (!vinculo.usandoMontaje && !sensorRotCalibracion.ContainsKey(bone))
        {
            sensorRotCalibracion[bone] = rawSensorRot;
            sensorYawCalibracion[bone] = ExtraerYawSensor(rawSensorRot);
            sensorAccelCalibracion[bone] = new Vector3(datos.ax, datos.ay, datos.az);
        }
        else if (!vinculo.usandoMontaje && !sensorYawCalibracion.ContainsKey(bone))
        {
            sensorYawCalibracion[bone] = ExtraerYawSensor(sensorRotCalibracion[bone]);
        }

        if (!sensorAccelCalibracion.ContainsKey(bone))
        {
            sensorAccelCalibracion[bone] = new Vector3(datos.ax, datos.ay, datos.az);
        }

        Quaternion rotOriginalGlobal;
        if (vinculo.usandoMontaje)
        {
            rotOriginalGlobal = transform.rotation * vinculo.huesoReferencia;
        }
        else if (!rotacionesInicialesTPose.TryGetValue(bone, out rotOriginalGlobal))
        {
            rotOriginalGlobal = Quaternion.identity;
        }

        bool tieneRotacionAnterior = ultimasRotacionesSensorEstables.TryGetValue(bone, out Quaternion rotAnteriorFrame);
        if (!tieneRotacionAnterior) rotAnteriorFrame = rawSensorRot;

        if (!ultimasRotacionesRelativasEstables.ContainsKey(bone))
        {
            ultimasRotacionesRelativasEstables[bone] = Quaternion.identity;
        }

        // 3. Filtro fino anti-microtemblor en reposo físico absoluto (< 1.5 deg/s)
        ultimasRotacionesSensorEstables[bone] = rawSensorRot;
        float deltaAnguloCuaternion = Quaternion.Angle(rotAnteriorFrame, rawSensorRot);
        float magnitudCuaternion = (Time.deltaTime > 0.0001f) ? (deltaAnguloCuaternion / Time.deltaTime) : 0f;

        float magGyro = Mathf.Sqrt(datos.gx * datos.gx + datos.gy * datos.gy + datos.gz * datos.gz);
        bool enReposoAbsoluto = (magnitudCuaternion < 1.0f) && (magGyro < 1.5f);

        Quaternion rotEstableActual = rotacionesObjetivoEstables.TryGetValue(bone, out Quaternion rEst) ? rEst : rotOriginalGlobal;

        if (enReposoAbsoluto && !vinculo.usandoMontaje)
        {
            if (EsHuesoDependiente(bone))
            {
                Quaternion qRelCongelada = ultimasRotacionesRelativasEstables[bone];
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

        // 4. Desacople y cálculo de la orientación instantánea respecto a la T-Pose de calibración (sin alterar jamás sensorRotCalibracion)
        // Montaje: sensor -> marco fijo; offset: hueso -> sensor. El giro relativo queda en el marco del avatar.
        Quaternion qRelLocal = vinculo.usandoMontaje
            ? rawSensorRot * vinculo.offset.Value * Quaternion.Inverse(vinculo.huesoReferencia)
            : Quaternion.Inverse(sensorRotCalibracion[bone]) * rawSensorRot;

        // Mantener qRelLocal siempre en el hemisferio canónico positivo (w >= 0, arco corto <= 180°)
        if (qRelLocal.w < 0f)
        {
            qRelLocal = new Quaternion(-qRelLocal.x, -qRelLocal.y, -qRelLocal.z, -qRelLocal.w);
        }

        // Si el check de estabilización en pedaleo está activo, proyectar qRelLocal eliminando el giro horizontal (Yaw)
        // de forma puramente geométrica y sin memoria, evitando deriva lateral o inversión de ejes sin causar temblor.
        if (estabilizarAperturaEnPedaleo &&
            (bone == HumanBodyBones.LeftUpperLeg || bone == HumanBodyBones.RightUpperLeg ||
             bone == HumanBodyBones.LeftLowerLeg || bone == HumanBodyBones.RightLowerLeg))
        {
            qRelLocal = EliminarTwistYawLocal(qRelLocal);
        }

        ultimasRotacionesRelativasEstables[bone] = qRelLocal;
        Quaternion relativeRotGlobal = transform.rotation * qRelLocal * Quaternion.Inverse(transform.rotation);
        Quaternion rotSensorCandidata = relativeRotGlobal * rotOriginalGlobal;

        // 5. Aplicar restricciones anatómicas y biomecánicas estrictas (rodillas, codos, caderas)
        Quaternion rotSensorRestringida = AplicarRestriccionAnatomica(bone, rotSensorCandidata);

        // 6. Rotación final validada por los límites biomecánicos humanos
        Quaternion rotacionFinal = rotSensorRestringida;
        rotacionesObjetivoEstables[bone] = rotacionFinal;

        // 7. Representación en vivo sobre el modelo 3D sin retraso ni acumulación temporal:
        if (huesosTransform.TryGetValue(bone, out Transform tActual) && tActual != null)
        {
            if (sensibilidadFiltro >= 85.0f)
            {
                tActual.rotation = rotacionFinal;
            }
            else
            {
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

    /// <summary>
    /// Descomposición Swing-Twist sobre el eje Y local (q_swing = q * Inverse(q_twist)):
    /// Elimina el 100% de la rotación horizontal/axial (Yaw) por la derecha,
    /// preservando intactos el Pitch sagital (X) y el Roll lateral (Z).
    /// </summary>
    private Quaternion EliminarTwistYawLocal(Quaternion q)
    {
        float magY = Mathf.Sqrt(q.y * q.y + q.w * q.w);
        if (magY < 0.0001f) return q;
        float cy = q.w / magY;
        float sy = q.y / magY;
        return new Quaternion(
            cy * q.x + sy * q.z,
            0f,
            cy * q.z - sy * q.x,
            cy * q.w + sy * q.y
        );
    }

    public void CalibrarTPose()
    {
        if (sistemaConexion != null && sesionOrientacion != sistemaConexion.SesionOrientacion)
            CargarConfiguracionDesdeSO();

        bool guardar = false;
        bool recalibrarLegacy = false;
        foreach (var entry in vinculos)
        {
            var vinculo = entry.Value;
            string etiqueta = $"{vinculo.nombre} ({vinculo.mac})";
            if (!ObtenerMuestraActual(vinculo, out IMUData datos))
            {
                Debug.Log($"[MOCAP T-pose] {etiqueta}: sin muestra reciente; referencia conservada.");
                continue;
            }

            if (!datos.muestraCruda)
            {
                bool temporal = CalibrarReferenciaLegacy(entry.Key, datos);
                recalibrarLegacy |= temporal;
                Debug.Log($"[MOCAP T-pose] {etiqueta}: {(temporal ? "calibración temporal legacy" : "cuaternión inválido")}; referencia persistente conservada.");
                continue;
            }

            if (!sistemaConexion.HayQuietudParaMontaje(vinculo.mac) || !datos.orientacionFija.HasValue ||
                !NormalizarRotacion(datos.orientacionFija.Value, out Quaternion sensor) ||
                !rotacionesInicialesTPose.TryGetValue(entry.Key, out Quaternion rotOriginal) ||
                !NormalizarRotacion(Quaternion.Inverse(rotacionAvatarInicial) * rotOriginal, out Quaternion hueso))
            {
                Debug.Log($"[MOCAP T-pose] {etiqueta}: falta una ventana reciente y estable de reposo con gravedad válida; referencia conservada.");
                continue;
            }

            PlayerPrefs.SetString(vinculo.claveMontaje, JsonUtility.ToJson(new ReferenciaMontaje { sensor = sensor, hueso = hueso }));
            vinculo.huesoReferencia = hueso;
            vinculo.offset = Quaternion.Inverse(sensor) * hueso;
            LimpiarEstadoHueso(entry.Key);
            guardar = true;
            Debug.Log($"[MOCAP T-pose] {etiqueta}: referencia de montaje guardada.");
        }
        if (guardar) PlayerPrefs.Save();
        if (recalibrarLegacy) sistemaConexion.CalibrarOffsetsGiroscopio();
    }

    private bool CalibrarReferenciaLegacy(HumanBodyBones bone, IMUData datos)
    {
        if (!NormalizarRotacion(new Quaternion(datos.qx, datos.qy, datos.qz, datos.qw), out Quaternion rawRot))
            return false;

        LimpiarEstadoHueso(bone);
        sensorRotCalibracion[bone] = rawRot;
        sensorAccelCalibracion[bone] = new Vector3(datos.ax, datos.ay, datos.az);
        return true;
    }

    private void AutocalibrarTPose()
    {
        foreach (var entry in vinculos)
        {
            if (entry.Value.offset.HasValue) continue;
            if (ObtenerMuestraActual(entry.Value, out IMUData datos)) CalibrarReferenciaLegacy(entry.Key, datos);
            else LimpiarEstadoHueso(entry.Key);
        }
        if (sistemaConexion != null)
        {
            sistemaConexion.CalibrarOffsetsGiroscopio();
        }

        // 3. Limpiar ángulos articulares y referencias de estabilidad previas para sincronización instantánea
        // La calibración automática legacy no debe sustituir la pose de los slots persistidos.
        if (HayMontajesGuardados()) return;
        angulosArticularesFiltrados.Clear();
        rotacionesObjetivoEstables.Clear();

        // 4. Restaurar físicamente la posición original del hueso raíz (Hips) para realinear al avatar en el espacio
        Transform hipsTransform = (animator != null) ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
        if (hipsTransform != null && posicionesInicialesTPose.TryGetValue(HumanBodyBones.Hips, out Vector3 posOriginal))
        {
            hipsTransform.position = posOriginal;
        }

        // 5. RESTAURAR FÍSICAMENTE TODOS LOS HUESOS DEL MODELO 3D A SU T-POSE ORIGINAL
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

    private bool HayMontajesGuardados()
    {
        foreach (var vinculo in vinculos.Values)
            if (vinculo.offset.HasValue) return true;
        return false;
    }

    HumanBodyBones MapearNombreAHueso(string nombre)
    {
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

        Vector3 dirFemurWorld = -transform.up;
        dirPadreLocal[boneTibia] = (Quaternion.Inverse(rotFemurTPose) * dirFemurWorld).normalized;
        dirHuesoLocal[boneFemur] = dirPadreLocal[boneTibia];

        Vector3 dirTibiaWorld = -transform.up;
        dirHuesoLocal[boneTibia] = (Quaternion.Inverse(rotTibiaTPose) * dirTibiaWorld).normalized;

        Vector3 axisWorld = transform.right;

        ejesHingeRodillaLocal[boneTibia] = (Quaternion.Inverse(rotTibiaTPose) * axisWorld).normalized;
        ejeHingePadreLocal[boneTibia] = (Quaternion.Inverse(rotFemurTPose) * axisWorld).normalized;
    }

    private void CalcularGeometriaCodo(HumanBodyBones boneCodo, HumanBodyBones boneBrazo, HumanBodyBones boneMano)
    {
        if (!rotacionesInicialesTPose.TryGetValue(boneBrazo, out Quaternion rotBrazoTPose) ||
            !rotacionesInicialesTPose.TryGetValue(boneCodo, out Quaternion rotCodoTPose))
            return;

        Vector3 dirBrazoWorld = (boneCodo == HumanBodyBones.LeftLowerArm) ? -transform.right : transform.right;
        dirPadreLocal[boneCodo] = (Quaternion.Inverse(rotBrazoTPose) * dirBrazoWorld).normalized;

        Vector3 dirAntebrazoWorld = dirBrazoWorld;
        dirHuesoLocal[boneCodo] = (Quaternion.Inverse(rotCodoTPose) * dirAntebrazoWorld).normalized;

        Vector3 axisWorld = (boneCodo == HumanBodyBones.LeftLowerArm) ? transform.up : -transform.up;

        ejesHingeCodoLocal[boneCodo] = (Quaternion.Inverse(rotCodoTPose) * axisWorld).normalized;
        ejeHingePadreLocal[boneCodo] = (Quaternion.Inverse(rotBrazoTPose) * axisWorld).normalized;
    }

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
        float angulo;
        if (x <= 0.0f)
        {
            // Si y < -0.25f la tibia está en flexión profunda (>105°), evitar salto antipodal a 0°
            if (y < -0.25f)
            {
                angulo = angulosArticularesFiltrados.TryGetValue(bone, out float prevFlex) && prevFlex > 60f ? prevFlex : 145.0f;
            }
            else
            {
                angulo = 0.0f;
            }
        }
        else if (y < -0.5f && x < 0.25f)
        {
            angulo = angulosArticularesFiltrados.TryGetValue(bone, out float prevAng) ? prevAng : 0.0f;
        }
        else
        {
            angulo = Mathf.Atan2(x, y) * Mathf.Rad2Deg;
        }

        float anguloClamped = Mathf.Clamp(angulo, 0.0f, 145.0f);
        angulosArticularesFiltrados[bone] = anguloClamped;

        Vector3 axisHingeLocal = ejesHingeRodillaLocal.TryGetValue(bone, out Vector3 aHinge)
            ? aHinge
            : (Quaternion.Inverse(rotHuesoTPose) * transform.right).normalized;

        Quaternion rotHinge = Quaternion.AngleAxis(anguloClamped, axisHingeLocal);
        return rotNeutro * rotHinge;
    }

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

        Quaternion rotNeutro = tPadre.rotation * (Quaternion.Inverse(rotPadreTPose) * rotHuesoTPose);
        Quaternion rotRelativa = Quaternion.Inverse(rotNeutro) * rotCandidata;

        Vector3 vAntebrazoLocal = dirHuesoLocal.TryGetValue(bone, out Vector3 vAL) ? vAL : (Quaternion.Inverse(rotHuesoTPose) * ((bone == HumanBodyBones.LeftLowerArm) ? -transform.right : transform.right)).normalized;
        Vector3 vAdelanteLocal = (Quaternion.Inverse(rotHuesoTPose) * transform.forward).normalized;

        Vector3 vRotada = rotRelativa * vAntebrazoLocal;

        float y = Vector3.Dot(vRotada, vAntebrazoLocal);
        float x = Vector3.Dot(vRotada, vAdelanteLocal);

        float angulo;
        if (x <= 0.0f)
        {
            angulo = (y < -0.25f && angulosArticularesFiltrados.TryGetValue(bone, out float prevCodo) && prevCodo > 60f) ? prevCodo : 0.0f;
        }
        else if (y < -0.5f && x < 0.25f)
        {
            angulo = angulosArticularesFiltrados.TryGetValue(bone, out float prevAng) ? prevAng : 0.0f;
        }
        else
        {
            angulo = Mathf.Atan2(x, y) * Mathf.Rad2Deg;
        }
        float anguloClamped = Mathf.Clamp(angulo, 0f, 145f);
        angulosArticularesFiltrados[bone] = anguloClamped;

        Vector3 axisHingeLocal = ejesHingeCodoLocal.TryGetValue(bone, out Vector3 aHinge)
            ? aHinge
            : (Quaternion.Inverse(rotHuesoTPose) * ((bone == HumanBodyBones.LeftLowerArm) ? transform.up : -transform.up)).normalized;

        Quaternion rotHinge = Quaternion.AngleAxis(anguloClamped, axisHingeLocal);
        return rotNeutro * rotHinge;
    }

    /// <summary>
    /// Valida y restringe suavemente la cinemática de la cadera (fémur / UpperLeg) con respecto a la pelvis:
    /// - Permite libre movimiento de pedaleo, sentadilla y marcha en el plano sagital (-25° a 130°).
    /// - Permite movimiento lateral y rotación axial del muslo.
    /// - Si 'estabilizarAperturaEnPedaleo' está activo (check en pantalla), aplica factorPedaleoSagital
    ///   al subir el muslo más de 20° (multiplicando el ángulo lateral por 0.15 para bloquear el 85% de la apertura lateral).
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

        // 4. Marco de referencia anatómico del cuerpo/pelvis del avatar
        Quaternion rotPelvisRelativa = tPadre.rotation * Quaternion.Inverse(rotPadreTPose);
        Quaternion rotPelvisBodyWorld = rotPelvisRelativa * transform.rotation;

        // Proyección del vector del fémur en el marco anatómico del cuerpo:
        // - y: longitudinal (+1 arriba, -1 abajo hacia el suelo en T-pose)
        // - z: sagital (+1 adelante / flexión hacia el pecho, -1 atrás / hiperextensión)
        // - x: coronal (+1 derecha, -1 izquierda)
        Vector3 vFemurBody = (Quaternion.Inverse(rotPelvisBodyWorld) * vFemurWorldCandidato).normalized;

        // 5. Ángulo de flexión sagital (avance hacia adelante/arriba en pedaleo, marcha o sentadilla):
        float anguloFlexionSagital = Mathf.Atan2(vFemurBody.z, -vFemurBody.y) * Mathf.Rad2Deg;

        // Evitar inversión por salto de rama (±180°) únicamente cuando el muslo ya viene en flexión alta (> 60°):
        if (anguloFlexionSagital < -90.0f && vFemurBody.y > 0.25f &&
            angulosArticularesFiltrados.TryGetValue(bone, out float prevFlexCadera) && prevFlexCadera > 60.0f)
        {
            anguloFlexionSagital += 360.0f;
        }

        float flexClamped = Mathf.Clamp(anguloFlexionSagital, -25.0f, 130.0f);

        // 6. Movimiento lateral del muslo (abducción hacia afuera / aducción hacia adentro):
        float magSagital = Mathf.Sqrt(vFemurBody.y * vFemurBody.y + vFemurBody.z * vFemurBody.z);
        float anguloLateralCoronal = Mathf.Atan2(vFemurBody.x, Mathf.Max(0.0001f, magSagital)) * Mathf.Rad2Deg;

        // Check configurable en pantalla: si está activado, al subir el muslo más de 20° reduce la apertura lateral al 15% (bloquea el 85%)
        if (estabilizarAperturaEnPedaleo)
        {
            float factorPedaleoSagital = Mathf.Clamp01((Mathf.Abs(flexClamped) - 20.0f) / 25.0f);
            anguloLateralCoronal *= (1.0f - 0.85f * factorPedaleoSagital);
        }

        float latMin = (bone == HumanBodyBones.RightUpperLeg) ? -35.0f : -80.0f;
        float latMax = (bone == HumanBodyBones.RightUpperLeg) ? 80.0f : 35.0f;
        float latClamped = Mathf.Clamp(anguloLateralCoronal, latMin, latMax);

        // Registrar ángulo para telemetría
        angulosArticularesFiltrados[bone] = Mathf.Clamp(flexClamped, 0f, 130f);

        // 7. Reconstrucción 3D completa del fémur (3-DoF: Flexión sagital + Abducción/Aducción + Rotación sobre sí mismo):
        float flexClampedRad = flexClamped * Mathf.Deg2Rad;
        float latClampedRad = latClamped * Mathf.Deg2Rad;
        float cosLat = Mathf.Cos(latClampedRad);
        Vector3 vFemurBodyClamped = new Vector3(
            Mathf.Sin(latClampedRad),
            -Mathf.Cos(flexClampedRad) * cosLat,
            Mathf.Sin(flexClampedRad) * cosLat
        ).normalized;

        Vector3 vFemurWorldNeutro = (rotNeutro * vFemurLocal).normalized;
        Vector3 vFemurWorldClamped = (rotPelvisBodyWorld * vFemurBodyClamped).normalized;
        Quaternion qSwingClamped = Quaternion.FromToRotation(vFemurWorldNeutro, vFemurWorldClamped);
        Quaternion rotSinTwist = qSwingClamped * rotNeutro;

        // 8. Preservar la rotación del muslo sobre su propio eje longitudinal (rotación interna/externa de cadera):
        Quaternion qTwistResidual = rotCandidata * Quaternion.Inverse(rotSinTwist);
        Vector3 vecTwist = new Vector3(qTwistResidual.x, qTwistResidual.y, qTwistResidual.z);
        float sinHalfTwist = Vector3.Dot(vecTwist, vFemurWorldClamped);
        float anguloTwistAxial = 2.0f * Mathf.Atan2(sinHalfTwist, qTwistResidual.w) * Mathf.Rad2Deg;
        if (anguloTwistAxial > 180.0f) anguloTwistAxial -= 360.0f;
        if (anguloTwistAxial < -180.0f) anguloTwistAxial += 360.0f;

        if (estabilizarAperturaEnPedaleo)
        {
            float factorPedaleoSagital = Mathf.Clamp01((Mathf.Abs(flexClamped) - 20.0f) / 25.0f);
            anguloTwistAxial *= (1.0f - 0.85f * factorPedaleoSagital);
        }

        float twistClamped = Mathf.Clamp(anguloTwistAxial, -70.0f, 70.0f);
        Quaternion qTwistClamped = Quaternion.AngleAxis(twistClamped, vFemurWorldClamped);

        return qTwistClamped * rotSinTwist;
    }

    #endregion

    private void OnGUI()
    {
        if (!mostrarBotonEstabilizarPedaleo) return;

        if (estiloTogglePedaleoUI == null)
        {
            estiloTogglePedaleoUI = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true,
                padding = new RectOffset(8, 8, 4, 4)
            };
        }

        float ancho = 235f;
        float altoCheck = 42f;
        float x = Screen.width - ancho - 16f;
        float yBase = Mathf.Clamp(Screen.height * 0.48f, 260f, Screen.height - 110f);

        Color colorPrevio = GUI.backgroundColor;
        GUI.backgroundColor = estabilizarAperturaEnPedaleo
            ? new Color(0.15f, 0.65f, 0.95f, 0.95f)
            : new Color(0.25f, 0.25f, 0.32f, 0.90f);

        string iconoCheck = estabilizarAperturaEnPedaleo ? "☑" : "☐";
        string textoCheck = $"{iconoCheck} Limitar apertura en pedaleo\n     (Muslo >20° atenúa 85% lateral)";

        if (GUI.Button(new Rect(x, yBase, ancho, altoCheck), textoCheck, estiloTogglePedaleoUI))
        {
            EstablecerEstabilizarPedaleo(!estabilizarAperturaEnPedaleo);
        }

        GUI.backgroundColor = colorPrevio;
    }
}
