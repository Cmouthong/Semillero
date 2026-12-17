using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using EstadoAsignacion = GestorConfiguracionInicial.EstadoAsignacion;
using EstadoMontaje = ControladorHuesosMoCap.EstadoMontaje;

// Presentación local de EscenaCapturaMoCap. Los controles reutilizados conservan sus callbacks.
public sealed class VistaCapturaMoCap : MonoBehaviour
{
    internal static readonly Color Tinta = new Color32(16, 29, 43, 255);
    internal static readonly Color Superficie = new Color32(32, 52, 71, 255);
    internal static readonly Color Texto = new Color32(241, 246, 250, 255);
    internal static readonly Color Secundario = new Color32(169, 186, 200, 255);
    internal static readonly Color Accion = new Color32(101, 216, 241, 255);
    internal static readonly Color Alerta = new Color32(255, 138, 120, 255);

    [SerializeField] private TMP_FontAsset encabezados;
    [SerializeField] private TMP_FontAsset lectura;
    [SerializeField] private Button iniciar;
    [SerializeField] private Button inicio;
    [SerializeField] private Button ejesCaptura;
    [SerializeField] private Button aplicarEjes;
    [SerializeField] private RectTransform guardarEjes;
    [SerializeField] private ScrollRect listaPreparacion;
    [SerializeField] private ScrollRect listaCaptura;
    [SerializeField] private ScrollRect listaEjes;
    [SerializeField] private TMP_Text tituloEjesAnterior;
    [SerializeField] private Slider sensibilidad;
    [SerializeField] private TMP_Text valorSensibilidad;
    [SerializeField] private ControladorVistaCamara camara;

    private GestorConfiguracionInicial configuracion;
    private GrabadorDatosCSV grabador;
    private TMP_Text resumenPreparacion;
    private TMP_Text ayudaPreparacion;
    private TMP_Text etiquetaIniciar;
    private readonly HashSet<HumanBodyBones> huesosRecientesEnPreparacion = new HashSet<HumanBodyBones>();
    private Button verSinSenal;
    private TMP_Text etiquetaVerSinSenal;
    private TMP_Text senal;
    private TMP_Text estadoPuertoCaptura;
    private TMP_Text ayudaSenal;
    private readonly List<(string nombre, string macSinNormalizar, string mac)> asignacionesCaptura =
        new List<(string nombre, string macSinNormalizar, string mac)>();
    private (string puerto, Conexion.EstadoPuerto estado, bool recibe)? puertoMostrado;
    private (int asignados, int recientes, string faltante, bool sugerirRevision)? senalMostrada;
    private Button reintentarCaptura;
    private TMP_Dropdown puertos;
    private string[] listaPuertos;
    private float siguienteListaPuertos;
    private Button grabar;
    private Button descartarCsv;
    private TMP_Text tituloToma;
    private Button calibrar;
    private TMP_Text resultadoMontaje;
    private Button prepararEjes;
    private Button reintentarPreparacion;
    private Button reiniciarCaptura;
    private Button cancelarEjes;
    private RectTransform controlesCaptura;
    private readonly Button[] botonesVentana = new Button[3];
    private readonly List<Selectable> vistasAvatar = new List<Selectable>();
    private RectTransform hojaDetalle;
    private TMP_Text detalleNombre;
    private TMP_Text detalleEstado;
    private TMP_Text detalleMac;
    private TMP_Text detalleCuaterniones;
    private TMP_Text detalleTemperatura;
    private Button cerrarDetalle;
    private Mostrar_dato sensorDetallado;
    private Button origenDetalle;
    private CanvasGroup navegacionLista;
    private CanvasGroup navegacionReintento;

    private SuperposicionAngulosArticulares superposicionGuia;
    private RectTransform panelMontaje;
    private RectTransform panelGuia;
    private Button alternarGuia;
    private Button elegirFase;
    private Button paginaGuia;
    private FaseGuiaAngular[] fasesGuia;
    private int indiceFase;
    private int primeraFilaGuia;
    private IReadOnlyList<RangoGuiaAngular> rangosGuia;
    private RangoGuiaAngular[] rangosFase = Array.Empty<RangoGuiaAngular>();
    private readonly TMP_Text[] resumenObjetivos = new TMP_Text[2];
    private readonly TMP_Text[] rangoObjetivos = new TMP_Text[2];
    private readonly TMP_Text[] lecturaObjetivos = new TMP_Text[2];
    private readonly (SuperposicionAngulosArticulares.CoberturaGuia cobertura, int valor)?[] lecturasMostradas =
        new (SuperposicionAngulosArticulares.CoberturaGuia, int)?[2];

    internal TMP_Text EstadoSesion { get; private set; }
    internal Button Comparar { get; private set; }
    internal Selectable FocoPreparacion => configuracion.inputPuertoCOM;
    internal Selectable FocoCaptura => grabar;
    internal Selectable FocoEjes => configuracion.dropdownGlobalMapX;
    internal Button VolverAEjes(bool desdeCaptura) => desdeCaptura ? ejesCaptura : prepararEjes;

    internal void Construir(Controlador_paneles paneles, GestorConfiguracionInicial gestor,
        GrabadorDatosCSV registro, Button reiniciar)
    {
        configuracion = gestor;
        grabador = registro;
        string ejercicio = gestor.PerfilAplicado?.Nombre ?? "Configuración manual";
        string condicion = registro.SinCargaExterna ? "Sin carga externa" :
            gestor.PerfilAplicado != null && gestor.PerfilAplicado.AdmiteSinCargaExterna ? "Con carga externa" : "";
        Preparacion(paneles.panelBienvenida.GetComponent<RectTransform>(), ejercicio, condicion,
            paneles.TogglePanelCambioEjes);
        Captura(paneles.panelCapturaDatos.GetComponent<RectTransform>(), ejercicio, condicion, reiniciar,
            paneles.SolicitarCalibracion);
        Ejes(paneles.panelDeCambioEjes.GetComponent<RectTransform>(), paneles.CerrarPanelCambioEjes);
    }

    private void Update()
    {
        if (sensorDetallado != null && EscapePulsado()) CerrarDetalleSensor();
    }

    private void LateUpdate()
    {
        MostrarPanelGuia();
        if (configuracion != null && FocoCapturaMoCap.TabPulsado(out bool retroceder))
            FocoCapturaMoCap.RecorrerTab(retroceder, OrdenTab());
    }

    private IEnumerable<Selectable> OrdenTab()
    {
        if (listaPreparacion.isActiveAndEnabled)
        {
            yield return puertos;
            yield return configuracion.inputPuertoCOM;
            yield return reintentarPreparacion;
            yield return verSinSenal;
            foreach (var fila in listaPreparacion.content.GetComponentsInChildren<FilaConfiguracionSensor>())
                yield return fila.inputFieldMac;
            yield return inicio;
            yield return prepararEjes;
            yield return iniciar;
            yield return botonesVentana[0];
        }
        else if (listaEjes.isActiveAndEnabled)
        {
            yield return configuracion.dropdownGlobalMapX;
            yield return configuracion.dropdownGlobalMapY;
            yield return configuracion.dropdownGlobalMapZ;
            yield return aplicarEjes;
            foreach (var fila in listaEjes.content.GetComponentsInChildren<FilaConfiguracionSensor>())
            {
                yield return fila.dropdownMapX;
                yield return fila.dropdownMapY;
                yield return fila.dropdownMapZ;
            }
            yield return cancelarEjes;
            yield return guardarEjes.GetComponent<Button>();
            yield return botonesVentana[2];
        }
        else if (listaCaptura.isActiveAndEnabled)
        {
            foreach (var vista in vistasAvatar) yield return vista;
            yield return sensibilidad;
            yield return botonesVentana[1];
            yield return calibrar;
            yield return alternarGuia;
            yield return elegirFase;
            yield return paginaGuia;
            yield return reintentarCaptura;
            foreach (var sensor in listaCaptura.content.GetComponentsInChildren<Mostrar_dato>())
                yield return sensor.botonDetalles;
            yield return cerrarDetalle;
            yield return grabar;
            yield return Comparar;
            yield return descartarCsv;
            yield return ejesCaptura;
            yield return reiniciarCaptura;
        }
    }

