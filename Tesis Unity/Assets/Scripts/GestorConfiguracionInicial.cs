using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.IO.Ports;
using TMPro;

public class GestorConfiguracionInicial : MonoBehaviour
{
    [Header("Base de Datos")]
    [Tooltip("El archivo ScriptableObject con la configuracio de los 13 sensores")]
    public SensorConfig configuracionSensores;

    [Header("Referencias UI")]
    [Tooltip("Prefab de la fila para configurar un sensor (FilaConfiguracionSensor)")]
    public GameObject prefabFilaSensor;
    
    [Tooltip("El contenedor (Content) dentro del ScrollView donde se instanciaran las filas de la bienvenida")]
    public Transform contenedorFilas;

    [Tooltip("El segundo contenedor (Content) dentro del PanelDeCambioEjes para mostrar las filas de los ejes")]
    public Transform contenedorFilasEjes;

    [Header("Seleccion de Puerto COM")]
    [Tooltip("Campo de texto para escribir o autodetectar el puerto COM")]
    public TMP_InputField inputPuertoCOM;

    [Tooltip("Texto de estado (conexion, errores, etc.)")]
    public TMP_Text textoEstado;

    [Header("Referencias Sistema (Opcional)")]
    [Tooltip("Referencia al controlador de paneles para cambiar de vista al terminar")]
    public Controlador_paneles controladorPaneles;
    
    [Tooltip("Referencia a la conexion para activarla solo cuando se guarden los datos (Opcional)")]
    public Conexion sistemaConexion;
    
    [Header("Mapeo Maestro/Global de Ejes (Opcional)")]
    [Tooltip("Desplegable maestro para cambiar el Eje X de TODOS los sensores a la vez")]
    public TMP_Dropdown dropdownGlobalMapX;

    [Tooltip("Desplegable maestro para cambiar el Eje Y de TODOS los sensores a la vez")]
    public TMP_Dropdown dropdownGlobalMapY;

    [Tooltip("Desplegable maestro para cambiar el Eje Z de TODOS los sensores a la vez")]
    public TMP_Dropdown dropdownGlobalMapZ;

    private List<FilaConfiguracionSensor> filasMacInstanciadas = new List<FilaConfiguracionSensor>();
    private List<FilaConfiguracionSensor> filasEjesInstanciadas = new List<FilaConfiguracionSensor>();

    private Dictionary<string, string> asignacionesMacAHueso = new Dictionary<string, string>();
    private Dictionary<string, FilaConfiguracionSensor> filasAutoDetectadasMap = new Dictionary<string, FilaConfiguracionSensor>();

    private readonly List<string> lista13Huesos = new List<string>
    {
        "Cadera", "Pecho", "Cabeza",
        "Brazo Izquierdo", "Antebrazo Izquierdo", "Mano Izquierda",
        "Brazo Derecho", "Antebrazo Derecho", "Mano Derecha",
        "Muslo Izquierdo", "Pierna Izquierda",
        "Muslo Derecho", "Pierna Derecha"
    };

    private void OnEnable()
    {
        // Regresar al modelo manual original: desactivar suscripciones automáticas
        /*
        if (sistemaConexion == null) sistemaConexion = FindFirstObjectByType<Conexion>();
        if (sistemaConexion != null)
        {
            sistemaConexion.OnNuevaMacDetectada -= OnMacDetectadaEnVivo;
            sistemaConexion.OnNuevaMacDetectada += OnMacDetectadaEnVivo;
        }
        */
    }

    private void OnDisable()
    {
        /*
        if (sistemaConexion != null)
        {
            sistemaConexion.OnNuevaMacDetectada -= OnMacDetectadaEnVivo;
        }
        */
    }

