using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

[DefaultExecutionOrder(-100)]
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
    [Tooltip("Campo de texto para escribir el puerto COM")]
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
    private bool editandoEjes;
    private SensorConfig configuracionRuntime;
    private List<SensorSlot> valoresPerfil;
    public PerfilEjercicio PerfilAplicado { get; private set; }
    private PerfilEjercicio ejercicioSeleccionado;
    private bool sinCargaExterna;
    private const string ClavePuerto = "MoCap_COM";
    internal string ErrorPreparacion { get; private set; }
    internal string PuertoEditado => (inputPuertoCOM != null ? inputPuertoCOM.text :
        PlayerPrefs.GetString(ClavePuerto, "")).Trim().ToUpperInvariant();

    public void ConfigurarEjercicio(PerfilEjercicio perfil, bool sinCarga)
    {
        ejercicioSeleccionado = perfil;
        sinCargaExterna = sinCarga;
    }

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
        if (!editandoEjes) return;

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

        if (enabled && configuracionSensores != null)
            CargarConfiguracion();

        if (sistemaConexion != null)
        {
            string puerto = PuertoGuardado();
            sistemaConexion.portName = EsPuertoValido(puerto) ? puerto : "";
        }
    }

    private void CargarConfiguracion()
    {
        var fuente = configuracionSensores;
        configuracionRuntime = Instantiate(fuente);
        configuracionSensores = configuracionRuntime;
        var seleccionado = ejercicioSeleccionado;
        if (seleccionado != null)
        {
            if (seleccionado.TryValidarReferencia(out string error) &&
                seleccionado.TryResolverSlots(fuente, out valoresPerfil, out error))
            {
                PerfilAplicado = seleccionado;
                configuracionSensores.sensores = valoresPerfil.ConvertAll(slot => slot.Copiar());
            }
            else
            {
                Debug.LogWarning($"[MoCap Perfil] {error} Se usará la configuración manual.");
            }
        }

        foreach (var slot in configuracionSensores.sensores)
        {
            slot.MacAddress = PlayerPrefs.GetString(ClaveSlot("MAC", slot.Nombre), slot.MacAddress);
            slot.mapX = LeerEje("MapX", slot.Nombre, string.IsNullOrEmpty(slot.mapX) ? "x" : slot.mapX);
            slot.mapY = LeerEje("MapY", slot.Nombre, string.IsNullOrEmpty(slot.mapY) ? "z" : slot.mapY);
            slot.mapZ = LeerEje("MapZ", slot.Nombre, string.IsNullOrEmpty(slot.mapZ) ? "-y" : slot.mapZ);
        }

        // Los consumidores de Captura deben compartir la copia antes de OnEnable/Start.
        foreach (var conexion in FindObjectsByType<Conexion>(FindObjectsInactive.Include))
        {
            if (conexion.gameObject.scene == gameObject.scene && conexion.configuracionSensores == fuente)
                conexion.configuracionSensores = configuracionRuntime;
        }
        foreach (var avatar in FindObjectsByType<ControladorHuesosMoCap>(FindObjectsInactive.Include))
        {
            if (avatar.gameObject.scene == gameObject.scene && avatar.configuracionSensores == fuente)
                avatar.configuracionSensores = configuracionRuntime;
        }
        foreach (var grabador in FindObjectsByType<GrabadorDatosCSV>(FindObjectsInactive.Include))
        {
            if (grabador.gameObject.scene == gameObject.scene && grabador.configuracionSensores == fuente)
            {
                grabador.configuracionSensores = configuracionRuntime;
                grabador.SinCargaExterna = PerfilAplicado != null && sinCargaExterna;
            }
        }
        foreach (var paneles in FindObjectsByType<GestorUI_MoCap>(FindObjectsInactive.Include))
        {
            if (paneles.gameObject.scene == gameObject.scene && paneles.configuracionSensores == fuente)
                paneles.configuracionSensores = configuracionRuntime;
        }
        if (PerfilAplicado != null)
        {
            foreach (var camara in FindObjectsByType<ControladorVistaCamara>(FindObjectsInactive.Include))
            {
                if (camara.gameObject.scene == gameObject.scene)
                    camara.ConfigurarVistaInicial(PerfilAplicado.vistaInicial, PerfilAplicado.distanciaCamara, PerfilAplicado.alturaCamara);
            }
        }
    }

    private string ClaveSlot(string campo, string slot)
    {
        return PerfilAplicado != null ? $"MoCap_Perfil_{PerfilAplicado.name}_{campo}_{slot}" : $"MoCap_{campo}_{slot}";
    }

    private string LeerEje(string campo, string slot, string defecto)
    {
        string eje = PlayerPrefs.GetString(ClaveSlot(campo, slot), defecto);
        return PerfilAplicado == null || PerfilEjercicio.EsEjeValido(eje) ? eje : defecto;
    }

    private void GuardarValorSlot(string campo, string slot, string valor, string defecto)
    {
        if (string.IsNullOrEmpty(valor) && campo != "MAC") return;
        string clave = ClaveSlot(campo, slot);
        if (PerfilAplicado != null && valor == defecto) PlayerPrefs.DeleteKey(clave);
        else PlayerPrefs.SetString(clave, valor);
    }

    private void GuardarEjes(SensorSlot slot)
    {
        var defecto = PerfilAplicado != null ? valoresPerfil.Find(valor => valor.Nombre == slot.Nombre) : null;
        GuardarValorSlot("MapX", slot.Nombre, slot.mapX, defecto?.mapX);
        GuardarValorSlot("MapY", slot.Nombre, slot.mapY, defecto?.mapY);
        GuardarValorSlot("MapZ", slot.Nombre, slot.mapZ, defecto?.mapZ);
    }

    private void OnDestroy()
    {
        if (configuracionRuntime != null) Destroy(configuracionRuntime);
    }

    void Start()
    {
        if (configuracionRuntime == null && configuracionSensores != null)
            CargarConfiguracion();
        InicializarDropdownsGlobales();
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

        string puertoGuardado = PuertoGuardado();
        if (inputPuertoCOM != null)
        {
            inputPuertoCOM.SetTextWithoutNotify(puertoGuardado);
            inputPuertoCOM.onValueChanged.AddListener(_ => ErrorPreparacion = null);
        }

        if (sistemaConexion == null) sistemaConexion = FindAnyObjectByType<Conexion>(FindObjectsInactive.Include);
        sistemaConexion?.AsegurarPuerto(EsPuertoValido(puertoGuardado) ? puertoGuardado : "");
    }

    private static string PuertoGuardado() => PlayerPrefs.GetString(ClavePuerto, "").Trim().ToUpperInvariant();

    private static bool EsPuertoValido(string puerto) =>
        puerto.StartsWith("COM", System.StringComparison.Ordinal) &&
        int.TryParse(puerto.Substring(3), System.Globalization.NumberStyles.None, null, out int numero) && numero > 0;

    internal void ReintentarEnPreparacion()
    {
        string puerto = PuertoEditado;
        ErrorPreparacion = EsPuertoValido(puerto) ? null : "Escribe un puerto válido (ejemplo: COM3).";
        if (ErrorPreparacion == null) sistemaConexion?.ReintentarPuerto(puerto);
    }

    internal enum EstadoAsignacion { Valida, SinAsignar, FaltaMac, Invalida, NumeroDesconocido, Duplicada }

    internal IEnumerable<(FilaConfiguracionSensor fila, string mac, EstadoAsignacion estado)> AsignacionesEnPreparacion()
    {
        var asignaciones = new List<(FilaConfiguracionSensor fila, string mac, EstadoAsignacion estado)>();
        var asignadas = new HashSet<string>();
        var duplicadas = new HashSet<string>();
        foreach (var fila in filasMacInstanciadas)
        {
            if (fila == null) continue;
            EstadoAsignacion estado;
            if (!fila.TryLeerMacConfigurada(out string mac, out _))
                estado = EstadoAsignacion.NumeroDesconocido;
            else if (string.IsNullOrEmpty(mac))
                estado = PerfilAplicado == null ? EstadoAsignacion.SinAsignar : EstadoAsignacion.FaltaMac;
            else if (!Conexion.EsMacFormatoValido(mac))
                estado = EstadoAsignacion.Invalida;
            else
            {
                estado = EstadoAsignacion.Valida;
                if (!asignadas.Add(mac)) duplicadas.Add(mac);
            }
            asignaciones.Add((fila, mac, estado));
        }

        foreach (var (fila, mac, estado) in asignaciones)
            yield return (fila, mac, duplicadas.Contains(mac) ? EstadoAsignacion.Duplicada : estado);
    }

    internal static bool RequiereCorreccion(EstadoAsignacion estado) =>
        estado != EstadoAsignacion.Valida && estado != EstadoAsignacion.SinAsignar;

    public void GenerarVistaConfiguracion(bool regenerarMac = true)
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

        // 1. Limpiar e instanciar en el contenedor principal de la bienvenida (13 sensores para ingreso manual)
        if (regenerarMac && contenedorFilas != null)
        {
            filasMacInstanciadas.Clear();
            filasAutoDetectadasMap.Clear();
            asignacionesMacAHueso.Clear();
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
                    controladorPaneles?.Vista?.EstilizarFila(scriptFila, false);
                    filasMacInstanciadas.Add(scriptFila);
                }
            }
        }

    }

    internal void AbrirBorradorEjes()
    {
        DescartarBorradorEjes();
        if (contenedorFilasEjes == null || contenedorFilasEjes == contenedorFilas || prefabFilaSensor == null ||
            configuracionSensores == null) return;

        // Las opciones ya se cargaron al iniciar; conserva el estilo de Captura.
        dropdownGlobalMapX?.SetValueWithoutNotify(System.Array.IndexOf(opcionesEjes, "x"));
        dropdownGlobalMapY?.SetValueWithoutNotify(System.Array.IndexOf(opcionesEjes, "z"));
        dropdownGlobalMapZ?.SetValueWithoutNotify(System.Array.IndexOf(opcionesEjes, "-y"));
        editandoEjes = true;
        foreach (var slot in configuracionSensores.sensores)
        {
            GameObject nuevaFilaObj = Instantiate(prefabFilaSensor, contenedorFilasEjes);
            nuevaFilaObj.name = $"FilaEje_{slot.Nombre}";
            if (nuevaFilaObj.TryGetComponent(out FilaConfiguracionSensor fila))
            {
                fila.InicializarModoEjes(slot.Copiar(), dropdownGlobalMapX, configuracionSensores);
                controladorPaneles?.Vista?.EstilizarFila(fila, true);
                filasEjesInstanciadas.Add(fila);
            }
        }
    }

    internal void DescartarBorradorEjes()
    {
        editandoEjes = false;
        foreach (var fila in filasEjesInstanciadas)
        {
            if (fila == null) continue;
            fila.gameObject.SetActive(false);
            Destroy(fila.gameObject);
        }
        filasEjesInstanciadas.Clear();
    }

    public void GuardarCambiosEIniciar()
    {
        if (editandoEjes) return;

        string puertoSeleccionado = PuertoEditado;
        ErrorPreparacion = EsPuertoValido(puertoSeleccionado) ? null : "Escribe un puerto válido (ejemplo: COM3).";
        if (!string.IsNullOrEmpty(ErrorPreparacion))
        {
            Debug.LogError($"[MoCap Config] {ErrorPreparacion}");
            return;
        }
        foreach (var asignacion in AsignacionesEnPreparacion())
        {
            if (!RequiereCorreccion(asignacion.estado)) continue;
            controladorPaneles?.Vista?.EnfocarAsignacion(asignacion.fila);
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
                    GuardarValorSlot("MAC", slot.Nombre, mac,
                        PerfilAplicado != null ? valoresPerfil.Find(valor => valor.Nombre == slot.Nombre)?.MacAddress : null);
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
                    GuardarValorSlot("MAC", slot.Nombre, mac,
                        PerfilAplicado != null ? valoresPerfil.Find(valor => valor.Nombre == slot.Nombre)?.MacAddress : null);
                    GuardarEjes(slot);
                }
            }
        }

        GestorUI_MoCap gestorUI = FindAnyObjectByType<GestorUI_MoCap>();
        if (gestorUI != null)
        {
            gestorUI.GenerarPaneles();
        }

        PlayerPrefs.SetString(ClavePuerto, puertoSeleccionado);
        PlayerPrefs.Save();
        sistemaConexion?.AsegurarPuerto(puertoSeleccionado);

        Debug.Log("<color=green>[MoCap Config]</color> Configuracion guardada exitosamente.");

        if (controladorPaneles != null)
        {
            controladorPaneles.CerrarPanelCambioEjes();
            controladorPaneles.ActivarSensores();
        }

        ActualizarConfiguracionDelAvatar();
    }

    public void GuardarEjesYVolver()
    {
        if (!editandoEjes || controladorPaneles?.panelDeCambioEjes?.activeInHierarchy != true) return;

        GuardarEjesDeLasFilas();
        PlayerPrefs.Save();
        controladorPaneles?.CerrarPanelCambioEjes();
        ActualizarConfiguracionDelAvatar();
    }

    private void GuardarEjesDeLasFilas()
    {
        foreach (var fila in filasEjesInstanciadas)
        {
            if (fila == null) continue;
            SensorSlot borrador = fila.ObtenerDatosActualizados();
            SensorSlot slot = configuracionSensores.ObtenerSensorPorNombre(borrador.Nombre);
            if (slot == null) continue;
            slot.mapX = borrador.mapX;
            slot.mapY = borrador.mapY;
            slot.mapZ = borrador.mapZ;
            GuardarEjes(slot);
        }
    }

    private void ActualizarConfiguracionDelAvatar()
    {
        sistemaConexion?.ReiniciarRecepcion();

        ControladorHuesosMoCap controladorHuesos = FindAnyObjectByType<ControladorHuesosMoCap>();
        if (controladorHuesos != null)
        {
            controladorHuesos.CargarConfiguracionDesdeSO();
        }
    }

}