    private static bool EscapePulsado()
    {
#if ENABLE_INPUT_SYSTEM
        var teclado = UnityEngine.InputSystem.Keyboard.current;
        return teclado != null && teclado.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    private void OnRectTransformDimensionsChange()
    {
        if (controlesCaptura != null)
            controlesCaptura.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                Mathf.Min(1040, ((RectTransform)controlesCaptura.parent).rect.width));
    }

    private void Preparacion(RectTransform panel, string ejercicio, string condicion, UnityEngine.Events.UnityAction abrirEjes)
    {
        Pintar(panel.GetComponent<Image>(), Tinta);
        var hoja = Caja(panel, "Preparación", 0.5f, 12, 560, 456, Superficie);
        Rotulo(hoja, "Paso Preparación", "Preparar captura", 20, 10, 440, 20, 14, Accion);
        BotonVentana(hoja, 0, 366, 9, 174);
        Rotulo(hoja, "Ejercicio de preparación", ejercicio, 20, 31, 520, 39, 34, Texto, true);
        Rotulo(hoja, "Condición de preparación", condicion, 20, 70, 520, 19, 14, Secundario);
        Linea(hoja, 20, 93, 520, Accion);

        Rotulo(hoja, "Rótulo de puerto", "Receptor USB", 20, 101, 136, 32, 19, Texto, true);
        Mover(configuracion.inputPuertoCOM.transform, hoja, 297, 101, 104, 32);
        Campo(configuracion.inputPuertoCOM);
        puertos = Instantiate(configuracion.dropdownGlobalMapX, hoja);
        puertos.name = "Puertos detectados";
        puertos.onValueChanged = new TMP_Dropdown.DropdownEvent();
        Mover(puertos.transform, hoja, 166, 101, 121, 32);
        Dropdown(puertos);
        puertos.captionText.fontSize = 12;
        puertos.onValueChanged.AddListener(indice =>
        {
            if (indice == 0) return;
            configuracion.inputPuertoCOM.text = listaPuertos[indice - 1];
            puertos.SetValueWithoutNotify(0);
        });
        reintentarPreparacion = NuevoBoton(hoja, "Reintentar puerto", 411, 101, 129, 32, Tinta, Texto);
        reintentarPreparacion.onClick.AddListener(configuracion.ReintentarEnPreparacion);
        configuracion.textoEstado = Rotulo(hoja, "Estado de preparación", "", 20, 133, 520, 37, 14, Texto,
            alineacion: TextAlignmentOptions.TopLeft);
        Rotulo(hoja, "Ayuda de puerto", "En Windows, busca CP210x (COM…) en Administrador de dispositivos → Puertos.",
            20, 170, 520, 17, 13, Secundario);
        Linea(hoja, 20, 192, 520, Secundario);

        Rotulo(hoja, "Segmentos de preparación", "Sensores asignados", 20, 195, 156, 25, 19, Texto, true);
        resumenPreparacion = Rotulo(hoja, "Señal en preparación", "", 183, 196, 172, 24, 15, Texto);
        ayudaPreparacion = Rotulo(hoja, "Ayuda de señal en preparación", "", 20, 221, 520, 21, 14, Secundario);
        verSinSenal = NuevoBoton(hoja, "Ver sensores sin señal", 367, 196, 173, 26, Tinta);
        etiquetaVerSinSenal = verSinSenal.GetComponentInChildren<TMP_Text>();
        verSinSenal.onClick.AddListener(() =>
        {
            var fila = LeerPreparacion().primeraPendiente;
            if (fila != null) EnfocarAsignacion(fila);
        });
        Rotulo(hoja, "Ayuda de sensor", "Introduce el número (#) de la etiqueta del nodo o su MAC.",
            20, 242, 520, 18, 13, Secundario);
        Lista(listaPreparacion, hoja, 20, 264, 520, 142, 3);

        Mover(inicio.transform, hoja, 20, 418, 102, 30);
        Boton(inicio, "Inicio", Tinta, Texto);
        prepararEjes = NuevoBoton(hoja, "Ajustar ejes", 132, 418, 130, 30);
        prepararEjes.onClick.AddListener(abrirEjes);
        Mover(iniciar.transform, hoja, 356, 416, 184, 34);
        Boton(iniciar, "Guardar e iniciar", Accion, Tinta);
        etiquetaIniciar = iniciar.GetComponentInChildren<TMP_Text>(true);
    }

    internal void MostrarPreparacion()
    {
        if (!puertos.IsExpanded && Time.unscaledTime >= siguienteListaPuertos)
        {
            siguienteListaPuertos = Time.unscaledTime + 1f;
            ActualizarPuertos();
        }
        var (puerto, lecturas, primeraPendiente, requiereCorreccion) = LeerPreparacion();
        string estado = puerto.estado != Conexion.EstadoPuerto.SinSeleccion || configuracion.PuertoEditado.Length == 0
            ? DescribirPuerto(puerto, true) : "Pulsa Reintentar puerto para probar el puerto editado.";
        string error = configuracion.ErrorPreparacion;
        configuracion.textoEstado.text = error ?? estado;
        configuracion.textoEstado.color = error != null || PuertoConError(puerto.estado) ? Alerta : Texto;

        var (asignados, recientes, _, _) = lecturas.Estado(puerto.estado);
        bool conPerfil = configuracion.PerfilAplicado != null;
        int total = conPerfil ? configuracion.configuracionSensores.sensores.Count : asignados;
        int faltan = total - recientes;
        resumenPreparacion.text = $"{recientes} de {total} en línea";
        resumenPreparacion.color = total > 0 && faltan == 0 ? Accion : Secundario;
        etiquetaIniciar.text = conPerfil && !requiereCorreccion && recientes > 0 && faltan > 0
            ? $"Continuar con {recientes} de {total}" : "Guardar e iniciar";
        string ayuda = "";
        if (requiereCorreccion)
            ayuda = "Corrige las asignaciones marcadas en la lista.";
        else if (conPerfil && faltan > 0)
        {
            if (recientes == 0)
                ayuda = "Sin señal del perfil. Puedes entrar a Captura para reintentar.";
            else
            {
                int angulos = grabador.ContarAngulosPosibles(huesosRecientesEnPreparacion);
                string unidad = angulos == 1 ? "ángulo" : "ángulos";
                ayuda = angulos == 0 ? "Con esta señal: solo telemetría." :
                    $"Hasta {angulos} {unidad} si hay orientación al grabar.";
            }
        }
        else if (primeraPendiente != null)
            ayuda = faltan == 1 ? "Falta 1 sensor asignado." : $"Faltan {faltan} sensores asignados.";
        else if (asignados == 0)
            ayuda = "Asigna los nodos que vas a usar.";
        ayudaPreparacion.text = ayuda;
        ayudaPreparacion.color = requiereCorreccion || primeraPendiente != null ? Alerta : Secundario;
        // Desactivar un Selectable enfocado borra la selección en uGUI.
        bool hayDestino = primeraPendiente != null;
        verSinSenal.interactable = hayDestino || EventSystem.current?.currentSelectedGameObject == verSinSenal.gameObject;
        etiquetaVerSinSenal.color = hayDestino ? Accion : Secundario;
    }

