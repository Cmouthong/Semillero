using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Control de UI para ajustar la respuesta del avatar y la zona muerta de la telemetría.
/// </summary>
public class ControladorSensibilidadUI : MonoBehaviour
{
    [Header("Referencias UI")]
    [Tooltip("Ajusta cuánto suaviza el avatar los movimientos")]
    public Slider sliderSensibilidad;

    [Tooltip("Texto (TMP_Text) que muestra el valor numérico actual de la sensibilidad")]
    public TMP_Text textoSensibilidadTMP;
    public Text textoSensibilidadLegacy;

    [Header("Referencias Sistema")]
    [Tooltip("Referencia al componente de Conexión. Si es nulo, lo buscará automáticamente")]
    public Conexion conexionSistema;

    void Awake()
    {
        AutoDetectarReferencias();
    }

    void Start()
    {
        AutoDetectarReferencias();

        // Asegurar que el botón de reiniciar muestre "Reiniciar"
        if (transform.parent != null)
        {
            Transform btn = transform.parent.Find("BotonReiniciar");
            if (btn != null)
            {
                TMP_Text btnText = btn.GetComponentInChildren<TMP_Text>();
                if (btnText != null)
                {
                    btnText.text = "Reiniciar";
                }
                else
                {
                    Text legacyText = btn.GetComponentInChildren<Text>();
                    if (legacyText != null) legacyText.text = "Reiniciar";
                }
            }
        }

        if (sliderSensibilidad != null)
        {
            // Ajustar rango claro de 1 a 100%
            sliderSensibilidad.minValue = 1f;
            sliderSensibilidad.maxValue = 100f;

            sliderSensibilidad.SetValueWithoutNotify(conexionSistema != null ? conexionSistema.sensibilidadGlobal : 50f);

            sliderSensibilidad.onValueChanged.RemoveListener(OnSliderValChanged);
            sliderSensibilidad.onValueChanged.AddListener(OnSliderValChanged);

            OnSliderValChanged(sliderSensibilidad.value);
        }
    }

    private void AutoDetectarReferencias()
    {
        if (conexionSistema == null)
        {
            conexionSistema = FindAnyObjectByType<Conexion>();
        }

        if (sliderSensibilidad == null)
        {
            sliderSensibilidad = GetComponent<Slider>();
            if (sliderSensibilidad == null) sliderSensibilidad = GetComponentInChildren<Slider>(true);
        }

        // Buscar específicamente el objeto de texto llamado "Texto Sensibilidad"
        if (textoSensibilidadTMP == null && transform.parent != null)
        {
            Transform textObj = transform.parent.Find("Texto Sensibilidad");
            if (textObj != null)
            {
                textoSensibilidadTMP = textObj.GetComponent<TMP_Text>();
            }
        }

        // Fallback si no se encontró por nombre exacto
        if (textoSensibilidadTMP == null)
        {
            textoSensibilidadTMP = GetComponentInChildren<TMP_Text>(true);
            if (textoSensibilidadTMP == null && transform.parent != null)
            {
                TMP_Text[] allTexts = transform.parent.GetComponentsInChildren<TMP_Text>(true);
                foreach (var t in allTexts)
                {
                    if (t.gameObject.name == "Texto Sensibilidad")
                    {
                        textoSensibilidadTMP = t;
                        break;
                    }
                }
            }
        }

        if (textoSensibilidadLegacy == null && textoSensibilidadTMP == null)
        {
            textoSensibilidadLegacy = GetComponentInChildren<Text>(true);
            if (textoSensibilidadLegacy == null && transform.parent != null)
            {
                textoSensibilidadLegacy = transform.parent.GetComponentInChildren<Text>(true);
            }
        }
    }

    private void OnSliderValChanged(float val)
    {
        string textoDisplay = $"Sensibilidad: {(int)val}%";

        if (textoSensibilidadTMP != null)
        {
            textoSensibilidadTMP.text = textoDisplay;
        }

        if (textoSensibilidadLegacy != null)
        {
            textoSensibilidadLegacy.text = textoDisplay;
        }

        if (conexionSistema != null)
        {
            conexionSistema.CambiarSensibilidad(val);
            return;
        }

        ControladorHuesosMoCap mocap = FindAnyObjectByType<ControladorHuesosMoCap>();
        if (mocap != null)
        {
            mocap.sensibilidadFiltro = val;
        }
    }
}
