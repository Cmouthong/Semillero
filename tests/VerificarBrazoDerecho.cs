using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public static partial class VerificarPerfilEjercicio
{
    private static void VerificarBrazoDerecho(Action continuar)
    {
        const string segmento = "Brazo Derecho";
        const string claveMac = "MoCap_MAC_" + segmento;
        const string nodoDos = "5C:CF:7F:12:85:17";
        const string nodoCinco = "CC:50:E3:6E:56:C8";
        const float dt = 0.016f;
        const float tolerancia = 0.8f;
        const BindingFlags privado = BindingFlags.Instance | BindingFlags.NonPublic;
        var actualizar = typeof(ControladorHuesosMoCap).GetMethod("LateUpdate", privado);
        var quietud = typeof(Conexion).GetMethod("HayQuietudParaMontaje", privado);
        var mapaFijo = AssetDatabase.LoadAssetAtPath<SensorConfig>("Assets/Configuracion de sensores/ConfiguracionSensores.asset")
            .ObtenerSensorPorNombre(segmento);
        string[] claves = null;
        string[] preferenciasAntes = null;
        int caso = 0;
        float deltaAnterior = Time.captureDeltaTime;
        Quaternion[] gestosNodoDos = null;
        AbrirCaptura();

        string[] LeerPreferencias() => claves.Select(clave => PlayerPrefs.GetString(clave, "(sin clave)")).ToArray();
        string ClaveMontajeBrazo(string mac) => $"MoCap_MontajeV1_{segmento}_RightUpperArm_{mac}";

        void AbrirCaptura()
        {
            if (caso == 1) PlayerPrefs.SetString(ClaveMontajeBrazo(nodoCinco), MontajeDePrueba);
            Selector().value = 0;
            Pulsar("IrATomarDatos");
            Siguiente(Captura, () =>
            {
                var slots = Buscar<Conexion>().configuracionSensores.sensores;
                if (caso == 0)
                {
                    claves = slots.SelectMany(slot => new[] { "MAC", "MapX", "MapY", "MapZ" }
                        .Select(campo => $"MoCap_{campo}_{slot.Nombre}")).ToArray();
                    preferenciasAntes = LeerPreferencias();
                    foreach (var slot in slots)
                        GameObject.Find("FilaMac_" + slot.Nombre).GetComponent<FilaConfiguracionSensor>().inputFieldMac.text = "";
                }
                var fila = GameObject.Find("FilaMac_" + segmento).GetComponent<FilaConfiguracionSensor>();
                fila.inputFieldMac.text = caso == 0 ? "2" : "5";
                Pulsar("GuardarCambiosEIniciar");
                Siguiente(Captura, () => EsperarEnCaptura(
                    () => TextoInicio("Estado del puerto en captura").text.Contains("abierto"), ProbarGestos,
                    "Brazo Derecho con receptor simulado"));
            });
        }

        void ProbarGestos()
        {
            var conexion = Buscar<Conexion>();
            string mac = caso == 0 ? nodoDos : nodoCinco;
            var slots = conexion.configuracionSensores.sensores.Where(slot => !string.IsNullOrWhiteSpace(slot.MacAddress)).ToArray();
            var slot = slots.Single();
            Exigir(slot.Nombre == segmento && slot.MacAddress == mac && PlayerPrefs.GetString(claveMac) == mac,
                $"La entrada por número no dejó solo {mac} en {segmento}.");
            Exigir((slot.mapX, slot.mapY, slot.mapZ, slot.mapW) == ("x", "z", "-y", "w"),
                "El montaje del avatar cambió el mapa predeterminado de la telemetría.");
            var prefsCentro = LeerPreferencias();
            string claveMontaje = ClaveMontajeBrazo(mac);

            var avatar = Buscar<ControladorHuesosMoCap>();
            var modelo = avatar.GetComponent<Animator>();
            Transform Hueso(HumanBodyBones hueso) => modelo.GetBoneTransform(hueso);
            var brazo = Hueso(HumanBodyBones.RightUpperArm);
            var codo = Hueso(HumanBodyBones.RightLowerArm);
            var mano = Hueso(HumanBodyBones.RightHand);
            var otroBrazo = Hueso(HumanBodyBones.LeftUpperArm);
            var raiz = avatar.transform;
            var neutra = brazo.rotation;
            var codoLocal = codo.localRotation;
            var manoLocal = mano.localRotation;
            var otroLocal = otroBrazo.localRotation;
            Vector3 direccionNeutra = DireccionBrazo();
            Vector3 palmaNeutra = NormalPalma(true);
            Exigir(Vector3.Dot(direccionNeutra, -raiz.up) > 0.97f &&
                Vector3.Dot((Hueso(HumanBodyBones.LeftLowerArm).position - otroBrazo.position).normalized, -raiz.up) > 0.97f &&
                Vector3.Dot(palmaNeutra, -raiz.right) > 0.9f && Vector3.Dot(NormalPalma(false), raiz.right) > 0.9f,
                "La geometría del avatar no muestra los brazos abajo y ambas palmas hacia los muslos.");
            Exigir(Vector3.Dot((Hueso(HumanBodyBones.Head).position - Hueso(HumanBodyBones.Hips).position).normalized,
                raiz.up) > 0.9f, "El avatar no está de pie.");

            var sensibilidad = Buscar<ControladorSensibilidadUI>().sliderSensibilidad;
            Exigir(sensibilidad.value == 50f && conexion.sensibilidadGlobal == 50f,
                "La sensibilidad predeterminada de Captura no es 50%.");
            sensibilidad.value = 100f;
            uint timestamp = 1000;
            Muestra(Quaternion.identity, Vector3.zero);

            // Ejes físicos de la placa en reposo: X hacia delante, Y hacia arriba, Z hacia la derecha.
            var gestos = new[]
            {
                (nombre: "lateral", ejeSensor: Vector3.left, ejeAvatar: raiz.forward),
                (nombre: "frontal", ejeSensor: Vector3.forward, ejeAvatar: -raiz.right),
                (nombre: "axial", ejeSensor: Vector3.up, ejeAvatar: -raiz.up)
            };
            var medidas = new Quaternion[gestos.Length];
            for (int i = 0; i < gestos.Length; i++)
            {
                var gesto = gestos[i];
                const int pasos = 32;
                const float giro = 75f;
                const float amplitud = pasos * giro * dt;
                Girar(gesto.ejeSensor, 0f, giro, pasos);
                Quaternion esperado = Quaternion.AngleAxis(amplitud, gesto.ejeAvatar);
                medidas[i] = brazo.rotation;
                float error = Quaternion.Angle(medidas[i], esperado * neutra);
                Exigir(error < tolerancia && Vector3.Angle(DireccionBrazo(), esperado * direccionNeutra) < tolerancia &&
                    Vector3.Angle(NormalPalma(true), esperado * palmaNeutra) < tolerancia,
                    $"El gesto {gesto.nombre} de {mac} no corresponde a eje, sentido y amplitud: {error:F3}°.");
                ComprobarHijos();
                Girar(gesto.ejeSensor, amplitud, -giro, pasos);
                float retorno = Quaternion.Angle(brazo.rotation, neutra);
                Exigir(retorno < tolerancia, $"{gesto.nombre}: no volvió al reposo ({retorno:F3}°).");
                Debug.Log($"[H-079] {mac} {gesto.nombre} {amplitud:F1}°, error {error:F3}°, retorno {retorno:F3}°.");
            }
            if (caso == 0) gestosNodoDos = medidas;
            else Exigir(medidas.Zip(gestosNodoDos, Quaternion.Angle).All(error => error < 0.1f),
                "La MAC cambió la orientación del mismo segmento.");

            if (caso == 1)
            {
                Girar(Vector3.up, 0f, 75f, 16);
                conexion.UltimaVezVisto[mac] = Time.time - 2f;
                actualizar.Invoke(avatar, null);
                Exigir(Quaternion.Angle(brazo.rotation, neutra) < 0.1f, "Un brazo sin señal no volvió a su neutra local.");
                ComprobarHijos();
                Exigir(PlayerPrefs.GetString(claveMontaje) == MontajeDePrueba, "La captura modificó una referencia anterior.");
                PlayerPrefs.DeleteKey(claveMontaje);
                Salir();
                return;
            }

            Time.captureFramerate = 60;
            Siguiente(Captura, ProbarSensibilidad);

            void ProbarSensibilidad()
            {
                const float giro = 0.8f;
                const int pasos = 60;
                const float amplitud = giro * pasos * dt;
                var respuestas = new float[3];
                float[] niveles = { 1f, 50f, 100f };
                for (int i = 0; i < niveles.Length; i++)
                {
                    sensibilidad.value = niveles[i];
                    Girar(Vector3.up, 0f, giro, pasos);
                    respuestas[i] = GiroAxial();
                    for (int pausa = 0; pausa < 30; pausa++)
                        Muestra(Quaternion.AngleAxis(amplitud, Vector3.up), Vector3.zero);
                    Exigir(Mathf.Abs(GiroAxial() - amplitud) < 0.05f, "La pose de un giro pequeño no alcanzó su objetivo en reposo.");
                    Girar(Vector3.up, amplitud, -giro, pasos);
                    for (int pausa = 0; pausa < 30; pausa++) Muestra(Quaternion.identity, Vector3.zero);
                    Exigir(Mathf.Abs(GiroAxial()) < 0.05f, "Un giro pequeño no volvió al reposo.");
                }
                Exigir(respuestas[0] > 0.5f && respuestas[1] > respuestas[0] + 0.015f &&
                    respuestas[2] > respuestas[1] + 0.003f,
                    $"La sensibilidad no graduó la respuesta a 0,8°/s: {string.Join(", ", respuestas)}.");
                Debug.Log($"[H-079] Giro de 0,8°/s: respuesta a 1%, 50%, 100% = {string.Join(", ", respuestas)} grados.");
                Time.captureDeltaTime = deltaAnterior;
                if (OmitirMontaje)
                {
                    Salir();
                    return;
                }
                PrepararTeclado();
                PulsarCentrado(1);
            }

            void PulsarCentrado(int repeticion)
            {
                const float giro = 75f;
                const int pasos = 16;
                const float amplitud = giro * pasos * dt;
                Girar(Vector3.up, (repeticion - 1) * amplitud, giro, pasos);
                Exigir(Mathf.Abs(GiroAxial() - amplitud) < 0.1f, "El centrado anterior cambió la respuesta al giro siguiente.");
                Quaternion orientacion = Quaternion.AngleAxis(repeticion * amplitud, Vector3.up);
                double limite = Time.realtimeSinceStartupAsDouble + 8;
                paso = EsperarQuietud;

                void EsperarQuietud()
                {
                    Muestra(orientacion, Vector3.zero);
                    if (!(bool)quietud.Invoke(conexion, new object[] { mac }))
                    {
                        Exigir(Time.realtimeSinceStartupAsDouble < limite, "No se completó el reposo del brazo derecho.");
                        paso = EsperarQuietud;
                        return;
                    }
                    if (repeticion == 1)
                    {
                        GameObject.Find("Centrar postura (C)").GetComponent<Button>().onClick.Invoke();
                        Siguiente(Captura, ComprobarCentro);
                    }
                    else
                        EnviarTeclas(new[] { Key.C }, ComprobarCentro, () => Muestra(orientacion, Vector3.zero));
                }

                void ComprobarCentro()
                {
                    actualizar.Invoke(avatar, null);
                    Exigir(Quaternion.Angle(brazo.rotation, neutra) < 0.1f &&
                        TextoInicio("Resultado de montaje").text.Contains("Centrado en esta sesión: 1/1"),
                        $"{(repeticion == 1 ? "Botón" : "C")}: no llevó el brazo a neutra con una ventana estable.");
                    Exigir(!PlayerPrefs.HasKey(claveMontaje) && LeerPreferencias().SequenceEqual(prefsCentro) &&
                        (slot.mapX, slot.mapY, slot.mapZ, slot.mapW) == ("x", "z", "-y", "w") &&
                        (mapaFijo.mapaFijoX, mapaFijo.mapaFijoY, mapaFijo.mapaFijoZ) == ("z", "y", "-x") &&
                        slot.MacAddress == mac, "Centrar cambió mapas, asignaciones o referencias persistidas.");
                    ComprobarHijos();
                    if (repeticion == 1) PulsarCentrado(2);
                    else
                    {
                        InputSystem.RemoveDevice(tecladoCaptura);
                        Application.runInBackground = ejecucionEnSegundoPlano;
                        Salir();
                    }
                }
            }

            float GiroAxial()
            {
                Quaternion diferencia = brazo.rotation * Quaternion.Inverse(neutra);
                float seno = Vector3.Dot(new Vector3(diferencia.x, diferencia.y, diferencia.z), -raiz.up);
                return 2f * Mathf.Atan2(seno, diferencia.w) * Mathf.Rad2Deg;
            }

            void Girar(Vector3 eje, float desde, float velocidad, int pasos)
            {
                for (int i = 1; i <= pasos; i++)
                    Muestra(Quaternion.AngleAxis(desde + velocidad * dt * i, eje), velocidad * eje);
            }

            void Muestra(Quaternion sensor, Vector3 gyro)
            {
                Vector3 gravedad = Quaternion.Inverse(sensor) * Vector3.up;
                InyectarDatosSerie(conexion, FormattableString.Invariant(
                    $"{{{mac},{timestamp},{gravedad.x:R},{gravedad.y:R},{gravedad.z:R},{gyro.x:R},{gyro.y:R},{gyro.z:R},20,10,30,25}}"));
                timestamp += 16;
                actualizar.Invoke(avatar, null);
            }

            Vector3 DireccionBrazo() => (codo.position - brazo.position).normalized;

            Vector3 NormalPalma(bool derecha)
            {
                var muneca = Hueso(derecha ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
                var medio = Hueso(derecha ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal);
                var indice = Hueso(derecha ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal);
                var menique = Hueso(derecha ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal);
                return (derecha ? 1f : -1f) * Vector3.Cross(medio.position - muneca.position, indice.position - menique.position).normalized;
            }

            void ComprobarHijos() => Exigir(Quaternion.Angle(codo.localRotation, codoLocal) < 0.1f &&
                Quaternion.Angle(mano.localRotation, manoLocal) < 0.1f && Quaternion.Angle(otroBrazo.localRotation, otroLocal) < 0.1f,
                "Un segmento ausente no conservó su neutra relativa al padre.");
        }

        void Salir()
        {
            Pulsar("RegresarAConfiguracion");
            Siguiente(Captura, () =>
            {
                Pulsar("IrAlMenuPrincipal");
                caso++;
                if (caso == 1)
                {
                    Siguiente(Menu, AbrirCaptura);
                    return;
                }
                for (int i = 0; i < claves.Length; i++)
                {
                    if (preferenciasAntes[i] == "(sin clave)") PlayerPrefs.DeleteKey(claves[i]);
                    else PlayerPrefs.SetString(claves[i], preferenciasAntes[i]);
                }
                Debug.Log("[H-079] PASS brazo derecho: mapa por segmento, postura, retorno, sensibilidad y herencia local.");
                Siguiente(Menu, continuar);
            });
        }
    }
}