    private ((string puerto, Conexion.EstadoPuerto estado, bool recibe) puerto, LecturasAsignadas lecturas,
        FilaConfiguracionSensor primeraPendiente, bool requiereCorreccion) LeerPreparacion()
    {
        var conexion = configuracion.sistemaConexion;
        var puerto = conexion != null && configuracion.PuertoEditado == conexion.portName ? LeerPuerto(conexion) : default;
        bool abierto = puerto.estado == Conexion.EstadoPuerto.Abierto;
        var lecturas = new LecturasAsignadas();
        FilaConfiguracionSensor primeraPendiente = null;
        bool requiereCorreccion = false;
        bool conPerfil = configuracion.PerfilAplicado != null;
        huesosRecientesEnPreparacion.Clear();
        foreach (var (fila, mac, estado) in configuracion.AsignacionesEnPreparacion())
        {
            bool enLinea = estado == EstadoAsignacion.Valida &&
                lecturas.Agregar(abierto ? conexion : null, fila.Extremidad.text, mac);
            if (conPerfil && enLinea) huesosRecientesEnPreparacion.Add(fila.HuesoAsociado);
            if (!enLinea && ((estado == EstadoAsignacion.Valida && abierto) ||
                (conPerfil && estado == EstadoAsignacion.SinAsignar)))
                primeraPendiente ??= fila;
            requiereCorreccion |= GestorConfiguracionInicial.RequiereCorreccion(estado);
            MostrarEstadoFila(fila, estado, abierto, enLinea);
        }
        return (puerto, lecturas, primeraPendiente, requiereCorreccion);
    }

    private static void MostrarEstadoFila(FilaConfiguracionSensor fila, EstadoAsignacion estado, bool abierto, bool enLinea)
    {
        if (fila.EstadoAsignacion == null) return;
        var (texto, color) = estado switch
        {
            EstadoAsignacion.Duplicada => ("Duplicada", Alerta),
            EstadoAsignacion.Invalida => ("MAC inválida", Alerta),
            EstadoAsignacion.NumeroDesconocido => ("N.º sin registro", Alerta),
            EstadoAsignacion.SinAsignar => ("Sin asignar", Secundario),
            _ => !abierto ? ("Sin probar", Secundario) : enLinea ? ("En línea", Accion) : ("Sin señal", Alerta)
        };
        fila.EstadoAsignacion.text = texto;
        fila.EstadoAsignacion.color = color;
    }

    internal void EnfocarAsignacion(FilaConfiguracionSensor fila)
    {
        var campo = fila.inputFieldMac;
        if (EventSystem.current?.currentSelectedGameObject == campo.gameObject)
            campo.GetComponent<FocoCapturaMoCap>()?.DesplazarHastaControl();
        else
            campo.Select();
    }

    private void ActualizarPuertos()
    {
        string[] detectados;
        try { detectados = Conexion.ObtenerPuertosSerie(); }
        catch (Exception) { detectados = null; }
        var ordenados = (detectados ?? Array.Empty<string>()).OrderBy(puerto => puerto, StringComparer.OrdinalIgnoreCase).ToArray();
        string rotulo = detectados == null ? "Lista no disponible" :
            ordenados.Length == 0 ? "Sin puertos" : "Puertos detectados";
        if (listaPuertos != null && listaPuertos.SequenceEqual(ordenados) && puertos.options[0].text == rotulo) return;
        listaPuertos = ordenados;
        puertos.ClearOptions();
        puertos.AddOptions(new[] { rotulo }.Concat(listaPuertos).ToList());
        puertos.SetValueWithoutNotify(0);
        puertos.RefreshShownValue();
        puertos.interactable = listaPuertos.Length > 0;
    }

    private void Captura(RectTransform panel, string ejercicio, string condicion, Button reiniciar,
        UnityEngine.Events.UnityAction solicitarCalibracion)
    {
        panel.GetComponent<Image>().enabled = false;

        controlesCaptura = (RectTransform)new GameObject("Controles de captura", typeof(RectTransform)).transform;
        controlesCaptura.SetParent(panel, false);
        controlesCaptura.anchorMin = new Vector2(0.5f, 0);
        controlesCaptura.anchorMax = new Vector2(0.5f, 1);
        controlesCaptura.sizeDelta = Vector2.zero;
        OnRectTransformDimensionsChange();

        var vistas = Caja(controlesCaptura, "Vistas del avatar", 0, 12, 156, 180, Tinta, 12);
        Rotulo(vistas, "Rótulo de vista", "Vista del avatar", 8, 7, 140, 22, 17, Texto, true);
        NuevoBotonVista(vistas, "Frente", 1, 8, 34).onClick.AddListener(camara.VistaFrente);
        NuevoBotonVista(vistas, "Atrás", 2, 80, 34).onClick.AddListener(camara.VistaAtras);
        NuevoBotonVista(vistas, "Izquierda", 3, 8, 65).onClick.AddListener(camara.VistaIzquierda);
        NuevoBotonVista(vistas, "Derecha", 4, 80, 65).onClick.AddListener(camara.VistaDerecha);
        Mover(valorSensibilidad.transform, vistas, 8, 96, 140, 22);
        Tipografia(valorSensibilidad, 13, Secundario);
        valorSensibilidad.enableAutoSizing = true;
        valorSensibilidad.fontSizeMin = 9;
        valorSensibilidad.fontSizeMax = 13;
        Mover(sensibilidad.transform, vistas, 8, 118, 140, 22);
        sensibilidad.fillRect.GetComponent<Image>().color = Accion;
        sensibilidad.targetGraphic.color = Texto;
        Foco(sensibilidad);
        BotonVentana(vistas, 1, 8, 146, 140);

        var montaje = Caja(controlesCaptura, "Montaje de sensores", 0, 200, 156, 196, Superficie, 12);
        panelMontaje = montaje;
        calibrar = NuevoBoton(montaje, "Calibrar montaje (C)", 8, 8, 140, 28, Tinta, Texto);
        calibrar.onClick.AddListener(solicitarCalibracion);
        Rotulo(montaje, "Ayuda de montaje", "Comprueba la señal.\nBrazos en cruz (T-pose).\nMantente inmóvil.",
            8, 39, 140, 54, 12, Secundario, alineacion: TextAlignmentOptions.TopLeft);
        Linea(montaje, 8, 94, 140, Secundario);
        resultadoMontaje = Rotulo(montaje, "Resultado de montaje", "", 8, 101, 140, 90, 12, Secundario,
            alineacion: TextAlignmentOptions.TopLeft);

        var sesion = Caja(controlesCaptura, "Resumen de sesión", 1, 12, 200, 456, Superficie, -12);
        Rotulo(sesion, "Paso Captura", "Captura", 12, 8, 176, 22, 14, Accion);
        Rotulo(sesion, "Ejercicio de captura", ejercicio, 12, 27, 176, 37, 28, Texto, true);
        Rotulo(sesion, "Condición de captura", condicion, 12, 64, 176, 18, 13, Secundario);
        Linea(sesion, 12, 85, 176, Accion);
        Rotulo(sesion, "Título de señal actual", "Señal actual", 12, 89, 176, 22, 19, Texto, true);
        estadoPuertoCaptura = Rotulo(sesion, "Estado del puerto en captura", "", 12, 110, 176, 34, 12, Secundario);
        reintentarCaptura = NuevoBoton(sesion, "Reintentar puerto", 12, 144, 176, 24, Tinta, Texto);
        reintentarCaptura.onClick.AddListener(() =>
        {
            var conexion = grabador.sistemaConexion;
            if (reintentarCaptura.interactable && !grabador.estaGrabando && conexion != null)
                conexion.ReintentarPuerto(conexion.portName);
        });
        senal = Rotulo(sesion, "Estado de señal", "", 12, 169, 176, 19, 14, Texto);
        ayudaSenal = Rotulo(sesion, "Ayuda de señal", "", 12, 188, 176, 18, 12, Secundario);
        Lista(listaCaptura, sesion, 12, 207, 176, 86, 4);
        listaCaptura.viewport.offsetMin = new Vector2(4, 0);
        listaCaptura.viewport.offsetMax = new Vector2(-13, 0);
        navegacionLista = listaCaptura.gameObject.AddComponent<CanvasGroup>();
        navegacionReintento = reintentarCaptura.gameObject.AddComponent<CanvasGroup>();

        Linea(sesion, 12, 295, 176, Secundario);
        tituloToma = Rotulo(sesion, "Título de toma", "Estado de la toma", 12, 296, 176, 21, 18, Texto, true);
        EstadoSesion = Rotulo(sesion, "Estado de guardado", "", 12, 317, 176, 60, 14, Secundario,
            alineacion: TextAlignmentOptions.TopLeft);
        EstadoSesion.enableAutoSizing = true;
        EstadoSesion.fontSizeMin = 11;
        EstadoSesion.fontSizeMax = 14;
        grabar = grabador.textoBotonGrabacion.GetComponentInParent<Button>(true);
        Mover(grabar.transform, sesion, 12, 378, 176, 25);
        Boton(grabar, "Grabar", Accion, Tinta);
        grabador.textoBotonGrabacion.fontStyle = FontStyles.Bold;
        Comparar = NuevoBoton(sesion, "Comparar esta sesión", 12, 404, 176, 23, Accion);
        Comparar.gameObject.SetActive(false);
        descartarCsv = NuevoBoton(sesion, "Descartar CSV", 12, 404, 176, 23, Tinta, Texto);
        descartarCsv.onClick.AddListener(() =>
        {
            grabador.DescartarCsvPendiente();
            grabar.Select();
        });
        descartarCsv.gameObject.SetActive(false);
        Mover(ejesCaptura.transform, sesion, 12, 429, 84, 24);
        Boton(ejesCaptura, "Ajustar ejes", Tinta, Texto);
        Mover(reiniciar.transform, sesion, 104, 429, 84, 24);
        Boton(reiniciar, "Reiniciar", Tinta, Texto);
        reiniciarCaptura = reiniciar;

        DetalleSensor(sesion);
        ConstruirGuiaAngular(panel);
    }