    private void OnMacDetectadaEnVivo(string mac)
    {
        if (string.IsNullOrEmpty(mac)) return;
        string macUpper = mac.Trim().ToUpper();

        if (!asignacionesMacAHueso.ContainsKey(macUpper))
        {
            // Asignar la primera parte del cuerpo libre
            string huesoLibre = ObtenPrimerHuesoLibre();
            asignacionesMacAHueso[macUpper] = huesoLibre;

            if (contenedorFilas != null && prefabFilaSensor != null)
            {
                GameObject nuevaFilaObj = Instantiate(prefabFilaSensor, contenedorFilas);
                nuevaFilaObj.name = $"FilaAuto_{macUpper}";

                FilaConfiguracionSensor scriptFila = nuevaFilaObj.GetComponent<FilaConfiguracionSensor>();
                if (scriptFila != null)
                {
                    filasMacInstanciadas.Add(scriptFila);
                    filasAutoDetectadasMap[macUpper] = scriptFila;

                    // Inicializar inmediatamente la fila recién creada
                    HashSet<string> ocupados = new HashSet<string>(asignacionesMacAHueso.Values);
                    scriptFila.InicializarModoAutoDetectado(
                        macUpper,
                        huesoLibre,
                        lista13Huesos,
                        ocupados,
                        AlCambiarHuesoEnFila,
                        configuracionSensores
                    );
                }
            }

            RefrescarTodasLasFilasExclusividad();
        }
    }

    private string ObtenPrimerHuesoLibre()
    {
        HashSet<string> usados = new HashSet<string>(asignacionesMacAHueso.Values);
        foreach (var h in lista13Huesos)
        {
            if (!usados.Contains(h)) return h;
        }
        return lista13Huesos[0];
    }

    private void AlCambiarHuesoEnFila(string mac, string nuevoHueso)
    {
        if (string.IsNullOrEmpty(mac)) return;
        asignacionesMacAHueso[mac] = nuevoHueso;
        RefrescarTodasLasFilasExclusividad();
    }

    public void RefrescarTodasLasFilasExclusividad()
    {
        HashSet<string> ocupadosGlobal = new HashSet<string>(asignacionesMacAHueso.Values);

        foreach (var kvp in filasAutoDetectadasMap)
        {
            string mac = kvp.Key;
            FilaConfiguracionSensor fila = kvp.Value;

            if (fila != null)
            {
                string huesoActual = "";
                if (!asignacionesMacAHueso.TryGetValue(mac, out huesoActual))
                {
                    huesoActual = lista13Huesos[0];
                }

                fila.InicializarModoAutoDetectado(
                    mac,
                    huesoActual,
                    lista13Huesos,
                    ocupadosGlobal,
                    AlCambiarHuesoEnFila,
                    configuracionSensores
                );
            }
        }
    }

    /// <summary>
    /// Aplica la configuración de ejes seleccionada en los desplegables globales a las filas de sensores simultáneamente.
    /// </summary>
    public void AplicarMapeoGlobalATodos()
    {
        string mapX = "x";
        string mapY = "z";
        string mapZ = "-y";

        string[] opciones = new string[] { "x", "-x", "y", "-y", "z", "-z" };

        if (dropdownGlobalMapX != null && dropdownGlobalMapX.value >= 0 && dropdownGlobalMapX.value < opciones.Length)
            mapX = opciones[dropdownGlobalMapX.value];

        if (dropdownGlobalMapY != null && dropdownGlobalMapY.value >= 0 && dropdownGlobalMapY.value < opciones.Length)
            mapY = opciones[dropdownGlobalMapY.value];

        if (dropdownGlobalMapZ != null && dropdownGlobalMapZ.value >= 0 && dropdownGlobalMapZ.value < opciones.Length)
            mapZ = opciones[dropdownGlobalMapZ.value];

        foreach (var fila in filasMacInstanciadas)
        {
            if (fila != null) fila.EstablecerMapeoEjes(mapX, mapY, mapZ);
        }

        foreach (var fila in filasEjesInstanciadas)
        {
            if (fila != null) fila.EstablecerMapeoEjes(mapX, mapY, mapZ);
        }

        Debug.Log($"<color=cyan>[MoCap Config]</color> Se aplicó el mapeo global (X:{mapX}, Y:{mapY}, Z:{mapZ}) a las filas.");
    }

    private readonly string[] opcionesEjes = new string[] { "x", "-x", "y", "-y", "z", "-z" };

    void Awake()
    {
        // Limitar tasa de refresco a 60 FPS y desactivar VSync para optimizar consumo de CPU y GPU
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }

