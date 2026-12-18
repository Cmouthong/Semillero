using UnityEngine;
using TMPro;

/// <summary>
/// Script adjunto al Prefab de cada fila de configuración de sensor.
/// Se encarga únicamente de mostrar los datos en la UI y exponer la nueva MAC.
/// </summary>
public class FilaConfiguracionSensor : MonoBehaviour
{
    [Header("Referencias UI")]
    [Tooltip("Texto donde se mostrará el nombre del sensor (Ej: Brazo Derecho)")]
    public TextMeshProUGUI Extremidad;
    
    [Tooltip("Campo de texto donde el usuario escribe/edita la MAC")]
    public TMP_InputField inputFieldMac;
    
    [Header("Referencias UI Mapeo de Ejes (Opcional/Dinámico)")]
    [Tooltip("Desplegable para seleccionar la reasignación del Eje X (x, -x, y, -y, z, -z)")]
    public TMP_Dropdown dropdownMapX;

    [Tooltip("Desplegable para seleccionar la reasignación del Eje Y")]
    public TMP_Dropdown dropdownMapY;

    [Tooltip("Desplegable para seleccionar la reasignación del Eje Z")]
    public TMP_Dropdown dropdownMapZ;

    [Header("Referencias Auto-Detección y Selector Exclusivo")]
    [Tooltip("Desplegable para seleccionar la parte del cuerpo (Lado Izquierdo)")]
    public TMP_Dropdown dropdownHueso;

    [Tooltip("Campo de texto alternativo para Eje X (ej: x, -x)")]
    public TMP_InputField inputFieldMapX;

    [Tooltip("Campo de texto alternativo para Eje Y (ej: z, -z)")]
    public TMP_InputField inputFieldMapY;

    [Tooltip("Campo de texto alternativo para Eje Z (ej: -y, y)")]
    public TMP_InputField inputFieldMapZ;

    // Referencia interna al slot que esta fila representa
    private SensorSlot slotAsociado;
    internal HumanBodyBones HuesoAsociado => slotAsociado.HuesoAsociado;
    private SensorConfig configuracionSensores;
    private string macRegistradaActual;
    private System.Action<string, string> callbackCambioHueso;
    private System.Collections.Generic.List<string> listaHuesosOpcionesInternal = new System.Collections.Generic.List<string>();

    private readonly string[] opcionesEjes = new string[] { "x", "-x", "y", "-y", "z", "-z" };

    /// <summary>
    /// Modo Auto-Detección: Muestra la MAC detectada en el lado izquierdo (Texto) y el selector exclusivo de parte del cuerpo en el lado derecho (Dropdown).
    /// </summary>
    public void InicializarModoAutoDetectado(
        string mac, 
        string huesoSeleccionadoActual, 
        System.Collections.Generic.List<string> listaTodosLosHuesos, 
        System.Collections.Generic.HashSet<string> huesosOcupadosPorOtros, 
        System.Action<string, string> alCambiarHueso,
        SensorConfig configuracion = null)
    {
        macRegistradaActual = mac;
        callbackCambioHueso = alCambiarHueso;

        int numero = configuracion == null ? 0 : configuracion.ObtenerNumeroSensor(mac);
        string identificador = numero > 0 ? $"#{numero} · {mac}" : mac;
        // Lado izquierdo: mostrar el identificador físico y la MAC.
        if (Extremidad != null)
        {
            Extremidad.gameObject.SetActive(true);
            Extremidad.enabled = true;
            Extremidad.text = identificador;
            Extremidad.color = new Color(0.02f, 0.12f, 0.45f, 1f);
        }
        else if (inputFieldMac != null)
        {
            inputFieldMac.gameObject.SetActive(true);
            inputFieldMac.text = identificador;
            inputFieldMac.readOnly = true;
        }

        // Lado Derecho: Configurar desplegable de la extremidad
        if (dropdownHueso == null)
        {
            dropdownHueso = GetComponentInChildren<TMP_Dropdown>();
        }

        if (dropdownHueso != null)
        {
            dropdownHueso.gameObject.SetActive(true);

            RefrescarOpcionesHueso(huesoSeleccionadoActual, listaTodosLosHuesos, huesosOcupadosPorOtros);

            dropdownHueso.onValueChanged.RemoveAllListeners();
            dropdownHueso.onValueChanged.AddListener((int idx) =>
            {
                if (idx >= 0 && idx < listaHuesosOpcionesInternal.Count)
                {
                    string nuevoHueso = listaHuesosOpcionesInternal[idx];
                    callbackCambioHueso?.Invoke(macRegistradaActual, nuevoHueso);
                }
            });
        }

        GarantizarAltoFila();
    }