    private void ConstruirGuiaAngular(RectTransform captura)
    {
        var perfil = configuracion.PerfilAplicado;
        if (perfil == null) return;
        if (!perfil.TryObtenerGuiaAngular(out rangosGuia, out string error))
        {
            Debug.LogWarning(error, perfil);
            return;
        }
        if (rangosGuia.Count == 0) return;
        var animador = grabador.animator != null ? grabador.animator : grabador.GetComponent<Animator>();
        if (animador == null || !animador.isHuman) return;

        var avatar = animador.gameObject;
        superposicionGuia = avatar.GetComponent<SuperposicionAngulosArticulares>() ??
            avatar.AddComponent<SuperposicionAngulosArticulares>();
        superposicionGuia.ConfigurarGuia(captura.gameObject, grabador, rangosGuia);
        superposicionGuia.GuiaActualizada += ActualizarLecturasGuia;
        fasesGuia = new[] { FaseGuiaAngular.SinSeleccion }.Concat(
            rangosGuia.Select(rango => rango.fase).Distinct().OrderBy(fase => fase)).ToArray();

        alternarGuia = NuevoBoton(controlesCaptura, "Ángulos (F9)", 12, 435, 156, 27, Superficie, Texto);
        alternarGuia.GetComponentInChildren<TMP_Text>().text = "Mostrar ángulos (F9)";
        alternarGuia.onClick.AddListener(superposicionGuia.Alternar);
        panelGuia = Caja(controlesCaptura, "Guía angular", 0, 200, 156, 227, Superficie, 12);
        panelGuia.GetComponent<Image>().raycastTarget = true;
        Rotulo(panelGuia, "Título de guía", "Guía configurable", 8, 4, 140, 23, 16, Texto);
        Rotulo(panelGuia, "Alcance de guía", "No evalúa la técnica\nni la seguridad.", 8, 28, 140, 32, 12, Secundario);
        elegirFase = NuevoBoton(panelGuia, "Elegir fase", 8, 63, 140, 25, Tinta, Texto);
        elegirFase.onClick.AddListener(() =>
        {
            indiceFase = (indiceFase + 1) % fasesGuia.Length;
            var fase = fasesGuia[indiceFase];
            superposicionGuia.ElegirFase(fase);
            elegirFase.GetComponentInChildren<TMP_Text>().text = indiceFase == 0 ? "Elegir fase" : $"Fase: {fase}  ›";
            rangosFase = rangosGuia.Where(rango => rango.fase == fase).ToArray();
            primeraFilaGuia = 0;
            MostrarObjetivosGuia();
        });
        for (int i = 0; i < resumenObjetivos.Length; i++)
        {
            int y = 93 + 49 * i;
            resumenObjetivos[i] = Rotulo(panelGuia, $"Objetivo angular {i + 1}", "", 8, y, 140, 16, 12, Texto);
            var intervalo = Rotulo(panelGuia, $"Rango angular {i + 1}", "", 8, y + 16, 140, 16, 12, Texto);
            intervalo.textWrappingMode = TextWrappingModes.NoWrap;
            intervalo.overflowMode = TextOverflowModes.Overflow;
            rangoObjetivos[i] = intervalo;
            lecturaObjetivos[i] = Rotulo(panelGuia, $"Lectura angular {i + 1}", "", 8, y + 32, 140, 16, 11, Secundario);
        }
        paginaGuia = NuevoBoton(panelGuia, "Más objetivos", 8, 195, 140, 25, Tinta, Texto);
        paginaGuia.onClick.AddListener(() =>
        {
            primeraFilaGuia += resumenObjetivos.Length;
            if (primeraFilaGuia >= rangosFase.Length) primeraFilaGuia = 0;
            MostrarObjetivosGuia();
        });
        MostrarObjetivosGuia();
        panelGuia.gameObject.SetActive(false);
    }

    private void MostrarPanelGuia()
    {
        if (panelGuia == null || panelGuia.gameObject.activeSelf == superposicionGuia.mostrar) return;
        bool mostrar = superposicionGuia.mostrar;
        var foco = EventSystem.current?.currentSelectedGameObject;
        var panelQueSeOculta = mostrar ? panelMontaje : panelGuia;
        bool restaurarFoco = foco != null && foco.transform.IsChildOf(panelQueSeOculta);
        panelMontaje.gameObject.SetActive(!mostrar);
        panelGuia.gameObject.SetActive(mostrar);
        alternarGuia.GetComponentInChildren<TMP_Text>().text = mostrar ? "Ocultar ángulos (F9)" : "Mostrar ángulos (F9)";
        if (restaurarFoco) alternarGuia.Select();
    }

