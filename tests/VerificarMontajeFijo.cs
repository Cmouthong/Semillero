using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class VerificarPerfilEjercicio
{
    private static void VerificarMontajeFijo(Action continuar)
    {
        const string segmento = "Brazo Izquierdo";
        const string mac = "5C:CF:7F:12:85:17";
        const string macManual = "MoCap_MAC_Brazo Izquierdo";
        const string mapaManualX = "MoCap_MapX_Brazo Izquierdo";
        const string mapaPerfilX = "MoCap_Perfil_Press banca plano_MapX_Brazo Izquierdo";
        const string mapaPerfilY = "MoCap_Perfil_Press banca plano_MapY_Brazo Izquierdo";
        var catalogo = AssetDatabase.LoadAssetAtPath<SensorConfig>(
            "Assets/Configuracion de sensores/ConfiguracionSensores.asset");
        var mapa = catalogo.ObtenerSensorPorNombre(segmento);
        var mapaOriginal = mapa.Copiar();
        Quaternion[] poses = null;
        Quaternion poseMediaVuelta = default;
        int caso = 0;

        PlayerPrefs.DeleteKey(ClaveMontaje);
        AbrirCaptura();

        void AbrirCaptura()
        {
            if (caso == 0 || caso == 2) Selector().value = 0;
            else Elegir("Press banca plano");
            if (caso == 2)
            {
                PlayerPrefs.SetString(ClaveMontaje, MontajeDePrueba);
                PlayerPrefs.SetString(mapaManualX, "-y");
                PlayerPrefs.SetString(mapaPerfilX, "invalido");
                PlayerPrefs.SetString(mapaPerfilY, "-z");
            }
            if (caso == 4)
            {
                mapa.mapX = "-z";
                mapa.mapY = "x";
            }
            Pulsar("IrATomarDatos");
            Siguiente(Captura, Reproducir);
        }

        void Reproducir()
        {
            bool manual = caso == 0 || caso == 2;
            var gestor = Buscar<GestorConfiguracionInicial>();
            Exigir((gestor.PerfilAplicado == null) == manual, "Entrada de Captura incorrecta.");
            if (manual) GameObject.Find("FilaMac_" + segmento).GetComponent<FilaConfiguracionSensor>().inputFieldMac.text = mac;
            Pulsar("GuardarCambiosEIniciar");
            Siguiente(Captura, () => EsperarEnCaptura(
                () => TextoInicio("Estado del puerto en captura").text.Contains("abierto"), CompararPoses,
                "Captura con montaje fijo y receptor simulado"));
        }

        void CompararPoses()
        {
            var conexion = Buscar<Conexion>();
            var avatar = Buscar<ControladorHuesosMoCap>();
            var brazo = avatar.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var actualizar = typeof(ControladorHuesosMoCap).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            var slot = conexion.configuracionSensores.ObtenerSensorPorNombre(segmento);
            Exigir(slot.MacAddress == mac &&
                (caso != 2 || slot.mapX == "-y") &&
                (caso < 3 || (slot.mapX == "invalido" && slot.mapY == "-z")),
                "No se aplicaron la asignación y los mapas editables de control.");
            Exigir(GameObject.Find("Centrar postura (C)").GetComponent<Button>().interactable,
                "Captura no abrió con sus controles ordinarios.");
            conexion.CambiarSensibilidad(100);
            Quaternion posturaNeutra = brazo.rotation;
            uint timestamp = 1000;
            var medidas = new Quaternion[4];
            Muestra(0);
            medidas[0] = brazo.rotation;
            for (int i = 0; i < 12; i++) Muestra(90);
            medidas[1] = brazo.rotation;
            for (int i = 0; i < 12; i++) Muestra(90);
            medidas[2] = brazo.rotation;
            for (int i = 0; i < 24; i++) Muestra(-90);
            medidas[3] = brazo.rotation;
            float giro = Quaternion.Angle(medidas[0], medidas[2]);
            Exigir(giro > 30f && Quaternion.Angle(medidas[0], posturaNeutra) < 0.1f &&
                Quaternion.Angle(medidas[3], posturaNeutra) < 0.15f, $"La trayectoria no salió de la postura neutra y volvió: {giro:F2}°.");
            Vector3 eje = avatar.transform.TransformDirection(caso == 4 ? Vector3.right : Vector3.down);
            var esperada = Quaternion.AngleAxis(24 * 0.016f * 90, eje) * posturaNeutra;
            Exigir(Quaternion.Angle(medidas[2], esperada) < 0.3f,
                $"El mapa del catálogo no dio el eje, sentido y amplitud esperados (caso {caso}).");

            if (caso == 0) poses = medidas;
            if (caso < 4)
                Exigir(medidas.Zip(poses, (a, b) => Quaternion.Angle(a, b)).Max() < 0.1f,
                    $"Manual, perfil, mapas editables o referencia alteraron la pose (caso {caso}).");
            else
                Exigir(Quaternion.Angle(medidas[2], poses[2]) > 30f,
                    "Cambiar solo el mapa del catálogo no reorientó la pose.");
            Exigir(PlayerPrefs.HasKey(ClaveMontaje) == (caso >= 2) &&
                (caso < 2 || PlayerPrefs.GetString(ClaveMontaje) == MontajeDePrueba),
                "La captura escribió o modificó una referencia persistente.");
            if (caso == 0 || caso == 2)
            {
                if (caso == 0)
                {
                    MuestraCuaternion("0", "1", 90);
                    Exigir(Quaternion.Angle(brazo.rotation, posturaNeutra) > 179f, "El avatar perdió la media vuelta del cuaternión legado.");
                    poseMediaVuelta = brazo.rotation;
                    MuestraCuaternion("0.98480775", "0.17364818", 90);
                    var paneles = Buscar<Controlador_paneles>();
                    paneles.AbrirPanelCambioEjes();
                    var fila = GameObject.Find("FilaEje_" + segmento).GetComponent<FilaConfiguracionSensor>();
                    fila.dropdownMapX.value = fila.dropdownMapX.options.FindIndex(opcion => opcion.text == "-x");
                    Pulsar("GuardarEjesYVolver");
                    Exigir(conexion.TryObtenerLecturaReciente(mac, 0.25f, out var datos) &&
                        Quaternion.Angle(new Quaternion(datos.qx, datos.qy, datos.qz, datos.qw),
                            Quaternion.AngleAxis(20f, Vector3.right)) < 0.1f,
                        "El mapa válido no se aplicó a la última lectura antes de la toma siguiente.");
                    ProbarSensibilidadBaja();
                }
                else
                {
                    ProbarEulerEnCsv();
                }
                return;
            }
            if (caso == 3)
            {
                InyectarDatosSerie(conexion, $"{{{mac},0.98480775,0,0,0.17364818}}");
                Exigir(conexion.TryObtenerLecturaReciente(mac, 0.25f, out var datos) &&
                    Quaternion.Angle(new Quaternion(datos.qx, datos.qy, datos.qz, datos.qw),
                        Quaternion.AngleAxis(20f, Vector3.down)) < 0.1f &&
                    PlayerPrefs.GetString(mapaPerfilX) == "invalido" && PlayerPrefs.GetString(mapaPerfilY) == "-z",
                    "El eje malformado del perfil no activó el mapa predeterminado completo o cambió las preferencias.");
            }
            if (caso != 3 || OmitirMontaje)
            {
                Salir();
                return;
            }

            for (int i = 0; i < 24; i++) Muestra(90);
            Exigir(Quaternion.Angle(brazo.rotation, posturaNeutra) > 30f, "No hubo giro antes de centrar.");
            var quietud = typeof(Conexion).GetMethod("HayQuietudParaMontaje", BindingFlags.Instance | BindingFlags.NonPublic);
            double limiteQuietud = Time.realtimeSinceStartupAsDouble + 8;
            paso = EsperarQuietud;

            void Muestra(int giroZ)
            {
                InyectarDatosSerie(conexion, $"{{{mac},{timestamp},0,0,1,0,0,{giroZ},20,10,30,25}}");
                timestamp += 16;
                actualizar.Invoke(avatar, null);
            }

            void MuestraCuaternion(string w, string x, int giroX)
            {
                InyectarDatosSerie(conexion,
                    $"{{\"mac\":\"{mac}\",\"qw\":{w},\"qx\":{x},\"qy\":0,\"qz\":0,\"gx\":{giroX}}}");
                actualizar.Invoke(avatar, null);
            }

            void ProbarEulerEnCsv()
            {
                var grabador = Buscar<GrabadorDatosCSV>();
                var grabarFrame = typeof(GrabadorDatosCSV).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                grabador.IniciarGrabacion();
                Exigir(grabador.estaGrabando, "No se inició la toma con el mapa de ejes repetidos.");
                var paneles = Buscar<Controlador_paneles>();
                paneles.AbrirPanelCambioEjes();
                Exigir(!paneles.panelDeCambioEjes.activeInHierarchy, "Se permitió abrir Ajustar ejes durante la toma.");

                // Cada muestra llega a un fotograma del grabador sin depender del ritmo del Editor.
                MuestraCuaternion("0.0008726645", "0.9999996", 90);
                grabarFrame.Invoke(grabador, null);
                MuestraCuaternion("0", "1", 90);
                grabarFrame.Invoke(grabador, null);
                Exigir(Quaternion.Angle(poseMediaVuelta, brazo.rotation) < 0.1f,
                    "El mapa de telemetría anuló una orientación válida para el avatar.");
                MuestraCuaternion("-0.0008726645", "0.9999996", 90);
                grabarFrame.Invoke(grabador, null);
                grabador.DetenerGrabacion();

                EsperarEnCaptura(() => !grabador.Ocupado, () =>
                {
                    string ruta = grabador.RutaSesionGuardada;
                    Exigir(File.Exists(ruta), "No se guardó el CSV de la media vuelta.");
                    var filas = File.ReadAllLines(ruta);
                    var columnas = filas[0].Split(',');
                    int x = Array.IndexOf(columnas, "Brazo_Izquierdo_EulerX(deg)");
                    Exigir(x >= 0, "Faltan las columnas de Euler del brazo.");
                    var euler = filas.Skip(1).Select(fila => fila.Split(',')).Where(valores => valores[x] != "")
                        .Select(valores => new Vector3(float.Parse(valores[x], CultureInfo.InvariantCulture),
                            float.Parse(valores[x + 1], CultureInfo.InvariantCulture),
                            float.Parse(valores[x + 2], CultureInfo.InvariantCulture))).ToArray();
                    Exigir(euler.Length == 3, "El CSV no contiene exactamente las tres muestras de Euler del brazo.");
                    for (int i = 0; i < euler.Length; i++)
                    {
                        var esperada = Quaternion.AngleAxis(-179.9f - 0.1f * i, Vector3.right);
                        Exigir(Quaternion.Angle(Quaternion.Euler(euler[i]), esperada) < 0.15f,
                            $"Los Euler del CSV no usan el mapa predeterminado en la muestra {i}: {euler[i]}.");
                        if (i == 0) continue;
                        for (int eje = 0; eje < 3; eje++)
                            Exigir(Mathf.Abs(Mathf.DeltaAngle(euler[i - 1][eje], euler[i][eje])) < 0.25f,
                                "Los Euler del CSV saltaron alrededor de la media vuelta.");
                    }
                    Exigir(PlayerPrefs.GetString(mapaManualX) == "-y", "El respaldo reemplazó el eje guardado.");

                    string evidencia = Directory.CreateDirectory(Path.Combine(Registros(), "H078")).FullName;
                    File.Move(ruta, Path.Combine(evidencia, Path.GetFileName(ruta)));
                    string diagnostico = Path.ChangeExtension(ruta, ".diagnostico.json");
                    File.Move(diagnostico, Path.Combine(evidencia, Path.GetFileName(diagnostico)));
                    string continuidad = RutaContinuidad(ruta);
                    File.Move(continuidad, Path.Combine(evidencia, Path.GetFileName(continuidad)));
                    Debug.Log("[H-078] Euler continuos cerca y en 180° con mapa repetido.");
                    Salir();
                }, "publicación del CSV de media vuelta");
            }

            void ProbarSensibilidadBaja()
            {
                float deltaAnterior = Time.captureDeltaTime;
                Time.captureFramerate = 60;
                Siguiente(Captura, () =>
                {
                    try
                    {
                        MuestraCuaternion("0.98480775", "0.17364818", 90);
                        Quaternion objetivo = brazo.rotation;
                        MuestraCuaternion("1", "0", 90);
                        conexion.CambiarSensibilidad(1);
                        MuestraCuaternion("0.98480775", "0.17364818", 90);
                        float distanciaEnGiro = Quaternion.Angle(brazo.rotation, objetivo);
                        MuestraCuaternion("0.98480775", "0.17364818", 0);
                        float distanciaEnReposo = Quaternion.Angle(brazo.rotation, objetivo);
                        Exigir(distanciaEnGiro > 1f && distanciaEnReposo > 0.2f && distanciaEnReposo < distanciaEnGiro,
                            $"La pose no continuó interpolándose al parar: {distanciaEnGiro:F2}° → {distanciaEnReposo:F2}°.");
                        for (int i = 0; i < 20; i++) MuestraCuaternion("0.98480775", "0.17364818", 0);
                        Exigir(Quaternion.Angle(brazo.rotation, objetivo) < 0.15f, "La pose no llegó al objetivo en reposo.");
                    }
                    finally
                    {
                        Time.captureDeltaTime = deltaAnterior;
                    }
                    Debug.Log("[H-078] La pose sigue interpolándose al parar con sensibilidad 1.");
                    Salir();
                });
            }

            void EsperarQuietud()
            {
                Muestra(0);
                if (!(bool)quietud.Invoke(conexion, new object[] { mac }))
                {
                    Exigir(Time.realtimeSinceStartupAsDouble < limiteQuietud, "No se completó el reposo de prueba.");
                    paso = EsperarQuietud;
                    return;
                }
                GameObject.Find("Centrar postura (C)").GetComponent<Button>().onClick.Invoke();
                Siguiente(Captura, () =>
                {
                    Exigir(Quaternion.Angle(brazo.rotation, posturaNeutra) < 0.1f &&
                        PlayerPrefs.GetString(ClaveMontaje) == MontajeDePrueba &&
                        TextoInicio("Resultado de montaje").text.Contains("Centrado en esta sesión: 1/"),
                        "El botón no volvió a la postura neutra sin modificar la referencia histórica.");
                    Salir();
                });
            }
        }

        void Salir()
        {
            Pulsar("RegresarAConfiguracion");
            Siguiente(Captura, () =>
            {
                Pulsar("IrAlMenuPrincipal");
                caso++;
                if (caso < 5)
                {
                    Siguiente(Menu, AbrirCaptura);
                    return;
                }
                mapa.mapX = mapaOriginal.mapX;
                mapa.mapY = mapaOriginal.mapY;
                PlayerPrefs.DeleteKey(macManual);
                PlayerPrefs.DeleteKey(mapaManualX);
                PlayerPrefs.DeleteKey(mapaPerfilX);
                PlayerPrefs.DeleteKey(mapaPerfilY);
                string centrado = OmitirMontaje ? "" : " y centrado de postura";
                Debug.Log("[H-078] PASS mapa fijo manual/perfil, referencia conservada" + centrado);
                Siguiente(Menu, continuar);
            });
        }
    }
}
