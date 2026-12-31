using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

public static partial class VerificarPerfilEjercicio
{
    private static Keyboard tecladoCaptura;
    private static bool ejecucionEnSegundoPlano;

    private static void PrepararTeclado()
    {
        // El escritorio aislado está inactivo; los eventos van al Game View.
        ejecucionEnSegundoPlano = Application.runInBackground;
        Application.runInBackground = true;
        var ajustesPrueba = UnityEngine.Object.Instantiate(InputSystem.settings);
        ajustesPrueba.hideFlags = HideFlags.HideAndDontSave;
        ajustesPrueba.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        ajustesPrueba.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings = ajustesPrueba;
        tecladoCaptura = InputSystem.AddDevice<Keyboard>();
        tecladoCaptura.MakeCurrent();
    }

    private static void ProbarRecorridoTab(Selectable[] orden, Action continuar, Action alAvanzar = null)
    {
        orden[0].Select();
        Avanzar(1);

        void Avanzar(int indice)
        {
            if (indice < orden.Length)
                EnviarTeclas(new[] { Key.Tab }, () =>
                {
                    VerificarFocoVisible(orden[indice]);
                    Avanzar(indice + 1);
                });
            else
            {
                alAvanzar?.Invoke();
                Retroceder(orden.Length - 2);
            }
        }

        void Retroceder(int indice)
        {
            if (indice >= 0)
                EnviarTeclas(new[] { Key.LeftShift, Key.Tab }, () =>
                {
                    VerificarFocoVisible(orden[indice]);
                    Retroceder(indice - 1);
                });
            else
            {
                Debug.Log($"[H-044] PASS teclado {TamanoOverlay}: {string.Join(" > ", orden.Select(control => control.name))} y regreso.");
                continuar();
            }
        }
    }
    private static void VerificarPreparacion(int segmentos)
    {
        var gestor = Buscar<GestorConfiguracionInicial>();
        var filas = gestor.contenedorFilas.GetComponentsInChildren<FilaConfiguracionSensor>();
        var puerto = gestor.inputPuertoCOM;
        Exigir(filas.Length == segmentos && puerto.text.StartsWith("COM", StringComparison.Ordinal) &&
            puerto.textComponent.text.StartsWith(puerto.text, StringComparison.Ordinal) &&
            puerto.textComponent.transform.IsChildOf(puerto.transform) &&
            gestor.textoEstado != puerto.textComponent,
            "Preparación no mostró el puerto o todas las filas esperadas.");
        VerificarFocoVisible(puerto);
        Exigir(!puerto.isFocused, "El campo del puerto capturó el teclado sin pedir edición.");
        VerificarPuntero(puerto);
        VerificarTextoVisible(puerto.textComponent);
        VerificarTextoVisible(TextoInicio("Ayuda de puerto"));
        VerificarTextoVisible(TextoInicio("Ayuda de sensor"));
        VerificarTextoVisible(TextoInicio("Segmentos de preparación"));
        var condicion = TextoInicio("Condición de preparación");
        if (!string.IsNullOrEmpty(condicion.text)) VerificarTextoVisible(condicion);
        VerificarBotonVentana();
        foreach (string nombre in new[] { "Gurdar e iniciar", "Ajustar ejes", "Volver al menu principal" })
            VerificarPuntero(GameObject.Find(nombre).GetComponent<Button>());

        var ultima = filas.Last().inputFieldMac;
        var primera = filas.First().inputFieldMac;
        VerificarTextoVisible(primera.textComponent);
        MoverFoco(MoveDirection.Down, primera);
        for (int i = 1; i < filas.Length; i++)
            MoverFoco(MoveDirection.Down, filas[i].inputFieldMac);
        VerificarFocoVisible(ultima);
        VerificarPuntero(ultima);
        var scroll = ultima.GetComponentInParent<ScrollRect>();
        var viewport = scroll.viewport;
        Exigir(Contiene(RectEnPantalla(viewport), RectEnPantalla((RectTransform)ultima.transform)),
            "La última MAC enfocada quedó recortada.");
        primera.Select();
        if (segmentos > 6)
        {
            var eventos = EventSystem.current;
            var rueda = new PointerEventData(eventos)
            {
                position = RectEnPantalla(viewport).center,
                scrollDelta = new Vector2(0, -8)
            };
            var impactos = new List<RaycastResult>();
            eventos.RaycastAll(rueda, impactos);
            Exigir(impactos.Count > 0 && ExecuteEvents.ExecuteHierarchy(impactos[0].gameObject, rueda,
                ExecuteEvents.scrollHandler) == scroll.gameObject && scroll.verticalNormalizedPosition < 0.5f,
                "La rueda no desplazó la lista manual.");
            scroll.verticalNormalizedPosition = 1f;
        }
        puerto.Select();
    }

    private static void VerificarFocoVisible(Selectable control)
    {
        var marco = control.targetGraphic.transform.Find("Marco de foco");
        var contorno = marco?.Find("Contorno cian").GetComponentsInChildren<Image>();
        Exigir(EventSystem.current.currentSelectedGameObject == control.gameObject &&
            marco != null && marco.gameObject.activeInHierarchy &&
            contorno?.Length == 4 && contorno.All(imagen =>
                imagen.color == (Color)new Color32(101, 216, 241, 255) &&
                imagen.canvasRenderer.GetColor() == Color.white) &&
            marco.Find("Borde tinta").GetComponentsInChildren<Image>().Length == 4,
            $"El foco de {control.name} no tiene el contorno de dos tonos visible.");
    }