    private void MostrarObjetivosGuia()
    {
        for (int i = 0; i < resumenObjetivos.Length; i++)
        {
            int indice = primeraFilaGuia + i;
            var rango = indice < rangosFase.Length ? rangosFase[indice] : null;
            lecturasMostradas[i] = null;
            lecturaObjetivos[i].text = "";
            string nombre = rango == null ? "" : ContratoSesion.ColumnasAngulos[(int)rango.articulacion]
                .Replace("_", " ").Replace("(deg)", "");
            resumenObjetivos[i].text = rango != null ? nombre + " · Rango" :
                indiceFase == 0 && i == 0 ? "Sin fase elegida" : "";
            rangoObjetivos[i].text = rango != null ? rango.FormatearIntervalo() : "";
        }
        paginaGuia.gameObject.SetActive(rangosFase.Length > resumenObjetivos.Length);
        if (paginaGuia.gameObject.activeSelf)
        {
            int paginas = (rangosFase.Length + resumenObjetivos.Length - 1) / resumenObjetivos.Length;
            paginaGuia.GetComponentInChildren<TMP_Text>().text =
                $"Más objetivos {primeraFilaGuia / resumenObjetivos.Length + 1}/{paginas}";
        }
    }

    private void ActualizarLecturasGuia()
    {
        for (int i = 0; i < lecturaObjetivos.Length && primeraFilaGuia + i < rangosFase.Length; i++)
        {
            var (cobertura, valor) = superposicionGuia.LecturaGuia(rangosFase[primeraFilaGuia + i].articulacion);
            var lectura = (cobertura, cobertura == SuperposicionAngulosArticulares.CoberturaGuia.Completa ? valor : 0);
            if (lecturasMostradas[i] == lectura) continue;
            lecturasMostradas[i] = lectura;
            lecturaObjetivos[i].text = cobertura switch
            {
                SuperposicionAngulosArticulares.CoberturaGuia.Completa => $"Lectura: {valor}°",
                SuperposicionAngulosArticulares.CoberturaGuia.Parcial => "Cobertura parcial",
                SuperposicionAngulosArticulares.CoberturaGuia.SinGeometria => "Lectura no disponible",
                _ => "Sin señal"
            };
        }
    }

    private void DetalleSensor(RectTransform sesion)
    {
        // La hoja usa el ancho de la columna y deja visibles avatar, montaje y grabación.
        hojaDetalle = Caja(sesion, "Detalle del sensor", 0, 89, 200, 202, Tinta);
        Pintar(hojaDetalle.GetComponent<Image>(), Tinta, true);
        Linea(hojaDetalle, 12, 0, 176, Accion);
        Rotulo(hojaDetalle, "Título del detalle", "Detalles del sensor", 12, 8, 176, 18, 12, Accion);
        detalleNombre = Rotulo(hojaDetalle, "Nombre del detalle", "", 12, 26, 176, 32, 15, Texto, true);
        detalleNombre.enableAutoSizing = true;
        detalleNombre.fontSizeMin = 11;
        detalleNombre.fontSizeMax = 15;
        detalleEstado = Rotulo(hojaDetalle, "Estado del detalle", "", 12, 60, 176, 18, 13, Texto);
        Linea(hojaDetalle, 12, 80, 176, Secundario);
        detalleMac = Rotulo(hojaDetalle, "MAC del detalle", "", 12, 86, 176, 16, 11, Secundario);
        detalleCuaterniones = Rotulo(hojaDetalle, "Cuaterniones del detalle", "", 12, 104, 176, 32, 11,
            Secundario, alineacion: TextAlignmentOptions.TopLeft);
        detalleCuaterniones.lineSpacing = -2;
        detalleTemperatura = Rotulo(hojaDetalle, "Temperatura del detalle", "", 12, 138, 176, 18, 11, Secundario);
        Linea(hojaDetalle, 12, 160, 176, Secundario);
        cerrarDetalle = NuevoBoton(hojaDetalle, "Cerrar", 12, 168, 176, 28, Tinta, Texto);
        cerrarDetalle.onClick.AddListener(() => CerrarDetalleSensor());
        hojaDetalle.gameObject.SetActive(false);
    }

    private void AbrirDetalleSensor(Mostrar_dato sensor, Button origen)
    {
        if (sensor == null || hojaDetalle == null) return;
        sensorDetallado = sensor;
        origenDetalle = origen;
        hojaDetalle.gameObject.SetActive(true);
        navegacionLista.interactable = false;
        navegacionReintento.interactable = false;
        sensor.ActualizarLectura();
        cerrarDetalle.Select();
    }

    internal bool MuestraDetalleDe(Mostrar_dato sensor) => sensor == sensorDetallado;

    internal void ActualizarDetalleSensor(Mostrar_dato.LecturaDetalle detalle)
    {
        detalleNombre.text = detalle.titulo ?? "";
        detalleEstado.text = "Estado: " + (detalle.estado ?? EstadoSegmentoMoCap.FueraDeLinea);
        detalleEstado.color = detalle.estado == EstadoSegmentoMoCap.EnLinea ? Accion : Alerta;
        detalleMac.text = "MAC " + (detalle.mac ?? "");
        detalleCuaterniones.text = detalle.cuaterniones ?? "";
        detalleTemperatura.text = detalle.temperatura ?? "";
    }

    internal void CerrarDetalleSensor(bool restaurarFoco = true)
    {
        if (hojaDetalle == null) return;
        var origen = origenDetalle;
        bool estabaAbierto = sensorDetallado != null || hojaDetalle.gameObject.activeSelf;
        sensorDetallado = null;
        origenDetalle = null;
        if (hojaDetalle.gameObject.activeSelf) hojaDetalle.gameObject.SetActive(false);
        navegacionLista.interactable = true;
        navegacionReintento.interactable = true;
        // Desactivar un Selectable enfocado borra la selección en uGUI: el foco
        // regresa al botón de origen después de plegar la hoja.
        if (!estabaAbierto || !restaurarFoco || origen == null) return;
        if (origen.isActiveAndEnabled && origen.IsInteractable()) origen.Select();
    }

    internal void MostrarCaptura(bool ocupada, bool videoOcupado, string estado, bool guardada, bool mostrarComparar)
    {
        bool grabando = grabador.estaGrabando;
        bool reintentar = grabador.PuedeReintentarGuardado;
        grabador.textoBotonGrabacion.text = grabando ? "Detener" : grabador.Guardando ? "Guardando CSV…" :
            reintentar ? "Reintentar CSV" : videoOcupado ? "Creando video..." : mostrarComparar ? "Grabar nueva" : "Grabar";
        grabar.interactable = grabando || !ocupada;
        if (reintentar != descartarCsv.gameObject.activeSelf)
        {
            var foco = EventSystem.current?.currentSelectedGameObject;
            if ((reintentar && foco == null) || (!reintentar && foco == descartarCsv.gameObject))
                grabar.Select();
            descartarCsv.gameObject.SetActive(reintentar);
        }
        grabar.image.color = grabando ? Alerta : mostrarComparar ? Tinta : Accion;
        grabador.textoBotonGrabacion.color = mostrarComparar ? Texto : Tinta;
        ejesCaptura.interactable = !ocupada;
        calibrar.interactable = !ocupada;
        bool listaParaGrabar = grabador.EstadoGrabacion == GrabadorDatosCSV.ListaParaGrabar;
        tituloToma.text = ocupada || listaParaGrabar ? "Estado de la toma" : "Última toma o intento";
        EstadoSesion.text = listaParaGrabar && !ocupada ? "Aún no hay una toma." : estado;
        EstadoSesion.color = grabando || reintentar || (!ocupada && !guardada && !listaParaGrabar)
            ? Alerta : guardada ? Texto : Secundario;

        var conexion = grabador.sistemaConexion;
        var puerto = LeerPuerto(conexion);
        if (puertoMostrado != puerto)
        {
            puertoMostrado = puerto;
            estadoPuertoCaptura.text = DescribirPuerto(puerto, false);
            estadoPuertoCaptura.color = PuertoConError(puerto.estado) ? Alerta : Secundario;
        }
        reintentarCaptura.interactable = !ocupada && puerto.estado != Conexion.EstadoPuerto.SinSeleccion;
        var estadoSenal = LeerSenalCaptura(conexion).Estado(puerto.estado);
        if (senalMostrada == estadoSenal) return;

        senalMostrada = estadoSenal;
        var (resumen, detalle, color) = ResumirSenal(estadoSenal);
        senal.text = resumen;
        senal.color = color;
        ayudaSenal.text = detalle;
    }

