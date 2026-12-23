using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static partial class CompositorMoCap
{
    // Conserva los controles compuestos; VistaCapturaMoCap enlaza acciones y presenta los estados.
    internal sealed class CapturaUI
    {
        internal const int ObjetivosPorPagina = 2;

        internal TMP_Text resumenPreparacion, ayudaPreparacion, etiquetaIniciar, estadoPreparacion, etiquetaVerSinSenal;
        internal TMP_Text senal, estadoPuertoCaptura, ayudaSenal, tituloToma, resultadoMontaje, estadoSesion;
        internal TMP_Text ayudaMontaje, ayudaEjes;
        internal Button verSinSenal, reintentarCaptura, grabar, descartarCsv, calibrar, prepararEjes;
        internal Button reintentarPreparacion, reiniciarCaptura, cancelarEjes, Comparar;
        internal TMP_Dropdown puertos;
        internal Button pantallaPreparacion, pantallaCaptura, pantallaEjes;
        internal (Button frente, Button atras, Button izquierda, Button derecha) vistasAvatar;
        internal RectTransform hojaDetalle, panelMontaje, panelGuia;
        internal TMP_Text detalleNombre, detalleEstado, detalleMac, detalleCuaterniones, detalleTemperatura;
        internal Button cerrarDetalle, alternarGuia, elegirFase, paginaGuia;
        internal CanvasGroup navegacionLista, navegacionReintento;
        internal readonly TMP_Text[] resumenObjetivos = new TMP_Text[ObjetivosPorPagina];
        internal readonly TMP_Text[] rangoObjetivos = new TMP_Text[ObjetivosPorPagina];
        internal readonly TMP_Text[] lecturaObjetivos = new TMP_Text[ObjetivosPorPagina];

        private readonly TMP_FontAsset encabezados;
        private readonly TMP_FontAsset lectura;
        private RectTransform controlesCaptura;
        private static readonly Color TinteInactivoCaptura = new Color32(185, 205, 219, 255);

        internal CapturaUI(TMP_FontAsset encabezados, TMP_FontAsset lectura)
        {
            this.encabezados = encabezados;
            this.lectura = lectura;
        }

        internal void Preparacion(RectTransform panel, string ejercicio, string condicion, TMP_InputField puerto,
            TMP_Dropdown plantillaPuertos, ScrollRect listaPreparacion, Button inicio, Button iniciar)
        {
            Pintar(panel.GetComponent<Image>(), Tinta);
            var hoja = Caja(panel, "Preparación", 0.5f, 12, 560, 456, Superficie);
            Rotulo(hoja, "Paso Preparación", "Preparar captura", 20, 10, 440, 20, 14, Accion);
            pantallaPreparacion = BotonVentana(hoja, 366, 9, 174);
            Rotulo(hoja, "Ejercicio de preparación", ejercicio, 20, 31, 520, 39, 34, Texto, true);
            Rotulo(hoja, "Condición de preparación", condicion, 20, 70, 520, 19, 14, Secundario);
            Linea(hoja, 20, 93, 520, Accion);

            Rotulo(hoja, "Rótulo de puerto", "Receptor USB", 20, 101, 136, 32, 19, Texto, true);
            Mover(puerto.transform, hoja, 297, 101, 104, 32);
            Campo(puerto);
            puertos = Object.Instantiate(plantillaPuertos, hoja);
            puertos.name = "Puertos detectados";
            puertos.onValueChanged = new TMP_Dropdown.DropdownEvent();
            Mover(puertos.transform, hoja, 166, 101, 121, 32);
            Dropdown(puertos);
            puertos.captionText.fontSize = 12;
            reintentarPreparacion = NuevoBoton(hoja, "Reintentar puerto", 411, 101, 129, 32, Tinta, Texto);
            estadoPreparacion = Rotulo(hoja, "Estado de preparación", "", 20, 133, 520, 37, 14, Texto,
                alineacion: TextAlignmentOptions.TopLeft);
            Rotulo(hoja, "Ayuda de puerto", "En Windows, busca CP210x (COM…) en Administrador de dispositivos → Puertos.",
                20, 170, 520, 17, 13, Secundario);
            Linea(hoja, 20, 192, 520, Secundario);

            Rotulo(hoja, "Segmentos de preparación", "Sensores asignados", 20, 195, 156, 25, 19, Texto, true);
            resumenPreparacion = Rotulo(hoja, "Señal en preparación", "", 183, 196, 172, 24, 15, Texto);
            ayudaPreparacion = Rotulo(hoja, "Ayuda de señal en preparación", "", 20, 221, 520, 21, 14, Secundario);
            verSinSenal = NuevoBoton(hoja, "Ver sensores sin señal", 367, 196, 173, 26, Tinta);
            etiquetaVerSinSenal = verSinSenal.GetComponentInChildren<TMP_Text>();
            Rotulo(hoja, "Ayuda de sensor", "Introduce el número (#) de la etiqueta del nodo o su MAC.",
                20, 242, 520, 18, 13, Secundario);
            Lista(listaPreparacion, hoja, 20, 264, 520, 142);

            Mover(inicio.transform, hoja, 20, 418, 102, 30);
            Boton(inicio, "Inicio", Tinta, Texto);
            prepararEjes = NuevoBoton(hoja, "Ajustar ejes", 132, 418, 130, 30);
            Mover(iniciar.transform, hoja, 356, 416, 184, 34);
            Boton(iniciar, "Guardar e iniciar", Accion, Tinta);
            etiquetaIniciar = iniciar.GetComponentInChildren<TMP_Text>(true);
        }

        internal void Captura(RectTransform panel, string ejercicio, string condicion, Button reiniciar,
            ScrollRect listaCaptura, Slider sensibilidad, TMP_Text valorSensibilidad, Button ejesCaptura,
            TMP_Text textoBotonGrabacion, bool montajeFijo)
        {
            panel.GetComponent<Image>().enabled = false;

            controlesCaptura = (RectTransform)new GameObject("Controles de captura", typeof(RectTransform)).transform;
            controlesCaptura.SetParent(panel, false);
            controlesCaptura.anchorMin = new Vector2(0.5f, 0);
            controlesCaptura.anchorMax = new Vector2(0.5f, 1);
            controlesCaptura.sizeDelta = Vector2.zero;
            AjustarAnchoCaptura();

            var vistas = Caja(controlesCaptura, "Vistas del avatar", 0, 12, 156, 180, Tinta, 12);
            Rotulo(vistas, "Rótulo de vista", "Vista del avatar", 8, 7, 140, 22, 17, Texto, true);
            vistasAvatar = (NuevoBotonVista(vistas, "Frente", 1, 8, 34),
                NuevoBotonVista(vistas, "Atrás", 2, 80, 34),
                NuevoBotonVista(vistas, "Izquierda", 3, 8, 65),
                NuevoBotonVista(vistas, "Derecha", 4, 80, 65));
            Mover(valorSensibilidad.transform, vistas, 8, 96, 140, 22);
            Tipografia(valorSensibilidad, 13, Secundario);
            valorSensibilidad.enableAutoSizing = true;
            valorSensibilidad.fontSizeMin = 9;
            valorSensibilidad.fontSizeMax = 13;
            Mover(sensibilidad.transform, vistas, 8, 118, 140, 22);
            sensibilidad.fillRect.GetComponent<Image>().color = Accion;
            sensibilidad.targetGraphic.color = Texto;
            Foco(sensibilidad);
            pantallaCaptura = BotonVentana(vistas, 8, 146, 140);

            var montaje = Caja(controlesCaptura, "Montaje de sensores", 0, 200, 156, 196, Superficie, 12);
            panelMontaje = montaje;
            calibrar = NuevoBoton(montaje, montajeFijo ? "Centrar postura (C)" : "Calibrar montaje (C)",
                8, 8, 140, 28, Tinta, Texto);
            string instrucciones = montajeFijo ? "De pie, brazos abajo.\nPalmas hacia los muslos.\nMantente inmóvil."
                : "Comprueba la señal.\nBrazos en cruz (T-pose).\nMantente inmóvil.";
            ayudaMontaje = Rotulo(montaje, "Ayuda de montaje", instrucciones,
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
            senal = Rotulo(sesion, "Estado de señal", "", 12, 169, 176, 19, 14, Texto);
            ayudaSenal = Rotulo(sesion, "Ayuda de señal", "", 12, 188, 176, 18, 12, Secundario);
            Lista(listaCaptura, sesion, 12, 207, 176, 86);
            navegacionLista = listaCaptura.gameObject.AddComponent<CanvasGroup>();
            navegacionReintento = reintentarCaptura.gameObject.AddComponent<CanvasGroup>();

            Linea(sesion, 12, 295, 176, Secundario);
            tituloToma = Rotulo(sesion, "Título de toma", "Estado de la toma", 12, 296, 176, 21, 18, Texto, true);
            estadoSesion = Rotulo(sesion, "Estado de guardado", "", 12, 317, 176, 60, 14, Secundario,
                alineacion: TextAlignmentOptions.TopLeft);
            estadoSesion.enableAutoSizing = true;
            estadoSesion.fontSizeMin = 11;
            estadoSesion.fontSizeMax = 14;
            grabar = textoBotonGrabacion.GetComponentInParent<Button>(true);
            Mover(grabar.transform, sesion, 12, 378, 176, 25);
            Boton(grabar, "Grabar", Accion, Tinta);
            textoBotonGrabacion.fontStyle = FontStyles.Bold;
            Comparar = NuevoBoton(sesion, "Comparar esta sesión", 12, 404, 176, 23, Accion);
            Comparar.gameObject.SetActive(false);
            descartarCsv = NuevoBoton(sesion, "Descartar CSV", 12, 404, 176, 23, Tinta, Texto);
            descartarCsv.gameObject.SetActive(false);
            Mover(ejesCaptura.transform, sesion, 12, 429, 84, 24);
            Boton(ejesCaptura, "Ajustar ejes", Tinta, Texto);
            Mover(reiniciar.transform, sesion, 104, 429, 84, 24);
            Boton(reiniciar, "Reiniciar", Tinta, Texto);
            reiniciarCaptura = reiniciar;

            DetalleSensor(sesion);
        }

        internal void GuiaAngular()
        {
            alternarGuia = NuevoBoton(controlesCaptura, "Ángulos (F9)", 12, 435, 156, 27, Superficie, Texto);
            alternarGuia.GetComponentInChildren<TMP_Text>().text = "Mostrar ángulos (F9)";
            panelGuia = Caja(controlesCaptura, "Guía angular", 0, 200, 156, 227, Superficie, 12);
            panelGuia.GetComponent<Image>().raycastTarget = true;
            Rotulo(panelGuia, "Título de guía", "Guía configurable", 8, 4, 140, 23, 16, Texto);
            Rotulo(panelGuia, "Alcance de guía", "No evalúa la técnica\nni la seguridad.", 8, 28, 140, 32, 12, Secundario);
            elegirFase = NuevoBoton(panelGuia, "Elegir fase", 8, 63, 140, 25, Tinta, Texto);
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
            panelGuia.gameObject.SetActive(false);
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
            hojaDetalle.gameObject.SetActive(false);
        }

        internal void Ejes(RectTransform panel, TMP_Text titulo, Button aplicarEjes, RectTransform guardarEjes,
            ScrollRect listaEjes, TMP_Dropdown x, TMP_Dropdown y, TMP_Dropdown z)
        {
            Pintar(panel.GetComponent<Image>(), Tinta);
            var hoja = Caja(panel, "Ajustes de ejes", 0.5f, 12, 560, 456, Superficie);
            pantallaEjes = BotonVentana(hoja, 366, 9, 174);
            Mover(titulo.transform, hoja, 20, 8, 340, 48);
            titulo.text = "Ajustar ejes";
            Tipografia(titulo, 34, Texto, titulo: true);
            AjustarTitulo(titulo, 34);
            ayudaEjes = Rotulo(hoja, "Ayuda de ejes", "Edita un segmento o aplica un mapa a todos. Los cambios solo se usan al guardar.",
                20, 58, 520, 22, 14, Secundario);
            Linea(hoja, 20, 90, 520, Accion);
            Rotulo(hoja, "Rótulo de ejes globales", "Mapa global", 20, 110, 174, 33, 17, Texto);
            var global = (RectTransform)aplicarEjes.transform.parent;
            Mover(global, hoja, 195, 98, 345, 63);
            if (global.TryGetComponent(out Image fondoGlobal)) fondoGlobal.enabled = false;
            var selectores = new[] { x, y, z };
            string[] nombres = { "EJE X", "EJE Y", "EJE Z" };
            for (int i = 0; i < selectores.Length; i++)
            {
                var etiqueta = global.Find(nombres[i]).GetComponent<TMP_Text>();
                Tipografia(etiqueta, 12, Secundario, TextAlignmentOptions.Center);
                Dropdown(selectores[i]);
            }
            Boton(aplicarEjes, "Aplicar a todos", Tinta, Texto);

            Rotulo(hoja, "Rótulo de mapa individual", "Mapa por segmento", 20, 162, 252, 20, 16, Texto);
            for (int i = 0; i < nombres.Length; i++)
                Rotulo(hoja, "Columna " + nombres[i], nombres[i], 289 + i * 75, 162, 68, 20, 12, Secundario,
                    alineacion: TextAlignmentOptions.Center);
            Lista(listaEjes, hoja, 20, 186, 520, 220);
            cancelarEjes = NuevoBoton(hoja, "Cancelar", 244, 416, 102, 34);
            Mover(guardarEjes, hoja, 356, 416, 184, 34);
            Boton(guardarEjes.GetComponent<Button>(), "Guardar ejes y volver", Accion, Tinta);
        }

        internal void AjustarAnchoCaptura()
        {
            if (controlesCaptura != null)
                controlesCaptura.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    Mathf.Min(1040, ((RectTransform)controlesCaptura.parent).rect.width));
        }

        internal void EstilizarFila(FilaConfiguracionSensor fila, bool ejes, ScrollRect lista)
        {
            var rect = (RectTransform)fila.transform;
            var layout = fila.GetComponent<LayoutElement>() ?? fila.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = 32;
            if (fila.TryGetComponent(out HorizontalLayoutGroup grupo)) grupo.enabled = false;
            if (fila.TryGetComponent(out Image imagen)) Pintar(imagen, Superficie, true);
            Mover(fila.Extremidad.transform, rect, 8, 2, ejes ? 252 : 173, 29);
            Tipografia(fila.Extremidad, 15, Texto);
            if (!ejes)
            {
                fila.Extremidad.enableAutoSizing = true;
                fila.Extremidad.fontSizeMin = 12;
                fila.Extremidad.fontSizeMax = 15;
                fila.EstadoAsignacion = Rotulo(rect, "Estado de asignación", "", 184, 2, 86, 29, 12, Secundario);
                Mover(fila.inputFieldMac.transform, rect, 277, 2, 216, 29);
                Campo(fila.inputFieldMac, lista);
                return;
            }

            var selectores = new[] { fila.dropdownMapX, fila.dropdownMapY, fila.dropdownMapZ };
            for (int i = 0; i < selectores.Length; i++)
            {
                Mover(selectores[i].transform, rect, 269 + i * 75, 2, 68, 29);
                Dropdown(selectores[i], lista);
            }
        }

        internal void EstilizarSensor(Mostrar_dato sensor, ScrollRect lista, System.Action<Mostrar_dato, Button> abrirDetalle)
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
                boton.GetComponentInChildren<TMP_Text>().fontSize = 12;
                boton.onClick.AddListener(() => abrirDetalle(sensor, boton));
                sensor.botonDetalles = boton;
            }
            Foco(sensor.botonDetalles, lista, rect);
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
                Estados(boton, Superficie, new Color32(39, 64, 86, 255), Tinta,
                    new Color32(53, 85, 111, 255), TinteInactivoCaptura, .1f);
                boton.navigation = new Navigation { mode = Navigation.Mode.Automatic };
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

        private Button BotonVentana(RectTransform padre, float x, float y, float ancho)
        {
            var boton = NuevoBoton(padre, "Modo de pantalla", x, y, ancho, 26);
            var etiqueta = boton.GetComponentInChildren<TMP_Text>(true);
            etiqueta.fontSize = 12;
            ControladorModoVentana.VincularBoton(boton);
            return boton;
        }

        private Button NuevoBotonVista(RectTransform padre, string nombre, int tecla, float x, float y)
        {
            var boton = NuevoBoton(padre, nombre, x, y, 68, 26);
            var etiqueta = boton.GetComponentInChildren<TMP_Text>(true);
            etiqueta.text = $"<color=#65D8F1>{tecla}</color> {nombre}";
            etiqueta.fontSize = 12;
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
            Estados(control, Color.white, new Color32(223, 235, 242, 255), TinteInactivoCaptura,
                Color.white, TinteInactivoCaptura, .1f);
            control.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            FocoCapturaMoCap.Instalar(control, lista, elemento);
        }

        private static void Lista(ScrollRect lista, RectTransform padre, float x, float y, float ancho, float alto)
        {
            Mover(lista.transform, padre, x, y, ancho, alto);
            Pintar(lista.GetComponent<Image>(), Tinta, true);
            lista.horizontal = false;
            if (lista.horizontalScrollbar != null) lista.horizontalScrollbar.gameObject.SetActive(false);
            lista.horizontalScrollbar = null;
            lista.movementType = ScrollRect.MovementType.Clamped;
            lista.scrollSensitivity = 37;
            var barra = lista.verticalScrollbar;
            Pintar(barra.GetComponent<Image>(), Superficie, true);
            Pintar((Image)barra.targetGraphic, Secundario, true);
            Foco(barra);
            lista.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            if (lista.viewport.TryGetComponent(out Image fondoViewport)) fondoViewport.color = Color.white;
        }

        private TMP_Text Rotulo(RectTransform padre, string nombre, string texto, float x, float y,
            float ancho, float alto, float tamano, Color color, bool titulo = false,
            TextAlignmentOptions alineacion = TextAlignmentOptions.MidlineLeft)
        {
            var rotulo = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            Mover(rotulo.transform, padre, x, y, ancho, alto);
            Tipografia(rotulo, tamano, color, alineacion, titulo);
            rotulo.text = texto;
            if (titulo) AjustarTitulo(rotulo, tamano);
            return rotulo;
        }

        private static void AjustarTitulo(TMP_Text rotulo, float tamano)
        {
            rotulo.enableAutoSizing = true;
            rotulo.fontSizeMin = 17;
            rotulo.fontSizeMax = tamano;
        }

        private void Tipografia(TMP_Text rotulo, float tamano, Color color,
            TextAlignmentOptions alineacion = TextAlignmentOptions.MidlineLeft, bool titulo = false)
        {
            Rotular(rotulo, titulo ? encabezados : lectura, tamano, color, alineacion);
            rotulo.enableAutoSizing = false;
            rotulo.fontStyle = FontStyles.Normal;
            rotulo.margin = Vector4.zero;
            rotulo.textWrappingMode = TextWrappingModes.Normal;
            rotulo.overflowMode = TextOverflowModes.Ellipsis;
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
            UbicarArribaIzquierda(rect, x, y, ancho, alto);
        }
    }
}