    private static void Contraste(string par, Color frente, Color fondo, float minimo)
    {
        static double Lineal(float canal) =>
            canal <= .04045 ? canal / 12.92 : Math.Pow((canal + .055) / 1.055, 2.4);
        static double Luz(Color color) => .2126 * Lineal(color.r) + .7152 * Lineal(color.g) + .0722 * Lineal(color.b);
        double a = Luz(Color.Lerp(fondo, frente, frente.a)), b = Luz(fondo);
        double relacion = (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
        Exigir(relacion >= minimo, $"{par}: contraste {relacion:F2}:1, mínimo {minimo}:1.");
        Debug.Log($"[H-044] Contraste {par}: {relacion:F2}:1");
    }

    private static void VerificarContrasteBoton(Button boton, Color adyacente)
    {
        var grafico = boton.targetGraphic;
        var rotulo = boton.GetComponentInChildren<TMP_Text>();
        var interior = grafico.transform.Find("Relleno")?.GetComponent<Image>();
        var colores = boton.colors;
        foreach (var (estado, tinte) in new[] { ("normal", colores.normalColor), ("foco", colores.selectedColor),
                     ("sobre", colores.highlightedColor), ("pulsado", colores.pressedColor) })
        {
            var fondo = interior != null ? interior.color : grafico.color * tinte;
            Contraste(boton.name + " " + estado, rotulo.color, fondo, 4.5f);
        }
        var marco = grafico.transform.Find("Marco de foco");
        var anillo = marco.Find("Contorno cian").GetComponentInChildren<Image>(true).color;
        Contraste(boton.name + " anillo sobre superficie", anillo, adyacente, 3f);
        var borde = marco.Find("Borde tinta").GetComponentInChildren<Image>(true).color;
        var seleccionado = interior != null ? interior.color : grafico.color * colores.selectedColor;
        if (seleccionado.grayscale > .5f)
            Contraste(boton.name + " borde sobre foco claro", borde, seleccionado, 3f);
    }

    private static void VerificarTextoVisible(TMP_Text texto)
    {
        texto.ForceMeshUpdate();
        Exigir(!texto.isTextTruncated && texto.textInfo.characterInfo.Take(texto.textInfo.characterCount)
            .Any(caracter => caracter.isVisible), $"El texto de {texto.name} está vacío o recortado.");
    }

    private static Button VerificarBotonVentana()
    {
        var boton = GameObject.Find("Modo de pantalla").GetComponent<Button>();
        VerificarPuntero(boton);
        VerificarTextoVisible(boton.GetComponentInChildren<TMP_Text>());
        Exigir(boton.GetComponentInChildren<TMP_Text>().text == "Modo de pantalla (F11)",
            "No se identifica el modo de pantalla ni su atajo.");
        return boton;
    }

    private static void VerificarAvatarCaptura()
    {
        Canvas.ForceUpdateCanvases();
        var camara = Camera.main;
        var controles = RectEnPantalla(GameObject.Find("Resumen de sesión").GetComponent<RectTransform>());
        var vistas = RectEnPantalla(GameObject.Find("Vistas del avatar").GetComponent<RectTransform>());
        var montaje = RectEnPantalla(GameObject.Find("Montaje de sensores").GetComponent<RectTransform>());
        var area = ProyectarAvatar(camara);
        Exigir(camara.rect == new Rect(0, 0, 1, 1) && camara.targetTexture == null &&
            Contiene(camara.pixelRect, area) && area.height >= camara.pixelHeight * 0.26f &&
            Contiene(camara.pixelRect, montaje) && !montaje.Overlaps(vistas) && !montaje.Overlaps(controles) &&
            !area.Overlaps(controles) && !area.Overlaps(vistas) && !area.Overlaps(montaje),
            $"El avatar quedó cortado o cubierto: huesos {area}; cámara {camara.pixelRect}; controles {controles}, {vistas}.");
        Debug.Log($"[H-022] Avatar {Screen.width}x{Screen.height}: huesos {area}; controles {vistas} y {controles}.");
    }

    private static Rect ProyectarAvatar(Camera camara)
    {
        var avatar = Buscar<GrabadorDatosCSV>().animator;
        var huesos = new[] { HumanBodyBones.Head, HumanBodyBones.Hips, HumanBodyBones.LeftHand,
            HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
        var puntos = huesos.Select(hueso => camara.WorldToScreenPoint(avatar.GetBoneTransform(hueso).position)).ToArray();
        Exigir(puntos.All(p => p.z > 0), "El avatar quedó detrás de la cámara.");
        return Rect.MinMaxRect(puntos.Min(p => p.x) - 8, puntos.Min(p => p.y) - 8,
            puntos.Max(p => p.x) + 8, puntos.Max(p => p.y) + 8);
    }

    private static void ProbarOverlayCaptura()
    {
        var perfil = ConfigurarEscenaEjercicio.CargarCatalogo().Single(p => p.Nombre == "Press banca plano");
        ConfigurarEscenaEjercicio.GuardarSeleccion(perfil);
        ConfigurarEscenaEjercicio.CambiarCarga(true);
        Pulsar("IrATomarDatos");
        Siguiente(Captura, () =>
        {
            var gestor = Buscar<GestorConfiguracionInicial>();
            Exigir(VerificarOverlayReal(gestor.inputPuertoCOM.GetComponentInParent<Canvas>(), "[H-022]"),
                "Captura no heredó el tamaño efectivo de Inicio.");
            VerificarCaptura(SlotsBanca, perfil.Nombre);
            Exigir(TextoInicio("Condición de preparación").text == "Sin carga externa", "Falta la condición del perfil.");
            ProbarPuertoPreparacion(gestor, ProbarEdicion);
        });

        void ProbarEdicion()
        {
            var gestor = Buscar<GestorConfiguracionInicial>();
            TomarPNG("preparacion");
            PrepararTeclado();
            var mac = gestor.contenedorFilas.GetComponentInChildren<FilaConfiguracionSensor>().inputFieldMac;
            var reintentar = GameObject.Find("Reintentar puerto").GetComponent<Button>();
            var orden = new Selectable[] { gestor.inputPuertoCOM, reintentar,
                GameObject.Find("Ver sensores sin señal").GetComponent<Button>(), mac }
                .Where(control => control.IsInteractable()).ToArray();
            ProbarRecorridoTab(orden, () => VerificarEdicionSinAtajos(gestor.inputPuertoCOM, () =>
                VerificarEdicionSinAtajos(mac, ProbarEjesDesdePreparacion)), () => TomarPNG("preparacion-foco"));
        }
    }

    private static void ProbarPuertoPreparacion(GestorConfiguracionInicial gestor, Action continuar)
    {
        EsperarEnCaptura(() => gestor.textoEstado.text.Contains("COM23 no disponible"), () =>
        {
            VerificarTextoVisible(gestor.textoEstado);
            Exigir(gestor.inputPuertoCOM.text == PuertoSerieSimulado.Ausente &&
                PuertoSerieSimulado.Intentos.ToArray().SequenceEqual(new[] { PuertoSerieSimulado.Ausente }),
                "Se abrió otro puerto después de fallar el que estaba guardado.");
            var selector = GameObject.Find("Puertos detectados").GetComponent<TMP_Dropdown>();
            var reintentar = GameObject.Find("Reintentar puerto").GetComponent<Button>();
            VerificarPuntero(selector);
            VerificarPuntero(reintentar);
            VerificarTextoVisible(selector.captionText);
            gestor.inputPuertoCOM.text = "";
            reintentar.Select();
            SometerFoco(reintentar);
            Exigir(PuertoSerieSimulado.Intentos.Count == 1 && gestor.inputPuertoCOM.text == "",
                "Una entrada vacía usó el puerto guardado en silencio.");
            gestor.inputPuertoCOM.Select();
            MoverFoco(MoveDirection.Left, selector);
            VerificarFocoVisible(selector);
            SometerFoco(selector);
            var opciones = selector.GetComponentsInChildren<Toggle>().Where(item => item.isActiveAndEnabled).ToArray();
            Exigir(opciones.Length == 3 && opciones[1].GetComponentInChildren<TMP_Text>().text == PuertoSerieSimulado.Elegible,
                "El selector no mostró los dos puertos disponibles.");
            MoverFoco(MoveDirection.Down, opciones[1]);
            SometerFoco(opciones[1]);
            Exigir(gestor.inputPuertoCOM.text == PuertoSerieSimulado.Elegible && PuertoSerieSimulado.Intentos.Count == 1 &&
                PlayerPrefs.GetString("MoCap_COM") == PuertoSerieSimulado.Ausente,
                "Elegir una opción abrió o guardó un puerto antes de confirmarlo.");

            var fila = gestor.contenedorFilas.GetComponentsInChildren<FilaConfiguracionSensor>().First();
            const string macPendiente = "02:00:00:00:00:29";
            fila.inputFieldMac.text = macPendiente;
            gestor.inputPuertoCOM.Select();
            MoverFoco(MoveDirection.Right, reintentar);
            VerificarFocoVisible(reintentar);
            SometerFoco(reintentar);
            EsperarEnCaptura(() => gestor.textoEstado.text.Contains("COM24 ocupado") && PuertoSerieSimulado.Abiertos == 0, () =>
            {
                VerificarTextoVisible(gestor.textoEstado);
                Exigir(PuertoSerieSimulado.Intentos.ToArray().SequenceEqual(
                    new[] { PuertoSerieSimulado.Ausente, PuertoSerieSimulado.Elegible }) &&
                    PuertoSerieSimulado.Abiertos == 0, "El puerto ocupado dejó un enlace o activó otro COM.");
                PuertoSerieSimulado.Ocupado = false;
                SometerFoco(reintentar);
                EsperarEnCaptura(() => gestor.textoEstado.text.Contains("Esperando tramas válidas"), () =>
                {
                    VerificarFocoVisible(reintentar);
                    VerificarTextoVisible(gestor.textoEstado);
                    Exigir(fila.inputFieldMac.text == macPendiente && gestor.PerfilAplicado?.Nombre == "Press banca plano" &&
                        PlayerPrefs.GetString(ClaveMontaje) == MontajeDePrueba &&
                        PlayerPrefs.GetString("MoCap_COM") == PuertoSerieSimulado.Ausente &&
                        PuertoSerieSimulado.Intentos.Count == 3 && PuertoSerieSimulado.Abiertos == 1,
                        "Reintentar no conservó las ediciones, el perfil, el montaje o el puerto guardado.");
                    ProbarAsignacionesPerfil(gestor, continuar);
                }, "el mismo COM abierto después de liberar el puerto");
            }, "el diagnóstico de puerto ocupado");
        }, "el diagnóstico del puerto guardado ausente");
    }

    private static void ProbarAsignacionesPerfil(GestorConfiguracionInicial gestor, Action continuar)
    {
        PuertoSerieSimulado.Fragmentos.Enqueue(TramaICM("02:00:00:00:FF:11"));
        EsperarEnCaptura(() => gestor.textoEstado.text.Contains("Recibe tramas"), () =>
        {
            Exigir(TextoInicio("Señal en preparación").text == "0 de 6 en línea",
                "Preparación contó una MAC ajena entre las asignadas.");
            VerificarTextoVisible(TextoInicio("Señal en preparación"));
            VerificarTextoVisible(TextoInicio("Ayuda de señal en preparación"));
            TomarPNG("preparacion-sin-senal");
            Siguiente(Captura, () => ProbarDuplicadosPerfil(gestor, continuar));
        }, "tráfico sin asignar en Preparación");
    }

    private static void ProbarDuplicadosPerfil(GestorConfiguracionInicial gestor, Action continuar)
    {
        var filas = gestor.contenedorFilas.GetComponentsInChildren<FilaConfiguracionSensor>();
        string[] valores = filas.Select(fila => fila.inputFieldMac.text).ToArray();
        foreach (var fila in filas) fila.inputFieldMac.text = valores[0].Replace(":", "-").ToLowerInvariant();
        PuertoSerieSimulado.Fragmentos.Enqueue(TramaICM(valores[0]));
        EsperarEnCaptura(() => gestor.sistemaConexion.UltimaVezVisto.ContainsKey(valores[0]) &&
            filas.All(fila => EstadoFila(fila).text == "Duplicada"), () =>
        {
            Exigir(TextoInicio("Señal en preparación").text == "0 de 6 en línea" &&
                TextoInicio("Ayuda de señal en preparación").text.Contains("Corrige"),
                "Un único nodo duplicado se presentó como señal del perfil completo.");
            VerificarTextoVisible(EstadoFila(filas[0]));
            Pulsar("GuardarCambiosEIniciar");
            Exigir(filas[0].inputFieldMac.gameObject == EventSystem.current.currentSelectedGameObject &&
                PlayerPrefs.GetString("MoCap_COM") == PuertoSerieSimulado.Ausente,
                "El perfil con duplicados se guardó o no enfocó la primera MAC a corregir.");
            for (int i = 0; i < filas.Length; i++) filas[i].inputFieldMac.text = valores[i];

            PuertoSerieSimulado.Fragmentos.Enqueue(TramaICM(valores[0]));
            EsperarEnCaptura(() => EstadoFila(filas[0]).text == "En línea" &&
                filas.Skip(1).All(fila => EstadoFila(fila).text == "Sin señal"), () =>
            {
                Exigir(TextoInicio("Señal en preparación").text == "1 de 6 en línea",
                     "Preparación no distinguió las filas válidas de los segmentos faltantes.");
                VerificarTextoVisible(EstadoFila(filas[1]));
                ProbarAtajoSenal(gestor, filas, continuar);
            }, "los segmentos faltantes de Preparación");
        }, "las seis filas del perfil marcadas como duplicadas");
    }

    private static void ProbarAtajoSenal(GestorConfiguracionInicial gestor, FilaConfiguracionSensor[] filas, Action continuar)
    {
        var atajo = GameObject.Find("Ver sensores sin señal").GetComponent<Button>();
        var destino = filas.Last().inputFieldMac;
        string anterior = destino.text;
        destino.text = "02:00:00:00:00:37";
        var valores = filas.Select(fila => fila.inputFieldMac.text).ToArray();
        int intentos = PuertoSerieSimulado.Intentos.Count;
        var lista = gestor.contenedorFilas.GetComponentInParent<ScrollRect>();
        lista.verticalNormalizedPosition = 1f;
        PuertoSerieSimulado.FlujoContinuo = string.Concat(valores.Take(5).Select(TramaICM));
        EsperarEnCaptura(() => TextoInicio("Señal en preparación").text == "5 de 6 en línea", () =>
        {
            Canvas.ForceUpdateCanvases();
            Exigir(!Contiene(RectEnPantalla(lista.viewport), RectEnPantalla((RectTransform)destino.transform)),
                "La prueba no comenzó con la primera fila afectada fuera del viewport.");
            VerificarPuntero(atajo);
            VerificarTextoVisible(atajo.GetComponentInChildren<TMP_Text>());
            GameObject.Find("Reintentar puerto").GetComponent<Button>().Select();
            MoverFoco(MoveDirection.Down, atajo);
            VerificarFocoVisible(atajo);
            SometerFoco(atajo);
            ComprobarDestino();
            lista.verticalNormalizedPosition = 1f;
            atajo.onClick.Invoke();
            ComprobarDestino();
            TomarPNG("preparacion-atajo");
            Siguiente(Captura, () =>
            {
                atajo.Select();
                PuertoSerieSimulado.FlujoContinuo = string.Concat(valores.Select(TramaICM));
                EsperarEnCaptura(() => TextoInicio("Señal en preparación").text == "6 de 6 en línea", () =>
                {
                    VerificarFocoVisible(atajo);
                    SometerFoco(atajo);
                    VerificarFocoVisible(atajo);
                    Exigir(PuertoSerieSimulado.Intentos.Count == intentos, "El atajo abrió un puerto.");
                    TomarPNG("preparacion-completa");
                    Siguiente(Captura, () =>
                    {
                        PuertoSerieSimulado.FlujoContinuo = null;
                        destino.text = anterior;
                        filas[0].inputFieldMac.Select();
                        gestor.inputPuertoCOM.Select();
                        continuar();
                    });
                }, "los seis sensores sin mover el foco");
            });
        }, "la última fila como única asignación sin señal");

        void ComprobarDestino()
        {
            VerificarFocoVisible(destino);
            Exigir(!destino.isFocused && Contiene(RectEnPantalla(lista.viewport), RectEnPantalla((RectTransform)destino.transform)) &&
                gestor.contenedorFilas.GetComponentsInChildren<FilaConfiguracionSensor>().SequenceEqual(filas) &&
                filas.Select(fila => fila.inputFieldMac.text).SequenceEqual(valores) &&
                PlayerPrefs.GetString("MoCap_COM") == PuertoSerieSimulado.Ausente,
                "El atajo dejó la fila recortada, abrió el editor, reordenó las filas o cambió las ediciones.");
        }
    }

    private static TMP_Text EstadoFila(FilaConfiguracionSensor fila) =>
        fila.transform.Find("Estado de asignación").GetComponent<TMP_Text>();

    private static string TramaICM(string mac) => $"{{{mac},500,0,0,1,0,0,0,20,10,30,25}}\n";

    private static void EsperarEnCaptura(Func<bool> condicion, Action continuar, string descripcion)
    {
        float limiteReal = Time.realtimeSinceStartup + 10;
        Siguiente(Captura, Comprobar);
        void Comprobar()
        {
            if (condicion()) continuar();
            else
            {
                Exigir(Time.realtimeSinceStartup < limiteReal, $"No apareció {descripcion}.");
                Siguiente(Captura, Comprobar);
            }
        }
    }

    private static void VerificarEdicionSinAtajos(TMP_InputField campo, Action continuar)
    {
        string valor = campo.text;
        campo.ActivateInputField();
        Siguiente(Captura, () =>
        {
            Exigir(campo.isFocused, $"El campo {campo.name} no entró en edición.");
            var rotacion = Camera.main.transform.rotation;
            EnviarTeclas(new[] { Key.Digit1, Key.UpArrow, Key.C }, () =>
            {
                Exigir(Quaternion.Angle(rotacion, Camera.main.transform.rotation) < 0.1f &&
                    campo.isFocused && EventSystem.current.currentSelectedGameObject == campo.gameObject,
                    $"El atajo de cámara interrumpió la edición de {campo.name}.");
                campo.DeactivateInputField();
                campo.text = valor;
                continuar();
            });
        });
    }

    private static void ProbarEjesDesdePreparacion()
    {
        var gestor = Buscar<GestorConfiguracionInicial>();
        var entrada = gestor.contenedorFilas.GetComponentInChildren<FilaConfiguracionSensor>().inputFieldMac;
        const string macPrueba = "02:00:00:00:00:22";
        string puerto = gestor.inputPuertoCOM.text;
        entrada.text = macPrueba;
        var abrir = GameObject.Find("Ajustar ejes").GetComponent<Button>();
        ComprobarDescarteEjes(abrir, () =>
        {
            var rotacion = Camera.main.transform.rotation;
            EventSystem.current.SetSelectedGameObject(null);
            EnviarTeclas(new[] { Key.Digit1, Key.UpArrow, Key.C }, () =>
            {
                Exigir(Quaternion.Angle(rotacion, Camera.main.transform.rotation) < 0.1f &&
                    EventSystem.current.currentSelectedGameObject == null, "Un atajo giró la cámara en Ejes.");
                gestor.dropdownGlobalMapX.Select();
                ProbarOpcionesEjes();
            });
        });

        void ProbarOpcionesEjes()
        {
            VerificarDisposicionEjes();
            VerificarBotonVentana();
            VerificarFocoVisible(gestor.dropdownGlobalMapX);
            var selector = gestor.dropdownGlobalMapX;
            VerificarTextoVisible(selector.captionText);
            VerificarTextoVisible(gestor.contenedorFilasEjes.GetComponentInChildren<FilaConfiguracionSensor>().dropdownMapX.captionText);
            SometerFoco(selector);
            var opciones = selector.GetComponentsInChildren<Toggle>().Where(item => item.isActiveAndEnabled).ToArray();
            Exigir(opciones.Length == 6, "El desplegable de ejes no abrió las seis opciones.");
            var opcion = EventSystem.current.currentSelectedGameObject.GetComponent<Toggle>();
            Exigir(opciones.Contains(opcion), "El eje abierto no enfocó una opción.");
            ExecuteEvents.Execute(opcion.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.cancelHandler);
            selector.Hide();
            selector.value = 1;
            Pulsar("AplicarMapeoGlobalATodos");
            Exigir(gestor.contenedorFilasEjes.GetComponentsInChildren<FilaConfiguracionSensor>()
                .All(fila => fila.dropdownMapX.value == 1), "Aplicar a todos no actualizó las filas visibles.");
            TomarPNG("ejes");
            Siguiente(Captura, () =>
            {
                Pulsar("GuardarEjesYVolver");
                VerificarFocoVisible(abrir);
                 Exigir(entrada.text == macPrueba && gestor.inputPuertoCOM.text == puerto &&
                    PlayerPrefs.GetString("MoCap_Perfil_Press banca plano_MapX_Cadera") == "-x",
                    "Volver de Ejes perdió una MAC pendiente o no guardó el eje en el perfil.");
                var iniciar = GameObject.Find("Gurdar e iniciar").GetComponent<Button>();
                iniciar.Select();
                SometerFoco(iniciar);
                Siguiente(Captura, ProbarAtajosCaptura);
            });
        }
    }

    private static void ComprobarDescarteEjes(Button abrir, Action reabierto)
    {
        var gestor = Buscar<GestorConfiguracionInicial>();
        var slots = gestor.configuracionSensores.sensores;
        string prefijo = gestor.PerfilAplicado == null ? "MoCap" : "MoCap_Perfil_" + gestor.PerfilAplicado.name;
        string[] claves = slots.Select(slot => $"{prefijo}_MapX_{slot.Nombre}").ToArray();
        var prefs = claves.Select(clave => PlayerPrefs.GetString(clave, "(sin clave)")).ToArray();
        var mapas = slots.Select(slot => (slot.mapX, slot.mapY, slot.mapZ)).ToArray();
        var propiedadSesion = typeof(Conexion).GetProperty("SesionOrientacion", BindingFlags.Instance | BindingFlags.NonPublic);
        int sesion = (int)propiedadSesion.GetValue(gestor.sistemaConexion);
        string puerto = gestor.inputPuertoCOM.text;
        var entradas = gestor.contenedorFilas.GetComponentsInChildren<FilaConfiguracionSensor>(true)
            .Select(fila => fila.inputFieldMac.text).ToArray();
        abrir.Select();
        SometerFoco(abrir);
        Siguiente(Captura, () =>
        {
            var cancelar = GameObject.Find("Cancelar").GetComponent<Button>();
            var guardar = GameObject.Find("Guardar ejes y volver").GetComponent<Button>();
            VerificarPuntero(cancelar);
            VerificarPuntero(guardar);
            Exigir(!RectEnPantalla((RectTransform)cancelar.transform)
                .Overlaps(RectEnPantalla((RectTransform)guardar.transform)), "Guardar y Cancelar se solapan.");
            gestor.dropdownGlobalMapX.value = 5;
            Pulsar("AplicarMapeoGlobalATodos");
            var fila = gestor.contenedorFilasEjes.GetComponentInChildren<FilaConfiguracionSensor>();
            fila.dropdownMapY.value = (fila.dropdownMapY.value + 1) % 6;
            Exigir(slotIntacto(), "Editar ejes alteró la configuración antes de guardar.");
            guardar.Select();
            MoverFoco(MoveDirection.Left, cancelar);
            VerificarFocoVisible(cancelar);
            SometerFoco(cancelar);
            VerificarFocoVisible(abrir);
            Exigir(slotIntacto() && gestor.inputPuertoCOM.text == puerto &&
                gestor.contenedorFilas.GetComponentsInChildren<FilaConfiguracionSensor>(true)
                    .Select(f => f.inputFieldMac.text).SequenceEqual(entradas),
                "Cancelar alteró la configuración, la conexión de orientación o el borrador de puerto y MAC.");
            SometerFoco(abrir);
            Siguiente(Captura, () =>
            {
                var filas = gestor.contenedorFilasEjes.GetComponentsInChildren<FilaConfiguracionSensor>();
                Exigir(gestor.dropdownGlobalMapX.value == 0 && filas.Length == slots.Count &&
                    filas.Select(f => (Eje(f.dropdownMapX), Eje(f.dropdownMapY), Eje(f.dropdownMapZ))).SequenceEqual(mapas),
                    "Reabrir Ejes reutilizó un borrador descartado.");
                reabierto();
            });
        });

        bool slotIntacto() => slots.Select(slot => (slot.mapX, slot.mapY, slot.mapZ)).SequenceEqual(mapas) &&
            claves.Select(clave => PlayerPrefs.GetString(clave, "(sin clave)")).SequenceEqual(prefs) &&
            (int)propiedadSesion.GetValue(gestor.sistemaConexion) == sesion;
        string Eje(TMP_Dropdown control) => control.options[control.value].text;
    }

    private static void EnviarTeclas(Key[] teclas, Action comprobar, Action antesDePulsar = null)
    {
        bool procesadas = false;
        InputSystem.onBeforeUpdate += PonerEnCola;
        InputSystem.onAfterUpdate += ComprobarEstadoPlayer;
        Siguiente(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, () =>
        {
            InputSystem.onBeforeUpdate -= PonerEnCola;
            InputSystem.onAfterUpdate -= ComprobarEstadoPlayer;
            Exigir(procesadas, $"Input System no procesó {string.Join(", ", teclas)} en el Player.");
            InputSystem.onBeforeUpdate += SoltarTeclas;
            comprobar();
        });

        void PonerEnCola()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            InputSystem.onBeforeUpdate -= PonerEnCola;
            antesDePulsar?.Invoke();
            tecladoCaptura.MakeCurrent();
            InputSystem.QueueStateEvent(tecladoCaptura, new KeyboardState(teclas));
        }

        void ComprobarEstadoPlayer()
        {
            if (InputState.currentUpdateType == InputUpdateType.Dynamic &&
                teclas.All(tecla => tecladoCaptura[tecla].isPressed))
                procesadas = true;
        }
    }

    private static void SoltarTeclas()
    {
        if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
        InputSystem.onBeforeUpdate -= SoltarTeclas;
        if (tecladoCaptura.added)
            InputSystem.QueueStateEvent(tecladoCaptura, new KeyboardState());
    }

    private static void ProbarAtajosCaptura()
    {
        var camara = Buscar<ControladorVistaCamara>();
        var grabar = Buscar<GrabadorDatosCSV>().textoBotonGrabacion.GetComponentInParent<Button>();
        VerificarFocoVisible(grabar);
        bool transicion = camara.transicionSuave;
        // Evita esperar una interpolación; la orientación se lee del Transform real de la cámara.
        camara.transicionSuave = false;
        var objetivo = camara.objetivoLookAt;
        var teclas = new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
        var direcciones = new[] { -objetivo.forward, objetivo.forward, objetivo.right, -objetivo.right };
        var nombres = new[] { "Frente", "Atrás", "Izquierda", "Derecha" };
        var acciones = new Selectable[] { grabar, GameObject.Find("Cambiar EJES").GetComponentInParent<Button>(),
            GameObject.Find("BotonReiniciar").GetComponent<Button>() };
        VerificarContrasteBoton(grabar, GameObject.Find("Resumen de sesión").GetComponent<Image>().color);
        ProbarRecorridoTab(acciones, () => ProbarVista(0));

        void ProbarVista(int indice)
        {
            var etiqueta = GameObject.Find(nombres[indice]).GetComponentInChildren<TMP_Text>();
            VerificarTextoVisible(etiqueta);
            Exigir(etiqueta.GetParsedText() == $"{indice + 1} {nombres[indice]}", "Falta la correspondencia de tecla y vista.");
            EnviarTeclas(new[] { teclas[indice] }, () =>
            {
                VerificarDireccion(direcciones[indice], teclas[indice]);
                VerificarFocoVisible(grabar);
                if (indice + 1 < teclas.Length)
                    ProbarVista(indice + 1);
                else
                    ProbarFlechas();
            });
        }

        void ProbarFlechas()
        {
            EnviarTeclas(new[] { Key.DownArrow }, () =>
            {
                VerificarDireccion(direcciones[3], Key.DownArrow);
                var foco = EventSystem.current.currentSelectedGameObject;
                Exigir(foco != null && foco != grabar.gameObject, "La flecha no navegó la UI con Grabar enfocado.");
                EventSystem.current.SetSelectedGameObject(null);
                EnviarTeclas(new[] { Key.LeftArrow }, () =>
                {
                    VerificarDireccion(direcciones[2], Key.LeftArrow);
                    Exigir(EventSystem.current.currentSelectedGameObject == null, "La flecha directa cambió el foco.");
                    EnviarTeclas(new[] { Key.Digit4 }, () =>
                    {
                        VerificarDireccion(direcciones[3], Key.Digit4);
                        camara.transicionSuave = transicion;
                        grabar.Select();
                        Debug.Log("[H-022] PASS teclado real: 1–4, flechas con y sin foco, bloqueo en Preparación y Ejes.");
                        var abrir = GameObject.Find("Cambiar EJES").GetComponentInParent<Button>();
                        ComprobarDescarteEjes(abrir, () =>
                        {
                            EditarEjePecho("x");
                            VerificarFocoVisible(abrir);
                            Exigir(!PlayerPrefs.HasKey("MoCap_Perfil_Press banca plano_MapX_Pecho"),
                                "Guardar desde Captura no quitó el override al restaurar el valor del perfil.");
                            grabar.Select();
                             Siguiente(Captura, OmitirMontaje ? ProbarControlesOverlay :
                                 () => ProbarMontajeOverlay(ProbarControlesOverlay));
                        });
                    });
                });
            });
        }

        void VerificarDireccion(Vector3 esperada, Key tecla)
        {
            Exigir(Vector3.Angle(camara.transform.forward, esperada) < 1f,
                $"La cámara no mostró la orientación esperada al pulsar {tecla}.");
        }
    }

    private static void ProbarMontajeOverlay(Action continuar)
    {
        var boton = GameObject.Find("Centrar postura (C)").GetComponent<Button>();
        var resultado = TextoInicio("Resultado de montaje");
        var conexion = Buscar<Conexion>();
        var slot = conexion.configuracionSensores.ObtenerSensorPorNombre("Cadera");
        string clave = $"MoCap_MontajeV1_{slot.Nombre}_{slot.HuesoAsociado}_{slot.MacAddress}";
        VerificarPuntero(boton);
        VerificarTextoVisible(boton.GetComponentInChildren<TMP_Text>());
        VerificarTextoVisible(TextoInicio("Ayuda de montaje"));
        Exigir(resultado.text == "" && !PlayerPrefs.HasKey(clave), "C en Preparación o Ejes dejó una calibración pendiente.");
        boton.Select();
        SometerFoco(boton);
        Siguiente(Captura, () =>
        {
            Exigir(resultado.text.Contains("Sin señal reciente: 6") && !PlayerPrefs.HasKey(clave),
                "El botón no explicó o no rechazó la calibración sin señal.");
            VerificarTextoVisible(resultado);
            TomarPNG("montaje-sin-senal");
            double limiteQuietud = Time.realtimeSinceStartupAsDouble + 8;
            AcumularQuietud();

            void AcumularQuietud()
            {
                InyectarTrama(conexion, slot.MacAddress);
                var quietud = typeof(Conexion).GetMethod("HayQuietudParaMontaje", BindingFlags.Instance | BindingFlags.NonPublic);
                if ((bool)quietud.Invoke(conexion, new object[] { slot.MacAddress }))
                {
                    SometerFoco(boton);
                    Siguiente(Captura, ComprobarCentrado);
                    return;
                }
                Exigir(Time.realtimeSinceStartupAsDouble < limiteQuietud, "No se completó la ventana sintética de reposo.");
                paso = AcumularQuietud;
            }
        });

        void ComprobarCentrado()
        {
            Exigir(!PlayerPrefs.HasKey(clave) && resultado.text.Contains("Centrado en esta sesión: 1/6") &&
                resultado.text.Contains("Cadera") && resultado.text.Contains("Sin señal reciente: 5"),
                "El centrado no fue temporal, o no explicó el resultado parcial.");
            VerificarTextoVisible(resultado);
            VerificarFocoVisible(boton);
            TomarPNG("montaje-centrado");
            // La trama de giro entra en el mismo Dynamic Update que C, antes de Update/LateUpdate.
            EnviarTeclas(new[] { Key.C }, () => Siguiente(Captura, () =>
            {
                Exigir(resultado.text.Contains("Sin reposo estable: 1") && !PlayerPrefs.HasKey(clave),
                    $"C no rechazó el giro o escribió un montaje. Resultado: {resultado.text}");
                VerificarTextoVisible(resultado);
                TomarPNG("montaje-movimiento");
                var abrir = GameObject.Find("Cambiar EJES").GetComponentInParent<Button>();
                string texto = resultado.text;
                typeof(Conexion).GetMethod("ReiniciarRecepcion", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(conexion, null);
                boton.onClick.Invoke();
                abrir.onClick.Invoke();
                var cancelar = GameObject.Find("Cancelar").GetComponent<Button>();
                cancelar.Select();
                SometerFoco(cancelar);
                Siguiente(Captura, () =>
                {
                    Exigir(resultado.text == texto && !PlayerPrefs.HasKey(clave),
                        "La solicitud del botón sobrevivió al salir de Captura.");
                    Buscar<GrabadorDatosCSV>().textoBotonGrabacion.GetComponentInParent<Button>().Select();
                    EsperarEnCaptura(() => TextoInicio("Estado de señal").text == "Sin señal · 0/6",
                        continuar, "caducidad de la señal sintética de calibración");
                });
            }), () => InyectarTrama(conexion, slot.MacAddress, 30));
        }
    }

    private static void ProbarControlesOverlay()
    {
        var grabador = Buscar<GrabadorDatosCSV>();
        var registro = grabador.textoBotonGrabacion.GetComponentInParent<Button>();
        var conexion = Buscar<Conexion>();
        float desdeDetalle = 0f;
        float hastaDetalle = 0f;
        VerificarAvatarCaptura();
        VerificarPuntero(registro);
        VerificarBotonVentana();
        VerificarTextoVisible(TextoInicio("Paso Captura"));
        VerificarTextoVisible(GameObject.Find("Izquierda").GetComponentInChildren<TMP_Text>());
        VerificarFocoVisible(registro);
        VerificarAccion(registro, "Grabar", new Color32(101, 216, 241, 255));
        Rect posicion = RectEnPantalla((RectTransform)registro.transform);
        Exigir(TextoInicio("Estado de señal").text == "Sin señal · 0/6", "Falta el aviso sin señal.");
        var estadoPuerto = TextoInicio("Estado del puerto en captura");
        var reintentar = GameObject.Find("Reintentar puerto").GetComponent<Button>();
        Exigir(PlayerPrefs.GetString("MoCap_COM") == PuertoSerieSimulado.Elegible, "Guardar e iniciar no confirmó el COM elegido.");
        PuertoSerieSimulado.Desconectado = true;
        EsperarEnCaptura(() => estadoPuerto.text.Contains("COM24 no abierto"), () =>
        {
            VerificarTextoVisible(estadoPuerto);
            VerificarPuntero(reintentar);
            reintentar.Select();
            VerificarFocoVisible(reintentar);
            PuertoSerieSimulado.Desconectado = false;
            SometerFoco(reintentar);
            EsperarEnCaptura(() => estadoPuerto.text.Contains("Esperando tramas válidas"), ComprobarTramas,
                "espera de tramas tras reintentar en Captura");
        }, "puerto cerrado después de un fallo de lectura");

        void ComprobarTramas()
        {
            TomarFotogramaVideo();
            TomarPNG("captura");
            var slots = conexion.configuracionSensores.sensores;
            PuertoSerieSimulado.Fragmentos.Enqueue(TramasInvalidas(slots[0].MacAddress));
            EsperarEnCaptura(() => PuertoSerieSimulado.Fragmentos.IsEmpty, () =>
            {
                Exigir(estadoPuerto.text.Contains("Esperando tramas válidas") &&
                    TextoInicio("Estado de señal").text == "Sin señal · 0/6",
                    "Bytes o líneas inválidas se confundieron con telemetría.");
                ProbarFormatosValidos();
            }, "consumo de las líneas inválidas");
        }

        void ProbarFormatosValidos()
        {
            PuertoSerieSimulado.Fragmentos.Enqueue(
                "{02:00:00:00:FF:01,1,0,0,0}\n" +
                "02:00:00:00:FF:02,0,0,1,0,0,0\n" +
                "{02:00:00:00:FF:03,0,0,1,1,0,0,20,10,30}\n" +
                "{02:00:00:00:FF:04,0,0,0,1,0,0,0,20,10,30}\n" +
                "{02:00:00:00:FF:05,0.0,0,1,0,0,0,20,10,30,25}\n" +
                "[OK]{02:00:00:00:FF:06,0,0,0,1,0,0,0,20,10,30,25}\r\n" +
                "{\"mac\":\"02:00:00:00:FF:07\",\"qw\":1,\"qx\":0,\"qy\":0,\"qz\":0}\n" +
                "{\"mac\":\"02:00:00:00:FF:08\",\"qw\":1,\"gx\":5}\n" +
                "{\"mac\":\"02:00:00:00:FF:09\",\"ax\":0,\"ay\":0,\"az\":1,\"gx\":0,\"gy\":0,\"gz\":0,\"temp\":2.5e1}\n");
            EsperarEnCaptura(() => Datos("09") != null, () =>
            {
                Exigir(Enumerable.Range(1, 9).All(numero => Datos(numero.ToString("00")) != null) &&
                    Mathf.Abs(Datos("03").gx - Mathf.Rad2Deg) < 0.01f && Datos("04").az == 1f &&
                    Datos("05").temp == 25f && Datos("06").temp == 25f && Datos("08").gx == 5f &&
                    Datos("09").temp == 25f && estadoPuerto.text.Contains("Recibe tramas"),
                    "Se perdió un formato válido, sus unidades o sus campos.");
                ProbarGrabacion();
            }, "los formatos actual y legados de nodos sin asignar");

            IMUData Datos(string sufijo) =>
                conexion.SensoresActivos.TryGetValue("02:00:00:00:FF:" + sufijo, out var datos) ? datos : null;
        }

        void ProbarGrabacion()
        {
            Exigir(TextoInicio("Estado de señal").text == "Sin señal · 0/6", "El nodo sin asignar se contó como disponible.");
            registro.Select();
            SometerFoco(registro);
            Exigir(grabador.estaGrabando && grabador.EstadoGrabacion.Contains("Sin señal"),
                "La toma no pudo esperar a los módulos asignados.");
            SometerFoco(registro);
            Siguiente(Captura, () =>
            {
                Exigir(TextoGuardado().Contains("Sin muestras") && !CompararCaptura().isActiveAndEnabled,
                    "El intento sin señal mostró comparación.");
                var slots = conexion.configuracionSensores.sensores;
                foreach (var slot in slots.Take(5)) PuertoSerieSimulado.Fragmentos.Enqueue(TramaICM(slot.MacAddress));
                EsperarEnCaptura(() => TextoInicio("Estado de señal").text == "Señal parcial · 5/6", () =>
                {
                    var ayuda = TextoInicio("Ayuda de señal");
                    string faltante = slots[5].Nombre;
                    Exigir(ayuda.text.Contains(faltante), "La señal parcial no identificó el segmento faltante.");
                    Exigir(TextoInicio("Título de toma").text == "Última toma o intento" &&
                         TextoGuardado().Contains("Sin muestras") && EventSystem.current.currentSelectedGameObject == registro.gameObject,
                        "La recuperación borró el resultado anterior o cambió el foco.");
                    VerificarTextoVisible(TextoInicio("Estado de guardado"));
                    VerificarTextoVisible(ayuda);
                    var lista = Buscar<GestorUI_MoCap>().contenedorPaneles.GetComponentInParent<ScrollRect>();
                    lista.verticalNormalizedPosition = 0f;
                    Canvas.ForceUpdateCanvases();
                    var tarjeta = lista.content.GetComponentsInChildren<Mostrar_dato>().Last();
                    Exigir(tarjeta.tituloTexto.text.Contains(faltante) &&
                        tarjeta.datosTexto.text == EstadoSegmentoMoCap.FueraDeLinea,
                        "No se encontró la tarjeta del segmento que falta con su estado textual.");
                    VerificarTextoVisible(tarjeta.tituloTexto);
                    VerificarTextoVisible(tarjeta.datosTexto);
                    TomarPNG("parcial");
                    Siguiente(Captura, () => ComprobarCambiosDeSenal(slots, ayuda, () =>
                    {
                        PuertoSerieSimulado.FlujoContinuo = string.Concat(slots.Take(5).Select(slot => TramaICM(slot.MacAddress)));
                        EsperarEnCaptura(() => slots.Take(5).All(slot =>
                            conexion.TryObtenerLecturaReciente(slot.MacAddress, 0.1f, out _)), () =>
                        {
                            SometerFoco(registro);
                            Exigir(grabador.estaGrabando, "Se bloqueó una grabación parcial legítima.");
                            Siguiente(Captura, () =>
                            {
                                lista.verticalNormalizedPosition = 1f;
                                string trama = TramaICM(slots[5].MacAddress);
                                PuertoSerieSimulado.Fragmentos.Enqueue(trama.Substring(0, 20));
                                PuertoSerieSimulado.Fragmentos.Enqueue(trama.Substring(20));
                                EsperarEnCaptura(() => TextoInicio("Estado de señal").text == "En línea · 6/6", ComprobarCompleta,
                                    "señal completa tras una trama fragmentada");
                            });
                        }, "señal fresca de los cinco sensores al iniciar la toma");
                    }));
                }, "cinco sensores asignados en línea");
            });
        }

        void ComprobarCambiosDeSenal(List<SensorSlot> slots, TMP_Text ayuda, Action continuar)
        {
            var senal = TextoInicio("Estado de señal");
            PuertoSerieSimulado.Fragmentos.Enqueue(string.Concat(slots.Select(slot => TramaICM(slot.MacAddress))));
            EsperarEnCaptura(() => senal.text == "En línea · 6/6", () =>
            {
                conexion.UltimaVezVisto[slots[5].MacAddress] = float.NegativeInfinity;
                 EsperarEnCaptura(() => senal.text == "Señal parcial · 5/6" && ayuda.text == "Falta: " + slots[5].Nombre, () =>
                 {
                    var tarjetaVencida = Buscar<GestorUI_MoCap>().contenedorPaneles
                        .GetComponentsInChildren<Mostrar_dato>().Last();
                    Exigir(tarjetaVencida.datosTexto.text == EstadoSegmentoMoCap.SinSenal,
                        "La tarjeta no indicó que venció la señal de un sensor ya recibido.");
                    conexion.UltimaVezVisto[slots[0].MacAddress] = float.NegativeInfinity;
                    conexion.UltimaVezVisto[slots[5].MacAddress] = Time.time;
                    EsperarEnCaptura(() => senal.text == "Señal parcial · 5/6" && ayuda.text == "Falta: " + slots[0].Nombre, () =>
                    {
                        EsperarEnCaptura(() => senal.text == "Sin señal · 0/6" &&
                            estadoPuerto.text == "COM24 abierto · Esperando tramas válidas", () =>
                        {
                            Exigir(PuertoSerieSimulado.Abiertos == 1, "La telemetría vencida cerró el puerto.");
                            Debug.Log($"[H-034] PASS cambio de faltante y caducidad con COM abierto {TamanoOverlay}");
                            ComprobarAsignacionAlVolver(slots[0], continuar);
                        }, "vencimiento de tramas sin cerrar el puerto");
                    }, "cambio del único segmento faltante");
                }, "señal parcial después de vencer un segmento");
            }, "recuperación de los seis sensores antes del cambio de faltante");
        }

        void ComprobarAsignacionAlVolver(SensorSlot slot, Action continuar)
        {
            var paneles = Buscar<Controlador_paneles>();
            var senal = TextoInicio("Estado de señal");
            string mac = slot.MacAddress;
            paneles.AbrirPanelCambioEjes();
            Exigir(paneles.panelDeCambioEjes.activeInHierarchy, "No se abrió Ejes antes de cambiar la asignación de prueba.");
            slot.MacAddress = "";
            paneles.CerrarPanelCambioEjes();
            EsperarEnCaptura(() => senal.text == "Sin señal · 0/5", () =>
            {
                slot.MacAddress = " " + mac.ToLowerInvariant() + " ";
                PuertoSerieSimulado.Fragmentos.Enqueue(TramaICM(mac));
                EsperarEnCaptura(() => senal.text == "Señal parcial · 1/6", () =>
                {
                    slot.MacAddress = mac;
                    registro.Select();
                    Debug.Log($"[H-034] PASS asignacion tras volver de Ejes {TamanoOverlay}");
                    continuar();
                }, "lectura de la MAC reasignada con espacios y minúsculas");
            }, "asignación eliminada al volver de Ejes");
        }

        void ComprobarCompleta()
        {
            VerificarAccion(registro, "Detener", new Color32(255, 138, 120, 255));
            VerificarTextoVisible(TextoInicio("Estado de guardado"));
            TomarPNG("grabando");
            Exigir(!reintentar.interactable &&
                grabador.textoBotonGrabacion.text == "Detener" &&
                posicion == RectEnPantalla((RectTransform)registro.transform),
                "La grabación permitió reabrir el puerto, movió el botón o no mostró Detener.");
            if (OmitirMontaje)
            {
                ProbarDetalleSensor(ContinuarSinTeclado);
                return;
            }
            var calibrar = GameObject.Find("Centrar postura (C)").GetComponent<Button>();
            var resultado = TextoInicio("Resultado de montaje");
            string anterior = resultado.text;
            Exigir(!calibrar.interactable, "Calibrar montaje siguió habilitado durante la grabación.");
            calibrar.onClick.Invoke();
            EnviarTeclas(new[] { Key.C }, () =>
            {
                Exigir(resultado.text == anterior && grabador.estaGrabando,
                    "Calibrar mediante botón o C interrumpió la grabación.");
                ProbarDetalleSensor(ContinuarSinTeclado);
            });
        }

        void ProbarDetalleSensor(Action continuar)
        {
            var gestorUI = Buscar<GestorUI_MoCap>();
            var tarjetas = gestorUI.contenedorPaneles.GetComponentsInChildren<Mostrar_dato>();
            Exigir(tarjetas.Length == 6, "La lista compacta no conservó las seis tarjetas.");
            var tarjeta = tarjetas.Last();
            string mac = tarjeta.MAC_Asignada.Trim().ToUpper();
            var slot = conexion.configuracionSensores.ObtenerSensorPorMac(mac);
            Exigir(slot != null, "La tarjeta compacta no corresponde a ningún slot configurado.");
            int numero = conexion.configuracionSensores.ObtenerNumeroSensor(mac);
            string flujoAnterior = PuertoSerieSimulado.FlujoContinuo;
            PuertoSerieSimulado.FlujoContinuo = (flujoAnterior ?? "") + TramaICM(mac);
            var boton = tarjeta.GetComponentInChildren<Button>();
            Exigir(boton != null && boton.name == "Detalles del sensor",
                "La tarjeta compacta no ofrece Detalles del sensor.");
            boton.Select();
            var anterior = tarjetas[tarjetas.Length - 2];
            var botonAnterior = anterior.GetComponentInChildren<Button>();
            MoverFoco(MoveDirection.Up, botonAnterior);
            var viewport = gestorUI.contenedorPaneles.GetComponentInParent<ScrollRect>().viewport;
            Rect areaVisible = RectEnPantalla(viewport);
            foreach (var elemento in new[] { anterior.tituloTexto.rectTransform, anterior.datosTexto.rectTransform,
                (RectTransform)botonAnterior.transform })
                Exigir(Contiene(areaVisible, RectEnPantalla(elemento)),
                    "Al subir el foco, la tarjeta perdió el nombre, estado o botón bajo la máscara.");
            MoverFoco(MoveDirection.Down, boton);
            VerificarFocoVisible(boton);
            VerificarPuntero(boton);
            Exigir(tarjeta.tituloTexto.text == EstadoSegmentoMoCap.Titulo(numero, slot.Nombre) &&
                !tarjeta.tituloTexto.text.Contains(":") && !tarjeta.tituloTexto.text.Contains(mac) &&
                tarjeta.datosTexto.text == EstadoSegmentoMoCap.EnLinea,
                $"La tarjeta compacta no prioriza #N · Nombre y el estado textual: " +
                $"{tarjeta.tituloTexto.text} / {tarjeta.datosTexto.text}.");
            VerificarTextoVisible(tarjeta.tituloTexto);
            VerificarTextoVisible(tarjeta.datosTexto);

            var sesion = GameObject.Find("Resumen de sesión").transform;
            var hoja = sesion.Find("Detalle del sensor");
            Exigir(hoja != null && !hoja.gameObject.activeSelf, "El detalle del sensor no empezó plegado.");
            var cerrar = hoja.Find("Cerrar").GetComponent<Button>();
            Exigir(hoja.GetComponentsInChildren<Selectable>(true).All(control => !control.isActiveAndEnabled),
                "Los controles del detalle plegado siguen en el recorrido de navegación.");

            var inicioGrabacion = typeof(GrabadorDatosCSV).GetField("tiempoInicioGrabacion",
                BindingFlags.Instance | BindingFlags.NonPublic);
            float inicioToma = (float)inicioGrabacion.GetValue(grabador);
            desdeDetalle = Time.time - inicioToma;
            EnviarTeclas(new[] { Key.Enter }, ComprobarDetalleAbierto);

            void ComprobarDetalleAbierto()
            {
                Exigir(hoja.gameObject.activeSelf && EventSystem.current.currentSelectedGameObject == cerrar.gameObject,
                    "Detalles del sensor no abrió con el control o no enfocó Cerrar.");
                Exigir(!boton.IsInteractable(),
                    "Una tarjeta tapada por la hoja sigue en el recorrido de navegación.");
                VerificarPuntero(registro);

                var nombreDetalle = hoja.Find("Nombre del detalle").GetComponent<TMP_Text>();
                var estadoDetalle = hoja.Find("Estado del detalle").GetComponent<TMP_Text>();
                var macDetalle = hoja.Find("MAC del detalle").GetComponent<TMP_Text>();
                var cuaternionesDetalle = hoja.Find("Cuaterniones del detalle").GetComponent<TMP_Text>();
                var temperaturaDetalle = hoja.Find("Temperatura del detalle").GetComponent<TMP_Text>();
                var datos = conexion.SensoresActivos[mac];
                Exigir(nombreDetalle.text == tarjeta.tituloTexto.text &&
                    estadoDetalle.text == "Estado: " + EstadoSegmentoMoCap.EnLinea &&
                    macDetalle.text == "MAC " + mac &&
                    cuaternionesDetalle.text == $"QW {datos.qw:F1}  QX {datos.qx:F1}\nQY {datos.qy:F1}  QZ {datos.qz:F1}" &&
                    temperaturaDetalle.text == $"Temperatura {datos.temp:F1} °C",
                    "El detalle no conserva nombre, estado, MAC, cuaterniones o temperatura.");
                foreach (var texto in new[] { nombreDetalle, estadoDetalle, macDetalle,
                    cuaternionesDetalle, temperaturaDetalle })
                    VerificarTextoVisible(texto);

                Canvas.ForceUpdateCanvases();
                Rect pantalla = new Rect(0, 0, Screen.width, Screen.height);
                Rect rectHoja = RectEnPantalla(hoja.GetComponent<RectTransform>());
                Exigir(Contiene(pantalla, rectHoja) &&
                    !rectHoja.Overlaps(RectEnPantalla((RectTransform)registro.transform)) &&
                    !rectHoja.Overlaps(RectEnPantalla((RectTransform)GameObject.Find("Montaje de sensores").transform)) &&
                    !rectHoja.Overlaps(ProyectarAvatar(Camera.main)),
                    "El detalle del sensor se sale de pantalla o cubre grabación, montaje o avatar.");
                TomarPNG("detalle-sensor");
                ProbarRecorridoTab(new Selectable[] { cerrar, registro }, ComprobarAlertaTermica);
            }

            void ComprobarAlertaTermica()
            {
                var temperaturaDetalle = hoja.Find("Temperatura del detalle").GetComponent<TMP_Text>();
                string alerta = $"(Δ{5f:+0.0;-0.0} °C)";
                PuertoSerieSimulado.FlujoContinuo = (flujoAnterior ?? "") +
                    $"{{{mac},500,0,0,1,0,0,0,20,10,30,30}}\n";
                float observarHasta = Time.time + 0.3f;
                EsperarEnCaptura(() => Time.time >= observarHasta && temperaturaDetalle.text.Contains(alerta), () =>
                {
                    Exigir(temperaturaDetalle.text.Contains(EstadoSegmentoMoCap.ColorAlertaHtml) &&
                        temperaturaDetalle.GetParsedText().Contains(alerta) && grabador.estaGrabando &&
                        TextoInicio("Estado de señal").text == "En línea · 6/6" &&
                        tarjeta.datosTexto.text == EstadoSegmentoMoCap.EnLinea,
                        "El Δ de temperatura no es coral y textual o la toma cambió.");
                    VerificarTextoVisible(temperaturaDetalle);
                    TomarPNG("detalle-sensor-temperatura");
                    Siguiente(Captura, () => EnviarTeclas(new[] { Key.Escape }, ComprobarCierre));
                }, "temperatura con Δ de 5 °C en el detalle");
            }

            void ComprobarCierre()
            {
                Exigir(!hoja.gameObject.activeSelf &&
                    EventSystem.current.currentSelectedGameObject == boton.gameObject,
                    "Escape no plegó el detalle o no devolvió el foco al botón de origen.");
                VerificarFocoVisible(boton);
                Exigir(hoja.GetComponentsInChildren<Selectable>(true).All(control => !control.isActiveAndEnabled) &&
                    gestorUI.contenedorPaneles.GetComponentsInChildren<Mostrar_dato>().SequenceEqual(tarjetas),
                    "El detalle plegado dejó controles en el recorrido o regeneró la lista.");
                TomarPNG("detalle-sensor-cerrado");
                Siguiente(Captura, ComprobarBotonCerrar);
            }

            void ComprobarBotonCerrar()
            {
                SometerFoco(boton);
                SometerFoco(cerrar);
                Exigir(!hoja.gameObject.activeSelf &&
                    EventSystem.current.currentSelectedGameObject == boton.gameObject,
                    "Cerrar no plegó el detalle o no devolvió el foco al botón de origen.");
                hastaDetalle = Time.time - inicioToma;
                PuertoSerieSimulado.FlujoContinuo = flujoAnterior;
                MoverFoco(MoveDirection.Down, registro);
                Debug.Log($"[H-041] PASS tarjeta y detalle {TamanoOverlay}: estado textual, teclado, foco y temperatura.");
                continuar();
            }
        }

        void ContinuarSinTeclado()
        {
            InputSystem.RemoveDevice(tecladoCaptura);
            Application.runInBackground = ejecucionEnSegundoPlano;
            // La lectura térmica anterior puede estar aún en el hilo serie.
            // La marca posterior confirma que ya cruzó la cola antes de medir frescura.
            const string finDetalle = "02:00:00:00:FF:12";
            PuertoSerieSimulado.Fragmentos.Enqueue(TramaICM(finDetalle));
            EsperarEnCaptura(() => conexion.SensoresActivos.ContainsKey(finDetalle), ComprobarTramaInvalida,
                "drenaje de lecturas válidas del detalle");
        }

        void ComprobarTramaInvalida()
        {
            var sensor = Buscar<GestorUI_MoCap>().contenedorPaneles.GetComponentInChildren<Mostrar_dato>();
            VerificarTextoVisible(sensor.datosTexto);
            string estado = sensor.datosTexto.text;
            Exigir((estado == EstadoSegmentoMoCap.EnLinea || estado == EstadoSegmentoMoCap.SinSenal ||
                estado == EstadoSegmentoMoCap.FueraDeLinea) && !sensor.tituloTexto.text.Contains(":") &&
                !sensor.datosTexto.text.Contains("QW") && !sensor.datosTexto.text.Contains("°C"),
                "La tarjeta compacta no muestra un estado textual o conserva datos técnicos.");
            string mac = conexion.configuracionSensores.sensores[5].MacAddress;
            float ultima = conexion.UltimaVezVisto[mac];
            const string marca = "02:00:00:00:FF:10";
            PuertoSerieSimulado.Fragmentos.Enqueue(TramasInvalidas(mac) + TramaICM(marca));
            EsperarEnCaptura(() => conexion.SensoresActivos.ContainsKey(marca), () =>
            {
                Exigir(conexion.UltimaVezVisto[mac] == ultima, "Una trama mal formada renovó una asignación activa.");
                GuardadoCsvSimulado.FallarSiguiente = true;
                PuertoSerieSimulado.FlujoContinuo = null;
                PuertoSerieSimulado.Desconectado = true;
                EsperarEnCaptura(() => GuardadoCsvSimulado.Temporal != null, () =>
                {
                    string temporal = GuardadoCsvSimulado.Temporal;
                    byte[] contenido;
                    try { contenido = File.ReadAllBytes(temporal); }
                    finally { GuardadoCsvSimulado.PermitirPublicacion.Set(); }
                    EsperarEnCaptura(() => grabador.PuedeReintentarGuardado, () => ReintentarTramo(temporal, contenido),
                        "la acción de reintento tras el fallo simulado");
                }, "el CSV temporal del tramo ante desconexión total");
            }, "consumo de las tramas inválidas en un slot que ya tenía señal");
        }

        void ReintentarTramo(string temporal, byte[] contenido)
        {
            using (var csv = new StreamReader(new MemoryStream(contenido)))
            {
                csv.ReadLine();
                var tiempos = new List<float>();
                string fila;
                while ((fila = csv.ReadLine()) != null)
                    tiempos.Add(float.Parse(fila.Split(',')[0], CultureInfo.InvariantCulture));
                int antes = tiempos.FindLastIndex(t => t <= desdeDetalle);
                int despues = tiempos.FindIndex(t => t >= hastaDetalle);
                Exigir(antes >= 0 && despues > antes + 1,
                    "El CSV no conserva muestras antes, durante y después del detalle.");
                float brechaMaxima = 0f;
                for (int i = antes + 1; i <= despues; i++)
                    brechaMaxima = Mathf.Max(brechaMaxima, tiempos[i] - tiempos[i - 1]);
                Exigir(brechaMaxima < 0.25f, "El CSV contiene una pausa durante la prueba del detalle.");
                Debug.Log($"[H-041] CSV {TamanoOverlay}: {despues - antes + 1} filas en el recorrido, " +
                    $"brecha máxima {brechaMaxima * 1000f:F1} ms.");
            }
            VerificarAccion(registro, "Reintentar CSV", new Color32(101, 216, 241, 255));
            Exigir(!File.Exists(temporal) && grabador.RutaSesionGuardada == null &&
                !CompararCaptura().isActiveAndEnabled, "Un CSV incompleto se ofreció para comparar.");
            VerificarPuntero(GameObject.Find("Descartar CSV").GetComponent<Button>());
            VerificarTextoVisible(TextoInicio("Estado de guardado"));
            TomarPNG("reintentar-csv");
            Siguiente(Captura, () =>
            {
                VerificarFocoVisible(registro);
                SometerFoco(registro);
                EsperarEnCaptura(() => CompararCaptura().isActiveAndEnabled && PuertoSerieSimulado.Abiertos == 0,
                    () => CompararTramo(contenido), "el tramo publicado después de reintentar");
            });
        }

        void CompararTramo(byte[] contenido)
        {
            var comparar = CompararCaptura();
            VerificarDisposicionCaptura(comparar);
            VerificarFocoVisible(comparar);
            VerificarAccion(comparar, "Comparar esta sesión", new Color32(101, 216, 241, 255));
            VerificarAccion(registro, "Grabar nueva", new Color32(16, 29, 43, 255));
            MoverFoco(MoveDirection.Up, registro);
            VerificarFocoVisible(registro);
            MoverFoco(MoveDirection.Down, comparar);
            string ruta = grabador.RutaSesionGuardada;
            Exigir(File.Exists(ruta) && contenido.SequenceEqual(File.ReadAllBytes(ruta)) &&
                TextoGuardado().Contains(Path.GetFileName(ruta)) &&
                TextoGuardado().Contains("Tramo guardado") && !grabador.estaGrabando &&
                TextoInicio("Estado de señal").text == "Sin señal · 0/6" && PuertoSerieSimulado.Abiertos == 0,
                "La pérdida de puerto no guardó el tramo o dejó señal anterior visible.");
            string tardio = conexion.configuracionSensores.sensores[5].Nombre.Replace(" ", "_");
            Exigir(!File.ReadLines(ruta).First().Contains(tardio + "_Euler"),
                "La llegada de un sensor después de iniciar cambió las columnas de la toma.");
            VerificarTextoVisible(TextoInicio("Estado de guardado"));
            PuertoSerieSimulado.Desconectado = false;
            TomarPNG("guardada");
            Siguiente(Captura, () =>
            {
                SometerFoco(comparar);
                Siguiente(Comparacion, () =>
                {
                    var destino = Buscar<ComparadorSesionesMoCap>();
                    var perfil = ConfigurarEscenaEjercicio.LeerSeleccion();
                    Exigir(destino.archivoComparar == ruta && destino.inputArchivoComparar.text == ruta &&
                        contenido.SequenceEqual(File.ReadAllBytes(ruta)) &&
                        destino.inputArchivoBase.text == perfil.referenciaCsv.name + ".csv" &&
                        TextoInicio("Archivo de Sesión evaluada").text == Path.GetFileName(ruta) &&
                        TextoInicio("Procedencia de Sesión evaluada").text == "Grabada en esta sesión" &&
                        TextoInicio("Procedencia de Referencia").text == "Demo del perfil: " + perfil.Nombre,
                        "Comparación recibió otro CSV u otro perfil.");
                    Debug.Log($"[H-042] PASS precarga desde Captura {TamanoOverlay}: rutas, bytes y procedencia.");
                    Debug.Log($"[H-023] PASS Connection {TamanoOverlay}");
                    Debug.Log($"[H-038] PASS Captura {TamanoOverlay}: señal, foco, acción principal y CSV.");
                    Pulsar("IrAlMenuPrincipal");
                    Siguiente(Menu, ProbarCapturaParcialPerfil);
                });
            });
        }

    }

    private static void ProbarCapturaParcialPerfil()
    {
        var perfil = ConfigurarEscenaEjercicio.LeerSeleccion();
        Exigir(perfil?.Nombre == "Press banca plano", "El banco parcial perdió el perfil de banca.");
        var casos = new[] { 0, 1, 6, 3 };
        var izquierda = new[] { 0, 2, 3 }; // Cadera #4, brazo izquierdo #2 y antebrazo izquierdo #5.
        const string prefijo = "MoCap_Perfil_Press banca plano_";
        PlayerPrefs.SetString(prefijo + "MapX_Cadera", "-x");
        int caso = 0;
        Pulsar("IrATomarDatos");
        Siguiente(Captura, PrepararCaso);

        void PrepararCaso()
        {
            int cantidad = casos[caso];
            var gestor = Buscar<GestorConfiguracionInicial>();
            var conexion = gestor.sistemaConexion;
            var grabador = Buscar<GrabadorDatosCSV>();
            var filas = gestor.contenedorFilas.GetComponentsInChildren<FilaConfiguracionSensor>();
            var iniciar = GameObject.Find("Gurdar e iniciar").GetComponent<Button>();
            var etiqueta = iniciar.GetComponentInChildren<TMP_Text>();
            var ayuda = TextoInicio("Ayuda de señal en preparación");
            var activos = cantidad == 6 ? Enumerable.Range(0, 6).ToArray() : izquierda.Take(cantidad).ToArray();

            if (cantidad == 3)
            {
                filas[0].inputFieldMac.text = "#4";
                filas[1].inputFieldMac.text = "";
                filas[2].inputFieldMac.text = "#2";
                filas[3].inputFieldMac.text = "#5";
                filas[4].inputFieldMac.text = "ZZ:00:00:00:00:00";
                FalloEdicion(filas[4], "MAC inválida", "#999");
                FalloEdicion(filas[4], "N.º sin registro", "#2");
                FalloEdicion(filas[2], "Duplicada", null);
                filas[4].inputFieldMac.text = "02:00:00:00:51:04"; // Un ajuste válido que queda fuera de línea.
            }

            var slots = gestor.configuracionSensores.sensores;
            var asignaciones = slots.Select((slot, i) =>
            {
                Exigir(filas[i].TryLeerMacConfigurada(out string mac, out _), "El banco tiene una asignación incorrecta.");
                return mac;
            }).ToArray();
            var mapas = slots.Select(slot => (slot.mapX, slot.mapY, slot.mapZ)).ToArray();
            var angulos = new[] { "Hombro_Izq(deg)", "Codo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)" }
                .Take(cantidad == 6 ? 4 : cantidad == 3 ? 2 : 0).ToArray();
            PuertoSerieSimulado.FlujoContinuo = string.Concat(activos.Select(i => TramaICM(asignaciones[i])));
            string accion = cantidad == 1 || cantidad == 3 ? $"Continuar con {cantidad} de 6" : "Guardar e iniciar";
            iniciar.Select();
            EsperarEnCaptura(() => TextoInicio("Señal en preparación").text == $"{cantidad} de 6 en línea" &&
                etiqueta.text == accion, () =>
            {
                VerificarTextoVisible(etiqueta);
                VerificarFocoVisible(iniciar);
                VerificarPuntero(iniciar);
                if (cantidad == 1)
                    Exigir(ayuda.text.Contains("solo telemetría"), "Falta el aviso de telemetría en Preparación.");
                if (cantidad == 3)
                {
                    Exigir(ayuda.text.Contains("Hasta 2 ángulos") && EstadoFila(filas[1]).text == "Sin asignar" &&
                        EstadoFila(filas[4]).text == "Sin señal", "Preparación no distinguió el vacío de un nodo sin señal.");
                    var ver = GameObject.Find("Ver sensores sin señal").GetComponent<Button>();
                    ver.Select();
                    SometerFoco(ver);
                    VerificarFocoVisible(filas[1].inputFieldMac);
                    iniciar.Select();
                    VerificarTextoVisible(ayuda);
                    TomarPNG("h051-preparacion-3-de-6");
                    Siguiente(Captura, Entrar);
                }
                else Entrar();
            }, $"la oferta del perfil con {cantidad} de 6");

            void Entrar()
            {
                SometerFoco(iniciar);
                Siguiente(Captura, VerificarToma);
            }

            void FalloEdicion(FilaConfiguracionSensor fila, string esperado, string siguiente)
            {
                // Validación sin esperar un frame: pulsar debe leer el campo actual y enfocar la fila.
                var previa = MacsGuardadas();
                iniciar.Select();
                SometerFoco(iniciar);
                Exigir(EventSystem.current.currentSelectedGameObject == fila.inputFieldMac.gameObject &&
                    iniciar.isActiveAndEnabled && previa.SequenceEqual(MacsGuardadas()),
                    $"{esperado} no bloqueó la edición ni enfocó la fila.");
                if (siguiente != null) fila.inputFieldMac.text = siguiente;
            }

            string[] MacsGuardadas() =>
                SlotsBanca.Select(slot => PlayerPrefs.GetString(prefijo + "MAC_" + slot, "(default)")).ToArray();

            void VerificarToma()
            {
                var registro = grabador.textoBotonGrabacion.GetComponentInParent<Button>();
                VerificarFocoVisible(registro);
                Exigir(gestor.PerfilAplicado == perfil && grabador.SinCargaExterna &&
                    slots.Select(slot => slot.MacAddress).SequenceEqual(asignaciones) &&
                    slots.Select(slot => (slot.mapX, slot.mapY, slot.mapZ)).SequenceEqual(mapas),
                    "Continuar no conservó el perfil, la carga, las asignaciones o los mapas.");
                if (cantidad == 0)
                {
                    var antes = Directory.GetFiles(Registros());
                    SometerFoco(registro);
                    Exigir(grabador.estaGrabando && grabador.EstadoGrabacion.Contains("Sin señal"),
                        "La toma del perfil no esperó señal.");
                    Siguiente(Captura, () =>
                    {
                        SometerFoco(registro);
                        Siguiente(Captura, () =>
                        {
                            Exigir(TextoGuardado().Contains("Sin muestras") && !CompararCaptura().isActiveAndEnabled &&
                                antes.SequenceEqual(Directory.GetFiles(Registros())),
                                "Una toma sin muestras llegó a publicarse.");
                            AbrirSiguienteCaso();
                        });
                    });
                    return;
                }

                EsperarEnCaptura(() => activos.All(i => conexion.TryObtenerLecturaReciente(asignaciones[i], 0.1f, out _)),
                    () =>
                    {
                        SometerFoco(registro);
                        Exigir(grabador.estaGrabando, $"No se inició la toma con {cantidad} sensores.");
                        double desde = Time.realtimeSinceStartupAsDouble;
                        EsperarEnCaptura(() => Time.realtimeSinceStartupAsDouble - desde >= 0.12, () =>
                        {
                            if (cantidad == 1)
                                Exigir(TextoGuardado().Contains("Solo telemetría"), "La toma de un nodo no avisó Solo telemetría.");
                            SometerFoco(registro);
                            EsperarEnCaptura(() => grabador.RutaSesionGuardada != null && !grabador.Ocupado &&
                                CompararCaptura().isActiveAndEnabled == (angulos.Length > 0), VerificarCsv, "el CSV del perfil");
                        }, "muestras nuevas después de iniciar");
                    }, "tramas frescas de los nodos del perfil");
            }

            void VerificarCsv()
            {
                string ruta = Path.GetFullPath(grabador.RutaSesionGuardada);
                var csv = File.ReadAllLines(ruta);
                var previstas = new[] { "Hombro_Izq(deg)", "Codo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)" };
                var asignados = Enumerable.Range(0, asignaciones.Length).Where(i => !string.IsNullOrEmpty(asignaciones[i]));
                var columnas = new[] { "Tiempo(s)" }.Concat(previstas).Concat(asignados.SelectMany(i =>
                    new[] { "X", "Y", "Z" }.Select(eje => $"{SlotsBanca[i].Replace(' ', '_')}_Euler{eje}(deg)")))
                    .Append("SinCargaExterna").Append("IdContinuidad").Append("ContinuidadV1");
                Exigir(csv.Length > 1 && csv[0].Split(',').SequenceEqual(columnas) &&
                    csv.Skip(1).All(linea => linea.EndsWith(",1")), "El CSV no fijó sus columnas según las asignaciones.");
                var filasCsv = csv.Skip(1).Select(linea => linea.Split(',')).ToArray();
                Exigir(previstas.Where((_, i) => filasCsv.Any(fila => fila[i + 1] != "")).SequenceEqual(angulos),
                    "Se publicaron medidas sin todos los módulos de la articulación.");
                string evidencia = Directory.CreateDirectory(Path.Combine(CarpetaPNG(), "..", "H051")).FullName;
                File.Copy(ruta, Path.Combine(evidencia, $"perfil-{cantidad}-de-6-{TamanoOverlay}.csv"), true);
                if (cantidad != 3)
                {
                    AbrirSiguienteCaso();
                    return;
                }

                Exigir(PlayerPrefs.HasKey(prefijo + "MAC_Pecho") &&
                    PlayerPrefs.GetString(prefijo + "MAC_Pecho") == "" &&
                    PlayerPrefs.GetString(prefijo + "MAC_Brazo Derecho") == asignaciones[4] &&
                    PlayerPrefs.GetString(prefijo + "MapX_Cadera") == mapas[0].Item1,
                    "No se conservaron el vacío explícito, el ajuste fuera de línea y el mapa persistente.");
                byte[] contenido = File.ReadAllBytes(ruta);
                PuertoSerieSimulado.FlujoContinuo = null;
                CompararCaptura().Select();
                SometerFoco(CompararCaptura());
                Siguiente(Comparacion, () =>
                {
                    var destino = Buscar<ComparadorSesionesMoCap>();
                    Exigir(destino.archivoComparar == ruta && destino.inputArchivoComparar.text == ruta &&
                        File.ReadAllBytes(ruta).SequenceEqual(contenido) && ConfigurarEscenaEjercicio.LeerSeleccion() == perfil &&
                        destino.inputArchivoBase.text == perfil.referenciaCsv.name + ".csv" &&
                        TextoInicio("Procedencia de Referencia").text == "Demo del perfil: " + perfil.Nombre,
                        "La comparación parcial no recibió el perfil, su referencia y los bytes del CSV exacto.");
                    SometerComparacion("Iniciar comparación");
                    EsperarAnalisis(() =>
                    {
                        var cobertura = TextoInicio("Cobertura del resultado");
                        Exigir(cobertura.text.Contains("2 de 4"), "DTW no informó 2 de 4 series comparables.");
                        VerificarTextoVisible(cobertura);
                        File.WriteAllText(Path.Combine(evidencia, $"DTW-{TamanoOverlay}.txt"), destino.textResultados.text);
                        TomarPNG("h051-cobertura-2-de-4");
                        Siguiente(Comparacion, () =>
                        {
                            Pulsar("IrAlMenuPrincipal");
                            Siguiente(Menu, VerificarPersistencia);
                        });
                    });
                });

                void VerificarPersistencia()
                {
                    Pulsar("IrATomarDatos");
                    Siguiente(Captura, () =>
                    {
                        var reabierto = Buscar<GestorConfiguracionInicial>();
                        Exigir(reabierto.PerfilAplicado == perfil &&
                            reabierto.configuracionSensores.sensores.Select(slot => slot.MacAddress).SequenceEqual(asignaciones) &&
                            reabierto.configuracionSensores.sensores.Select(slot => (slot.mapX, slot.mapY, slot.mapZ)).SequenceEqual(mapas),
                            "Reabrir Preparación no recuperó las asignaciones y los mapas del perfil parcial.");
                        Debug.Log($"[H-051] PASS perfil parcial {TamanoOverlay}: 0/1/3/6, foco, CSV, DTW 2 de 4 y persistencia.");
                        Pulsar("IrAlMenuPrincipal");
                        Siguiente(Menu, ProbarManualOverlay);
                    });
                }
            }
        }

        void AbrirSiguienteCaso()
        {
            PuertoSerieSimulado.FlujoContinuo = null;
            caso++;
            Pulsar("RegresarAConfiguracion");
            Siguiente(Captura, PrepararCaso);
        }
    }

    private static void VerificarAccion(Button boton, string accion, Color color)
    {
        var rotulo = boton.GetComponentInChildren<TMP_Text>();
        Exigir(boton.IsInteractable() && rotulo.text == accion && boton.image.color == color,
            $"La acción {accion} no tiene la jerarquía esperada.");
        VerificarTextoVisible(rotulo);
        VerificarPuntero(boton);
    }

    private static string TramasInvalidas(string mac) =>
        $"[STATS] bytes\n{{{mac},0,0,1,0,0,0,basura}}\n{{{mac},0,0,1,0,0,0,20,10}}\n" +
        $"{{{mac},500,0,0,1,0,0,0,20,10,30,25,9}}\n{{{mac},0.1,0,0,1,0,0,0,20,10,30,25}}\n" +
        $"{{{mac},500,NaN,0,1,0,0,0,20,10,30,25}}\n{{{mac},1,0,0,0}}basura\n" +
        $"{{\"mac\":\"{mac}\"}}\n{{\"mac\":\"{mac}\",\"qw\":1,\"extra\":0}}\n" +
        $"{{\"mac\":\"{mac}\",\"qw\":1,\"qw\":0}}\n{{\"mac\":\"{mac}\",\"qw\":1,}}\n" +
        $"{{\"mac\":\"{mac}\",\"qw\":\"1\"}}\n{{\"mac\":\"{mac}\",\"qw\":01}}\n" +
        $"{{\"mac\":\"{mac}\",\"qw\":1e99}}\n{{\"mac\":\"{mac}\",\"ax\":0,\"ay\":0,\"az\":1,\"gx\":0,\"gy\":0}}\n";

    private static void ProbarManualOverlay()
    {
        ConfigurarEscenaEjercicio.GuardarSeleccion(null);
        Pulsar("IrATomarDatos");
        Siguiente(Captura, () =>
        {
            VerificarPreparacion(13);
            Exigir(TextoInicio("Ejercicio de preparación").text == "Configuración manual", "Falta el modo manual.");
            TomarPNG("manual");
            Siguiente(Captura, () =>
            {
                var gestor = Buscar<GestorConfiguracionInicial>();
                var filas = gestor.contenedorFilas.GetComponentsInChildren<FilaConfiguracionSensor>();
                string primera = filas[0].inputFieldMac.text;
                string segunda = filas[1].inputFieldMac.text;
                filas[0].inputFieldMac.text = "02:00:00:00:FE:11";
                filas[1].inputFieldMac.text = "0200.0000.fe11";
                EsperarEnCaptura(() => EstadoFila(filas[0]).text == "Duplicada" &&
                    EstadoFila(filas[1]).text == "Duplicada", () =>
                {
                    Pulsar("GuardarCambiosEIniciar");
                    Exigir(EstadoFila(filas[0]).isActiveAndEnabled && EstadoFila(filas[1]).isActiveAndEnabled &&
                        EventSystem.current.currentSelectedGameObject == filas[0].inputFieldMac.gameObject,
                        "El modo manual guardó dos filas con la misma MAC ajena al inventario.");
                    VerificarTextoVisible(EstadoFila(filas[1]));
                    filas[0].inputFieldMac.text = primera;
                    filas[1].inputFieldMac.text = "";
                    EsperarEnCaptura(() => EstadoFila(filas[1]).text == "Sin asignar", IniciarManual,
                        "el slot manual vacío opcional");
                }, "la MAC manual duplicada");

                void IniciarManual()
                {
                    filas[1].inputFieldMac.text = segunda;
                    Pulsar("GuardarCambiosEIniciar");
                    Siguiente(Captura, ProbarCierreEntreEscenas);
                }
            });
        });
    }

    private static void ProbarCierreEntreEscenas()
    {
        VerificarAvatarCaptura();
        VerificarPuntero(GameObject.Find("BotonReiniciar").GetComponent<Button>());
        var conexionAnterior = Buscar<Conexion>();
        string puerto = conexionAnterior.portName;
        PuertoSerieSimulado.DemorarSiguienteApertura = true;
        int aperturasPublicadas = 0;
        Application.logMessageReceived += ContarApertura;
        var reintentar = GameObject.Find("Reintentar puerto").GetComponent<Button>();
        reintentar.Select();
        SometerFoco(reintentar);
        EsperarEnCaptura(() => PuertoSerieSimulado.AperturaIniciada.IsSet, () =>
        {
            int intentos = PuertoSerieSimulado.Intentos.Count;
            Pulsar("RegresarAConfiguracion");
            EsperarEnCaptura(() => Buscar<Conexion>() != conexionAnterior, () =>
            {
                PuertoSerieSimulado.PermitirApertura.Set();
                EsperarEnCaptura(() => PuertoSerieSimulado.CierreIniciado.IsSet, () =>
                {
                    float inicio = Time.realtimeSinceStartup;
                    EsperarEnCaptura(() => Time.realtimeSinceStartup - inicio >= 0.75f, () =>
                    {
                        var gestor = Buscar<GestorConfiguracionInicial>();
                        Exigir(PuertoSerieSimulado.Intentos.Count == intentos && PuertoSerieSimulado.Abiertos == 1 &&
                            aperturasPublicadas == 0 && gestor.textoEstado.text.Contains($"Abriendo {puerto}"),
                            "La nueva escena compitió por el COM o publicó el éxito de la apertura cancelada.");
                        PuertoSerieSimulado.PermitirCierre.Set();
                        EsperarEnCaptura(() => gestor.textoEstado.text.Contains("Esperando tramas válidas"), () =>
                        {
                            Application.logMessageReceived -= ContarApertura;
                            Exigir(PuertoSerieSimulado.Intentos.Count == intentos + 1 && aperturasPublicadas == 1 &&
                                PuertoSerieSimulado.Abiertos == 1 && gestor.inputPuertoCOM.text == puerto,
                                "La nueva escena no abrió una sola vez el mismo COM después del cierre.");
                            Debug.Log($"[H-023] PASS cierre entre escenas, demora ≥750 ms ({TamanoOverlay})");
                            TerminarOverlay(gestor);
                        }, "la nueva conexión después de liberar el COM");
                    }, "el cierre retenido por más de 750 ms");
                }, "la liberación del intento descartado");
            }, "la nueva instancia de Captura");
        }, "la apertura demorada que se cancela al reiniciar");

        void ContarApertura(string mensaje, string pila, LogType tipo)
        {
            if (mensaje.StartsWith($"[SISTEMA CONEXION] Conectado exitosamente en {puerto} ", StringComparison.Ordinal))
                aperturasPublicadas++;
        }
    }

    private static void TerminarOverlay(GestorConfiguracionInicial gestor)
    {
        VerificarFocoVisible(gestor.inputPuertoCOM);
        ValidarPNG();
        var ventana = VerificarBotonVentana();
        int esperado = Screen.fullScreen && Screen.fullScreenMode != FullScreenMode.Windowed ? 1 : 0;
        ventana.Select();
        SometerFoco(ventana);
        Exigir(PlayerPrefs.GetInt("MoCap_ModoVentana", -1) == esperado,
            "El botón de ventana no conservó la acción global y su preferencia.");
        Debug.Log($"[H-022] PASS Overlay {TamanoOverlay}: preparación, ejes, avatar, registro, comparador y regreso.");
        if (!OmitirMontaje)
            Debug.Log($"[H-025] PASS Captura {TamanoOverlay}: ayudas, guardar y cancelar en ambos orígenes, calibración y teclado.");
        Terminar(0);
    }

    private static string CarpetaPNG() => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "H022-PNG"));

