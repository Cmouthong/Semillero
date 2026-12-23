using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Copiar solo a Assets/Editor de la copia de pruebas (ver progress/impl_H-005.md).
public static class H005CapturaEditor
{
    private const string Mac = "02:00:00:00:00:05";
    private const string OtraMac = "02:00:00:00:00:06";
    private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly Quaternion montaje = Quaternion.AngleAxis(30f, new Vector3(1f, 0f, 1f));
    private static Conexion conexion;
    private static ControladorHuesosMoCap controlador;
    private static SensorSlot cadera, pecho;
    private static Transform hueso;
    private static Quaternion huesoBase;
    private static int timestamp;
    private static string clave;

    public static void Guardar() => Ejecutar(false);
    public static void Recuperar() => Ejecutar(true);
    public static void ReproducirReposo() => Ejecutar(false, reproducir: true);

    private static void Ejecutar(bool recuperar, bool reproducir = false)
    {
        try
        {
            Exigir(PlayerSettings.productName.StartsWith("TesisHarnessTest_H005_", StringComparison.Ordinal), "producto aislado");
            Exigir(!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode, "solo modo edición");
            EditorSceneManager.OpenScene("Assets/Scenes/EscenaCapturaMoCap.unity");
            conexion = UnityEngine.Object.FindObjectsByType<Conexion>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
            controlador = UnityEngine.Object.FindObjectsByType<ControladorHuesosMoCap>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
            Exigir(!conexion.enabled && controlador.sistemaConexion == conexion, "Conexion de Captura desactivada y vinculada");

            // Preparar el mismo SensorConfig que consume Captura. No ejecutar Gestor.Start: abre el puerto.
            var config = UnityEngine.Object.Instantiate(controlador.configuracionSensores);
            conexion.configuracionSensores = controlador.configuracionSensores = config;
            cadera = config.sensores.Single(slot => slot.Nombre == "Cadera");
            pecho = config.sensores.Single(slot => slot.Nombre == "Pecho");
            foreach (var slot in config.sensores) slot.MacAddress = "";
            cadera.MacAddress = PlayerPrefs.GetString("MoCap_MAC_Cadera", Mac);
            cadera.mapX = recuperar ? "-y" : "z";
            cadera.mapY = recuperar ? "x" : "-x";
            cadera.mapZ = recuperar ? "-z" : "y";
            conexion.CambiarSensibilidad(100f);
            Call(conexion, "ReiniciarRecepcion");
            Call(controlador, "Start");
            hueso = controlador.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            huesoBase = hueso.rotation;
            clave = $"MoCap_MontajeV1_{cadera.Nombre}_{HumanBodyBones.Hips}_{Mac}";
            Exigir(PlayerPrefs.HasKey(clave) == recuperar, "presencia esperada de la referencia antes de recibir tramas");
            if (reproducir)
            {
                ReproducirDiagnostico();
                Debug.Log("[H005] PASS reproducirreposo");
                EditorApplication.Exit(0);
                return;
            }

            Neutro();
            if (!recuperar)
            {
                Auto();
                Exigir(!PlayerPrefs.HasKey(clave), "autocalibracion legacy no persiste");
                ComprobarRecargaLegacy();
                Neutro();
                PulsarC();
                Exigir(!PlayerPrefs.HasKey(clave), "C rechaza una sola muestra cruda");
                Reposo(ruido: true);
                var legacy = LeerLegacy();
                PulsarC();
                Cercano(LeerLegacy(), legacy, 0.08f, "cuaternion de telemetria legacy conservado");
                PlayerPrefs.SetString("MoCap_MAC_Cadera", Mac);
                PlayerPrefs.Save();
            }
            string referencia = PlayerPrefs.GetString(clave);
            Exigir(!string.IsNullOrEmpty(referencia), "referencia explicita guardada");
            Cercano(hueso.rotation, huesoBase, 0.15f, "T-pose");

            // Dos direcciones horizontales no colineales, con el mismo montaje inclinado 30°.
            Barrido(Vector3.right, 34f);
            Auto();
            Cercano(hueso.rotation, Mundial(Vector3.right, 34f), 1f, "auto no recoloca slot ya calibrado");
            Barrido(Vector3.right, 0f, 34f);
            Barrido(Vector3.forward, -27f);
            Barrido(Vector3.forward, 0f, -27f);
            ComprobarYawLento();
            Exigir(PlayerPrefs.GetString(clave) == referencia, "movimiento y auto no reemplazan referencia");
            Exigir(Mathf.Abs(conexion.SensoresActivos[Mac].temp - 27.5f) < 0.01f &&
                Mathf.Abs(conexion.SensoresActivos[Mac].my - 12f) < 0.01f, "telemetria cruda intacta");

            Reposo(velocidad: 0.6f);
            PulsarC();
            Exigir(PlayerPrefs.GetString(clave) == referencia, "C rechaza yaw coherente de 0,6 grados/s con RMS bajo");
            Reposo(oscilacion: 1.8f);
            PulsarC();
            Exigir(PlayerPrefs.GetString(clave) == referencia, "C rechaza oscilacion de media baja y RMS alto");
            Reposo();
            Muestra(Vector3.right, 1f, 55f);
            PulsarC();
            Exigir(PlayerPrefs.GetString(clave) == referencia, "C durante un giro conserva la referencia");
            Reposo(1f);
            Muestra(Vector3.right, 1f, 0f, escalaAccel: 1.22f);
            PulsarC();
            Exigir(PlayerPrefs.GetString(clave) == referencia, "C con aceleracion ajena a 1 g conserva la referencia");
            Reposo(1f);
            Thread.Sleep(210);
            PulsarC();
            Exigir(PlayerPrefs.GetString(clave) == referencia, "C con ventana envejecida conserva la referencia");

            conexion.UltimaVezVisto[Mac] = Time.time - 2f;
            PulsarC();
            Exigir(PlayerPrefs.GetString(clave) == referencia, "offline no reemplaza la referencia");
            Neutro();
            conexion.CerrarPuerto();
            PulsarC();
            Exigir(PlayerPrefs.GetString(clave) == referencia, "cerrar la recepcion invalida la ultima muestra");
            Call(conexion, "ProcessData", $"{{{Mac},1,0,0,0}}");
            PulsarC();
            Exigir(PlayerPrefs.GetString(clave) == referencia, "CSV de cuaternion antiguo no reemplaza la referencia");
            Call(conexion, "ProcessData", $"{{\"mac\":\"{Mac}\",\"qw\":1,\"qx\":0}}");
            PulsarC();
            Exigir(PlayerPrefs.GetString(clave) == referencia, "JSON de cuaternion antiguo no reemplaza la referencia");
            Cercano(LeerLegacy(), Quaternion.identity, 0.08f, "cuaternion legacy procesado");
            Call(conexion, "ProcessData", $"{{{Mac},1,0,0,0,0,0,0,0,0,0,27}}");
            PulsarC();
            Exigir(PlayerPrefs.GetString(clave) == referencia, "trama sin gravedad no reemplaza la referencia");

            cadera.MacAddress = OtraMac;
            pecho.MacAddress = Mac;
            controlador.CargarConfiguracionDesdeSO();
            Call(conexion, "ReiniciarRecepcion");
            Reposo();
            PulsarC();
            Exigir(PlayerPrefs.GetString(clave) == referencia && !PlayerPrefs.HasKey(clave.Replace(Mac, OtraMac)) &&
                PlayerPrefs.HasKey($"MoCap_MontajeV1_Pecho_{pecho.HuesoAsociado}_{Mac}"),
                "cambio de slot y MAC no reutiliza la referencia ni calibra una MAC offline");

            cadera.MacAddress = Mac;
            pecho.MacAddress = "";
            Call(conexion, "ReiniciarRecepcion"); // La inicialización de OnEnable, sin abrir COM.
            Neutro();
            Barrido(Vector3.forward, 22f);
            Exigir(PlayerPrefs.GetString(clave) == referencia, "reconexion recupera la misma referencia");

            if (recuperar)
            {
                PlayerPrefs.SetString(clave, "{\"sensor\":{\"x\":0,\"y\":0,\"z\":0,\"w\":0},\"hueso\":{\"w\":1}}");
                Call(conexion, "ReiniciarRecepcion");
                Neutro();
                Auto();
                Exigir(PlayerPrefs.GetString(clave).Contains("\"w\":0"), "registro invalido no se reemplaza automaticamente");
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
            }
            ComprobarRechazoLegacy();
            if (!recuperar) ComprobarQuietudCapturaFija();
            Debug.Log($"[H005] PASS {(recuperar ? "recuperar" : "guardar")}");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static void Auto()
    {
        Campo("autocalibradoInicial").SetValue(controlador, false);
        Campo("tiempoPrimerDato").SetValue(controlador, Time.time - 1f);
        Call(controlador, "LateUpdate");
    }

    private static void ComprobarRechazoLegacy()
    {
        cadera.mapX = "-y";
        cadera.mapY = "z";
        cadera.mapZ = "-y";
        Call(conexion, "ReiniciarRecepcion");
        Call(conexion, "ProcessData", $"{{\"mac\":\"{Mac}\",\"qw\":0,\"qx\":1,\"qy\":0,\"qz\":0,\"gx\":90}}");
        Exigir(conexion.SensoresActivos[Mac] == null, "el modo legado rechaza el cuaternion anulado por su mapa");
        Call(conexion, "ProcessData", $"{{\"mac\":\"{Mac}\",\"qw\":1}}");
        Exigir(conexion.SensoresActivos[Mac] != null, "el mismo mapa legado acepta un cuaternion no anulado");
    }

    private static void PulsarC()
    {
        Campo("pendingCalibrarTPose").SetValue(controlador, true);
        Call(controlador, "LateUpdate");
    }

    private static void ComprobarRecargaLegacy()
    {
        Call(conexion, "ProcessData", $"{{\"mac\":\"{Mac}\",\"qw\":1,\"gx\":5}}");
        PulsarC();
        Call(conexion, "ProcessData", $"{{\"mac\":\"{Mac}\",\"qw\":0.9659258,\"qx\":0.258819,\"gx\":5}}");
        Call(controlador, "LateUpdate");
        Quaternion antes = hueso.rotation;
        Exigir(Quaternion.Angle(antes, huesoBase) > 20f, "pose legacy movida antes de R");
        Campo("pendingCargarConfig").SetValue(controlador, true);
        Call(controlador, "LateUpdate");
        Cercano(hueso.rotation, antes, 0.08f, "R sin cambio conserva la pose y referencia legacy");
        Exigir((bool)Campo("autocalibradoInicial").GetValue(controlador), "R no rearma autocalibracion");
    }

    private static void ComprobarYawLento()
    {
        conexion.CambiarSensibilidad(50f);
        // Edit Mode no avanza deltaTime: observar el objetivo real previo a Slerp, en Captura.
        var objetivos = (System.Collections.Generic.Dictionary<HumanBodyBones, Quaternion>)
            Campo("rotacionesObjetivoEstables").GetValue(controlador);
        foreach (float velocidad in new[] { 0.25f, 1f, 12f })
        {
            const int muestras = 180;
            const float dt = 0.017f;
            Quaternion antes = objetivos[HumanBodyBones.Hips];
            for (int i = 1; i <= muestras; i++)
            {
                Muestra(Vector3.up, velocidad * dt * i, velocidad);
                Call(controlador, "LateUpdate");
            }
            Quaternion giro = Quaternion.AngleAxis(velocidad * dt * muestras, controlador.transform.up);
            Cercano(objetivos[HumanBodyBones.Hips], giro * antes, 0.32f, $"yaw {velocidad} grados/s a sensibilidad 50");
            for (int i = muestras - 1; i >= 0; i--)
            {
                Muestra(Vector3.up, velocidad * dt * i, -velocidad);
                Call(controlador, "LateUpdate");
            }
        }
        conexion.CambiarSensibilidad(100f);
        Neutro();
    }

    private static void Reposo(float inclinacion = 0f, bool ruido = false, float velocidad = 0f, float oscilacion = 0f)
    {
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        int muestra = 0;
        while (true)
        {
            Vector3 ruidoGyro = ruido ? new Vector3(-0.15f, -0.03f, 0.09f) : Vector3.zero;
            ruidoGyro.x += ((muestra++ % 2 == 0) ? 1f : -1f) * (ruido ? 0.85f : oscilacion);
            Muestra(velocidad == 0f ? Vector3.right : Vector3.up, inclinacion, velocidad, ruidoGyro: ruidoGyro);
            Call(controlador, "LateUpdate");
            if (reloj.Elapsed.TotalSeconds >= 0.85) break;
            Thread.Sleep(40);
        }
        if (ruido) Exigir(HayQuietud(), "ventana con ruido bipolar simetrico y sesgo realista");
        if (velocidad != 0f || oscilacion != 0f) Exigir(!HayQuietud(), "ventana de movimiento rechazada");
    }

    private static bool HayQuietud() => (bool)conexion.GetType().GetMethod("HayQuietudParaMontaje", Privado)
        .Invoke(conexion, new object[] { Mac });

    private static void ComprobarQuietudCapturaFija()
    {
        var modoFijo = typeof(Conexion).GetProperty("UsaMontajeFijo", Privado);
        Vector3 gravity = Vector3.up;
        Vector3 inclinacionModerada = Quaternion.AngleAxis(1.4f, Vector3.forward) * gravity;
        Vector3 inclinacionExcesiva = Quaternion.AngleAxis(2.5f, Vector3.forward) * gravity;
        var casos = new (string nombre, Vector3 otraGravedad, float giroA, float giroB, float? picoFinal, bool quietoEnCaptura)[]
        {
            ("sesgo de giro 0,487 °/s", gravity, 0.487f, 0.487f, null, true),
            ("oscilación de 1,8 °/s RMS", gravity, 1.8f, -1.8f, null, true),
            ("pico de 3,8 °/s", gravity, 0f, 0f, 3.8f, true),
            ("variación de gravedad de 1,4°", inclinacionModerada, 0f, 0f, null, true),
            ("giro sostenido de 1 °/s", gravity, 1f, 1f, null, false),
            ("oscilación de 3,5 °/s RMS", gravity, 3.5f, -3.5f, null, false),
            ("pico de 7 °/s", gravity, 0f, 0f, 7f, false),
            ("variación de gravedad de 2,5°", inclinacionExcesiva, 0f, 0f, null, false),
            ("gravedad fuera de rango", 1.22f * gravity, 0f, 0f, null, false)
        };

        foreach (bool fijo in new[] { false, true })
        {
            modoFijo.SetValue(conexion, fijo);
            Ventana(gravity, 0f, 0f, null);
            Exigir(HayQuietud(), $"reposo sin ruido elegible en {(fijo ? "Captura fija" : "H-005")}");
            foreach (var caso in casos)
            {
                Ventana(caso.otraGravedad, caso.giroA, caso.giroB, caso.picoFinal);
                Exigir(HayQuietud() == (fijo && caso.quietoEnCaptura),
                    $"{(fijo ? "Captura fija" : "H-005")}: decisión esperada con {caso.nombre}");
            }
        }

        foreach (float sensibilidad in new[] { 1f, 100f })
        {
            conexion.CambiarSensibilidad(sensibilidad);
            Ventana(inclinacionModerada, 0.487f, 0.487f, 3.8f);
            Exigir(HayQuietud(), $"Captura fija acepta reposo moderado con sensibilidad {sensibilidad}%");
        }
        modoFijo.SetValue(conexion, false);
        Debug.Log("[H-079] PASS quietud fija y legado");

        void Ventana(Vector3 otraGravedad, float giroA, float giroB, float? picoFinal)
        {
            Call(conexion, "ReiniciarRecepcion");
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            int indice = 0;
            do
            {
                bool alterna = indice++ % 2 != 0;
                timestamp += 17;
                EnviarTrama(timestamp, alterna ? otraGravedad : gravity, (alterna ? giroB : giroA) * gravity);
                Thread.Sleep(16);
            } while (reloj.Elapsed.TotalSeconds < 0.80);
            if (picoFinal.HasValue)
            {
                Exigir(HayQuietud(), "ventana elegible antes del pico de giro");
                timestamp += 17;
                EnviarTrama(timestamp, gravity, picoFinal.Value * gravity);
            }
        }
    }

    private static void ReproducirDiagnostico()
    {
        string[] lineas = File.ReadAllLines(Environment.GetEnvironmentVariable("MOCAP_H005_REPOSO_CSV"));
        Exigir(lineas[0] == "\"segundos\",\"accel\",\"gyro\",\"ax\",\"ay\",\"az\",\"gx\",\"gy\",\"gz\"", "columnas del diagnostico");
        var tramas = lineas.Skip(1).Select(linea => linea.Trim('"')
            .Split(new[] { "\",\"" }, StringSplitOptions.None)
            .Select(campo => float.Parse(campo.Replace(',', '.'), CultureInfo.InvariantCulture)).ToArray()).ToArray();
        Exigir(tramas.Length > 30, $"archivo externo: {tramas.Length} muestras");
        foreach (bool giroSostenido in new[] { false, true })
        {
            Call(conexion, "ReiniciarRecepcion");
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            int ventanasAceptadas = 0;
            float? primera = null;
            string previa = PlayerPrefs.GetString(clave, "");
            foreach (float[] trama in tramas)
            {
                float tiempo = trama[0] - tramas[0][0];
                double espera = tiempo - reloj.Elapsed.TotalSeconds;
                if (espera > 0) Thread.Sleep(TimeSpan.FromSeconds(espera));
                var acel = new Vector3(trama[3], trama[4], trama[5]);
                var gyro = new Vector3(trama[6], trama[7], trama[8]);
                if (giroSostenido) gyro += acel.normalized; // +1 °/s vertical: sin cambiar la gravedad observada.
                EnviarTrama(Mathf.RoundToInt(trama[0] * 1000f), acel, gyro);
                Call(controlador, "LateUpdate");
                if (!HayQuietud()) continue;
                ventanasAceptadas++;
                if (primera.HasValue) continue;
                primera = tiempo;
                PulsarC();
            }
            if (giroSostenido)
            {
                PulsarC();
                Exigir(ventanasAceptadas == 0 && PlayerPrefs.GetString(clave, "") == previa,
                    "diagnostico con +1 grado/s sostenido: 0 ventanas elegibles y persistencia intacta");
            }
            else
            {
                Exigir(primera.HasValue && !string.IsNullOrEmpty(PlayerPrefs.GetString(clave, "")),
                    $"diagnostico original: {ventanasAceptadas} ventanas elegibles, primera a {primera:F3} s, C guardo");
            }
        }
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }

    private static FieldInfo Campo(string nombre) => controlador.GetType().GetField(nombre, Privado);
    private static void Call(object objeto, string metodo, params object[] args) =>
        objeto.GetType().GetMethod(metodo, Privado).Invoke(objeto, args);

    private static Quaternion LeerLegacy()
    {
        var datos = conexion.SensoresActivos[Mac];
        return new Quaternion(datos.qx, datos.qy, datos.qz, datos.qw);
    }

    private static void Neutro()
    {
        Muestra(Vector3.right, 0f, 0f);
        Call(controlador, "LateUpdate");
    }

    private static void Barrido(Vector3 eje, float destino, float origen = 0f)
    {
        const int muestras = 30;
        float velocidad = (destino - origen) / (muestras * 0.017f);
        for (int i = 1; i <= muestras; i++)
        {
            float angulo = Mathf.Lerp(origen, destino, (float)i / muestras);
            Muestra(eje, angulo, velocidad);
            Call(controlador, "LateUpdate");
        }
        Cercano(hueso.rotation, Mundial(eje, destino), 1f, $"montaje 30°, eje {eje}, giro {destino}°");
    }

    private static Quaternion Mundial(Vector3 eje, float grados) =>
        Quaternion.AngleAxis(grados, controlador.transform.rotation * eje) * huesoBase;

    private static Vector3 IntercambiarYZ(Vector3 vector) => new Vector3(vector.x, vector.z, vector.y);

    private static void Muestra(Vector3 eje, float angulo, float velocidad, float escalaAccel = 1f, Vector3 ruidoGyro = default)
    {
        Quaternion orientacion = Quaternion.AngleAxis(angulo, eje) * montaje;
        Quaternion inversa = Quaternion.Inverse(orientacion);
        Vector3 accel = escalaAccel * IntercambiarYZ(inversa * Vector3.up);
        Vector3 gyro = -IntercambiarYZ(inversa * (velocidad * eje));
        timestamp += 17;
        EnviarTrama(timestamp, accel, gyro + ruidoGyro);
    }

    private static void EnviarTrama(int marcaTiempo, Vector3 accel, Vector3 gyro)
    {
        string trama = string.Format(CultureInfo.InvariantCulture,
            "{{{0},{1},{2:R},{3:R},{4:R},{5:R},{6:R},{7:R},11,12,13,27.5}}",
            Mac, marcaTiempo, accel.x, accel.y, accel.z, gyro.x, gyro.y, gyro.z);
        Call(conexion, "ProcessData", trama);
    }

    private static void Cercano(Quaternion actual, Quaternion esperado, float tolerancia, string etiqueta)
    {
        float error = Quaternion.Angle(actual, esperado);
        Exigir(error <= tolerancia, $"{etiqueta}: error {error:F3}° (tolerancia {tolerancia}°)");
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
        Debug.Log($"[H005] OK {mensaje}");
    }
}