    /// <summary>
    /// Actualiza dinámicamente las opciones del desplegable marcando como [Ocupado] los huesos usados por otros sensores.
    /// </summary>
    public void RefrescarOpcionesHueso(string huesoSeleccionadoActual, System.Collections.Generic.List<string> listaTodosLosHuesos, System.Collections.Generic.HashSet<string> huesosOcupadosPorOtros)
    {
        if (dropdownHueso == null) return;
        if (listaTodosLosHuesos == null || listaTodosLosHuesos.Count == 0) return;
        if (huesosOcupadosPorOtros == null) huesosOcupadosPorOtros = new System.Collections.Generic.HashSet<string>();

        dropdownHueso.ClearOptions();
        listaHuesosOpcionesInternal.Clear();

        System.Collections.Generic.List<string> etiquetasMostrar = new System.Collections.Generic.List<string>();

        int idxSeleccionado = 0;
        int i = 0;

        foreach (var hueso in listaTodosLosHuesos)
        {
            if (string.IsNullOrEmpty(hueso)) continue;

            bool esElMismo = (hueso == huesoSeleccionadoActual);
            bool estaOcupado = !esElMismo && huesosOcupadosPorOtros.Contains(hueso);

            listaHuesosOpcionesInternal.Add(hueso);

            if (estaOcupado)
            {
                etiquetasMostrar.Add($"[Ocupado] {hueso}");
            }
            else
            {
                etiquetasMostrar.Add(hueso);
            }

            if (esElMismo)
            {
                idxSeleccionado = i;
            }

            i++;
        }

        dropdownHueso.AddOptions(etiquetasMostrar);
        dropdownHueso.value = idxSeleccionado;
        dropdownHueso.RefreshShownValue();
    }

    /// <summary>
    private void AutoDetectarReferencias()
    {
        if (inputFieldMac == null)
        {
            inputFieldMac = GetComponentInChildren<TMP_InputField>(true);
        }

        if (Extremidad == null)
        {
            foreach (var t in GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (t.gameObject.name == "MAC" || t.gameObject.name == "Extremidad" || t.gameObject.name == "Label")
                {
                    Extremidad = t;
                    break;
                }
            }
            if (Extremidad == null) Extremidad = GetComponentInChildren<TextMeshProUGUI>(true);
        }

        if (dropdownHueso == null)
        {
            foreach (var d in GetComponentsInChildren<TMP_Dropdown>(true))
            {
                if (d.gameObject.name == "DropdownHueso" || d.gameObject.name.Contains("Hueso") || d.gameObject.name == "Dropdown")
                {
                    dropdownHueso = d;
                    break;
                }
            }
            if (dropdownHueso == null) dropdownHueso = GetComponentInChildren<TMP_Dropdown>(true);
        }
    }

    /// <summary>
    /// Configura la fila por defecto
    /// </summary>
    public void Inicializar(SensorSlot slot)
    {
        InicializarModoMac(slot);
    }

    /// <summary>
    /// Modo 1: Pantalla de Bienvenida (Nombre de extremidad + Campo para escribir la MAC)
    /// </summary>
    public void InicializarModoMac(SensorSlot slot, SensorConfig configuracion = null) =>
        InicializarModoMac(slot, configuracion, false);

    internal void InicializarModoMac(SensorSlot slot, SensorConfig configuracion, bool disposicionCompuesta)
    {
        slotAsociado = slot;
        configuracionSensores = configuracion;
        AutoDetectarReferencias();
        
        if (Extremidad != null && !disposicionCompuesta)
        {
            Extremidad.color = new Color(0.02f, 0.12f, 0.45f, 1f);
        }

        if (inputFieldMac != null)
        {
            inputFieldMac.gameObject.SetActive(true);
            inputFieldMac.SetTextWithoutNotify(slot.MacAddress ?? "");
            inputFieldMac.onValueChanged.RemoveListener(PrevisualizarNumeroSensor);
            inputFieldMac.onValueChanged.AddListener(PrevisualizarNumeroSensor);
        }
        ActualizarEtiquetaSensor();

        // Ocultar desplegables de ejes y dropdown de hueso/articulación si existen en este prefab
        if (dropdownMapX != null) dropdownMapX.gameObject.SetActive(false);
        if (dropdownMapY != null) dropdownMapY.gameObject.SetActive(false);
        if (dropdownMapZ != null) dropdownMapZ.gameObject.SetActive(false);
        if (dropdownHueso != null) dropdownHueso.gameObject.SetActive(false);

        if (!disposicionCompuesta) GarantizarAltoFila();
    }