    private static void TomarPNG(string estado)
    {
        Directory.CreateDirectory(CarpetaPNG());
        ScreenCapture.CaptureScreenshot(Path.Combine(CarpetaPNG(), $"{estado}-{TamanoOverlay}.png"));
    }

    private static void TomarFotogramaVideo()
    {
        var camara = Camera.main;
        var anterior = RenderTexture.active;
        var video = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
        var png = new Texture2D(video.width, video.height, TextureFormat.RGB24, false);
        try
        {
            camara.targetTexture = video;
            camara.Render();
            RenderTexture.active = video;
            var fotograma = new Rect(0, 0, video.width, video.height);
            Exigir(Contiene(fotograma, ProyectarAvatar(camara)), "El avatar quedó cortado en el encuadre de vídeo.");
            png.ReadPixels(fotograma, 0, 0);
            png.Apply();
            Directory.CreateDirectory(CarpetaPNG());
            File.WriteAllBytes(Path.Combine(CarpetaPNG(), $"fotograma-{TamanoOverlay}.png"), png.EncodeToPNG());
        }
        finally
        {
            camara.targetTexture = null;
            RenderTexture.active = anterior;
            RenderTexture.ReleaseTemporary(video);
            UnityEngine.Object.Destroy(png);
        }
    }

    private static void ValidarPNG()
    {
        var estados = new[] { "preparacion", "preparacion-sin-senal", "preparacion-atajo", "preparacion-completa",
            "ejes", "captura", "parcial", "grabando", "detalle-sensor", "detalle-sensor-temperatura",
            "detalle-sensor-cerrado", "reintentar-csv", "guardada", "manual" };
        var estadosMontaje = new[] { "montaje-sin-senal", "montaje-centrado", "montaje-movimiento" };
        foreach (string estado in OmitirMontaje ? estados : estados.Concat(estadosMontaje))
        {
            string ruta = Path.Combine(CarpetaPNG(), $"{estado}-{TamanoOverlay}.png");
            var imagen = new Texture2D(2, 2);
            bool valida = File.Exists(ruta) && imagen.LoadImage(File.ReadAllBytes(ruta)) &&
                imagen.width == resolucionOverlay.x && imagen.height == resolucionOverlay.y;
            UnityEngine.Object.Destroy(imagen);
            Exigir(valida, $"No se produjo el PNG de tamaño nativo: {ruta}.");
        }
    }
}