    void Start()
    {
        InicializarDropdownsGlobales();

        if (configuracionSensores != null)
        {
            foreach (var slot in configuracionSensores.sensores)
            {
                string macGuardada = PlayerPrefs.GetString($"MoCap_MAC_{slot.Nombre}", slot.MacAddress);
                slot.MacAddress = macGuardada;

                string defX = string.IsNullOrEmpty(slot.mapX) ? "x" : slot.mapX;
                string defY = string.IsNullOrEmpty(slot.mapY) ? "z" : slot.mapY;
                string defZ = string.IsNullOrEmpty(slot.mapZ) ? "-y" : slot.mapZ;

                slot.mapX = PlayerPrefs.GetString($"MoCap_MapX_{slot.Nombre}", defX);
                slot.mapY = PlayerPrefs.GetString($"MoCap_MapY_{slot.Nombre}", defY);
                slot.mapZ = PlayerPrefs.GetString($"MoCap_MapZ_{slot.Nombre}", defZ);
            }
        }

        GenerarVistaConfiguracion();
        InicializarPuertoCOM();
    }

    private void InicializarDropdownsGlobales()
    {
        InicializarDropdownGlobal(dropdownGlobalMapX, "x");
        InicializarDropdownGlobal(dropdownGlobalMapY, "z");
        InicializarDropdownGlobal(dropdownGlobalMapZ, "-y");
    }

    private void InicializarDropdownGlobal(TMP_Dropdown dropdown, string valorDefecto)
    {
        if (dropdown != null)
        {
            dropdown.ClearOptions();
            var lista = new List<string>(opcionesEjes);
            dropdown.AddOptions(lista);
            int idx = System.Array.IndexOf(opcionesEjes, valorDefecto.ToLower().Trim());
            dropdown.value = idx >= 0 ? idx : 0;
            dropdown.RefreshShownValue();

            if (dropdown.captionText != null)
            {
                dropdown.captionText.fontSize = 24f;
                dropdown.captionText.alignment = TextAlignmentOptions.Center;
                dropdown.captionText.fontStyle = FontStyles.Bold;
            }
            if (dropdown.itemText != null)
            {
                dropdown.itemText.fontSize = 24f;
                dropdown.itemText.alignment = TextAlignmentOptions.Center;
                dropdown.itemText.fontStyle = FontStyles.Bold;
            }
        }
    }

    private void InicializarPuertoCOM()
    {
        if (inputPuertoCOM == null)
        {
            inputPuertoCOM = GetComponentInChildren<TMP_InputField>(true);
        }

        string puertoAutodetectado = "";
        string[] puertosDisponibles = SerialPort.GetPortNames();

        if (puertosDisponibles != null && puertosDisponibles.Length > 0)
        {
            // Autodetectar el último o primer puerto COM disponible (ej. COM8)
            puertoAutodetectado = puertosDisponibles[puertosDisponibles.Length - 1];
            Debug.Log($"<color=green>[MoCap Config]</color> Puerto COM autodetectado en sistema: <b>{puertoAutodetectado}</b>");
        }
        else
        {
            puertoAutodetectado = PlayerPrefs.GetString("MoCap_COM", "COM3");
        }

        if (inputPuertoCOM != null)
        {
            inputPuertoCOM.text = puertoAutodetectado;
        }

        if (textoEstado != null)
        {
            textoEstado.text = $"Puerto COM actual: {puertoAutodetectado}";
        }

        // Activar e iniciar inmediatamente la recepción serie
        if (sistemaConexion == null) sistemaConexion = FindAnyObjectByType<Conexion>();
        if (sistemaConexion != null)
        {
            sistemaConexion.portName = puertoAutodetectado;
            sistemaConexion.enabled = true;
            PlayerPrefs.SetString("MoCap_COM", puertoAutodetectado);
            PlayerPrefs.Save();
        }
    }