    private LecturasAsignadas LeerSenalCaptura(Conexion conexion)
    {
        var slots = configuracion.configuracionSensores.sensores;
        if (asignacionesCaptura.Count > slots.Count)
            asignacionesCaptura.RemoveRange(slots.Count, asignacionesCaptura.Count - slots.Count);

        // Los slots son mutables. Compara los valores crudos también al volver de Ejes.
        var lecturas = new LecturasAsignadas();
        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (i == asignacionesCaptura.Count) asignacionesCaptura.Add(default);
            var asignacion = asignacionesCaptura[i];
            string macSinNormalizar = slot?.MacAddress;
            string nombre = slot?.Nombre;
            if (asignacion.macSinNormalizar != macSinNormalizar || asignacion.nombre != nombre)
            {
                if (asignacion.macSinNormalizar != macSinNormalizar)
                    asignacion.mac = GrabadorDatosCSV.MacConfigurada(slot);
                asignacion.macSinNormalizar = macSinNormalizar;
                asignacion.nombre = nombre;
                asignacionesCaptura[i] = asignacion;
            }
            if (asignacion.mac != null)
                lecturas.Agregar(conexion, asignacion.nombre, asignacion.mac);
        }
        return lecturas;
    }

    internal void MostrarResultadoMontaje(List<(string segmento, EstadoMontaje estado)> resultado)
    {
        if (superposicionGuia != null && superposicionGuia.mostrar)
        {
            superposicionGuia.EstablecerVisible(false);
            MostrarPanelGuia();
        }
        var guardados = resultado?.Where(slot => slot.estado == EstadoMontaje.Guardado).ToArray();
        int cantidad = guardados?.Length ?? 0;
        resultadoMontaje.color = cantidad > 0 ? Accion : Alerta;
        if (resultado == null || resultado.Count == 0)
        {
            resultadoMontaje.text = resultado == null ? "Sin guardar: avatar no disponible." :
                "Sin guardar: no hay sensores vinculados al avatar.";
            return;
        }

        var lineas = new List<string>
        {
            cantidad == 0 ? "Montaje sin guardar." : $"Montaje guardado: {cantidad}/{resultado.Count}."
        };
        if (cantidad == 1) lineas.Add(guardados[0].segmento);
        foreach (var grupo in resultado.Where(slot => slot.estado != EstadoMontaje.Guardado).GroupBy(slot => slot.estado))
        {
            string motivo = grupo.Key switch
            {
                EstadoMontaje.SinSenal => "Sin señal reciente",
                EstadoMontaje.SinReposo => "Sin reposo estable",
                EstadoMontaje.Temporal => "Solo ajuste temporal",
                _ => "Orientación no válida"
            };
            lineas.Add($"{motivo}: {grupo.Count()}.");
        }
        resultadoMontaje.text = string.Join("\n", lineas);
    }

    private static (string puerto, Conexion.EstadoPuerto estado, bool recibe) LeerPuerto(Conexion conexion)
    {
        if (conexion == null) return default;
        var estado = conexion.Estado;
        return estado == Conexion.EstadoPuerto.SinSeleccion ? default :
            (conexion.portName, estado, estado == Conexion.EstadoPuerto.Abierto && conexion.HayTramasRecientes);
    }

    private static bool PuertoConError(Conexion.EstadoPuerto estado) =>
        estado == Conexion.EstadoPuerto.Ocupado || estado == Conexion.EstadoPuerto.NoAbierto ||
        estado == Conexion.EstadoPuerto.NoDisponible;

    private static string DescribirPuerto((string puerto, Conexion.EstadoPuerto estado, bool recibe) lectura,
        bool preparacion)
    {
        var (puerto, estado, recibe) = lectura;
        switch (estado)
        {
            case Conexion.EstadoPuerto.Abriendo: return $"Abriendo {puerto}…";
            case Conexion.EstadoPuerto.NoDisponible: return $"{puerto} no disponible.\nConecta el USB y reintenta.";
            case Conexion.EstadoPuerto.Ocupado: return $"{puerto} ocupado.\nLibera el puerto y reintenta.";
            case Conexion.EstadoPuerto.NoAbierto: return $"{puerto} no abierto.\nRevisa USB y libera el puerto.";
            case Conexion.EstadoPuerto.Abierto: return recibe
                ? $"{puerto} abierto · Recibe tramas"
                : $"{puerto} abierto · Esperando tramas válidas";
            default: return preparacion ? "Elige un puerto detectado o escribe su nombre." : "Sin puerto seleccionado.";
        }
    }

    private struct LecturasAsignadas
    {
        private int asignados;
        private int recientes;
        private string faltante;

        internal bool Agregar(Conexion conexion, string nombre, string mac)
        {
            asignados++;
            if (conexion != null && conexion.TryObtenerLecturaReciente(mac, Conexion.SegundosSensorEnLinea, out _))
            {
                recientes++;
                return true;
            }
            faltante = nombre;
            return false;
        }

        internal (int asignados, int recientes, string faltante, bool sugerirRevision) Estado(Conexion.EstadoPuerto puerto) =>
            (asignados, recientes, recientes > 0 && asignados - recientes == 1 ? faltante : null,
                asignados > 0 && recientes == 0 && puerto == Conexion.EstadoPuerto.Abierto);
    }

    private static (string resumen, string ayuda, Color color) ResumirSenal(
        (int asignados, int recientes, string faltante, bool sugerirRevision) estado)
    {
        var (asignados, recientes, faltante, sugerirRevision) = estado;
        if (asignados == 0) return ("Sin sensores asignados", "Asigna los nodos en Preparación.", Alerta);
        if (recientes == 0) return ($"Sin señal · 0/{asignados}",
            sugerirRevision ? "Revisa nodos y MAC asignadas." : "", Alerta);
        if (recientes == asignados) return ($"En línea · {recientes}/{asignados}", "", Accion);
        int faltan = asignados - recientes;
        string ayuda = faltan == 1 ? "Falta: " + faltante : $"Faltan {faltan}; ver lista ↓";
        return ($"Señal parcial · {recientes}/{asignados}", ayuda, Alerta);
    }

    private void Ejes(RectTransform panel, UnityEngine.Events.UnityAction cancelar)
    {
        Pintar(panel.GetComponent<Image>(), Tinta);
        var hoja = Caja(panel, "Ajustes de ejes", 0.5f, 12, 560, 456, Superficie);
        tituloEjesAnterior.gameObject.SetActive(false);
        BotonVentana(hoja, 2, 366, 9, 174);
        Rotulo(hoja, "Título de ejes", "Ajustar ejes", 20, 8, 340, 48, 34, Texto, true);
        Rotulo(hoja, "Ayuda de ejes", "Edita un segmento o aplica un mapa a todos. Los cambios solo se usan al guardar.",
            20, 58, 520, 22, 14, Secundario);
        Linea(hoja, 20, 90, 520, Accion);
        Rotulo(hoja, "Rótulo de ejes globales", "Mapa global", 20, 110, 174, 33, 17, Texto);
        var global = (RectTransform)aplicarEjes.transform.parent;
        Mover(global, hoja, 195, 98, 345, 63);
        if (global.TryGetComponent(out Image fondoGlobal)) fondoGlobal.enabled = false;
        var selectores = new[] { configuracion.dropdownGlobalMapX,
            configuracion.dropdownGlobalMapY, configuracion.dropdownGlobalMapZ };
        string[] nombres = { "EJE X", "EJE Y", "EJE Z" };
        for (int i = 0; i < selectores.Length; i++)
        {
            var etiqueta = global.Find(nombres[i]).GetComponent<TMP_Text>();
            Mover(etiqueta.transform, global, i * 54, 0, 48, 18);
            Tipografia(etiqueta, 12, Secundario, TextAlignmentOptions.Center);
            Mover(selectores[i].transform, global, i * 54, 21, 48, 30);
            Dropdown(selectores[i]);
        }
        Mover(aplicarEjes.transform, global, 169, 21, 176, 30);
        Boton(aplicarEjes, "Aplicar a todos", Tinta, Texto);

        Rotulo(hoja, "Rótulo de mapa individual", "Mapa por segmento", 20, 162, 252, 20, 16, Texto);
        for (int i = 0; i < nombres.Length; i++)
            Rotulo(hoja, "Columna " + nombres[i], nombres[i], 289 + i * 75, 162, 68, 20, 12, Secundario,
                alineacion: TextAlignmentOptions.Center);
        Lista(listaEjes, hoja, 20, 186, 520, 220, 4);
        cancelarEjes = NuevoBoton(hoja, "Cancelar", 244, 416, 102, 34);
        cancelarEjes.onClick.AddListener(cancelar);
        Mover(guardarEjes, hoja, 356, 416, 184, 34);
        Boton(guardarEjes.GetComponent<Button>(), "Guardar ejes y volver", Accion, Tinta);
    }

    internal void EstilizarFila(FilaConfiguracionSensor fila, bool ejes)
    {
        var rect = (RectTransform)fila.transform;
        var layout = fila.GetComponent<LayoutElement>();
        layout.minHeight = layout.preferredHeight = 32;
        if (fila.TryGetComponent(out HorizontalLayoutGroup grupo)) grupo.enabled = false;
        if (fila.TryGetComponent(out Image imagen)) Pintar(imagen, Superficie, true);
        Mover(fila.Extremidad.transform, rect, 8, 2, 252, 29);
        Tipografia(fila.Extremidad, 15, Texto);
        if (!ejes)
        {
            Mover(fila.Extremidad.transform, rect, 8, 2, 173, 29);
            fila.Extremidad.enableAutoSizing = true;
            fila.Extremidad.fontSizeMin = 12;
            fila.Extremidad.fontSizeMax = 15;
            fila.EstadoAsignacion = Rotulo(rect, "Estado de asignación", "", 184, 2, 86, 29, 12, Secundario);
            Mover(fila.inputFieldMac.transform, rect, 277, 2, 216, 29);
            Campo(fila.inputFieldMac, listaPreparacion);
            return;
        }

        var selectores = new[] { fila.dropdownMapX, fila.dropdownMapY, fila.dropdownMapZ };
        for (int i = 0; i < selectores.Length; i++)
        {
            Mover(selectores[i].transform, rect, 269 + i * 75, 2, 68, 29);
            Dropdown(selectores[i], listaEjes);
        }
    }

    internal void EstilizarSensor(Mostrar_dato sensor)
    {
        var rect = (RectTransform)sensor.transform;
        if (sensor.TryGetComponent(out LayoutGroup grupo)) grupo.enabled = false;
        if (sensor.TryGetComponent(out ContentSizeFitter ajuste)) ajuste.enabled = false;
        var layout = sensor.GetComponent<LayoutElement>() ?? sensor.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = layout.preferredHeight = 80;
        if (sensor.TryGetComponent(out Image imagen)) Pintar(imagen, Superficie, true);

        // La tarjeta compacta prioriza #N · Nombre y el estado textual. MAC,
        // cuaterniones y temperatura viven en Detalles del sensor.
        Mover(sensor.tituloTexto.transform, rect, 6, 1, 148, 28);
        Tipografia(sensor.tituloTexto, 14, Texto, TextAlignmentOptions.MidlineLeft, true);
        sensor.tituloTexto.enableAutoSizing = true;
        sensor.tituloTexto.fontSizeMin = 10;
        sensor.tituloTexto.fontSizeMax = 14;
        sensor.tituloTexto.lineSpacing = -3;
        Mover(sensor.datosTexto.transform, rect, 6, 30, 148, 18);
        Tipografia(sensor.datosTexto, 12, Texto);
        sensor.datosTexto.enableAutoSizing = true;
        sensor.datosTexto.fontSizeMin = 10;
        sensor.datosTexto.fontSizeMax = 12;
        sensor.datosTexto.lineSpacing = -2;
        sensor.datosTexto.overflowMode = TextOverflowModes.Overflow;

        if (sensor.botonDetalles == null)
        {
            var boton = NuevoBoton(rect, "Detalles del sensor", 6, 51, 148, 26, Tinta, Texto);
            boton.onClick.AddListener(() => AbrirDetalleSensor(sensor, boton));
            sensor.botonDetalles = boton;
        }
        Mover(sensor.botonDetalles.transform, rect, 6, 51, 148, 26);
        Boton(sensor.botonDetalles, "Detalles del sensor", Tinta, Texto);
        sensor.botonDetalles.GetComponentInChildren<TMP_Text>().fontSize = 12;
        Foco(sensor.botonDetalles, listaCaptura, rect);
    }

    private void Campo(TMP_InputField campo, ScrollRect lista = null)
    {
        Pintar((Image)campo.targetGraphic, Tinta, true);
        campo.shouldActivateOnSelect = false;
        campo.customCaretColor = true;
        campo.caretColor = Accion;
        campo.selectionColor = new Color32(59, 100, 124, 255);
        campo.textViewport.offsetMin = new Vector2(8, 1);
        campo.textViewport.offsetMax = new Vector2(-8, -1);
        Tipografia(campo.textComponent, 15, Texto);
        campo.textComponent.overflowMode = TextOverflowModes.Overflow;
        if (campo.placeholder is TMP_Text ayuda) Tipografia(ayuda, 14, Secundario);
        Foco(campo, lista);
    }

    private void Dropdown(TMP_Dropdown selector, ScrollRect lista = null)
    {
        Pintar((Image)selector.targetGraphic, Tinta, true);
        Tipografia(selector.captionText, 15, Texto, TextAlignmentOptions.Center);
        selector.captionText.rectTransform.offsetMin = new Vector2(2, 0);
        selector.captionText.rectTransform.offsetMax = new Vector2(-16, 0);
        Tipografia(selector.itemText, 15, Texto, TextAlignmentOptions.Center);
        var flecha = selector.transform.Find("Arrow").GetComponent<Image>();
        flecha.raycastTarget = false;
        flecha.enabled = false;
        if (flecha.transform.childCount == 0)
            Rotulo(flecha.rectTransform, "Indicador", "↓", 0, 0, flecha.rectTransform.rect.width,
                flecha.rectTransform.rect.height, 13, Accion, alineacion: TextAlignmentOptions.Center)
                .overflowMode = TextOverflowModes.Overflow;
        Pintar(selector.template.GetComponent<Image>(), Tinta, true);
        foreach (var boton in selector.template.GetComponentsInChildren<Toggle>(true))
        {
            Pintar((Image)boton.targetGraphic, Color.white, true);
            ((Image)boton.graphic).color = Accion;
            Estados(boton);
            var colores = boton.colors;
            colores.normalColor = Superficie;
            colores.highlightedColor = new Color32(39, 64, 86, 255);
            colores.selectedColor = new Color32(53, 85, 111, 255);
            colores.pressedColor = Tinta;
            boton.colors = colores;
            FocoCapturaMoCap.Instalar(boton);
        }
        Foco(selector, lista);
    }

    private Button NuevoBoton(RectTransform padre, string nombre, float x, float y, float ancho, float alto,
        Color? fondo = null, Color? texto = null)
    {
        var boton = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
        boton.targetGraphic = boton.GetComponent<Image>();
        Mover(boton.transform, padre, x, y, ancho, alto);
        Rotulo((RectTransform)boton.transform, "Etiqueta", nombre, 0, 0, ancho, alto, 14, Texto);
        Boton(boton, nombre, fondo ?? Superficie, texto ?? (fondo.HasValue ? Tinta : Texto));
        return boton;
    }

    private void BotonVentana(RectTransform padre, int panel, float x, float y, float ancho)
    {
        var boton = NuevoBoton(padre, "Modo de pantalla", x, y, ancho, 26);
        var etiqueta = boton.GetComponentInChildren<TMP_Text>(true);
        etiqueta.fontSize = 12;
        etiqueta.text = ControladorModoVentana.EtiquetaModo;
        botonesVentana[panel] = boton;
        boton.onClick.AddListener(ControladorModoVentana.Alternar);
    }

    private Button NuevoBotonVista(RectTransform padre, string nombre, int tecla, float x, float y)
    {
        var boton = NuevoBoton(padre, nombre, x, y, 68, 26);
        var etiqueta = boton.GetComponentInChildren<TMP_Text>(true);
        etiqueta.text = $"<color=#65D8F1>{tecla}</color> {nombre}";
        etiqueta.fontSize = 12;
        vistasAvatar.Add(boton);
        return boton;
    }

    private void Boton(Button boton, string nombre, Color fondo, Color texto)
    {
        Pintar(boton.image, fondo, true);
        var rotulo = boton.GetComponentInChildren<TMP_Text>(true);
        rotulo.text = nombre;
        Tipografia(rotulo, 14, texto, TextAlignmentOptions.Center);
        rotulo.rectTransform.anchorMin = Vector2.zero;
        rotulo.rectTransform.anchorMax = Vector2.one;
        rotulo.rectTransform.offsetMin = new Vector2(2, 0);
        rotulo.rectTransform.offsetMax = new Vector2(-2, 0);
        Foco(boton);
    }

    private static void Foco(Selectable control, ScrollRect lista = null, RectTransform elemento = null)
    {
        Estados(control);
        FocoCapturaMoCap.Instalar(control, lista, elemento);
    }

    private static void Estados(Selectable control)
    {
        control.transition = Selectable.Transition.ColorTint;
        var colores = ColorBlock.defaultColorBlock;
        colores.highlightedColor = new Color32(223, 235, 242, 255);
        colores.pressedColor = new Color32(185, 205, 219, 255);
        colores.selectedColor = Color.white;
        colores.disabledColor = new Color32(185, 205, 219, 255);
        control.colors = colores;
        control.navigation = new Navigation { mode = Navigation.Mode.Automatic };
    }

    private static void Lista(ScrollRect lista, RectTransform padre, float x, float y, float ancho, float alto, float espacio)
    {
        Mover(lista.transform, padre, x, y, ancho, alto);
        Pintar(lista.GetComponent<Image>(), Tinta, true);
        lista.horizontal = false;
        if (lista.horizontalScrollbar != null) lista.horizontalScrollbar.gameObject.SetActive(false);
        lista.horizontalScrollbar = null;
        lista.movementType = ScrollRect.MovementType.Clamped;
        lista.scrollSensitivity = 37;
        var barra = lista.verticalScrollbar;
        var rectBarra = (RectTransform)barra.transform;
        rectBarra.anchorMin = new Vector2(1, 0);
        rectBarra.anchorMax = Vector2.one;
        rectBarra.offsetMin = new Vector2(-9, 3);
        rectBarra.offsetMax = new Vector2(-3, -3);
        Pintar(barra.GetComponent<Image>(), Superficie, true);
        Pintar((Image)barra.targetGraphic, Secundario, true);
        Foco(barra);
        lista.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        lista.viewport.anchorMin = Vector2.zero;
        lista.viewport.anchorMax = Vector2.one;
        lista.viewport.offsetMin = new Vector2(4, 4);
        lista.viewport.offsetMax = new Vector2(-13, -4);
        if (lista.viewport.TryGetComponent(out Image fondoViewport)) fondoViewport.color = Color.white;

        var contenido = lista.content;
        contenido.anchorMin = new Vector2(0, 1);
        contenido.anchorMax = Vector2.one;
        contenido.pivot = new Vector2(0.5f, 1);
        contenido.anchoredPosition = Vector2.zero;
        contenido.sizeDelta = Vector2.zero;
        var layout = contenido.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 2, 2);
        layout.spacing = espacio;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        contenido.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private TMP_Text Rotulo(RectTransform padre, string nombre, string texto, float x, float y,
        float ancho, float alto, float tamano, Color color, bool titulo = false,
        TextAlignmentOptions alineacion = TextAlignmentOptions.MidlineLeft)
    {
        var rotulo = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        Mover(rotulo.transform, padre, x, y, ancho, alto);
        Tipografia(rotulo, tamano, color, alineacion, titulo);
        rotulo.text = texto;
        if (titulo)
        {
            rotulo.enableAutoSizing = true;
            rotulo.fontSizeMin = 17;
            rotulo.fontSizeMax = tamano;
        }
        return rotulo;
    }

    private void Tipografia(TMP_Text rotulo, float tamano, Color color,
        TextAlignmentOptions alineacion = TextAlignmentOptions.MidlineLeft, bool titulo = false)
    {
        rotulo.font = titulo ? encabezados : lectura;
        rotulo.fontSize = tamano;
        rotulo.enableAutoSizing = false;
        rotulo.fontStyle = FontStyles.Normal;
        rotulo.alignment = alineacion;
        rotulo.color = color;
        rotulo.margin = Vector4.zero;
        rotulo.textWrappingMode = TextWrappingModes.Normal;
        rotulo.overflowMode = TextOverflowModes.Ellipsis;
        rotulo.raycastTarget = false;
    }

    private static RectTransform Caja(RectTransform padre, string nombre, float anclaX,
        float y, float ancho, float alto, Color color, float x = 0)
    {
        var imagen = new GameObject(nombre, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var rect = imagen.rectTransform;
        rect.SetParent(padre, false);
        rect.anchorMin = rect.anchorMax = new Vector2(anclaX, 1);
        rect.pivot = new Vector2(anclaX, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, alto);
        Pintar(imagen, color);
        return rect;
    }

    private static void Linea(RectTransform padre, float x, float y, float ancho, Color color) =>
        Caja(padre, "Divisor", 0, y, ancho, 1, color, x);

    private static void Pintar(Image imagen, Color color, bool raycast = false)
    {
        imagen.sprite = null;
        imagen.type = Image.Type.Simple;
        imagen.color = color;
        imagen.raycastTarget = raycast;
    }

    private static void Mover(Transform objeto, RectTransform padre, float x, float y, float ancho, float alto)
    {
        var rect = (RectTransform)objeto;
        if (rect.parent != padre) rect.SetParent(padre, false);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(ancho, alto);
    }
}
