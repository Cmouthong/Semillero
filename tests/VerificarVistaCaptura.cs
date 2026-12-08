using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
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
        Exigir(EventSystem.current.currentSelectedGameObject == control.gameObject &&
            control.targetGraphic.GetComponents<Outline>().Any(contorno => contorno.enabled &&
                contorno.effectColor == (Color)new Color32(101, 216, 241, 255)),
            $"El foco de {control.name} no tiene el contorno cian visible.");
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
        Exigir(!ControladorModoVentana.Instancia.mostrarBotonEnPantalla,
            "El botón flotante original sigue cubriendo los controles de Captura.");
        return boton;
    }

    private static void VerificarAvatarCaptura()
    {
        Canvas.ForceUpdateCanvases();
        var camara = Camera.main;
        var controles = RectEnPantalla(GameObject.Find("Resumen de sesión").GetComponent<RectTransform>());
        var vistas = RectEnPantalla(GameObject.Find("Vistas del avatar").GetComponent<RectTransform>());
        var area = ProyectarAvatar(camara);
        Exigir(camara.rect == new Rect(0, 0, 1, 1) && camara.targetTexture == null &&
            Contiene(camara.pixelRect, area) && area.height >= camara.pixelHeight * 0.26f &&
            !area.Overlaps(controles) && !area.Overlaps(vistas),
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
            TomarPNG("preparacion");
            // El escritorio de la prueba queda inactivo. Enruta el teclado al Player sin cambiar el asset.
            ejecucionEnSegundoPlano = Application.runInBackground;
            Application.runInBackground = true;
            var ajustesPrueba = UnityEngine.Object.Instantiate(InputSystem.settings);
            ajustesPrueba.hideFlags = HideFlags.HideAndDontSave;
            ajustesPrueba.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            ajustesPrueba.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings = ajustesPrueba;
            tecladoCaptura = InputSystem.AddDevice<Keyboard>();
            tecladoCaptura.MakeCurrent();
            var mac = gestor.contenedorFilas.GetComponentInChildren<FilaConfiguracionSensor>().inputFieldMac;
            VerificarEdicionSinAtajos(gestor.inputPuertoCOM, () =>
                VerificarEdicionSinAtajos(mac, ProbarEjesDesdePreparacion));
        });
    }

    private static void VerificarEdicionSinAtajos(TMP_InputField campo, Action continuar)
    {
        campo.ActivateInputField();
        Siguiente(Captura, () =>
        {
            Exigir(campo.isFocused, $"El campo {campo.name} no entró en edición.");
            var rotacion = Camera.main.transform.rotation;
            EnviarTeclas(new[] { Key.Digit1, Key.UpArrow }, () =>
            {
                Exigir(Quaternion.Angle(rotacion, Camera.main.transform.rotation) < 0.1f &&
                    campo.isFocused && EventSystem.current.currentSelectedGameObject == campo.gameObject,
                    $"El atajo de cámara interrumpió la edición de {campo.name}.");
                campo.DeactivateInputField();
                continuar();
            });
        });
    }

    private static void ProbarEjesDesdePreparacion()
    {
        var gestor = Buscar<GestorConfiguracionInicial>();
        var entrada = gestor.contenedorFilas.GetComponentInChildren<FilaConfiguracionSensor>().inputFieldMac;
        const string macPrueba = "02:00:00:00:00:22";
        entrada.text = macPrueba;
        var abrir = GameObject.Find("Ajustar ejes").GetComponent<Button>();
        abrir.Select();
        SometerFoco(abrir);
        Siguiente(Captura, () =>
        {
            var rotacion = Camera.main.transform.rotation;
            EventSystem.current.SetSelectedGameObject(null);
            EnviarTeclas(new[] { Key.Digit1, Key.UpArrow }, () =>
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
                Exigir(entrada.text == macPrueba &&
                    PlayerPrefs.GetString("MoCap_Perfil_Press banca plano_MapX_Cadera") == "-x",
                    "Volver de Ejes perdió una MAC pendiente o no guardó el eje en el perfil.");
                var iniciar = GameObject.Find("Gurdar e iniciar").GetComponent<Button>();
                iniciar.Select();
                SometerFoco(iniciar);
                Siguiente(Captura, ProbarAtajosCaptura);
            });
        }
    }

    private static void EnviarTeclas(Key[] teclas, Action comprobar)
    {
        bool procesadas = false;
        InputSystem.onBeforeUpdate += PonerEnCola;
        InputSystem.onAfterUpdate += ComprobarEstadoPlayer;
        Siguiente(Captura, () =>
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
        ProbarVista(0);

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
                        InputSystem.RemoveDevice(tecladoCaptura);
                        Application.runInBackground = ejecucionEnSegundoPlano;
                        Debug.Log("[H-022] PASS teclado real: 1–4, flechas con y sin foco, bloqueo en Preparación y Ejes.");
                        ProbarControlesOverlay();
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

    private static void ProbarControlesOverlay()
    {
        var grabador = Buscar<GrabadorDatosCSV>();
        var registro = grabador.textoBotonGrabacion.GetComponentInParent<Button>();
        var conexion = Buscar<Conexion>();
        VerificarAvatarCaptura();
        VerificarPuntero(registro);
        VerificarBotonVentana();
        VerificarTextoVisible(TextoInicio("Paso Captura"));
        VerificarTextoVisible(GameObject.Find("Izquierda").GetComponentInChildren<TMP_Text>());
        VerificarFocoVisible(registro);
        Rect posicion = RectEnPantalla((RectTransform)registro.transform);
        Exigir(TextoInicio("Estado de señal").text == "Sin señal · 0/6", "Falta el aviso sin señal.");
        TomarFotogramaVideo();
        TomarPNG("captura");
        SometerFoco(registro);
        Siguiente(Captura, () =>
        {
            Exigir(TextoGuardado().Contains("Sin señal") && !CompararCaptura().isActiveAndEnabled,
                "El intento sin señal mostró comparación.");
            foreach (var slot in conexion.configuracionSensores.sensores) InyectarTrama(conexion, slot.MacAddress);
            SometerFoco(registro);
            Siguiente(Captura, () =>
            {
                Exigir(TextoInicio("Estado de señal").text == "En línea · 6/6" &&
                    grabador.textoBotonGrabacion.text == "Detener" &&
                    posicion == RectEnPantalla((RectTransform)registro.transform),
                    "Cambió la posición del botón o no reflejó grabación con todos los sensores.");
                SometerFoco(registro);
                Siguiente(Captura, () =>
                {
                    var comparar = CompararCaptura();
                    VerificarDisposicionCaptura(comparar);
                    VerificarFocoVisible(comparar);
                    var sensor = Buscar<GestorUI_MoCap>().contenedorPaneles.GetComponentInChildren<Mostrar_dato>();
                    VerificarTextoVisible(sensor.datosTexto);
                    Exigir(sensor.datosTexto.textInfo.characterInfo.Take(sensor.datosTexto.textInfo.characterCount)
                        .Any(caracter => caracter.character == '°' && caracter.isVisible),
                        "La tarjeta de señal recortó la temperatura.");
                    string ruta = grabador.RutaSesionGuardada;
                    Exigir(File.Exists(ruta) && TextoGuardado().Contains(Path.GetFileName(ruta)), "Falta el CSV guardado.");
                    TomarPNG("guardada");
                    Siguiente(Captura, () =>
                    {
                        SometerFoco(comparar);
                        Siguiente(Comparacion, () =>
                        {
                            var destino = Buscar<ComparadorSesionesMoCap>();
                            Exigir(destino.archivoComparar == ruta &&
                                destino.inputArchivoBase.text == ConfigurarEscenaEjercicio.LeerSeleccion().referenciaCsv.name + ".csv",
                                "Comparación recibió otro CSV u otro perfil.");
                            Pulsar("IrAlMenuPrincipal");
                            Siguiente(Menu, ProbarManualOverlay);
                        });
                    });
                });
            });
        });
    }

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
                Pulsar("GuardarCambiosEIniciar");
                Siguiente(Captura, () =>
                {
                    VerificarAvatarCaptura();
                    VerificarPuntero(GameObject.Find("BotonReiniciar").GetComponent<Button>());
                    Pulsar("RegresarAConfiguracion");
                    Siguiente(Captura, () =>
                    {
                        VerificarFocoVisible(Buscar<GestorConfiguracionInicial>().inputPuertoCOM);
                        ValidarPNG();
                        var ventana = VerificarBotonVentana();
                        int esperado = Screen.fullScreen && Screen.fullScreenMode != FullScreenMode.Windowed ? 1 : 0;
                        ventana.Select();
                        SometerFoco(ventana);
                        Exigir(PlayerPrefs.GetInt("MoCap_ModoVentana", -1) == esperado,
                            "El botón de ventana no conservó la acción global y su preferencia.");
                        Debug.Log($"[H-022] PASS Overlay {TamanoOverlay}: preparación, ejes, avatar, registro, comparador y regreso.");
                        Terminar(0);
                    });
                });
            });
        });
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
        foreach (string estado in new[] { "preparacion", "ejes", "captura", "guardada", "manual" })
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