    public void GenerarVistaConfiguracion()
    {
        if (configuracionSensores == null || prefabFilaSensor == null)
        {
            Debug.LogError("[MoCap Config] Faltan referencias en GestorConfiguracionInicial. Revisa el Inspector.");
            return;
        }

        // Búsqueda autoadaptativa de contenedorFilasEjes si no se asignó manualmente en el Inspector (Solo dentro de PanelDeCambioEjes)
        if (contenedorFilasEjes == null)
        {
            GameObject panelEjes = GameObject.Find("PanelDeCambioEjes");
            if (panelEjes == null)
            {
                var todosPaneles = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var g in todosPaneles)
                {
                    if (g.name == "PanelDeCambioEjes" && g.scene.isLoaded) { panelEjes = g; break; }
                }
            }

            if (panelEjes != null)
            {
                var scrollViews = panelEjes.GetComponentsInChildren<ScrollRect>(true);
                foreach (var sr in scrollViews)
                {
                    if (sr.content != null && sr.transform.IsChildOf(panelEjes.transform))
                    {
                        contenedorFilasEjes = sr.content;
                        Debug.Log($"<color=green>[MoCap Config]</color> Contenedor de filas de ejes autodetectado: {contenedorFilasEjes.name}");
                        break;
                    }
                }
            }
        }

        filasMacInstanciadas.Clear();
        filasEjesInstanciadas.Clear();
        filasAutoDetectadasMap.Clear();
        asignacionesMacAHueso.Clear();

        // 1. Limpiar e instanciar en el contenedor principal de la bienvenida (13 sensores para ingreso manual)
        if (contenedorFilas != null)
        {
            foreach (Transform child in contenedorFilas)
            {
                Destroy(child.gameObject);
            }

            foreach (var slot in configuracionSensores.sensores)
            {
                GameObject nuevaFilaObj = Instantiate(prefabFilaSensor, contenedorFilas);
                nuevaFilaObj.name = $"FilaMac_{slot.Nombre}";

                FilaConfiguracionSensor scriptFila = nuevaFilaObj.GetComponent<FilaConfiguracionSensor>();
                if (scriptFila != null)
                {
                    scriptFila.InicializarModoMac(slot, configuracionSensores);
                    filasMacInstanciadas.Add(scriptFila);
                }
            }
        }