    /// <summary>
    /// Modo 2: Pantalla de Cambio de Ejes (Nombre de extremidad + 3 Desplegables alineados horizontalmente para X, Y, Z)
    /// Oculta el campo de la MAC para dejar espacio a los ejes.
    /// </summary>
    public void InicializarModoEjes(SensorSlot slot, TMP_Dropdown plantillaDropdown = null, SensorConfig configuracion = null) =>
        InicializarModoEjes(slot, plantillaDropdown, configuracion, false);

    internal void InicializarModoEjes(SensorSlot slot, TMP_Dropdown plantillaDropdown, SensorConfig configuracion,
        bool disposicionCompuesta)
    {
        slotAsociado = slot;
        configuracionSensores = configuracion;
        AutoDetectarReferencias();

        // Ocultar el campo de MAC en el panel de ejes
        if (inputFieldMac != null)
        {
            inputFieldMac.gameObject.SetActive(false);
        }

        // Ocultar el desplegable de asignación de extremidad si existe en este prefab
        if (dropdownHueso != null)
        {
            dropdownHueso.gameObject.SetActive(false);
        }

        if (!disposicionCompuesta)
        {
            GarantizarAltoFila();
            ConfigurarLayoutHorizontalFila();
        }

        if (Extremidad != null)
        {
            Extremidad.gameObject.SetActive(true);
            Extremidad.enabled = true;
            ActualizarEtiquetaSensor();
        }
        if (Extremidad != null && !disposicionCompuesta)
        {
            Extremidad.textWrappingMode = TextWrappingModes.NoWrap;
            Extremidad.overflowMode = TextOverflowModes.Overflow;
            Extremidad.alignment = TextAlignmentOptions.MidlineLeft;
            Extremidad.color = new Color(0.05f, 0.05f, 0.35f, 1f); // Azul oscuro nítido y legible
            Extremidad.transform.localScale = Vector3.one;

            var txtLayout = Extremidad.GetComponent<UnityEngine.UI.LayoutElement>();
            if (txtLayout == null) txtLayout = Extremidad.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            txtLayout.preferredWidth = 180f;
            txtLayout.minWidth = 140f;
            txtLayout.preferredHeight = 40f;
        }

        // Plantilla para clonar desplegables de ejes si la fila solo trae 1 desplegable (dropdownHueso)
        TMP_Dropdown plantillaUsar = (plantillaDropdown != null) ? plantillaDropdown : dropdownHueso;

        // Si la fila no tiene los 3 desplegables independientes de ejes, crearlos dinámicamente
        if (dropdownMapX == null || dropdownMapX == dropdownHueso)
        {
            if (plantillaUsar != null) dropdownMapX = CrearDropdownDinamico(plantillaUsar, "Dropdown_X");
        }
        if (dropdownMapY == null || dropdownMapY == dropdownHueso)
        {
            if (plantillaUsar != null) dropdownMapY = CrearDropdownDinamico(plantillaUsar, "Dropdown_Y");
        }
        if (dropdownMapZ == null || dropdownMapZ == dropdownHueso)
        {
            if (plantillaUsar != null) dropdownMapZ = CrearDropdownDinamico(plantillaUsar, "Dropdown_Z");
        }

        foreach (var dropdown in new[] { dropdownMapX, dropdownMapY, dropdownMapZ })
        {
            if (dropdown == null) continue;
            dropdown.gameObject.SetActive(true);
            if (!disposicionCompuesta) AjustarLayoutDropdown(dropdown);
        }

        InicializarUIEjes(dropdownMapX, inputFieldMac != null ? inputFieldMapX : null, string.IsNullOrEmpty(slot.mapX) ? "x" : slot.mapX, disposicionCompuesta);
        InicializarUIEjes(dropdownMapY, inputFieldMac != null ? inputFieldMapY : null, string.IsNullOrEmpty(slot.mapY) ? "y" : slot.mapY, disposicionCompuesta);
        InicializarUIEjes(dropdownMapZ, inputFieldMac != null ? inputFieldMapZ : null, string.IsNullOrEmpty(slot.mapZ) ? "z" : slot.mapZ, disposicionCompuesta);
    }

