using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ControladorVistaCamara : MonoBehaviour
{
    public enum TipoVista { Frente, Atras, Izquierda, Derecha }

    [Header("Configuración de Objetivo")]
    [Tooltip("El objetivo que la cámara seguirá con la mirada. Si es nulo, buscará automáticamente al Animator.")]
    public Transform objetivoLookAt;
    
    [Header("Parámetros de Distancia y Altura")]
    public float distancia = 8.2f;      // Ajustado por defecto a la distancia exacta de tu escena
    public float alturaOffset = 2.8f;   // Ajustado por defecto para coincidir con la altura Y=3.5 de la cámara
    [SerializeField] private float correccionVerticalEncuadre;

    [Header("Transición")]
    public bool transicionSuave = true;
    public float velocidadTransicion = 5.0f;

    [Header("Interfaz de Usuario")]
    public bool mostrarGuiaUI = true;
    [SerializeField] private GameObject panelAtajosCaptura;

    private TipoVista vistaActual = TipoVista.Frente;
    private Vector3 posicionObjetivo;
    private Quaternion rotacionObjetivo;

    public void ConfigurarVistaInicial(TipoVista vista, float distanciaInicial, float alturaInicial)
    {
        vistaActual = vista;
        distancia = Mathf.Max(0.1f, distanciaInicial);
        alturaOffset = alturaInicial;
    }
    
    private void Start()
    {
        // Si no se asignó objetivo en el Inspector, buscarlo en la escena
        if (objetivoLookAt == null)
        {
            Animator animator = FindAnyObjectByType<Animator>();
            if (animator != null)
            {
                objetivoLookAt = animator.transform;
            }
        }

        CambiarVista(vistaActual, true);
    }

    private void Update()
    {
        if (panelAtajosCaptura == null || panelAtajosCaptura.activeInHierarchy)
            LeerAtajosDeVista();

        ActualizarPosicion();
    }

    private void LeerAtajosDeVista()
    {
        var seleccionado = EventSystem.current?.currentSelectedGameObject;
        if (seleccionado != null && seleccionado.GetComponent<TMP_InputField>()?.isFocused == true) return;

        bool numeros = panelAtajosCaptura != null;
        bool flechas = mostrarGuiaUI || seleccionado == null;
#if ENABLE_INPUT_SYSTEM
        var teclado = Keyboard.current;
        if (teclado == null) return;
        if ((numeros && teclado.digit1Key.wasPressedThisFrame) || (flechas && teclado.upArrowKey.wasPressedThisFrame)) VistaFrente();
        else if ((numeros && teclado.digit2Key.wasPressedThisFrame) || (flechas && teclado.downArrowKey.wasPressedThisFrame)) VistaAtras();
        else if ((numeros && teclado.digit3Key.wasPressedThisFrame) || (flechas && teclado.leftArrowKey.wasPressedThisFrame)) VistaIzquierda();
        else if ((numeros && teclado.digit4Key.wasPressedThisFrame) || (flechas && teclado.rightArrowKey.wasPressedThisFrame)) VistaDerecha();
#else
        if ((numeros && Input.GetKeyDown(KeyCode.Alpha1)) || (flechas && Input.GetKeyDown(KeyCode.UpArrow))) VistaFrente();
        else if ((numeros && Input.GetKeyDown(KeyCode.Alpha2)) || (flechas && Input.GetKeyDown(KeyCode.DownArrow))) VistaAtras();
        else if ((numeros && Input.GetKeyDown(KeyCode.Alpha3)) || (flechas && Input.GetKeyDown(KeyCode.LeftArrow))) VistaIzquierda();
        else if ((numeros && Input.GetKeyDown(KeyCode.Alpha4)) || (flechas && Input.GetKeyDown(KeyCode.RightArrow))) VistaDerecha();
#endif
    }

    private void ActualizarPosicion()
    {
        // 2. Resolver el punto de mira de la cámara
        Vector3 puntoMira = ObtenerPuntoMiraObjetivo();
        Transform refTransform = ObtenerTransformReferencia();

        // 3. Obtener vectores de dirección locales del avatar (para respetar si el modelo está girado 180 grados)
        Vector3 localForward = refTransform != null ? refTransform.forward : Vector3.forward;
        Vector3 localRight = refTransform != null ? refTransform.right : Vector3.right;

        Vector3 direccion = localForward;
        switch (vistaActual)
        {
            case TipoVista.Frente:
                direccion = localForward; // El frente es la dirección hacia donde mira el avatar
                break;
            case TipoVista.Atras:
                direccion = -localForward;
                break;
            case TipoVista.Izquierda:
                direccion = -localRight;
                break;
            case TipoVista.Derecha:
                direccion = localRight;
                break;
        }

        posicionObjetivo = puntoMira + (direccion * distancia);
        rotacionObjetivo = Quaternion.LookRotation(puntoMira - posicionObjetivo);

        // 4. Aplicar movimiento a la cámara
        if (transicionSuave)
        {
            transform.position = Vector3.Lerp(transform.position, posicionObjetivo, Time.deltaTime * velocidadTransicion);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, Time.deltaTime * velocidadTransicion);
        }
        else
        {
            transform.position = posicionObjetivo;
            transform.rotation = rotacionObjetivo;
        }
    }

    /// <summary>
    /// Cambia la cámara a uno de los 4 ángulos de vista.
    /// </summary>
    public void CambiarVista(TipoVista nuevaVista, bool instantaneo = false)
    {
        vistaActual = nuevaVista;
        
        Vector3 puntoMira = ObtenerPuntoMiraObjetivo();
        Transform refTransform = ObtenerTransformReferencia();

        Vector3 localForward = refTransform != null ? refTransform.forward : Vector3.forward;
        Vector3 localRight = refTransform != null ? refTransform.right : Vector3.right;

        Vector3 direccion = localForward;
        switch (vistaActual)
        {
            case TipoVista.Frente:
                direccion = localForward;
                break;
            case TipoVista.Atras:
                direccion = -localForward;
                break;
            case TipoVista.Izquierda:
                direccion = -localRight;
                break;
            case TipoVista.Derecha:
                direccion = localRight;
                break;
        }

        posicionObjetivo = puntoMira + (direccion * distancia);
        rotacionObjetivo = Quaternion.LookRotation(puntoMira - posicionObjetivo);

        if (instantaneo)
        {
            transform.position = posicionObjetivo;
            transform.rotation = rotacionObjetivo;
        }
    }

    // Funciones de ayuda públicas para botones de la UI
    public void VistaFrente() => CambiarVista(TipoVista.Frente);
    public void VistaAtras() => CambiarVista(TipoVista.Atras);
    public void VistaIzquierda() => CambiarVista(TipoVista.Izquierda);
    public void VistaDerecha() => CambiarVista(TipoVista.Derecha);

    private Vector3 ObtenerPuntoMiraObjetivo()
    {
        float alturaEncuadre = alturaOffset + correccionVerticalEncuadre;
        if (objetivoLookAt != null)
        {
            return objetivoLookAt.position + Vector3.up * alturaEncuadre;
        }

        // Si no hay objetivo explícito, buscar el transform raíz del Animator
        Animator animator = FindAnyObjectByType<Animator>();
        if (animator != null)
        {
            return animator.transform.position + Vector3.up * alturaEncuadre;
        }

        // Fallback absoluto a las coordenadas exactas de tu escena
        return new Vector3(-42.5f, 0.7f + alturaEncuadre, -3.5f);
    }

    private Transform ObtenerTransformReferencia()
    {
        if (objetivoLookAt != null) return objetivoLookAt;
        
        Animator animator = FindAnyObjectByType<Animator>();
        if (animator != null) return animator.transform;
        
        return null;
    }

    private void OnGUI()
    {
        if (!mostrarGuiaUI) return;

        float boxWidth = 490f;
        float boxHeight = 40f;
        float margenX = 15f;
        float margenY = 15f;

        // Posicionar en la esquina inferior derecha para evitar solapamientos
        float x = Screen.width - boxWidth - margenX;
        float y = Screen.height - boxHeight - margenY;

        // Dibujar una caja flotante de fondo oscura y translúcida
        GUI.backgroundColor = new Color(0.1f, 0.1f, 0.15f, 0.92f);
        GUI.Box(new Rect(x, y, boxWidth, boxHeight), "", GUI.skin.box);

        // Estilo del texto
        GUIStyle labelStyle = new GUIStyle();
        labelStyle.normal.textColor = Color.white;
        labelStyle.fontSize = 12;
        labelStyle.fontStyle = FontStyle.Bold;
        labelStyle.alignment = TextAnchor.MiddleLeft;

        // Mostrar texto guía
        GUI.Label(new Rect(x + 12, y + 2, 175, 35), $"🎥 Vista: {vistaActual}", labelStyle);

        // Dibujar los 4 botones interactivos alineados
        if (GUI.Button(new Rect(x + 185, y + 5, 70, 30), "Frente")) VistaFrente();
        if (GUI.Button(new Rect(x + 260, y + 5, 70, 30), "Atrás")) VistaAtras();
        if (GUI.Button(new Rect(x + 335, y + 5, 72, 30), "Izquierda")) VistaIzquierda();
        if (GUI.Button(new Rect(x + 412, y + 5, 70, 30), "Derecha")) VistaDerecha();
    }
}
