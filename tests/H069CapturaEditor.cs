using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Banco de caracterización del montaje estático; se compila solo en la copia de pruebas.
public static class H069CapturaEditor
{
    private const string Mac = "02:00:00:00:00:69";
    private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    private const int PasoMs = 17;
    private const int Pasos = 36;
    private const float Elevacion = 36f;
    private const float ToleranciaEstatica = 1.5f;
    private const float ToleranciaEtapas = 0.15f;
    private static readonly FieldInfo muestraCruda = typeof(IMUData).GetField("muestraCruda", Privado);
    private static readonly FieldInfo orientacionFija = typeof(IMUData).GetField("orientacionFija", Privado);

    [Serializable]
    private sealed class ReferenciaMontaje
    {
        public Quaternion sensor;
        public Quaternion hueso;
    }

    public static void Caracterizar()
    {
        try
        {
            Exigir(PlayerSettings.companyName == "MoCapHarness" &&
                PlayerSettings.productName.StartsWith("TesisHarnessTest_H005_", StringComparison.Ordinal), "producto aislado");
            Exigir(!EditorApplication.isPlayingOrWillChangePlaymode, "solo modo edición");
            string evidencia = Environment.GetEnvironmentVariable("MOCAP_H069_EVIDENCIA");
            using (var csv = new StreamWriter(Path.Combine(evidencia, "H069-traza.csv")) { AutoFlush = true })
            {
                csv.WriteLine("hueso,rumbo_inicial_deg,inclinacion_montaje_deg,yaw_raiz_deg,fase,elevacion_entrada_deg," +
                    "mac,ms,ax_g,ay_g,az_g,gx_deg_s,gy_deg_s,gz_deg_s,mx,my,mz,temp_c," +
                    ColumnasQ("sensor_simulado_mundo") + "," + ColumnasQ("sensor_fijo") + "," +
                    ColumnasQ("esperada_avatar") + "," + ColumnasQ("pre_avatar") + "," +
                    ColumnasQ("post_avatar") + "," + ColumnasQ("pose_avatar") + "," +
                    "esperada_lateral,esperada_altura,esperada_frente,visible_lateral,visible_altura,visible_frente," +
                    "elevacion_pre_deg,cruce_pre_deg,giro_vertical_pre_deg,delta_altura_esperado,delta_altura_visible," +
                    "error_pre_deg,error_post_deg,error_pose_deg");

                foreach (var hueso in new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm })
                foreach (int inclinacion in new[] { 0, 30 })
                foreach (int yawRaiz in new[] { 0, 37 })
                foreach (int rumbo in new[] { 0, 45, 90, 180 })
                    Probar(csv, hueso, rumbo, inclinacion, yawRaiz);
            }
            Debug.Log("[H069] PASS caracterizar: 32 casos de montaje estatico");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static void Probar(StreamWriter csv, HumanBodyBones hueso, int rumbo, int inclinacion, int yawRaiz)
    {
        string caso = $"{hueso},{rumbo},{inclinacion},{yawRaiz}";
        Debug.Log($"[H069] Caso {caso} (hueso, rumbo, inclinacion, yaw raiz)");
        EditorSceneManager.OpenScene("Assets/Scenes/EscenaCapturaMoCap.unity");
        var conexion = Buscar<Conexion>();
        var controlador = Buscar<ControladorHuesosMoCap>();
        Exigir(!conexion.enabled && controlador.sistemaConexion == conexion, "Conexion de Captura desactivada y vinculada");
        var config = UnityEngine.Object.Instantiate(controlador.configuracionSensores);
        try
        {
            conexion.configuracionSensores = controlador.configuracionSensores = config;
            var slot = config.sensores.Single(s => s.HuesoAsociado == hueso);
            foreach (var sensor in config.sensores) sensor.MacAddress = "";
            slot.MacAddress = Mac;

            Quaternion raiz = Quaternion.AngleAxis(yawRaiz, Vector3.up);
            Quaternion invRaiz = Quaternion.Inverse(raiz);
            controlador.transform.rotation = raiz;
            conexion.CambiarSensibilidad(100f); // Pose directa en Edit Mode, sin Slerp dependiente de deltaTime.
            Llamar(conexion, "ReiniciarRecepcion");
            Llamar(controlador, "Start");

            bool izquierda = hueso == HumanBodyBones.LeftUpperArm;
            var animator = controlador.GetComponent<Animator>();
            Transform brazo = animator.GetBoneTransform(hueso);
            Transform codo = animator.GetBoneTransform(izquierda ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            Vector3 DireccionVisible() => invRaiz * (codo.position - brazo.position).normalized;
            Quaternion neutro = invRaiz * brazo.rotation;
            Vector3 direccionT = DireccionVisible();
            float lado = izquierda ? -1f : 1f;
            Exigir(lado * direccionT.x > 0.9f, "el brazo parte de la T del lado esperado");

            Vector3 ejeElevacion = lado * Vector3.forward;
            Vector3 ejeCruce = -lado * Vector3.right;
            Quaternion montaje = Quaternion.AngleAxis(rumbo, Vector3.up) *
                Quaternion.AngleAxis(inclinacion, new Vector3(1f, 0f, 2f));
            int ms = 0;

            (string trama, Quaternion simulada, Quaternion fija) Enviar(float grados, float velocidad, int intervaloMs)
            {
                // IMU rígida en el brazo. Generar gravedad y velocidad angular en el marco local del sensor.
                Quaternion simulada = raiz * Quaternion.AngleAxis(grados, ejeElevacion) * montaje;
                Quaternion inversa = Quaternion.Inverse(simulada);
                Vector3 accel = IntercambiarYZ(inversa * Vector3.up);
                Vector3 gyro = -IntercambiarYZ(inversa * (raiz * ejeElevacion * velocidad));
                ms += intervaloMs;
                string trama = $"{Mac},{ms},{Csv(accel)},{Csv(gyro)},11,12,13,27.5";
                Llamar(conexion, "ProcessData", "{" + trama + "}");
                Llamar(controlador, "LateUpdate");
                var datos = conexion.SensoresActivos[Mac];
                Quaternion? fija = (Quaternion?)orientacionFija.GetValue(datos);
                Exigir((bool)muestraCruda.GetValue(datos) && fija.HasValue &&
                    new Vector3(datos.ax, datos.ay, datos.az).Equals(accel) &&
                    new Vector3(datos.gx, datos.gy, datos.gz).Equals(gyro), "trama cruda decodificada y fusionada");
                return (trama, simulada, fija.Value);
            }

            string clave = $"MoCap_MontajeV1_{slot.Nombre}_{hueso}_{Mac}";
            Exigir(!PlayerPrefs.HasKey(clave), "referencia nueva para el caso");
            Quaternion fijaReposo = default;
            for (int i = 0; i < 24; i++)
            {
                if (i > 0) Thread.Sleep(40);
                var entrada = Enviar(0f, 0f, 40);
                fijaReposo = entrada.fija;
                // Todavía no hay candidata de montaje: el bloque de salida se deja vacío.
                csv.WriteLine($"{caso},reposo,0,{entrada.trama},{Csv(entrada.simulada)},{Csv(entrada.fija)}" + new string(',', 30));
            }
            Campo(controlador, "pendingCalibrarTPose").SetValue(controlador, true);
            Llamar(controlador, "LateUpdate");
            Exigir(PlayerPrefs.HasKey(clave), "C guardó la referencia estática real");
            var referencia = JsonUtility.FromJson<ReferenciaMontaje>(PlayerPrefs.GetString(clave));
            Exigir(Quaternion.Angle(fijaReposo, referencia.sensor) <= ToleranciaEtapas &&
                Quaternion.Angle(neutro, referencia.hueso) <= ToleranciaEtapas, "referencias fijas del sensor y de T guardadas");
            var relativas = Rotaciones(controlador, "ultimasRotacionesRelativasEstables");
            var objetivos = Rotaciones(controlador, "rotacionesObjetivoEstables");

            // Predicción de la firma estática: el yaw libre deja el eje del gesto girado -rumbo.
            // La trayectoria correcta usa siempre ejeElevacion, independientemente del montaje y del filtro.
            float rad = rumbo * Mathf.Deg2Rad;
            Vector3 ejeEstatico = Mathf.Cos(rad) * ejeElevacion + Mathf.Sin(rad) * ejeCruce;
            float errorMaximo = 0f;

            void Medir(string fase, float grados, float velocidad)
            {
                var entrada = Enviar(grados, velocidad, PasoMs);
                Quaternion esperada = Quaternion.AngleAxis(grados, ejeElevacion) * neutro;
                Vector3 direccionEsperada = Quaternion.AngleAxis(grados, ejeElevacion) * direccionT;
                // El controlador guarda qRel antes de la restricción. En mundo la candidata es
                // (raiz * qRel * invRaiz) * (raiz * referencia.hueso); aquí se expresa en avatar.
                Quaternion pre = relativas[hueso] * referencia.hueso;
                Quaternion post = invRaiz * objetivos[hueso];
                Quaternion pose = invRaiz * brazo.rotation;
                Vector3 visible = DireccionVisible();
                Vector3 direccionPose = pose * Quaternion.Inverse(neutro) * direccionT;
                Vector3 giro = VectorAngulo(relativas[hueso]);
                float elevacionPre = Vector3.Dot(giro, ejeElevacion);
                float crucePre = Vector3.Dot(giro, ejeCruce);
                float alturaEsperada = direccionEsperada.y - direccionT.y;
                float alturaVisible = visible.y - direccionT.y;
                float errorPre = Quaternion.Angle(pre, esperada);
                float errorPost = Quaternion.Angle(post, esperada);
                float errorPose = Quaternion.Angle(pose, esperada);
                errorMaximo = Mathf.Max(errorMaximo, Mathf.Max(errorPre, Mathf.Max(errorPost, errorPose)));

                csv.WriteLine($"{caso},{fase},{Numero(grados)},{entrada.trama},{Csv(entrada.simulada)},{Csv(entrada.fija)}," +
                    $"{Csv(esperada)},{Csv(pre)},{Csv(post)},{Csv(pose)},{Csv(direccionEsperada)},{Csv(visible)}," +
                    FormattableString.Invariant($"{elevacionPre:R},{crucePre:R},{giro.y:R},{alturaEsperada:R},{alturaVisible:R},{errorPre:R},{errorPost:R},{errorPose:R}"));
                Exigir(Quaternion.Angle(pre, post) <= ToleranciaEtapas &&
                    Quaternion.Angle(post, pose) <= ToleranciaEtapas &&
                    Vector3.Angle(direccionPose, visible) <= ToleranciaEtapas, $"{caso} {fase}: pre, post y pose coherentes");
                Quaternion giroEstatico = Quaternion.AngleAxis(grados, ejeEstatico);
                Exigir(Quaternion.Angle(pre, giroEstatico * neutro) <= ToleranciaEstatica &&
                    Mathf.Abs(visible.y - (giroEstatico * direccionT).y) <= 0.027f,
                    $"{caso} {fase}: eje firmado y altura de la caracterización estática");
                if (fase == "pico")
                {
                    Debug.Log(FormattableString.Invariant(
                        $"[H069] Pico {caso}: elevacion={elevacionPre:F3} cruce={crucePre:F3} altura={alturaVisible:F4} altura_esperada={alturaEsperada:F4} error_real={errorPose:F3}"));
                }
            }

            Medir("neutro", 0f, 0f);
            float rapidez = Elevacion / (Pasos * PasoMs * 0.001f);
            for (int paso = 1; paso <= Pasos; paso++)
                Medir(paso == Pasos ? "pico" : "ida", Elevacion * paso / Pasos, rapidez);
            for (int paso = Pasos - 1; paso >= 0; paso--)
                Medir(paso == 0 ? "retorno" : "vuelta", Elevacion * paso / Pasos, -rapidez);

            bool correccionIdeal = errorMaximo < 1f;
            Debug.Log(FormattableString.Invariant(
                $"[H069] {caso} correccion_ideal={(correccionIdeal ? "si" : "no")} error_max_deg={errorMaximo:F3}"));
            Exigir(correccionIdeal == (rumbo == 0), $"{caso}: distinguir firma estática de la trayectoria ideal (<1°)");
            PlayerPrefs.DeleteKey(clave);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(config);
        }
    }

    private static T Buscar<T>() where T : UnityEngine.Object =>
        UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include).Single();

    private static Dictionary<HumanBodyBones, Quaternion> Rotaciones(ControladorHuesosMoCap controlador, string campo) =>
        (Dictionary<HumanBodyBones, Quaternion>)Campo(controlador, campo).GetValue(controlador);

    private static FieldInfo Campo(ControladorHuesosMoCap controlador, string nombre) =>
        controlador.GetType().GetField(nombre, Privado);

    private static void Llamar(object objeto, string metodo, params object[] args) =>
        objeto.GetType().GetMethod(metodo, Privado).Invoke(objeto, args);

    private static Vector3 IntercambiarYZ(Vector3 vector) => new Vector3(vector.x, vector.z, vector.y);

    private static Vector3 VectorAngulo(Quaternion rotacion)
    {
        rotacion.ToAngleAxis(out float angulo, out Vector3 eje);
        return eje * Mathf.DeltaAngle(0f, angulo);
    }

    private static string ColumnasQ(string nombre) => $"{nombre}_qx,{nombre}_qy,{nombre}_qz,{nombre}_qw";
    private static string Numero(float valor) => valor.ToString("R", CultureInfo.InvariantCulture);
    private static string Csv(Vector3 v) => FormattableString.Invariant($"{v.x:R},{v.y:R},{v.z:R}");
    private static string Csv(Quaternion q) => FormattableString.Invariant($"{q.x:R},{q.y:R},{q.z:R},{q.w:R}");

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }
}
