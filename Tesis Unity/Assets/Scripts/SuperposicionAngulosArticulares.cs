using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Superposición (overlay) 3D en vivo de los ángulos articulares sobre el avatar.
/// Dibuja, por articulación: dos trazos cortos de los segmentos óseos, un arco compacto que representa el ángulo
/// medido y una etiqueta flotante ubicada POR FUERA de la silueta del modelo 3D (conectada por una línea guía sutil)
/// para que ni el modelo 3D tape los ángulos ni los textos tapen al modelo 3D.
///
/// - Usa EXACTAMENTE las mismas fórmulas vectoriales que GrabadorDatosCSV.
/// - Todo se proyecta hacia la cámara por delante de la malla y usa ZTest Always (incluido en Resources para el .exe).
/// - Tecla [F9] (o el botón en pantalla, o el método público Alternar()) para mostrar/ocultar.
/// - Optimizado para 0 reconstrucciones innecesarias de malla TextMeshPro por fotograma.
/// </summary>
[DefaultExecutionOrder(100)] // Después de ControladorHuesosMoCap (orden 0) para seguir la pose final
public class SuperposicionAngulosArticulares : MonoBehaviour
{
    [Header("Control")]
    [Tooltip("Mostrar u ocultar la superposición de ángulos")]
    public bool mostrar = false;
    [Tooltip("Tecla para alternar la superposición (por defecto F9)")]
    public KeyCode teclaAlternar = KeyCode.F9;
    [Tooltip("Mostrar el control de ángulos en pantalla (F9)")]
    public bool mostrarBotonUI = false;
    [Tooltip("Si es true y hay sensores transmitiendo, dibuja solo las articulaciones con sensor activo. Si ningún sensor transmite (traje offline), se dibujan todas.")]
    public bool soloArticulacionesConSensorActivo = false;

    [Header("Aspecto Compacto y Posición Exterior")]
    [Tooltip("Radio base del arco en metros (compacto para no tapar el modelo)")]
    public float radioArco = 0.08f;
    [Tooltip("Grosor base de las líneas en metros")]
    public float grosorLinea = 0.009f;
    [Tooltip("Tamaño de la fuente de las etiquetas TextMeshPro")]
    public float tamanoTexto = 1.45f;
    [Tooltip("Distancia de cámara a la que la escala visual es 1x")]
    public float distanciaReferencia = 6.0f;
    [Tooltip("Distancia mínima desde el eje central del cuerpo hacia afuera para el inicio del texto (m)")]
    public float distanciaLateralExterior = 0.25f;
    [Tooltip("Margen lateral desde el centro del hueso hacia afuera (supera el grosor de la piel del modelo) (m)")]
    public float margenDesdeArticulacion = 0.19f;
    [Tooltip("Separación vertical mínima entre etiquetas del mismo lado para evitar solapamientos (m)")]
    public float separacionVerticalMinima = 0.18f;
    [Tooltip("Avance hacia la cámara a lo largo del rayo visual para que la malla 3D jamás tape los ángulos en el .exe (m)")]
    public float avanceFrenteMalla = 0.38f;
    [Range(8, 32)] public int segmentosArco = 14;

    [Header("Rangos verdes por articulación (grados, según definición del CSV)")]
    public Vector2 rangoCadera = new Vector2(20f, 110f);
    public Vector2 rangoRodilla = new Vector2(20f, 115f);
    public Vector2 rangoTobillo = new Vector2(70f, 125f);
    public Vector2 rangoHombro = new Vector2(40f, 110f);
    public Vector2 rangoCodo = new Vector2(0f, 90f);
    [Tooltip("Grados fuera del rango verde que se muestran en amarillo (más allá = rojo)")]
    public float margenAmarillo = 15f;

    private static readonly Color Verde = new Color(0.15f, 0.95f, 0.35f, 1f);
    private static readonly Color Amarillo = new Color(1.00f, 0.88f, 0.10f, 1f);
    private static readonly Color Rojo = new Color(1.00f, 0.25f, 0.20f, 1f);
    private static readonly Color Neutro = new Color(0.92f, 0.95f, 0.98f, 1f);

    private enum Tipo { Cadera, Rodilla, Tobillo, Hombro, Codo }

    internal enum CoberturaGuia { SinSenal, Parcial, SinGeometria, Completa }

    private class Articulacion
    {
        public ColumnaAngular serie;
        public string etiqueta;
        public Tipo tipo;
        public bool esLadoDerecho;
        public int ordenAnatomico; // 0=Hombro, 1=Codo, 2=Cadera, 3=Rodilla, 4=Tobillo
        public Transform t1, t2, t3, t4;

        // Requisitos de sensor activo (mismo criterio que GrabadorDatosCSV)
        public HumanBodyBones sensorA;
        public string claveA;
        public bool requiereB;
        public HumanBodyBones sensorB;
        public string claveB;