    private void ConfigurarLayoutHorizontalFila()
    {
        var horizGroup = GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        if (horizGroup == null)
        {
            horizGroup = gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        }
        horizGroup.childAlignment = TextAnchor.MiddleCenter;
        horizGroup.childControlWidth = true;
        horizGroup.childControlHeight = true;
        horizGroup.childForceExpandWidth = true;
        horizGroup.childForceExpandHeight = false;
        horizGroup.spacing = 15f;
        horizGroup.padding = new RectOffset(15, 15, 5, 5);
    }

    private void AjustarLayoutDropdown(TMP_Dropdown dropdown)
    {
        if (dropdown == null) return;
        dropdown.transform.localScale = Vector3.one;
        var layout = dropdown.GetComponent<UnityEngine.UI.LayoutElement>();
        if (layout == null) layout = dropdown.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        layout.preferredWidth = 120f;
        layout.preferredHeight = 35f;
        layout.minWidth = 90f;
    }

    private void GarantizarAltoFila()
    {
        var layoutElem = GetComponent<UnityEngine.UI.LayoutElement>();
        if (layoutElem == null)
        {
            layoutElem = gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        }
        layoutElem.preferredHeight = 60f;
        layoutElem.minHeight = 50f;
    }

    private TMP_Dropdown CrearDropdownDinamico(TMP_Dropdown plantilla, string nombre)
    {
        TMP_Dropdown nuevo = Instantiate(plantilla, transform);
        nuevo.name = nombre;
        nuevo.transform.localScale = Vector3.one;
        nuevo.gameObject.SetActive(true);
        return nuevo;
    }

    private void InicializarUIEjes(TMP_Dropdown dropdown, TMP_InputField input, string valorActual, bool disposicionCompuesta = false)
    {
        valorActual = valorActual.Trim().ToLower();

        if (dropdown != null)
        {
            dropdown.ClearOptions();
            var listaOpciones = new System.Collections.Generic.List<string>(opcionesEjes);
            dropdown.AddOptions(listaOpciones);

            int idx = System.Array.IndexOf(opcionesEjes, valorActual);
            dropdown.value = idx >= 0 ? idx : 0;
            dropdown.RefreshShownValue();

            if (!disposicionCompuesta) AmpliarTextoDropdown(dropdown);
        }

        if (input != null)
        {
            input.text = valorActual;
        }
    }

    private void AmpliarTextoDropdown(TMP_Dropdown dropdown, float tamañoFuente = 22f)
    {
        if (dropdown == null || dropdown.GetComponent<FocoCapturaMoCap>() != null) return;

        if (dropdown.captionText != null)
        {
            dropdown.captionText.fontSize = tamañoFuente;
            dropdown.captionText.alignment = TextAlignmentOptions.Center;
            dropdown.captionText.fontStyle = FontStyles.Bold;
        }

        if (dropdown.itemText != null)
        {
            dropdown.itemText.fontSize = tamañoFuente;
            dropdown.itemText.alignment = TextAlignmentOptions.Center;
            dropdown.itemText.fontStyle = FontStyles.Bold;
        }
    }

    /// <summary>
    /// Verifica si la MAC ingresada es válida (solo A-Z, 0-9, :, -, . y espacios)
    /// </summary>
    public bool EsMacValida()
    {
        if (inputFieldMac == null) return false;
        
        string texto = inputFieldMac.text.Trim();
        if (string.IsNullOrEmpty(texto)) return false;

        // Validamos carácter por carácter. Permitimos espacios intermedios que luego limpiaremos.
        foreach (char c in texto)
        {
            bool esLetraBasica = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
            bool esNumero = (c >= '0' && c <= '9');
            bool esSignoValido = (c == ':' || c == '-' || c == '.' || c == ' ');

            if (!esLetraBasica && !esNumero && !esSignoValido)
            {
                Debug.LogWarning($"Caracter inválido detectado en MAC: '{c}'");
                return false; 
            }
        }
        
        return true;
    }

    public static string FormatearAMacEstandar(string rawMac)
    {
        if (string.IsNullOrEmpty(rawMac)) return "";
        rawMac = rawMac.Trim().ToUpperInvariant();
        string cleanHex = "";
        foreach (char c in rawMac)
        {
            if (c == ':' || c == '-' || c == '.' || c == ' ') continue;
            if (!System.Uri.IsHexDigit(c)) return rawMac;
            cleanHex += c;
        }

        if (cleanHex.Length != 12) return rawMac;

        return string.Format("{0}:{1}:{2}:{3}:{4}:{5}",
            cleanHex.Substring(0, 2),
            cleanHex.Substring(2, 2),
            cleanHex.Substring(4, 2),
            cleanHex.Substring(6, 2),
            cleanHex.Substring(8, 2),
            cleanHex.Substring(10, 2)
        );
    }

