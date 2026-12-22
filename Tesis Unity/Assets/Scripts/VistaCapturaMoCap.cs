using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static CompositorMoCap;
using EstadoAsignacion = GestorConfiguracionInicial.EstadoAsignacion;
using EstadoMontaje = ControladorHuesosMoCap.EstadoMontaje;

// Presentación local de EscenaCapturaMoCap. Los controles reutilizados conservan sus callbacks.
public sealed class VistaCapturaMoCap : MonoBehaviour
{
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
    private readonly HashSet<HumanBodyBones> huesosRecientesEnPreparacion = new HashSet<HumanBodyBones>();
    private readonly List<(string nombre, string macSinNormalizar, string mac)> asignacionesCaptura =
        new List<(string nombre, string macSinNormalizar, string mac)>();
    private (string puerto, Conexion.EstadoPuerto estado, bool recibe)? puertoMostrado;
    private (int asignados, int recientes, string faltante, bool sugerirRevision)? senalMostrada;
    private string[] listaPuertos;
    private float siguienteListaPuertos;
    private Mostrar_dato sensorDetallado;
    private Button origenDetalle;

    private SuperposicionAngulosArticulares superposicionGuia;
    private FaseGuiaAngular[] fasesGuia;
    private int indiceFase;
    private int primeraFilaGuia;
    private IReadOnlyList<RangoGuiaAngular> rangosGuia;
    private RangoGuiaAngular[] rangosFase = Array.Empty<RangoGuiaAngular>();
    private readonly (SuperposicionAngulosArticulares.CoberturaGuia cobertura, int valor)?[] lecturasMostradas =
        new (SuperposicionAngulosArticulares.CoberturaGuia, int)?[CapturaUI.ObjetivosPorPagina];

    private CapturaUI ui;
    private CapturaUI Ui => ui ??= new CapturaUI(encabezados, lectura);

    internal Button Comparar => Ui.Comparar;
    internal Selectable FocoPreparacion => configuracion.inputPuertoCOM;
    internal Selectable FocoCaptura => Ui.grabar;
    internal Selectable FocoEjes => configuracion.dropdownGlobalMapX;
    internal Button VolverAEjes(bool desdeCaptura) => desdeCaptura ? ejesCaptura : Ui.prepararEjes;