        public GameObject raiz;
        public LineRenderer cuerpo;
        public LineRenderer arco;
        public LineRenderer referencia;
        public TextMeshPro texto;

        // Estado calculado en el fotograma actual para resolución de solapamientos
        public Vector3 verticeMundo;
        public Vector3 anclaArcoMundo;
        public float escalaActual;
        public float xDeseadoCam;
        public float yDeseadoCam;
        public float zProfundidadCam;
        public bool etiquetaSobreBrazoHorizontal;

        // Caché de propiedades de TMP para evitar reconstruir la malla de texto cada fotograma
        public int ultimoEntero = int.MinValue;
        public int ultimoNivel = -1;
        public int ultimoModoAlineacion = -1; // 0=SobreBrazo, 1=ColumnaIzq, 2=ColumnaDer
        public float ultimoTamanoFuente = -1f;
        public bool visible = true;
        public CoberturaGuia cobertura;
    }

    private readonly List<Articulacion> articulaciones = new List<Articulacion>();
    private readonly List<Articulacion> grupoIzquierdaPantalla = new List<Articulacion>(8);
    private readonly List<Articulacion> grupoDerechaPantalla = new List<Articulacion>(8);

    // Búferes pre-asignados para SetPositions (cero basura de memoria por frame)
    private readonly Vector3[] bufferCuerpo = new Vector3[3];
    private readonly Vector3[] bufferReferencia = new Vector3[2];
    private Vector3[] bufferArco;

    private Animator animator;
    private Transform huesoPelvis;
    private Transform huesoPecho;
    private GrabadorDatosCSV grabador;
    private Camera camara;
    private GameObject raizOverlay;
    private Material materialLineas;
    private Material materialTextoOverlay;
    private TMP_FontAsset fuenteTMP;
    private bool alternarPendiente = false;
    private float proximaBusquedaReferencias = 0f;
    private GUIStyle estiloBotonAngulos;
    private GameObject panelGuia;
    private ControladorHuesosMoCap poseGuia;
    private IReadOnlyList<RangoGuiaAngular> rangosGuia;
    internal bool UsaGuiaDePerfil => rangosGuia != null;
    private readonly HashSet<ColumnaAngular> objetivosFase = new HashSet<ColumnaAngular>();
    internal event System.Action GuiaActualizada;

    private const string PrefsKey = "MoCap_AngulosOverlay";

    internal void ConfigurarGuia(GameObject panel, GrabadorDatosCSV registro, IReadOnlyList<RangoGuiaAngular> rangos)
    {
        panelGuia = panel;
        grabador = registro;
        poseGuia = GetComponent<ControladorHuesosMoCap>();
        rangosGuia = rangos;
        mostrar = false;
        mostrarBotonUI = false;
        enabled = true;
    }

    internal void ElegirFase(FaseGuiaAngular fase)
    {
        objetivosFase.Clear();
        foreach (var rango in rangosGuia)
            if (rango.fase == fase) objetivosFase.Add(rango.articulacion);
    }

    internal (CoberturaGuia cobertura, int valor) LecturaGuia(ColumnaAngular serie)
    {
        if (camara == null) return (CoberturaGuia.SinGeometria, 0);
        foreach (var a in articulaciones)
            if (a.serie == serie) return (a.cobertura, a.ultimoEntero);
        return (CoberturaGuia.SinGeometria, 0);
    }

    void Start()
    {
        animator = GetComponent<Animator>();

        if (animator == null || !animator.isHuman)
        {
            Debug.LogWarning("[ANGULOS OVERLAY] No se encontró un Animator Humanoid; la superposición queda desactivada.");
            enabled = false;
            return;
        }

        huesoPelvis = animator.GetBoneTransform(HumanBodyBones.Hips);
        huesoPecho = animator.GetBoneTransform(HumanBodyBones.Chest);
        if (huesoPecho == null) huesoPecho = animator.GetBoneTransform(HumanBodyBones.Spine);

        // Asegurar tecla F9 y dimensiones compactas
        if (teclaAlternar == KeyCode.G) teclaAlternar = KeyCode.F9;
        if (tamanoTexto > 1.8f) tamanoTexto = 1.45f;
        if (radioArco > 0.11f) radioArco = 0.08f;
        if (grosorLinea > 0.013f) grosorLinea = 0.009f;
        if (segmentosArco > 16) segmentosArco = 14;

        bufferArco = new Vector3[segmentosArco + 1];

        if (!UsaGuiaDePerfil && PlayerPrefs.HasKey(PrefsKey))
        {
            mostrar = PlayerPrefs.GetInt(PrefsKey, 1) == 1;
        }

        InicializarMateriales();

        raizOverlay = new GameObject("SuperposicionAngulos");
        raizOverlay.transform.SetParent(null);
        raizOverlay.transform.position = Vector3.zero;
        raizOverlay.transform.rotation = Quaternion.identity;

        ConstruirArticulaciones();
        RefrescarReferencias(true);

        Debug.Log($"<color=cyan>[ANGULOS OVERLAY]</color> Inicializada con diseño exterior optimizado ({articulaciones.Count} articulaciones). Visible={mostrar} (Tecla [{teclaAlternar}])");
    }