    public bool TryLeerMacConfigurada(out string mac, out string error)
    {
        mac = slotAsociado?.MacAddress;
        error = null;
        if (slotAsociado == null || inputFieldMac == null || !inputFieldMac.gameObject.activeSelf)
            return true;

        string entrada = inputFieldMac.text.Trim();
        bool tienePrefijo = entrada.StartsWith("#");
        string numeroTexto = tienePrefijo ? entrada.Substring(1).Trim() : entrada;
        bool esNumero = numeroTexto.Length < 12 && int.TryParse(numeroTexto, out _);
        if (configuracionSensores != null && (tienePrefijo || esNumero))
        {
            mac = int.TryParse(numeroTexto, out int numero) ? configuracionSensores.ObtenerMacPorNumero(numero) : null;
            if (string.IsNullOrEmpty(mac))
            {
                error = $"{slotAsociado.Nombre}: número de sensor no registrado ({entrada}).";
                return false;
            }
            mac = FormatearAMacEstandar(mac);
            return true;
        }

        mac = FormatearAMacEstandar(entrada);
        return true;
    }

    internal TMP_Text EstadoAsignacion { get; set; }

    public void ActualizarEtiquetaSensor()
    {
        MostrarEtiquetaSensor(slotAsociado?.MacAddress);
    }

    private void PrevisualizarNumeroSensor(string texto)
    {
        TryLeerMacConfigurada(out string mac, out _);
        MostrarEtiquetaSensor(mac);
    }

    private void MostrarEtiquetaSensor(string mac)
    {
        if (Extremidad == null || slotAsociado == null) return;
        string parte = string.IsNullOrEmpty(slotAsociado.Nombre) ? slotAsociado.HuesoAsociado.ToString() : slotAsociado.Nombre;
        int numero = configuracionSensores == null ? 0 : configuracionSensores.ObtenerNumeroSensor(mac);
        Extremidad.text = numero > 0 ? $"{parte} · #{numero}" : parte;
    }

    /// <summary>
    /// Devuelve el slot de configuración actualizado con lo que el usuario haya escrito en la UI.
    /// Permite vaciar la MAC si el usuario la elimina en el campo de texto.
    /// </summary>
    public SensorSlot ObtenerDatosActualizados()
    {
        AutoDetectarReferencias();
        if (slotAsociado != null)
        {
            // Actualizar MAC solo cuando el campo de texto esté visible en la pantalla
            if (inputFieldMac != null && inputFieldMac.gameObject.activeSelf &&
                TryLeerMacConfigurada(out string mac, out _))
            {
                inputFieldMac.SetTextWithoutNotify(mac);
                slotAsociado.MacAddress = mac;
                ActualizarEtiquetaSensor();
            }

            // Obtener mapeos de ejes actualizados de la UI
            slotAsociado.mapX = LeerValorEje(dropdownMapX, inputFieldMapX, slotAsociado.mapX);
            slotAsociado.mapY = LeerValorEje(dropdownMapY, inputFieldMapY, slotAsociado.mapY);
            slotAsociado.mapZ = LeerValorEje(dropdownMapZ, inputFieldMapZ, slotAsociado.mapZ);
        }
        return slotAsociado;
    }

    private string LeerValorEje(TMP_Dropdown dropdown, TMP_InputField input, string valorDefecto)
    {
        if (dropdown != null && dropdown.gameObject.activeSelf && dropdown.value >= 0 && dropdown.value < opcionesEjes.Length)
        {
            return opcionesEjes[dropdown.value];
        }

        if (input != null && input.gameObject.activeSelf && !string.IsNullOrEmpty(input.text))
        {
            return input.text.Trim().ToLower();
        }

        return valorDefecto;
    }

    /// <summary>
    /// Fuerza un nuevo mapeo de ejes desde un control global/maestro
    /// </summary>
    public void EstablecerMapeoEjes(string mapX, string mapY, string mapZ)
    {
        InicializarUIEjes(dropdownMapX, inputFieldMapX, mapX);
        InicializarUIEjes(dropdownMapY, inputFieldMapY, mapY);
        InicializarUIEjes(dropdownMapZ, inputFieldMapZ, mapZ);

        if (slotAsociado != null)
        {
            slotAsociado.mapX = mapX;
            slotAsociado.mapY = mapY;
            slotAsociado.mapZ = mapZ;
        }
    }
}