    internal void Construir(Controlador_paneles paneles, GestorConfiguracionInicial gestor,
        GrabadorDatosCSV registro, Button reiniciar)
    {
        configuracion = gestor;
        grabador = registro;
        bool montajeFijo = configuracion.CatalogoMontajeFijo != null;
        string ejercicio = gestor.PerfilAplicado?.Nombre ?? "Configuración manual";
        string condicion = registro.SinCargaExterna ? "Sin carga externa" :
            gestor.PerfilAplicado != null && gestor.PerfilAplicado.AdmiteSinCargaExterna ? "Con carga externa" : "";
        Ui.Preparacion((RectTransform)paneles.panelBienvenida.transform, ejercicio, condicion,
            configuracion.inputPuertoCOM, configuracion.dropdownGlobalMapX, listaPreparacion, inicio, iniciar);
        configuracion.textoEstado = Ui.estadoPreparacion;
        Ui.puertos.onValueChanged.AddListener(indice =>
        {
            if (indice == 0) return;
            configuracion.inputPuertoCOM.text = listaPuertos[indice - 1];
            Ui.puertos.SetValueWithoutNotify(0);
        });
        Ui.reintentarPreparacion.onClick.AddListener(configuracion.ReintentarEnPreparacion);
        Ui.verSinSenal.onClick.AddListener(() =>
        {
            var fila = LeerPreparacion().primeraPendiente;
            if (fila != null) EnfocarAsignacion(fila);
        });
        Ui.prepararEjes.onClick.AddListener(paneles.TogglePanelCambioEjes);

        var captura = (RectTransform)paneles.panelCapturaDatos.transform;
        Ui.Captura(captura, ejercicio, condicion, reiniciar, listaCaptura, sensibilidad, valorSensibilidad,
            ejesCaptura, grabador.textoBotonGrabacion);
        if (montajeFijo)
        {
            Ui.calibrar.GetComponentInChildren<TMP_Text>().text = "Centrar en T (C)";
            Ui.ayudaMontaje.text = "Para centrar: brazos en cruz (T) y sin moverte.";
        }
        Ui.vistasAvatar.frente.onClick.AddListener(camara.VistaFrente);
        Ui.vistasAvatar.atras.onClick.AddListener(camara.VistaAtras);
        Ui.vistasAvatar.izquierda.onClick.AddListener(camara.VistaIzquierda);
        Ui.vistasAvatar.derecha.onClick.AddListener(camara.VistaDerecha);
        Ui.calibrar.onClick.AddListener(paneles.SolicitarCalibracion);
        Ui.reintentarCaptura.onClick.AddListener(() =>
        {
            var conexion = grabador.sistemaConexion;
            if (Ui.reintentarCaptura.interactable && !grabador.estaGrabando && conexion != null)
                conexion.ReintentarPuerto(conexion.portName);
        });
        Ui.descartarCsv.onClick.AddListener(() =>
        {
            grabador.DescartarCsvPendiente();
            Ui.grabar.Select();
        });
        Ui.cerrarDetalle.onClick.AddListener(() => CerrarDetalleSensor());
        ConstruirGuiaAngular(captura);

        Ui.Ejes((RectTransform)paneles.panelDeCambioEjes.transform, tituloEjesAnterior, aplicarEjes, guardarEjes,
            listaEjes, configuracion.dropdownGlobalMapX, configuracion.dropdownGlobalMapY, configuracion.dropdownGlobalMapZ);
        if (montajeFijo)
            Ui.ayudaEjes.text = "Solo cambia la telemetría. El avatar usa el mapa fijo del segmento.";
        Ui.cancelarEjes.onClick.AddListener(paneles.CerrarPanelCambioEjes);
    }

    private void Update()
    {
        if (sensorDetallado != null && EscapePulsado()) CerrarDetalleSensor();
    }

    private void LateUpdate()
    {
        if (ui == null) return;
        MostrarPanelGuia();
        if (configuracion != null && FocoCapturaMoCap.TabPulsado(out bool retroceder))
            FocoCapturaMoCap.RecorrerTab(retroceder, OrdenTab());
    }