    private void InicializarMateriales()
    {
        // 1. Cargar shader desde Resources para que NUNCA sea eliminado al compilar el .exe
        Shader shaderLineas = Resources.Load<Shader>("Shaders/MoCapLineOverlay");
        if (shaderLineas == null) shaderLineas = Shader.Find("MoCap/LineOverlay");
        if (shaderLineas == null) shaderLineas = Shader.Find("Sprites/Default");
        if (shaderLineas == null) shaderLineas = Shader.Find("Universal Render Pipeline/Unlit");
        if (shaderLineas == null) shaderLineas = Shader.Find("Unlit/Color");

        if (shaderLineas != null)
        {
            materialLineas = new Material(shaderLineas);
            materialLineas.SetInt("_ZTest", (int)CompareFunction.Always);
            materialLineas.SetInt("_ZWrite", 0);
            materialLineas.renderQueue = (int)RenderQueue.Overlay + 100;
        }

        // 2. Fuente y material TextMeshPro forzando ZTest Always directamente sobre el material SDF en Resources
        fuenteTMP = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (fuenteTMP == null) fuenteTMP = Resources.Load<TMP_FontAsset>("LiberationSans SDF");
        if (fuenteTMP == null) fuenteTMP = TMP_Settings.defaultFontAsset;

        if (fuenteTMP != null && fuenteTMP.material != null)
        {
            materialTextoOverlay = new Material(fuenteTMP.material);
            Shader shaderTextoOverlay = Shader.Find("TextMeshPro/Distance Field Overlay");
            if (shaderTextoOverlay != null)
            {
                materialTextoOverlay.shader = shaderTextoOverlay;
            }
            materialTextoOverlay.SetInt(ShaderUtilities.ShaderTag_ZTestMode, (int)CompareFunction.Always);
            materialTextoOverlay.SetInt("_ZTest", (int)CompareFunction.Always);
            materialTextoOverlay.SetInt("_ZWrite", 0);
            materialTextoOverlay.renderQueue = (int)RenderQueue.Overlay + 150;
        }
    }

    private void ConstruirArticulaciones()
    {
        Agregar(ColumnaAngular.HombroIzquierda, "Hombro Izq", Tipo.Hombro, false, 0, HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm,
            HumanBodyBones.LeftUpperArm, "brazo i");
        Agregar(ColumnaAngular.HombroDerecha, "Hombro Der", Tipo.Hombro, true, 0, HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
            HumanBodyBones.RightUpperArm, "brazo d");

        Agregar(ColumnaAngular.CodoIzquierda, "Codo Izq", Tipo.Codo, false, 1, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.LastBone,
            HumanBodyBones.LeftUpperArm, "brazo i", HumanBodyBones.LeftLowerArm, "antebrazo i");
        Agregar(ColumnaAngular.CodoDerecha, "Codo Der", Tipo.Codo, true, 1, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.LastBone,
            HumanBodyBones.RightUpperArm, "brazo d", HumanBodyBones.RightLowerArm, "antebrazo d");

        Agregar(ColumnaAngular.CaderaIzquierda, "Cadera Izq", Tipo.Cadera, false, 2, HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.LeftUpperLeg, "muslo i");
        Agregar(ColumnaAngular.CaderaDerecha, "Cadera Der", Tipo.Cadera, true, 2, HumanBodyBones.Spine, HumanBodyBones.Hips, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg,
            HumanBodyBones.RightUpperLeg, "muslo d");

        Agregar(ColumnaAngular.RodillaIzquierda, "Rodilla Izq", Tipo.Rodilla, false, 3, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LastBone,
            HumanBodyBones.LeftUpperLeg, "muslo i", HumanBodyBones.LeftLowerLeg, "pierna i");
        Agregar(ColumnaAngular.RodillaDerecha, "Rodilla Der", Tipo.Rodilla, true, 3, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.LastBone,
            HumanBodyBones.RightUpperLeg, "muslo d", HumanBodyBones.RightLowerLeg, "pierna d");

        Agregar(ColumnaAngular.TobilloIzquierda, "Tobillo Izq", Tipo.Tobillo, false, 4, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, HumanBodyBones.LastBone,
            HumanBodyBones.LeftLowerLeg, "pierna i", HumanBodyBones.LeftFoot, "pie i");
        Agregar(ColumnaAngular.TobilloDerecha, "Tobillo Der", Tipo.Tobillo, true, 4, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes, HumanBodyBones.LastBone,
            HumanBodyBones.RightLowerLeg, "pierna d", HumanBodyBones.RightFoot, "pie d");
    }