        // 2. Limpiar e instanciar en el segundo contenedor si está asignado (PanelDeCambioEjes -> Content)
        if (contenedorFilasEjes != null && contenedorFilasEjes != contenedorFilas)
        {
            foreach (Transform child in contenedorFilasEjes)
            {
                Destroy(child.gameObject);
            }

            foreach (var slot in configuracionSensores.sensores)
            {
                GameObject nuevaFilaObj = Instantiate(prefabFilaSensor, contenedorFilasEjes);
                nuevaFilaObj.name = $"FilaEje_{slot.Nombre}";

                FilaConfiguracionSensor scriptFila = nuevaFilaObj.GetComponent<FilaConfiguracionSensor>();
                if (scriptFila != null)
                {
                    scriptFila.InicializarModoEjes(slot, dropdownGlobalMapX, configuracionSensores);
                    filasEjesInstanciadas.Add(scriptFila);
                }
            }
        }
    }

    public void GuardarCambiosEIniciar()
    {
        string mensajeError = "";
        string puertoSeleccionado = PlayerPrefs.GetString("MoCap_COM", "COM2");

        if (inputPuertoCOM != null && !string.IsNullOrEmpty(inputPuertoCOM.text))
        {
            puertoSeleccionado = inputPuertoCOM.text.Trim().ToUpper();
        }

        if (string.IsNullOrEmpty(puertoSeleccionado))
        {
            mensajeError = "No has ingresado ningún puerto COM válido (ej. COM3)";
        }
        else
        {
            mensajeError = ValidarNumerosSensores();
        }

        if (!string.IsNullOrEmpty(mensajeError))
        {
            Debug.LogError($"[MoCap Config] {mensajeError}");
            if (textoEstado != null)
            {
                textoEstado.text = $"ERROR: {mensajeError}";
                textoEstado.color = Color.red;
            }
            return;
        }

        Debug.Log("<color=cyan>[MoCap Config]</color> Guardando configuracion...");

        // 1. Guardar MACs y Ejes de la pantalla de bienvenida
        if (configuracionSensores != null && asignacionesMacAHueso.Count > 0)
        {
            foreach (var kvp in asignacionesMacAHueso)
            {
                string mac = kvp.Key;
                string huesoNombre = kvp.Value;

                var slot = configuracionSensores.ObtenerSensorPorNombre(huesoNombre);
                if (slot != null)
                {
                    slot.MacAddress = mac;
                    PlayerPrefs.SetString($"MoCap_MAC_{slot.Nombre}", mac);
                }
            }
        }

        foreach (var fila in filasMacInstanciadas)
        {
            if (fila != null)
            {
                SensorSlot slot = fila.ObtenerDatosActualizados();
                if (slot != null && !string.IsNullOrEmpty(slot.Nombre))
                {
                    string mac = slot.MacAddress != null ? slot.MacAddress.Trim().ToUpper() : "";
                    slot.MacAddress = mac;
                    PlayerPrefs.SetString($"MoCap_MAC_{slot.Nombre}", mac);

                    if (!string.IsNullOrEmpty(slot.mapX)) PlayerPrefs.SetString($"MoCap_MapX_{slot.Nombre}", slot.mapX);
                    if (!string.IsNullOrEmpty(slot.mapY)) PlayerPrefs.SetString($"MoCap_MapY_{slot.Nombre}", slot.mapY);
                    if (!string.IsNullOrEmpty(slot.mapZ)) PlayerPrefs.SetString($"MoCap_MapZ_{slot.Nombre}", slot.mapZ);
                }
            }
        }

        // 2. Guardar Ejes de la pantalla de cambio de ejes
        foreach (var fila in filasEjesInstanciadas)
        {
            if (fila != null)
            {
                SensorSlot slot = fila.ObtenerDatosActualizados();
                fila.ActualizarEtiquetaSensor();
                if (slot != null && !string.IsNullOrEmpty(slot.Nombre))
                {
                    if (!string.IsNullOrEmpty(slot.mapX)) PlayerPrefs.SetString($"MoCap_MapX_{slot.Nombre}", slot.mapX);
                    if (!string.IsNullOrEmpty(slot.mapY)) PlayerPrefs.SetString($"MoCap_MapY_{slot.Nombre}", slot.mapY);
                    if (!string.IsNullOrEmpty(slot.mapZ)) PlayerPrefs.SetString($"MoCap_MapZ_{slot.Nombre}", slot.mapZ);
                }
            }
        }

        GestorUI_MoCap gestorUI = FindAnyObjectByType<GestorUI_MoCap>();
        if (gestorUI != null)
        {
            gestorUI.GenerarPaneles();
        }

        PlayerPrefs.SetString("MoCap_COM", puertoSeleccionado);//adss
        PlayerPrefs.Save();

        if (sistemaConexion != null)
        {
            sistemaConexion.portName = puertoSeleccionado;
        }

        Debug.Log("<color=green>[MoCap Config]</color> Configuracion guardada exitosamente.");

        if (textoEstado != null)
        {
            textoEstado.text = $"Conectando a {puertoSeleccionado}...";
            textoEstado.color = Color.green;
        }

        if (controladorPaneles != null)
        {
            controladorPaneles.CerrarPanelCambioEjes();
            controladorPaneles.ActivarSensores();
        }

        if (sistemaConexion != null)
        {
            if (sistemaConexion.enabled)
            {
                sistemaConexion.enabled = false;
            }
            sistemaConexion.enabled = true;
        }

        ControladorHuesosMoCap controladorHuesos = FindAnyObjectByType<ControladorHuesosMoCap>();
        if (controladorHuesos != null)
        {
            controladorHuesos.CargarConfiguracionDesdeSO();
        }
    }

    private string ValidarNumerosSensores()
    {
        if (configuracionSensores == null) return null;
        var asignados = new HashSet<int>();
        foreach (var fila in filasMacInstanciadas)
        {
            if (fila == null) continue;
            if (!fila.TryLeerMacConfigurada(out string mac, out string error)) return error;
            int numero = configuracionSensores.ObtenerNumeroSensor(mac);
            if (numero > 0 && !asignados.Add(numero))
                return $"El sensor #{numero} está asignado a más de una parte del cuerpo.";
        }
        return null;
    }
}