    private IEnumerable<Selectable> OrdenTab()
    {
        if (listaPreparacion.isActiveAndEnabled)
        {
            yield return Ui.puertos;
            yield return configuracion.inputPuertoCOM;
            yield return Ui.reintentarPreparacion;
            yield return Ui.verSinSenal;
            foreach (var fila in listaPreparacion.content.GetComponentsInChildren<FilaConfiguracionSensor>())
                yield return fila.inputFieldMac;
            yield return inicio;
            yield return Ui.prepararEjes;
            yield return iniciar;
            yield return Ui.pantallaPreparacion;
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
            yield return Ui.cancelarEjes;
            yield return guardarEjes.GetComponent<Button>();
            yield return Ui.pantallaEjes;
        }
        else if (listaCaptura.isActiveAndEnabled)
        {
            yield return Ui.vistasAvatar.frente;
            yield return Ui.vistasAvatar.atras;
            yield return Ui.vistasAvatar.izquierda;
            yield return Ui.vistasAvatar.derecha;
            yield return sensibilidad;
            yield return Ui.pantallaCaptura;
            yield return Ui.calibrar;
            yield return Ui.alternarGuia;
            yield return Ui.elegirFase;
            yield return Ui.paginaGuia;
            yield return Ui.reintentarCaptura;
            foreach (var sensor in listaCaptura.content.GetComponentsInChildren<Mostrar_dato>())
                yield return sensor.botonDetalles;
            yield return Ui.cerrarDetalle;
            yield return Ui.grabar;
            yield return Comparar;
            yield return Ui.descartarCsv;
            yield return ejesCaptura;
            yield return Ui.reiniciarCaptura;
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

    private void OnRectTransformDimensionsChange() => ui?.AjustarAnchoCaptura();

    internal void MostrarPreparacion()
    {
        if (!Ui.puertos.IsExpanded && Time.unscaledTime >= siguienteListaPuertos)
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
        Ui.resumenPreparacion.text = $"{recientes} de {total} en línea";
        Ui.resumenPreparacion.color = total > 0 && faltan == 0 ? Accion : Secundario;
        Ui.etiquetaIniciar.text = conPerfil && !requiereCorreccion && recientes > 0 && faltan > 0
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
        Ui.ayudaPreparacion.text = ayuda;
        Ui.ayudaPreparacion.color = requiereCorreccion || primeraPendiente != null ? Alerta : Secundario;
        // Desactivar un Selectable enfocado borra la selección en uGUI.
        bool hayDestino = primeraPendiente != null;
        Ui.verSinSenal.interactable = hayDestino || EventSystem.current?.currentSelectedGameObject == Ui.verSinSenal.gameObject;
        Ui.etiquetaVerSinSenal.color = hayDestino ? Accion : Secundario;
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
        if (listaPuertos != null && listaPuertos.SequenceEqual(ordenados) && Ui.puertos.options[0].text == rotulo) return;
        listaPuertos = ordenados;
        Ui.puertos.ClearOptions();
        Ui.puertos.AddOptions(new[] { rotulo }.Concat(listaPuertos).ToList());
        Ui.puertos.SetValueWithoutNotify(0);
        Ui.puertos.RefreshShownValue();
        Ui.puertos.interactable = listaPuertos.Length > 0;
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

        Ui.GuiaAngular();
        Ui.alternarGuia.onClick.AddListener(superposicionGuia.Alternar);
        Ui.elegirFase.onClick.AddListener(() =>
        {
            indiceFase = (indiceFase + 1) % fasesGuia.Length;
            var fase = fasesGuia[indiceFase];
            superposicionGuia.ElegirFase(fase);
            Ui.elegirFase.GetComponentInChildren<TMP_Text>().text = indiceFase == 0 ? "Elegir fase" : $"Fase: {fase}  ›";
            rangosFase = rangosGuia.Where(rango => rango.fase == fase).ToArray();
            primeraFilaGuia = 0;
            MostrarObjetivosGuia();
        });
        Ui.paginaGuia.onClick.AddListener(() =>
        {
            primeraFilaGuia += Ui.resumenObjetivos.Length;
            if (primeraFilaGuia >= rangosFase.Length) primeraFilaGuia = 0;
            MostrarObjetivosGuia();
        });
        MostrarObjetivosGuia();
    }

    private void MostrarPanelGuia()
    {
        if (Ui.panelGuia == null || Ui.panelGuia.gameObject.activeSelf == superposicionGuia.mostrar) return;
        bool mostrar = superposicionGuia.mostrar;
        var foco = EventSystem.current?.currentSelectedGameObject;
        var panelQueSeOculta = mostrar ? Ui.panelMontaje : Ui.panelGuia;
        bool restaurarFoco = foco != null && foco.transform.IsChildOf(panelQueSeOculta);
        Ui.panelMontaje.gameObject.SetActive(!mostrar);
        Ui.panelGuia.gameObject.SetActive(mostrar);
        Ui.alternarGuia.GetComponentInChildren<TMP_Text>().text = mostrar ? "Ocultar ángulos (F9)" : "Mostrar ángulos (F9)";
        if (restaurarFoco) Ui.alternarGuia.Select();
    }

    private void MostrarObjetivosGuia()
    {
        for (int i = 0; i < Ui.resumenObjetivos.Length; i++)
        {
            int indice = primeraFilaGuia + i;
            var rango = indice < rangosFase.Length ? rangosFase[indice] : null;
            lecturasMostradas[i] = null;
            Ui.lecturaObjetivos[i].text = "";
            string nombre = rango == null ? "" : ContratoSesion.ColumnasAngulos[(int)rango.articulacion]
                .Replace("_", " ").Replace("(deg)", "");
            Ui.resumenObjetivos[i].text = rango != null ? nombre + " · Rango" :
                indiceFase == 0 && i == 0 ? "Sin fase elegida" : "";
            Ui.rangoObjetivos[i].text = rango != null ? rango.FormatearIntervalo() : "";
        }
        Ui.paginaGuia.gameObject.SetActive(rangosFase.Length > Ui.resumenObjetivos.Length);
        if (Ui.paginaGuia.gameObject.activeSelf)
        {
            int porPagina = Ui.resumenObjetivos.Length;
            int paginas = (rangosFase.Length + porPagina - 1) / porPagina;
            Ui.paginaGuia.GetComponentInChildren<TMP_Text>().text = $"Más objetivos {primeraFilaGuia / porPagina + 1}/{paginas}";
        }
    }

    private void ActualizarLecturasGuia()
    {
        for (int i = 0; i < Ui.lecturaObjetivos.Length && primeraFilaGuia + i < rangosFase.Length; i++)
        {
            var (cobertura, valor) = superposicionGuia.LecturaGuia(rangosFase[primeraFilaGuia + i].articulacion);
            var lectura = (cobertura, cobertura == SuperposicionAngulosArticulares.CoberturaGuia.Completa ? valor : 0);
            if (lecturasMostradas[i] == lectura) continue;
            lecturasMostradas[i] = lectura;
            Ui.lecturaObjetivos[i].text = cobertura switch
            {
                SuperposicionAngulosArticulares.CoberturaGuia.Completa => $"Lectura: {valor}°",
                SuperposicionAngulosArticulares.CoberturaGuia.Parcial => "Cobertura parcial",
                SuperposicionAngulosArticulares.CoberturaGuia.SinGeometria => "Lectura no disponible",
                _ => "Sin señal"
            };
        }
    }

    private void AbrirDetalleSensor(Mostrar_dato sensor, Button origen)
    {
        if (sensor == null || Ui.hojaDetalle == null) return;
        sensorDetallado = sensor;
        origenDetalle = origen;
        Ui.hojaDetalle.gameObject.SetActive(true);
        Ui.navegacionLista.interactable = false;
        Ui.navegacionReintento.interactable = false;
        sensor.ActualizarLectura();
        Ui.cerrarDetalle.Select();
    }

    internal bool MuestraDetalleDe(Mostrar_dato sensor) => sensor == sensorDetallado;

    internal void ActualizarDetalleSensor(Mostrar_dato.LecturaDetalle detalle)
    {
        Ui.detalleNombre.text = detalle.titulo ?? "";
        Ui.detalleEstado.text = "Estado: " + (detalle.estado ?? EstadoSegmentoMoCap.FueraDeLinea);
        Ui.detalleEstado.color = detalle.estado == EstadoSegmentoMoCap.EnLinea ? Accion : Alerta;
        Ui.detalleMac.text = "MAC " + (detalle.mac ?? "");
        Ui.detalleCuaterniones.text = detalle.cuaterniones ?? "";
        Ui.detalleTemperatura.text = detalle.temperatura ?? "";
    }

    internal void CerrarDetalleSensor(bool restaurarFoco = true)
    {
        if (Ui.hojaDetalle == null) return;
        var origen = origenDetalle;
        bool estabaAbierto = sensorDetallado != null || Ui.hojaDetalle.gameObject.activeSelf;
        sensorDetallado = null;
        origenDetalle = null;
        if (Ui.hojaDetalle.gameObject.activeSelf) Ui.hojaDetalle.gameObject.SetActive(false);
        Ui.navegacionLista.interactable = true;
        Ui.navegacionReintento.interactable = true;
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
        Ui.grabar.interactable = grabando || !ocupada;
        if (reintentar != Ui.descartarCsv.gameObject.activeSelf)
        {
            var foco = EventSystem.current?.currentSelectedGameObject;
            if ((reintentar && foco == null) || (!reintentar && foco == Ui.descartarCsv.gameObject))
                Ui.grabar.Select();
            Ui.descartarCsv.gameObject.SetActive(reintentar);
        }
        Ui.grabar.image.color = grabando ? Alerta : mostrarComparar ? Tinta : Accion;
        grabador.textoBotonGrabacion.color = mostrarComparar ? Texto : Tinta;
        ejesCaptura.interactable = !ocupada;
        Ui.calibrar.interactable = !ocupada;
        bool listaParaGrabar = grabador.EstadoGrabacion == GrabadorDatosCSV.ListaParaGrabar;
        Ui.tituloToma.text = ocupada || listaParaGrabar ? "Estado de la toma" : "Última toma o intento";
        Ui.estadoSesion.text = listaParaGrabar && !ocupada ? "Aún no hay una toma." : estado;
        Ui.estadoSesion.color = grabando || reintentar || (!ocupada && !guardada && !listaParaGrabar)
            ? Alerta : guardada ? Texto : Secundario;

        var conexion = grabador.sistemaConexion;
        var puerto = LeerPuerto(conexion);
        if (puertoMostrado != puerto)
        {
            puertoMostrado = puerto;
            Ui.estadoPuertoCaptura.text = DescribirPuerto(puerto, false);
            Ui.estadoPuertoCaptura.color = PuertoConError(puerto.estado) ? Alerta : Secundario;
        }
        Ui.reintentarCaptura.interactable = !ocupada && puerto.estado != Conexion.EstadoPuerto.SinSeleccion;
        var estadoSenal = LeerSenalCaptura(conexion).Estado(puerto.estado);
        if (senalMostrada == estadoSenal) return;

        senalMostrada = estadoSenal;
        var (resumen, detalle, color) = ResumirSenal(estadoSenal);
        Ui.senal.text = resumen;
        Ui.senal.color = color;
        Ui.ayudaSenal.text = detalle;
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
        bool fijo = configuracion.CatalogoMontajeFijo != null;
        var exito = fijo ? EstadoMontaje.Centrado : EstadoMontaje.Guardado;
        var ajustados = resultado?.Where(slot => slot.estado == exito).ToArray();
        int cantidad = ajustados?.Length ?? 0;
        Ui.resultadoMontaje.color = cantidad > 0 ? Accion : Alerta;
        if (resultado == null || resultado.Count == 0)
        {
            Ui.resultadoMontaje.text = resultado == null ? "Avatar no disponible." :
                "No hay sensores vinculados al avatar.";
            return;
        }

        var lineas = new List<string>
        {
            fijo
                ? cantidad == 0 ? "Sin centrar." : $"Centrado en esta sesión: {cantidad}/{resultado.Count}."
                : cantidad == 0 ? "Montaje sin guardar." : $"Montaje guardado: {cantidad}/{resultado.Count}."
        };
        if (cantidad == 1) lineas.Add(ajustados[0].segmento);
        foreach (var grupo in resultado.Where(slot => slot.estado != exito).GroupBy(slot => slot.estado))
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
        Ui.resultadoMontaje.text = string.Join("\n", lineas);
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


    internal void EstilizarFila(FilaConfiguracionSensor fila, bool ejes) =>
        Ui.EstilizarFila(fila, ejes, ejes ? listaEjes : listaPreparacion);

    internal void EstilizarSensor(Mostrar_dato sensor) =>
        Ui.EstilizarSensor(sensor, listaCaptura, AbrirDetalleSensor);
}