    private void Agregar(ColumnaAngular serie, string etiqueta, Tipo tipo, bool esLadoDerecho, int ordenAnatomico,
        HumanBodyBones h1, HumanBodyBones h2, HumanBodyBones h3, HumanBodyBones h4,
        HumanBodyBones sensorA, string claveA, HumanBodyBones sensorB = HumanBodyBones.LastBone, string claveB = null)
    {
        Articulacion a = new Articulacion
        {
            serie = serie,
            etiqueta = etiqueta,
            tipo = tipo,
            esLadoDerecho = esLadoDerecho,
            ordenAnatomico = ordenAnatomico,
            t1 = animator.GetBoneTransform(h1),
            t2 = animator.GetBoneTransform(h2),
            t3 = animator.GetBoneTransform(h3),
            t4 = (h4 != HumanBodyBones.LastBone) ? animator.GetBoneTransform(h4) : null,
            sensorA = sensorA,
            claveA = claveA,
            requiereB = (claveB != null),
            sensorB = sensorB,
            claveB = claveB
        };

        if (a.t1 == null || a.t2 == null) return;
        if (tipo == Tipo.Cadera || tipo == Tipo.Hombro)
        {
            if (a.t3 == null || a.t4 == null) return;
        }
        else if (tipo != Tipo.Tobillo && a.t3 == null)
        {
            return;
        }

        a.raiz = new GameObject("Ang_" + etiqueta.Replace(" ", "_"));
        a.raiz.transform.SetParent(raizOverlay.transform, false);

        a.cuerpo = CrearLinea(a.raiz.transform, "Cuerpo", 3);
        a.arco = CrearLinea(a.raiz.transform, "Arco", segmentosArco + 1);
        a.referencia = CrearLinea(a.raiz.transform, "LineaGuia", 2);

        GameObject goTexto = new GameObject("Texto");
        goTexto.transform.SetParent(a.raiz.transform, false);
        a.texto = goTexto.AddComponent<TextMeshPro>();
        if (fuenteTMP != null) a.texto.font = fuenteTMP;
        if (materialTextoOverlay != null)
        {
            a.texto.fontSharedMaterial = materialTextoOverlay;
            Renderer r = a.texto.renderer;
            if (r != null) r.sharedMaterial = materialTextoOverlay;
        }

        a.texto.alignment = TextAlignmentOptions.Center;
        a.texto.fontSize = tamanoTexto;
        a.ultimoTamanoFuente = tamanoTexto;
        a.texto.fontStyle = FontStyles.Bold;
        a.texto.richText = true;
        a.texto.lineSpacing = -18f;
        a.texto.textWrappingMode = TextWrappingModes.NoWrap;
        a.texto.overflowMode = TextOverflowModes.Overflow;
        a.texto.rectTransform.sizeDelta = new Vector2(4.0f, 1.5f);
        a.texto.outlineWidth = 0.26f;
        a.texto.outlineColor = new Color32(0, 0, 0, 255);

        articulaciones.Add(a);
    }

    private LineRenderer CrearLinea(Transform padre, string nombre, int puntos)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = puntos;
        lr.numCapVertices = 2;
        lr.numCornerVertices = 2;
        lr.alignment = LineAlignment.View;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        if (materialLineas != null) lr.sharedMaterial = materialLineas;
        return lr;
    }

    private void RefrescarReferencias(bool forzar)
    {
        if (!forzar && Time.unscaledTime < proximaBusquedaReferencias) return;
        proximaBusquedaReferencias = Time.unscaledTime + 1.0f;

        if (grabador == null) grabador = FindAnyObjectByType<GrabadorDatosCSV>();

        if (camara == null || !camara.isActiveAndEnabled)
        {
            camara = Camera.main;
            if (camara == null && Camera.allCamerasCount > 0)
            {
                foreach (Camera c in Camera.allCameras)
                {
                    if (c != null && c.isActiveAndEnabled && c.targetTexture == null) { camara = c; break; }
                }
            }
        }
    }

    /// <summary>Alterna la superposición (úsalo también desde el OnClick de un botón de la UI).</summary>
    public void Alternar()
    {
        EstablecerVisible(!mostrar);
    }

    public void EstablecerVisible(bool visible)
    {
        mostrar = visible;
        if (!UsaGuiaDePerfil)
        {
            PlayerPrefs.SetInt(PrefsKey, mostrar ? 1 : 0);
            PlayerPrefs.Save();
        }
        Debug.Log($"<color=cyan>[ANGULOS OVERLAY]</color> Visibilidad cambiada a: {(mostrar ? "VISIBLE" : "OCULTO")}");
    }

    void Update()
    {
        if (panelGuia != null && !panelGuia.activeInHierarchy) return;
#if ENABLE_INPUT_SYSTEM
        try
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f9Key.wasPressedThisFrame) alternarPendiente = true;
        }
        catch { }
