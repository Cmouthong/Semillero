using System;
using System.Globalization;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public static partial class VerificarPerfilEjercicio
{
    private const string PerfilH065 = "Guía angular sintética";
    private static readonly bool GuiaAngularH065 = Environment.GetCommandLineArgs().Contains("-mocapGuiaAngular");

    private static void PrepararGuiaAngularH065()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.SetString("MoCap_COM", PuertoSerieSimulado.Alternativo);
        string ruta = $"{CarpetaPerfiles}/Guia angular H065.asset";
        if (AssetDatabase.LoadAssetAtPath<PerfilEjercicio>(ruta) == null)
            Exigir(AssetDatabase.CopyAsset($"{CarpetaPerfiles}/Press banca plano.asset", ruta),
                "No se pudo crear el perfil sintético.");
        var perfil = AssetDatabase.LoadAssetAtPath<PerfilEjercicio>(ruta);
        var serializado = new SerializedObject(perfil);
        serializado.FindProperty("nombre").stringValue = PerfilH065;
        var rangos = serializado.FindProperty("rangosGuiaAngular");
        rangos.arraySize = 5;
        Rango(0, ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Ida, 89.999f, 90.001f);
        Rango(1, ColumnaAngular.HombroIzquierda, FaseGuiaAngular.Ida, 33, 44);
        Rango(2, ColumnaAngular.RodillaDerecha, FaseGuiaAngular.Ida, 55, 66);
        Rango(3, ColumnaAngular.CodoDerecha, FaseGuiaAngular.Ida, 178.999f, 179.001f);
        Rango(4, ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Vuelta, 99, 111);
        serializado.ApplyModifiedPropertiesWithoutUndo();
        Exigir(perfil.TryObtenerGuiaAngular(out var guia, out _) && guia.Count == 5, "No se deserializó la guía sintética.");

        Rango(4, ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Ida, 99, 111);
        serializado.ApplyModifiedPropertiesWithoutUndo();
        Exigir(!perfil.TryObtenerGuiaAngular(out guia, out var error) && guia.Count == 0 &&
            error.Contains("fila 5") && error.Contains("duplicado"), "Un asset inválido dejó rangos activos.");
        Rango(4, ColumnaAngular.CodoIzquierda, FaseGuiaAngular.Vuelta, 99, 111);
        serializado.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();

        void Rango(int indice, ColumnaAngular serie, FaseGuiaAngular fase, float minimo, float maximo)
        {
            var fila = rangos.GetArrayElementAtIndex(indice);
            fila.FindPropertyRelative("articulacion").intValue = (int)serie;
            fila.FindPropertyRelative("fase").intValue = (int)fase;
            fila.FindPropertyRelative("minimo").floatValue = minimo;
            fila.FindPropertyRelative("maximo").floatValue = maximo;
        }
    }

    private static void ProbarGuiaAngularH065()
    {
        PrepararTeclado();
        string carpeta = Directory.CreateDirectory(Path.Combine(CarpetaPNG(), "..", "H065-CSV")).FullName;
        string cabeceraGuia = null;
        AbrirCaptura(PerfilH065, VerificarGuia);

        void AbrirCaptura(string nombre, Action<GrabadorDatosCSV, string[]> verificar)
        {
            var perfil = ConfigurarEscenaEjercicio.CargarCatalogo().Single(p => p.Nombre == nombre);
            ConfigurarEscenaEjercicio.GuardarSeleccion(perfil);
            ConfigurarEscenaEjercicio.CambiarCarga(true);
            Pulsar("IrATomarDatos");
            Siguiente(Captura, () =>
            {
                var gestor = Buscar<GestorConfiguracionInicial>();
                Exigir(gestor.PerfilAplicado == perfil, "Preparación no aplicó el perfil solicitado.");
                var grabador = Buscar<GrabadorDatosCSV>();
                var macs = gestor.configuracionSensores.sensores.Select(slot => slot.MacAddress).ToArray();
                Exigir(macs.Length == 6 && macs.All(PerfilEjercicio.EsMacValida), "Asignaciones sintéticas inválidas.");
                Emitir(macs);
                var iniciar = GameObject.Find("Gurdar e iniciar").GetComponent<Button>();
                EsperarEnCaptura(() => TextoInicio("Señal en preparación").text == "6 de 6 en línea", () =>
                {
                    iniciar.Select();
                    SometerFoco(iniciar);
                    Siguiente(Captura, () => verificar(grabador, macs));
                }, "señal completa de Preparación");
            });
        }

        void VerificarGuia(GrabadorDatosCSV grabador, string[] macs)
        {
            Exigir(GameObject.Find("Guía angular") == null && Screen.width == resolucionOverlay.x &&
                Screen.height == resolucionOverlay.y, "Guía visible inicialmente o resolución efectiva incorrecta.");
            var registro = grabador.textoBotonGrabacion.GetComponentInParent<Button>();
            VerificarFocoVisible(registro);
            VerificarAvatarCaptura();
            var alternar = GameObject.Find("Ángulos (F9)").GetComponent<Button>();
            VerificarPuntero(alternar);
            alternar.Select();
            EnviarTeclas(new[] { Key.F9 }, () =>
            {
                var elegir = GameObject.Find("Elegir fase").GetComponent<Button>();
                Exigir(Objetivo(1).text == "Sin fase elegida" && Lectura(1).text == "" &&
                    !EtiquetaActiva("Codo_Izq"), "F9 infirió una fase o dibujó una lectura sin selección.");
                VerificarPanel();
                EnviarTeclas(new[] { Key.Tab }, () =>
                {
                    VerificarFocoVisible(elegir);
                    EnviarTeclas(new[] { Key.Enter }, () => VerificarIda(elegir));
                });
            });

            void VerificarIda(Button elegir)
            {
                Exigir(Objetivo(1).text == "Codo Izq · Rango" && Lectura(1).text.StartsWith("Lectura:") &&
                    Lectura(2).text.StartsWith("Lectura:") &&
                    EtiquetaActiva("Codo_Izq") && !EtiquetaActiva("Rodilla_Der"),
                    $"Ida no presentó cobertura completa: {Objetivo(1).text}, {Lectura(1).text}; {Objetivo(2).text}, {Lectura(2).text}.");
                VerificarRango(1, "89.999°–90.001°");
                Exigir(!RectRotuloAngular("Hombro_Izq").Overlaps(RectRotuloAngular("Codo_Izq")),
                    "Los rótulos 3D del hombro y el codo izquierdos se solapan en la pose sintética.");
                TomarPNG("h065-intervalo");
                var pagina = GameObject.Find("Más objetivos").GetComponent<Button>();
                EnviarTeclas(new[] { Key.Tab }, () =>
                {
                    VerificarFocoVisible(pagina);
                    EnviarTeclas(new[] { Key.Enter }, () =>
                    {
                        Exigir(Objetivo(1).text == "Rodilla Der · Rango" && Lectura(1).text == "Sin señal" &&
                            Objetivo(2).text == "Codo Der · Rango" && Lectura(2).text.StartsWith("Lectura:"),
                            $"La segunda página no distinguió ausencia y cobertura: {Objetivo(1).text}, {Lectura(1).text}; {Objetivo(2).text}, {Lectura(2).text}.");
                        VerificarTextoVisible(Lectura(1));
                        VerificarRango(2, "178.999°–179.001°");
                        EnviarTeclas(new[] { Key.LeftShift, Key.Tab }, () =>
                        {
                            VerificarFocoVisible(elegir);
                            EnviarTeclas(new[] { Key.Enter }, VerificarVuelta);
                        });
                    });
                });
            }

            void VerificarVuelta()
            {
                Exigir(Rango(1).text == "99°–111°" && Objetivo(2).text == "" &&
                    Lectura(1).text.StartsWith("Lectura:") && !EtiquetaActiva("Hombro_Izq"),
                    "El cambio de fase conservó objetivos o geometrías de Ida.");
                VerificarPanel();
                TomarPNG("h065-completa");
                GuardarCsv(grabador, "con-guia", cabecera =>
                {
                    cabeceraGuia = cabecera;
                    Emitir(new[] { macs[2] });
                    EsperarEnCaptura(() => Lectura(1).text == "Cobertura parcial", VerificarParcial, "cobertura parcial");
                });
            }

            void VerificarParcial()
            {
                Exigir(!EtiquetaActiva("Codo_Izq") && Rango(1).text == "99°–111°",
                    "La pérdida de un segmento dejó visible una medición o borró el rango.");
                VerificarTextoVisible(Lectura(1));
                TomarPNG("h065-parcial");
                PuertoSerieSimulado.FlujoContinuo = null;
                EsperarEnCaptura(() => Lectura(1).text == "Sin señal", () =>
                {
                    Exigir(!EtiquetaActiva("Codo_Izq") && Rango(1).text == "99°–111°",
                        "La pose congelada quedó etiquetada como lectura.");
                    VerificarTextoVisible(Lectura(1));
                    TomarPNG("h065-ausente");
                    // ScreenCapture escribe al renderizar un fotograma posterior.
                    Siguiente(Captura, () =>
                    {
                        GameObject.Find("Elegir fase").GetComponent<Button>().Select();
                        EnviarTeclas(new[] { Key.F9 }, () =>
                        {
                            VerificarFocoVisible(alternar);
                            Exigir(GameObject.Find("Guía angular") == null, "F9 no ocultó la guía.");
                            VerificarAvatarCaptura();
                            VolverAlMenu(() => AbrirCaptura("Press banca plano", VerificarLegado));
                        });
                    });
                }, "ausencia de señal en la serie");
            }
        }

        void VerificarLegado(GrabadorDatosCSV grabador, string[] _)
        {
            Exigir(GameObject.Find("Ángulos (F9)") == null && GameObject.Find("Guía angular") == null,
                "El perfil sin objetivos recibió controles de guía.");
            VerificarAvatarCaptura();
            EnviarTeclas(new[] { Key.F9 }, () =>
            {
                Exigir(GameObject.Find("Guía angular") == null &&
                    grabador.animator.GetComponent<SuperposicionAngulosArticulares>() == null,
                    "F9 creó la guía en un perfil legado.");
                TomarPNG("h065-sin-objetivos");
                GuardarCsv(grabador, "sin-guia", cabecera =>
                {
                    Exigir(cabecera == cabeceraGuia, "La guía cambió la cabecera del CSV.");
                    PuertoSerieSimulado.FlujoContinuo = null;
                    VolverAlMenu(VerificarManual);
                });
            });
        }

        void VerificarManual()
        {
            ConfigurarEscenaEjercicio.GuardarSeleccion(null);
            Pulsar("IrATomarDatos");
            Siguiente(Captura, () =>
            {
                var iniciar = GameObject.Find("Gurdar e iniciar").GetComponent<Button>();
                iniciar.Select();
                SometerFoco(iniciar);
                Siguiente(Captura, () => EnviarTeclas(new[] { Key.F9 }, () =>
                {
                    Exigir(GameObject.Find("Ángulos (F9)") == null && GameObject.Find("Guía angular") == null &&
                        GameObject.Find("Montaje de sensores") != null, "El modo manual cambió de aspecto o activó la guía.");
                    VerificarAvatarCaptura();
                    TomarPNG("h065-manual");
                    Siguiente(Captura, () =>
                    {
                        Debug.Log($"[H-065] PASS Guia angular {TamanoOverlay}: fase, foco, cobertura, modo manual y contrato CSV.");
                        Terminar(0);
                    });
                }));
            });
        }

        void VolverAlMenu(Action continuar)
        {
            Pulsar("RegresarAConfiguracion");
            Siguiente(Captura, () =>
            {
                Pulsar("IrAlMenuPrincipal");
                Siguiente(Menu, continuar);
            });
        }

        void GuardarCsv(GrabadorDatosCSV grabador, string caso, Action<string> continuar)
        {
            var boton = grabador.textoBotonGrabacion.GetComponentInParent<Button>();
            boton.Select();
            SometerFoco(boton);
            Exigir(grabador.estaGrabando, $"No se inició la grabación {caso}.");
            double desde = Time.realtimeSinceStartupAsDouble;
            EsperarEnCaptura(() => Time.realtimeSinceStartupAsDouble - desde >= 0.12, () =>
            {
                SometerFoco(boton);
                EsperarEnCaptura(() => grabador.RutaSesionGuardada != null && !grabador.Ocupado, () =>
                {
                    string ruta = grabador.RutaSesionGuardada;
                    var csv = File.ReadAllLines(ruta);
                    var columnas = new[] { "Tiempo(s)", "Hombro_Izq(deg)", "Codo_Izq(deg)", "Hombro_Der(deg)", "Codo_Der(deg)" }
                        .Concat(SlotsBanca.SelectMany(slot => new[] { "X", "Y", "Z" }.Select(eje =>
                             $"{slot.Replace(' ', '_')}_Euler{eje}(deg)"))).Append("SinCargaExterna")
                         .Append("IdContinuidad").Append("ContinuidadV1").ToArray();
                    Exigir(csv.Length > 1 && csv[0].Split(',').SequenceEqual(columnas) && csv.Skip(1).All(linea =>
                    {
                        var celdas = linea.Split(',');
                         return celdas.Length == columnas.Length && celdas[0] != "" && celdas[^3] == "1" &&
                             Guid.TryParseExact(celdas[^2], "N", out _) && celdas[^1] == "1" &&
                             celdas.Take(celdas.Length - 2).All(celda => celda == "" ||
                                 (float.TryParse(celda, NumberStyles.Float, CultureInfo.InvariantCulture, out float valor) &&
                                  !float.IsInfinity(valor) && !float.IsNaN(valor)));
                    }), $"El CSV {caso} dejó de cumplir el contrato nominal.");
                    File.Copy(ruta, Path.Combine(carpeta, $"{caso}-{TamanoOverlay}.csv"), true);
                    continuar(csv[0]);
                }, $"el CSV {caso}");
            }, $"muestras nuevas de {caso}");
        }

        void VerificarPanel()
        {
            Canvas.ForceUpdateCanvases();
            var panel = GameObject.Find("Guía angular").GetComponent<RectTransform>();
            var controles = RectEnPantalla(GameObject.Find("Resumen de sesión").GetComponent<RectTransform>());
            var estado = RectEnPantalla(panel);
            Exigir(Contiene(Camera.main.pixelRect, estado) && !estado.Overlaps(controles) &&
                !estado.Overlaps(ProyectarAvatar(Camera.main)), "La guía tapa el avatar o el panel de sesión.");
            var elegir = GameObject.Find("Elegir fase").GetComponent<Button>();
            VerificarPuntero(elegir);
            Color fondo = panel.GetComponent<Image>().color;
            VerificarContrasteBoton(elegir, fondo);
            VerificarTextoVisible(TextoInicio("Alcance de guía"));
            VerificarTextoVisible(Objetivo(1));
            Contraste("objetivo angular", Objetivo(1).color, fondo, 4.5f);
            Contraste("estado de lectura angular", Lectura(1).color, fondo, 4.5f);
        }

        static TMP_Text Objetivo(int fila) => TextoInicio($"Objetivo angular {fila}");
        static TMP_Text Rango(int fila) => TextoInicio($"Rango angular {fila}");
        static TMP_Text Lectura(int fila) => TextoInicio($"Lectura angular {fila}");
        static Rect RectRotuloAngular(string id)
        {
            var texto = GameObject.Find($"Ang_{id}").GetComponentInChildren<TextMeshPro>();
            texto.ForceMeshUpdate();
            var limites = texto.textBounds;
            var minimo = Camera.main.WorldToScreenPoint(texto.transform.TransformPoint(limites.min));
            var maximo = Camera.main.WorldToScreenPoint(texto.transform.TransformPoint(limites.max));
            return Rect.MinMaxRect(minimo.x, minimo.y, maximo.x, maximo.y);
        }
        static void VerificarRango(int fila, string intervalo)
        {
            var rotulo = Rango(fila);
            VerificarTextoVisible(rotulo);
            var rect = rotulo.rectTransform.rect;
            Exigir(rotulo.text == intervalo && rotulo.preferredWidth <= rect.width &&
                rotulo.preferredHeight <= rect.height && rotulo.textInfo.characterCount == rotulo.text.Length &&
                rotulo.textInfo.characterInfo[rotulo.textInfo.characterCount - 1].isVisible,
                $"El intervalo {intervalo} no se dibujó completo: {rotulo.text}, {rotulo.preferredWidth}×{rotulo.preferredHeight}.");
        }
        static bool EtiquetaActiva(string id) => GameObject.Find($"Ang_{id}") != null;
        static void Emitir(string[] macs) => PuertoSerieSimulado.FlujoContinuo = string.Concat(macs.Select(TramaICM));
    }
}