#endif
        try
        {
            if (Input.GetKeyDown(teclaAlternar) || Input.GetKeyDown(KeyCode.F9)) alternarPendiente = true;
        }
        catch { }

        if (alternarPendiente)
        {
            alternarPendiente = false;
            Alternar();
        }
    }

    void LateUpdate()
    {
        if (raizOverlay == null) return;

        RefrescarReferencias(false);

        bool conGuia = panelGuia != null;
        if (!mostrar || (conGuia && !panelGuia.activeInHierarchy) || camara == null)
        {
            if (raizOverlay.activeSelf) raizOverlay.SetActive(false);
            if (mostrar && conGuia && panelGuia.activeInHierarchy) GuiaActualizada?.Invoke();
            return;
        }
        if (!raizOverlay.activeSelf) raizOverlay.SetActive(true);

        if (bufferArco == null || bufferArco.Length != segmentosArco + 1)
        {
            bufferArco = new Vector3[segmentosArco + 1];
        }

        bool mostrarTodas = !soloArticulacionesConSensorActivo;
        if (!conGuia && !mostrarTodas)
        {
            bool algunaActiva = false;
            for (int i = 0; i < articulaciones.Count; i++)
            {
                if (SensorActivo(articulaciones[i])) { algunaActiva = true; break; }
            }
            mostrarTodas = !algunaActiva;
        }

        Transform tc = camara.transform;
        Vector3 centroCuerpo = ObtenerCentroCuerpo();
        float xCentroCam = Vector3.Dot(centroCuerpo - tc.position, tc.right);

        float dotVistaTrasera = Vector3.Dot(transform.forward, tc.forward);
        bool invertirLadosEnPantalla = dotVistaTrasera > 0.45f;

        grupoIzquierdaPantalla.Clear();
        grupoDerechaPantalla.Clear();

        for (int i = 0; i < articulaciones.Count; i++)
        {
            Articulacion a = articulaciones[i];
            if (conGuia && !PrepararLecturaGuia(a))
            {
                AplicarVisibilidad(a, false);
                continue;
            }
            if (ActualizarGeometriaArticulacion(a, conGuia || mostrarTodas, tc, xCentroCam, invertirLadosEnPantalla, out bool vaIzquierdaPantalla))
            {
                if (conGuia) a.cobertura = CoberturaGuia.Completa;
                if (vaIzquierdaPantalla)
                    grupoIzquierdaPantalla.Add(a);
                else
                    grupoDerechaPantalla.Add(a);
            }
        }

        ResolverColumnaExterior(grupoIzquierdaPantalla, tc, true);
        ResolverColumnaExterior(grupoDerechaPantalla, tc, false);
        if (conGuia) GuiaActualizada?.Invoke();
    }

    private Vector3 ProyectarFrenteAMalla(Vector3 puntoMundo, Vector3 posCam)
    {
        Vector3 rayo = puntoMundo - posCam;
        float dist = rayo.magnitude;
        if (dist <= 0.5f) return puntoMundo;
        float nuevoDist = Mathf.Max(0.35f, dist - avanceFrenteMalla);
        return posCam + rayo * (nuevoDist / dist);
    }

    private Vector3 ObtenerCentroCuerpo()
    {
        if (huesoPelvis != null && huesoPecho != null)
            return (huesoPelvis.position + huesoPecho.position) * 0.5f;
        if (huesoPelvis != null)
            return huesoPelvis.position;
        return transform.position + Vector3.up * 1.0f;
    }

    private bool SensorActivo(Articulacion a)
    {
        if (grabador == null) return true;
        if (!grabador.TieneSensorActivoYTransmitiendo(a.sensorA, a.claveA)) return false;
        if (a.requiereB && !grabador.TieneSensorActivoYTransmitiendo(a.sensorB, a.claveB)) return false;
        return true;
    }

    private bool PrepararLecturaGuia(Articulacion a)
    {
        a.cobertura = CoberturaGuia.SinSenal;
        if (!objetivosFase.Contains(a.serie) || grabador == null) return false;

        bool senalA = grabador.TieneOrientacionVigente(a.sensorA, a.claveA, poseGuia);
        // A diferencia del filtro visual legado, el vector del torso requiere pelvis
        // para cadera y hombro, tal como en EsquemaAngulos.
        bool senalB = a.requiereB
            ? grabador.TieneOrientacionVigente(a.sensorB, a.claveB, poseGuia)
            : grabador.TieneOrientacionVigente(HumanBodyBones.Hips, "cadera", poseGuia);
        if (!senalA && !senalB) return false;
        if (!senalA || !senalB)
        {
            a.cobertura = CoberturaGuia.Parcial;
            return false;
        }
        a.cobertura = CoberturaGuia.SinGeometria;
        return true;
    }

    private static void AplicarVisibilidad(Articulacion a, bool visible)
    {
        if (a.visible == visible) return;
        a.visible = visible;
        a.raiz.SetActive(visible);
    }

    private bool TryGeometria(Articulacion a, out Vector3 j, out Vector3 u, out Vector3 v)
    {
        j = Vector3.zero; u = Vector3.zero; v = Vector3.zero;
        switch (a.tipo)
        {
            case Tipo.Rodilla:
            case Tipo.Codo:
                j = a.t2.position;
                u = a.t2.position - a.t1.position;
                v = a.t3.position - a.t2.position;
                break;
            case Tipo.Cadera:
                j = a.t3.position;
                u = a.t2.position - a.t1.position;
                v = a.t4.position - a.t3.position;
                break;
            case Tipo.Tobillo:
                j = a.t2.position;
                u = a.t2.position - a.t1.position;
                v = (a.t3 != null) ? (a.t3.position - a.t2.position) : a.t2.forward;
                break;
            case Tipo.Hombro:
                j = a.t3.position;
                u = a.t1.position - a.t2.position;
                v = a.t4.position - a.t3.position;
                break;
        }
        return u.sqrMagnitude > 1e-8f && v.sqrMagnitude > 1e-8f;
    }

    private Vector2 RangoVerde(Tipo tipo)
    {
        switch (tipo)
        {
            case Tipo.Cadera: return rangoCadera;
            case Tipo.Rodilla: return rangoRodilla;
            case Tipo.Tobillo: return rangoTobillo;
            case Tipo.Hombro: return rangoHombro;
            default: return rangoCodo;
        }
    }

    private int NivelPorRango(float angulo, Vector2 rango)
    {
        if (angulo >= rango.x && angulo <= rango.y) return 0; // verde
        float fuera = (angulo < rango.x) ? (rango.x - angulo) : (angulo - rango.y);
        return (fuera <= margenAmarillo) ? 1 : 2;               // amarillo / rojo
    }

    private static Color ColorDeNivel(int nivel)
    {
        return nivel == 0 ? Verde : (nivel == 1 ? Amarillo : Rojo);
    }

    private float SesgoVerticalPorTipo(Tipo tipo)
    {
        switch (tipo)
        {
            case Tipo.Hombro: return 0.14f;
            case Tipo.Codo: return 0.12f;
            case Tipo.Cadera: return 0.06f;
            case Tipo.Rodilla: return -0.02f;
            case Tipo.Tobillo: return -0.04f;
            default: return 0f;
        }
    }

    private bool ActualizarGeometriaArticulacion(Articulacion a, bool ignorarFiltroSensor, Transform tc,
        float xCentroCam, bool invertirLadosEnPantalla, out bool vaIzquierdaPantalla)
    {
        vaIzquierdaPantalla = true;
        if (a.raiz == null) return false;

        Vector3 j, u, v;
        if ((!ignorarFiltroSensor && !SensorActivo(a)) || !TryGeometria(a, out j, out u, out v))
        {
            AplicarVisibilidad(a, false);
            return false;
        }
        AplicarVisibilidad(a, true);

        Vector3 posCam = tc.position;
        float distancia = Vector3.Distance(posCam, j);
        float escala = Mathf.Clamp(distancia / Mathf.Max(0.1f, distanciaReferencia), 0.45f, 2.2f);
        float factorRayo = (distancia > 0.5f) ? Mathf.Max(0.35f, distancia - avanceFrenteMalla) / distancia : 1.0f;
        a.escalaActual = escala * factorRayo;
        a.verticeMundo = j;

        float angulo = Vector3.Angle(u, v);
        if (panelGuia != null && (float.IsNaN(angulo) || float.IsInfinity(angulo)))
        {
            AplicarVisibilidad(a, false);
            return false;
        }
        Vector3 uN = u.normalized;
        Vector3 vN = v.normalized;

        // Trazos cortos y discretos en el vértice (1 sola llamada nativa SetPositions)
        float len1 = Mathf.Clamp(u.magnitude * 0.32f, 0.06f, 0.12f);
        float len2 = Mathf.Clamp(v.magnitude * 0.32f, 0.06f, 0.12f);

        bufferCuerpo[0] = ProyectarFrenteAMalla(j - uN * len1, posCam);
        bufferCuerpo[1] = ProyectarFrenteAMalla(j, posCam);
        bufferCuerpo[2] = ProyectarFrenteAMalla(j + vN * len2, posCam);
        a.cuerpo.SetPositions(bufferCuerpo);

        // Arco compacto en el vértice
        Vector3 eje = Vector3.Cross(uN, vN);
        if (eje.sqrMagnitude < 1e-6f) eje = Vector3.Cross(uN, tc.forward);
        if (eje.sqrMagnitude < 1e-6f) eje = Vector3.up;
        eje.Normalize();

        float radio = radioArco * Mathf.Lerp(1.0f, escala, 0.40f);
        int n = bufferArco.Length - 1;
        if (a.arco.positionCount != bufferArco.Length) a.arco.positionCount = bufferArco.Length;
        for (int i = 0; i <= n; i++)
        {
            float t = (float)i / n;
            Vector3 dir = Quaternion.AngleAxis(angulo * t, eje) * uN;
            bufferArco[i] = ProyectarFrenteAMalla(j + dir * radio, posCam);
        }
        a.arco.SetPositions(bufferArco);

        Vector3 bis = Quaternion.AngleAxis(angulo * 0.5f, eje) * uN;
        a.anclaArcoMundo = ProyectarFrenteAMalla(j + bis * (radio * 0.90f), posCam);

        // Coordenadas de la articulación en el plano de la cámara
        Vector3 relCam = j - posCam;
        float xJointCam = Vector3.Dot(relCam, tc.right);
        float yJointCam = Vector3.Dot(relCam, tc.up);
        float zJointCam = Vector3.Dot(relCam, tc.forward);

        vaIzquierdaPantalla = invertirLadosEnPantalla ? !a.esLadoDerecho : a.esLadoDerecho;
        float signoX = vaIzquierdaPantalla ? -1f : 1f;

        float distExterior = distanciaLateralExterior * Mathf.Lerp(1.0f, escala, 0.40f);
        float margenArt = margenDesdeArticulacion * Mathf.Lerp(1.0f, escala, 0.40f);

        a.etiquetaSobreBrazoHorizontal = false;
        if (a.tipo == Tipo.Hombro || a.tipo == Tipo.Codo)
        {
            Transform tHombro = (a.tipo == Tipo.Hombro) ? a.t3 : a.t1;
            Transform tCodo = (a.tipo == Tipo.Hombro) ? a.t4 : a.t2;
            if (tHombro != null && tCodo != null)
            {
                Vector3 dirBrazo = tCodo.position - tHombro.position;
                float dxBrazo = Mathf.Abs(Vector3.Dot(dirBrazo, tc.right));
                float dyBrazo = Mathf.Abs(Vector3.Dot(dirBrazo, tc.up));
                if (dxBrazo > dyBrazo * 0.85f)
                {
                    a.etiquetaSobreBrazoHorizontal = true;
                }
            }
        }

        if (a.etiquetaSobreBrazoHorizontal)
        {
            float offsetX = (a.tipo == Tipo.Hombro) ? (signoX * 0.08f * escala) : (signoX * 0.12f * escala);
            float offsetY = (a.tipo == Tipo.Hombro) ? (0.20f * escala) : (0.17f * escala);
            a.xDeseadoCam = xJointCam + offsetX;
            a.yDeseadoCam = yJointCam + offsetY;
        }
        else
        {
            if (vaIzquierdaPantalla)
                a.xDeseadoCam = Mathf.Min(xCentroCam - distExterior, xJointCam - margenArt);
            else
                a.xDeseadoCam = Mathf.Max(xCentroCam + distExterior, xJointCam + margenArt);

            a.yDeseadoCam = yJointCam + SesgoVerticalPorTipo(a.tipo) * escala;
        }

        a.zProfundidadCam = zJointCam;

        // Grosor fino proyectado al plano adelantado
        float grosor = grosorLinea * a.escalaActual;
        a.cuerpo.widthMultiplier = grosor;
        a.arco.widthMultiplier = grosor * 1.25f;
        a.referencia.widthMultiplier = grosor * 0.55f;

        // Color y texto (solo se regenera la malla de TextMeshPro cuando cambia el entero en grados)
        int nivel = panelGuia != null ? 3 : NivelPorRango(angulo, RangoVerde(a.tipo));
        int entero = Mathf.RoundToInt(angulo);
        if (nivel != a.ultimoNivel)
        {
            a.ultimoNivel = nivel;
            Color c = nivel == 3 ? Neutro : ColorDeNivel(nivel);
            a.cuerpo.startColor = c; a.cuerpo.endColor = c;
            a.arco.startColor = c; a.arco.endColor = c;
            Color cr = new Color(c.r, c.g, c.b, 0.50f);
            a.referencia.startColor = cr;
            a.referencia.endColor = new Color(c.r, c.g, c.b, 0.22f);
            a.texto.color = c;
            a.ultimoEntero = int.MinValue;
        }
        if (entero != a.ultimoEntero)
        {
            a.ultimoEntero = entero;
            a.texto.text = "<size=68%>" + a.etiqueta + "</size>\n" + entero + "\u00B0";
        }

        return true;
    }

    private void ResolverColumnaExterior(List<Articulacion> grupo, Transform tc, bool esColumnaIzquierda)
    {
        int count = grupo.Count;
        if (count == 0) return;

        grupo.Sort((a, b) =>
        {
            int cmp = b.yDeseadoCam.CompareTo(a.yDeseadoCam);
            if (Mathf.Abs(a.yDeseadoCam - b.yDeseadoCam) < 0.04f)
                return a.ordenAnatomico.CompareTo(b.ordenAnatomico);
            return cmp;
        });

        // La guía puede mostrar varios objetivos vecinos incluso en una pose de perfil.
        // Reserva altura para las dos líneas y permite que se alineen en columna.
        float separacion = UsaGuiaDePerfil ? Mathf.Max(separacionVerticalMinima, 0.36f) : separacionVerticalMinima;
        for (int i = 1; i < count; i++)
        {
            float distHorizontal = Mathf.Abs(grupo[i].xDeseadoCam - grupo[i - 1].xDeseadoCam);
            if (!UsaGuiaDePerfil && grupo[i].etiquetaSobreBrazoHorizontal &&
                grupo[i - 1].etiquetaSobreBrazoHorizontal && distHorizontal > 0.16f)
            {
                continue;
            }

            float maxPermitido = grupo[i - 1].yDeseadoCam - separacion;
            if (grupo[i].yDeseadoCam > maxPermitido)
            {
                grupo[i].yDeseadoCam = maxPermitido;
            }
        }

        Vector3 posCam = tc.position;
        Quaternion rotCam = tc.rotation;

        for (int i = 0; i < count; i++)
        {
            Articulacion a = grupo[i];

            Vector3 posTextoPlanoArt = posCam
                + tc.right * a.xDeseadoCam
                + tc.up * a.yDeseadoCam
                + tc.forward * a.zProfundidadCam;

            Vector3 posTextoAdelantado = ProyectarFrenteAMalla(posTextoPlanoArt, posCam);

            // Actualizar pivot y alignment ÚNICAMENTE cuando cambia el modo (evita reconstruir malla TMP cada frame)
            int modoAlineacion = a.etiquetaSobreBrazoHorizontal ? 0 : (esColumnaIzquierda ? 1 : 2);
            if (modoAlineacion != a.ultimoModoAlineacion)
            {
                a.ultimoModoAlineacion = modoAlineacion;
                if (modoAlineacion == 0)
                {
                    a.texto.rectTransform.pivot = new Vector2(0.5f, 0.0f);
                    a.texto.alignment = TextAlignmentOptions.Bottom;
                }
                else if (modoAlineacion == 1)
                {
                    a.texto.rectTransform.pivot = new Vector2(1.0f, 0.5f);
                    a.texto.alignment = TextAlignmentOptions.MidlineRight;
                }
                else
                {
                    a.texto.rectTransform.pivot = new Vector2(0.0f, 0.5f);
                    a.texto.alignment = TextAlignmentOptions.MidlineLeft;
                }
            }

            if (Mathf.Abs(a.ultimoTamanoFuente - tamanoTexto) > 0.001f)
            {
                a.ultimoTamanoFuente = tamanoTexto;
                a.texto.fontSize = tamanoTexto;
            }

            a.texto.transform.SetPositionAndRotation(posTextoAdelantado, rotCam);
            a.texto.transform.localScale = Vector3.one * a.escalaActual;

            bufferReferencia[0] = a.anclaArcoMundo;
            bufferReferencia[1] = posTextoAdelantado;
            a.referencia.SetPositions(bufferReferencia);
        }
    }

    private void OnGUI()
    {
        if (!mostrarBotonUI) return;

        if (estiloBotonAngulos == null)
        {
            estiloBotonAngulos = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        float ancho = 235f;
        float altoBoton = 32f;
        float x = Screen.width - ancho - 16f;
        float yBase = Mathf.Clamp(Screen.height * 0.48f, 260f, Screen.height - 150f);

        Color colorPrevio = GUI.backgroundColor;

        GUI.backgroundColor = mostrar ? new Color(0.18f, 0.80f, 0.32f, 0.95f) : new Color(0.30f, 0.30f, 0.36f, 0.90f);
        string labelAngulos = mostrar ? "Ángulos [F9]: ON" : "Ángulos [F9]: OFF";
        if (GUI.Button(new Rect(x, yBase, ancho, altoBoton), labelAngulos, estiloBotonAngulos))
        {
            Alternar();
        }

        GUI.backgroundColor = colorPrevio;
    }

    void OnDestroy()
    {
        if (raizOverlay != null) Destroy(raizOverlay);
        if (materialLineas != null) Destroy(materialLineas);
        if (materialTextoOverlay != null) Destroy(materialTextoOverlay);
    }
}
