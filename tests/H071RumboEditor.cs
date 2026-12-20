using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static AlineacionRumboBrazo;

public static class H071RumboEditor
{
    private static readonly Guid epoca = new Guid("00000000-0000-0000-0000-000000000071");
    private static readonly Guid otraEpoca = new Guid("00000000-0000-0000-0000-000000000072");
    private static readonly BrazoEnT derecha = new BrazoEnT(Lado.Derecho,
        Quaternion.AngleAxis(53f, new Vector3(2, 1, -3)), Vector3.right);
    private const string Mac = "02:00:00:00:00:71";
    private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;

    private sealed class Traza
    {
        public readonly List<Muestra> Muestras = new List<Muestra>();
        public readonly Ventana[] Bajadas = new Ventana[3];
        public Ventana Reposo;
        public long UltimoMs => Muestras[Muestras.Count - 1].AdquisicionMs;

        public Resultado Estimar(BrazoEnT brazo, long? ahora = null) =>
            AlineacionRumboBrazo.Estimar(Muestras, brazo, Reposo, Bajadas[0], Bajadas[1], Bajadas[2],
                ahora ?? UltimoMs, epoca);
    }

    public static void Verificar()
    {
        try
        {
            Exigir(PlayerSettings.companyName == "MoCapHarness" &&
                PlayerSettings.productName.StartsWith("TesisHarnessTest_H005_", StringComparison.Ordinal),
                "producto aislado");
            VerificarRechazos();
            string carpeta = Environment.GetEnvironmentVariable("MOCAP_H071_EVIDENCIA");
            using (var csv = new StreamWriter(Path.Combine(carpeta, "H071-reservados.csv")) { AutoFlush = true })
            {
                csv.WriteLine("caso,gesto,ms,error_avatar_deg,error_mundo_deg,fuera,altura,frente,esperado_fuera,esperada_altura,esperado_frente");
                ProbarMatrices(csv);
            }
            Debug.Log("[H071] PASS verificar: limites, 32 ideales y 32 trayectorias crudas, con controles de signo y plano");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static void ProbarMatrices(StreamWriter csv)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/EscenaCapturaMoCap.unity");
        var conexion = UnityEngine.Object.FindObjectsByType<Conexion>(FindObjectsInactive.Include).Single();
        Exigir(!conexion.enabled, "sin puerto en Captura");
        var procesar = typeof(Conexion).GetMethod("ProcessData", Privado);
        var reiniciar = typeof(Conexion).GetMethod("ReiniciarRecepcion", Privado);
        var fija = typeof(IMUData).GetField("orientacionFija", Privado);
        var cruda = typeof(IMUData).GetField("muestraCruda", Privado);
        float maxIdeal = 0f, maxCrudo = 0f;

        foreach (Lado lado in new[] { Lado.Izquierdo, Lado.Derecho })
        foreach (int inclinacion in new[] { 0, 30 })
        foreach (int yawRaiz in new[] { 0, 37 })
        foreach (int rumbo in new[] { 0, 45, 90, 180 })
        {
            string caso = $"{lado}-{inclinacion}-{yawRaiz}-{rumbo}";
            float signo = lado == Lado.Izquierdo ? -1f : 1f;
            Vector3 ejeBajada = -signo * Vector3.forward;
            var brazo = new BrazoEnT(lado, Quaternion.AngleAxis(53f * signo, new Vector3(2, 1, -3)),
                signo * Vector3.right);
            Quaternion raiz = Quaternion.AngleAxis(yawRaiz, Vector3.up);
            Quaternion montaje = Quaternion.AngleAxis(rumbo, Vector3.up) *
                Quaternion.AngleAxis(inclinacion, new Vector3(1f, 0f, 2f));

            Quaternion mundoSensorT = raiz * montaje;
            Vector3 gravedadLocalEnT = Quaternion.Inverse(mundoSensorT) * Vector3.up;
            Quaternion q0 = Quaternion.FromToRotation(gravedadLocalEnT, Vector3.up);
            Quaternion filtroDesdeAvatar = q0 * Quaternion.Inverse(montaje);
            Ajuste directo = null;
            for (int variante = 0; variante < 3; variante++)
            {
                Quaternion g = variante == 2 ? Quaternion.AngleAxis(67f, Vector3.up) * filtroDesdeAvatar : filtroDesdeAvatar;
                Muestra Ideal(Quaternion d, long ms) => Fabricar(ms, g * d * montaje, variante);
                Traza ideal = Generar(ejeBajada, Ideal);
                var ajuste = Aceptar(ideal.Estimar(brazo), "ideal " + caso);
                Quaternion hEsperada = Quaternion.Inverse(g);
                Exigir(Error(ajuste.FiltroAAvatar, hEsperada) < 1f, $"H lleva F a A: {caso}");
                if (variante == 0) directo = ajuste;
                if (variante == 1)
                    Exigir(Error(ajuste.FiltroAAvatar, directo.FiltroAAvatar) < 0.001f &&
                        Error(ajuste.SensorAFiltroEnT, directo.SensorAFiltroEnT) < 0.001f, $"q equivale a -q: {caso}");
                maxIdeal = Mathf.Max(maxIdeal, Reservados(variante == 0 ? csv : null, "ideal-" + caso,
                    brazo, raiz, ajuste, Ideal, ideal.UltimoMs, 100, 1f, compuesto: true));
            }

            reiniciar.Invoke(conexion, null);
            Quaternion anterior = mundoSensorT;
            long anteriorMs = 0;
            Muestra Filtrada(Quaternion d, long ms)
            {
                Quaternion mundoSensor = raiz * d * montaje;
                Quaternion inversa = Quaternion.Inverse(mundoSensor);
                float dt = (ms - anteriorMs) * 0.001f;
                Quaternion delta = Quaternion.Inverse(anterior) * mundoSensor;
                Vector3 v = new Vector3(delta.x, delta.y, delta.z);
                float norma = v.magnitude;
                Vector3 gyro = dt > 0f && norma > 1e-7f
                    ? v * (2f * Mathf.Atan2(norma, delta.w) * Mathf.Rad2Deg / (dt * norma))
                    : Vector3.zero;
                Vector3 accelRaw = IntercambiarYZ(inversa * Vector3.up);
                Vector3 gyroRaw = -IntercambiarYZ(gyro);
                procesar.Invoke(conexion, new object[] { $"{{{Mac},{ms},{Csv(accelRaw)},{Csv(gyroRaw)},11,12,13,27.5}}" });
                Exigir(conexion.SensoresActivos.TryGetValue(Mac, out var datos), "llegó la trama cruda");
                var accelLeida = new Vector3(datos.ax, datos.ay, datos.az);
                var giroLeido = new Vector3(datos.gx, datos.gy, datos.gz);
                var q = (Quaternion?)fija.GetValue(datos);
                Exigir((bool)cruda.GetValue(datos) && q.HasValue && accelLeida.Equals(accelRaw) &&
                    giroLeido.Equals(gyroRaw), "trama decodificada y fusionada por Madgwick");
                anterior = mundoSensor;
                anteriorMs = ms;
                return new Muestra(ms, epoca, IntercambiarYZ(accelLeida), -IntercambiarYZ(giroLeido), q.Value);
            }

            Traza crudo = Generar(ejeBajada, Filtrada, pasoMs: 17);
            var resultado = crudo.Estimar(brazo);
            var funcional = Aceptar(resultado, "crudo " + caso);
            float error = Reservados(csv, "crudo-" + caso, brazo, raiz, funcional,
                Filtrada, crudo.UltimoMs, 17, 2.5f, compuesto: false);
            maxCrudo = Mathf.Max(maxCrudo, error);
            Debug.Log(FormattableString.Invariant(
                $"[H071] crudo {caso} error_max_deg={error:F4} reposo_rms={resultado.Medicion.GiroRms:F4} consenso_deg={resultado.Medicion.SeparacionMaxGrados:F4}"));
        }

        Quaternion invertido = Quaternion.AngleAxis(180f, Vector3.right) * Quaternion.AngleAxis(61f, Vector3.up);
        Quaternion filtroInclinado = Quaternion.AngleAxis(2.5f, Vector3.right) * Quaternion.AngleAxis(123f, Vector3.up);
        Muestra Invertida(Quaternion d, long ms) => Con(Fabricar(ms, filtroInclinado * d * invertido, 2),
            accel: Quaternion.Inverse(d * invertido) * Vector3.up);
        Traza extra = Generar(Vector3.back, Invertida);
        Ajuste extraAjuste = Aceptar(extra.Estimar(derecha), "montaje invertido, vertical inclinada");
        maxIdeal = Mathf.Max(maxIdeal, Reservados(csv, "ideal-invertido",
            derecha, Quaternion.AngleAxis(37f, Vector3.up), extraAjuste, Invertida, extra.UltimoMs, 100, 1f, compuesto: true));

        Debug.Log(FormattableString.Invariant(
            $"[H071] error_max_deg ideal={maxIdeal:F4} (<1) crudo_madgwick={maxCrudo:F4} (<2.5)"));
    }

    private static float Reservados(StreamWriter csv, string caso, BrazoEnT brazo, Quaternion raiz,
        Ajuste ajuste, Func<Quaternion, long, Muestra> enviar, long ms, int pasoMs, float tolerancia, bool compuesto)
    {
        Vector3 lateral = brazo.HombroACodoAvatar;
        Quaternion alCostado = Quaternion.FromToRotation(lateral, Vector3.down);
        Vector3 rotacionLateral = lateral.x * Vector3.forward;
        Vector3 rotacionFrontal = Vector3.left;
        Vector3 codoLocal = Quaternion.Inverse(brazo.HuesoAAvatar) * lateral;
        Vector3 transversalLocal = Quaternion.Inverse(brazo.HuesoAAvatar) * Vector3.forward;
        float maximo = 0f;

        Vector3 Medir(string gesto, Quaternion d)
        {
            ms += pasoMs;
            Muestra m = enviar(d, ms);
            var (motivo, candidata) = ajuste.Predecir(m, ms, epoca);
            Exigir(motivo == Rechazo.Ninguno && candidata.HasValue, "hay pose " + caso);
            Quaternion esperada = d * brazo.HuesoAAvatar;
            float error = Error(candidata.Value, esperada);
            Quaternion poseMundo = raiz * candidata.Value;
            Vector3 codoMundo = raiz * (d * lateral);
            Vector3 transversalMundo = raiz * (d * Vector3.forward);
            float errorMundo = Mathf.Max(Vector3.Angle(poseMundo * codoLocal, codoMundo),
                Vector3.Angle(poseMundo * transversalLocal, transversalMundo));
            Vector3 direccion = candidata.Value * codoLocal;
            Vector3 dirEsperada = d * lateral;
            csv?.WriteLine(FormattableString.Invariant(
                $"{caso},{gesto},{ms},{error:R},{errorMundo:R},{Vector3.Dot(direccion, lateral):R},{direccion.y:R},{direccion.z:R},{Vector3.Dot(dirEsperada, lateral):R},{dirEsperada.y:R},{dirEsperada.z:R}"));
            Exigir(error < tolerancia && errorMundo < tolerancia,
                FormattableString.Invariant($"{caso} {gesto}: error {error:F4}°, mundo {errorMundo:F4}°, t={ms}"));
            maximo = Mathf.Max(maximo, Mathf.Max(error, errorMundo));
            return direccion;
        }

        int pasos = 1000 / pasoMs;
        for (int i = 1; i <= pasos; i++)
            Medir("al-costado", Quaternion.Slerp(Quaternion.identity, alCostado, i / (float)pasos));
        foreach (bool frontal in new[] { false, true })
        {
            string gesto = frontal ? "frontal" : "lateral";
            Vector3 eje = frontal ? rotacionFrontal : rotacionLateral;
            Vector3 Direccion(int i) => Medir(gesto, Quaternion.AngleAxis(48f * i / pasos, eje) * alCostado);
            float Pedido(Vector3 d) => frontal ? d.z : Vector3.Dot(d, lateral);
            float Ortogonal(Vector3 d) => frontal ? Vector3.Dot(d, lateral) : d.z;
            Vector3 inicio = Direccion(0), mitad = default, pico = default;
            for (int i = 1; i <= pasos; i++)
            {
                pico = Direccion(i);
                if (i == pasos / 2) mitad = pico;
            }
            Exigir(Pedido(pico) > Pedido(mitad) && Pedido(mitad) > Pedido(inicio) &&
                Pedido(pico) > 0.65f && Mathf.Abs(Ortogonal(pico)) < 0.08f &&
                pico.y > mitad.y && mitad.y > inicio.y, $"ida, signo y plano {caso} {gesto}");
            for (int i = pasos - 1; i >= 0; i--)
            {
                Vector3 vuelta = Direccion(i);
                if (i == pasos / 2) Exigir(Pedido(pico) > Pedido(vuelta) && vuelta.y < pico.y, "vuelta firmada");
                if (i == 0) Exigir(Vector3.Angle(vuelta, Vector3.down) < tolerancia, "retorno al costado");
            }
        }
        if (compuesto)
        {
            for (int i = 0; i <= 2 * pasos; i++)
            {
                float f = Mathf.Min(i, 2 * pasos - i) / (float)pasos;
                Quaternion d = Quaternion.AngleAxis(37f * f, Vector3.up) *
                    Quaternion.AngleAxis(42f * f, rotacionFrontal) *
                    Quaternion.AngleAxis(31f * f, Vector3.down) * alCostado;
                Medir("compuesto", d);
            }
        }
        return maximo;
    }

    private static Traza Generar(Vector3 eje, Func<Quaternion, long, Muestra> crear = null, int pasoMs = 100,
        Func<int, int, Quaternion> pasoBajada = null)
    {
        var t = new Traza();
        long ms = 0;
        void Agregar(Quaternion d)
        {
            t.Muestras.Add(crear == null ? Fabricar(ms, d) : crear(d, ms));
            ms += pasoMs;
        }
        for (int i = 0; i <= Mathf.CeilToInt(3000f / pasoMs); i++) Agregar(Quaternion.identity);
        t.Reposo = new Ventana(0, t.Muestras.Count - 1);
        int pasos = Mathf.CeilToInt(2500f / pasoMs);
        for (int repeticion = 0; repeticion < 3; repeticion++)
        {
            int inicio = t.Muestras.Count;
            Quaternion d = Quaternion.identity;
            Agregar(d);
            for (int i = 1; i <= pasos; i++)
            {
                d = pasoBajada == null ? Quaternion.AngleAxis(70f * i / pasos, eje) : pasoBajada(repeticion, i) * d;
                Agregar(d);
            }
            t.Bajadas[repeticion] = new Ventana(inicio, t.Muestras.Count - 1);
            for (int i = 0; i < 8; i++) Agregar(d);
            for (int i = 1; i <= pasos; i++) Agregar(Quaternion.Slerp(d, Quaternion.identity, i / (float)pasos));
        }
        return t;
    }

    private static void VerificarRechazos()
    {
        Vector3 eje = Vector3.back;
        Traza Base() => Generar(eje);
        void Caso(string nombre, Traza t, Rechazo esperado, long? ahora = null, BrazoEnT? brazo = null)
        {
            Resultado r = t.Estimar(brazo ?? derecha, ahora);
            Exigir(r.Motivo == esperado && (r.Alineacion != null) == (esperado == Rechazo.Ninguno) &&
                r.Medicion != null, $"{nombre}: esperado {esperado}, obtenido {r.Motivo}");
            Debug.Log($"[H071] {nombre}: {r.Motivo}");
        }

        foreach (int limite in new[] { 149, 150, 151 })
        {
            Traza t = Base();
            Caso($"edad {limite} ms", t, limite <= 150 ? Rechazo.Ninguno : Rechazo.Caducidad, t.UltimoMs + limite);
            int finBajada = t.Bajadas[1].Fin;
            for (int i = finBajada + 1; i < t.Muestras.Count; i++)
                t.Muestras[i] = Con(t.Muestras[i], ms: t.Muestras[i].AdquisicionMs + limite - 100);
            Caso($"hueco fuera de bajada {limite} ms", t, limite <= 150 ? Rechazo.Ninguno : Rechazo.Hueco);
        }

        foreach (float giro in new[] { 1.99f, 2f, 2.01f })
        {
            Traza t = Base();
            for (int i = 0; i <= t.Reposo.Fin; i++)
                t.Muestras[i] = Con(t.Muestras[i], giro: Vector3.right * (i % 2 == 0 ? giro : -giro));
            Caso($"quietud RMS alterno {giro:F2}", t, giro <= 2f ? Rechazo.Ninguno : Rechazo.Quietud);
        }
        foreach (float giro in new[] { 4.99f, 5f, 5.01f })
        {
            Traza t = Base();
            t.Muestras[4] = Con(t.Muestras[4], giro: Vector3.up * giro);
            Caso($"quietud giro pico {giro:F2}", t, giro <= 5f ? Rechazo.Ninguno : Rechazo.Quietud);
        }
        foreach (float gravedad in new[] { 0.919f, 0.92f, 0.921f, 1.079f, 1.08f, 1.081f })
        {
            Traza t = Base();
            t.Muestras[4] = Con(t.Muestras[4], accel: Vector3.up * gravedad);
            Caso($"quietud norma aceleracion {gravedad:F3}", t,
                gravedad >= 0.92f && gravedad <= 1.08f ? Rechazo.Ninguno : Rechazo.Quietud);
        }
        foreach (int duracion in new[] { 2999, 3000, 3001 })
        {
            Traza t = Base();
            int i = t.Reposo.Fin;
            t.Muestras[i] = Con(t.Muestras[i], ms: duracion);
            Caso($"quietud duracion {duracion} ms", t, duracion >= 3000 ? Rechazo.Ninguno : Rechazo.Quietud);
        }
        foreach (float angulo in new[] { 1.99f, 2f, 2.01f })
        {
            Traza t = Base();
            for (int i = 0; i <= t.Reposo.Fin; i++)
                t.Muestras[i] = Fabricar(t.Muestras[i].AdquisicionMs, Quaternion.AngleAxis(angulo * i / t.Reposo.Fin, Vector3.up));
            Caso($"quietud deriva de pose {angulo:F2}", t, angulo <= 2f ? Rechazo.Ninguno : Rechazo.Quietud);
            t = Base();
            for (int i = 0; i <= t.Reposo.Fin; i++)
                t.Muestras[i] = Con(t.Muestras[i], accel: Quaternion.AngleAxis(angulo * i / t.Reposo.Fin, Vector3.right) * Vector3.up);
            Caso($"quietud deriva vertical {angulo:F2}", t, angulo <= 2f ? Rechazo.Ninguno : Rechazo.Quietud);
        }
        foreach (float inclinacion in new[] { 19.99f, 20f, 20.01f, 89f })
            Caso($"inclinacion eje {inclinacion:F2}", Generar(Quaternion.AngleAxis(inclinacion, Vector3.right) * eje),
                inclinacion <= 20f ? Rechazo.Ninguno : Rechazo.EjeVertical);

        foreach (float arco in new[] { 24.99f, 25f, 25.01f })
            Caso($"arco {arco:F2}", Generar(eje, pasoBajada: (_, _) => Quaternion.AngleAxis(arco / 25, eje)),
                arco >= 25f ? Rechazo.Ninguno : Rechazo.Movimiento);
        foreach (float angulo in new[] { 11.99f, 12f, 12.01f, 90f, 180f })
            Caso($"consenso {angulo:F2}", Generar(eje, pasoBajada: (r, _) =>
                Quaternion.AngleAxis(2.8f, r == 1 ? Quaternion.AngleAxis(angulo, Vector3.up) * eje : eje)),
                angulo <= 12f ? Rechazo.Ninguno : Rechazo.Consenso);

        foreach (float arcoFuera in new[] { 14.99f, 15f, 15.01f })
        {
            Traza t = Generar(eje, pasoBajada: (r, i) => r == 0 && i == 7
                ? Quaternion.AngleAxis(arcoFuera, Vector3.right)
                : Quaternion.AngleAxis((100f - arcoFuera) / 24, eje));
            for (int i = 0; i < t.Muestras.Count; i++)
                t.Muestras[i] = Con(t.Muestras[i], ms: t.Muestras[i].AdquisicionMs + (i % 2 == 0 ? 0 : 20));
            Caso($"arco fuera del cono {arcoFuera:F2}%", t, arcoFuera <= 15f ? Rechazo.Ninguno : Rechazo.Ambiguedad);
            if (arcoFuera <= 15f)
                Exigir(Error(Quaternion.identity, Aceptar(t.Estimar(derecha), "impulso acotado").FiltroAAvatar) < 0.1f,
                    "el impulso no inclina H aunque sesgue la semilla");
        }

        foreach (float retroceso in new[] { 9.99f, 10f, 10.01f })
            Caso($"retroceso {retroceso:F2}%", Generar(eje, pasoBajada: (_, i) =>
                Quaternion.AngleAxis(i == 7 ? -retroceso : (100f - retroceso) / 24, eje)),
                retroceso <= 10f ? Rechazo.Ninguno : Rechazo.Ambiguedad);
        foreach (float salto in new[] { 24.99f, 25f, 25.01f })
        {
            Traza t = Base();
            int i = t.Bajadas[0].Fin + 1;
            t.Muestras[i] = Con(t.Muestras[i], q: Quaternion.AngleAxis(salto, eje) * t.Muestras[i].SensorAFiltro);
            Caso($"salto fuera de bajada {salto:F2}", t, salto <= 25f ? Rechazo.Ninguno : Rechazo.Salto);
        }

        Traza baseValida = Base();
        Caso("B_T nulo", baseValida, Rechazo.ReferenciaT,
            brazo: new BrazoEnT(Lado.Derecho, default, Vector3.right));
        Caso("B_T no finito", baseValida, Rechazo.ReferenciaT,
            brazo: new BrazoEnT(Lado.Derecho, new Quaternion(0, 0, 0, float.NaN), Vector3.right));
        Caso("B_T fuera de norma", baseValida, Rechazo.ReferenciaT,
            brazo: new BrazoEnT(Lado.Derecho, new Quaternion(0, 0, 0, 1.1f), Vector3.right));
        Caso("lado incompatible", baseValida, Rechazo.ReferenciaT,
            brazo: new BrazoEnT(Lado.Izquierdo, Quaternion.identity, Vector3.right));
        Caso("muestra futura", baseValida, Rechazo.Tiempo, baseValida.UltimoMs - 1);
        Resultado rangos = AlineacionRumboBrazo.Estimar(baseValida.Muestras, derecha, baseValida.Reposo,
            baseValida.Bajadas[0], baseValida.Bajadas[1], baseValida.Bajadas[1], baseValida.UltimoMs, epoca);
        Exigir(rangos.Motivo == Rechazo.Ventanas && rangos.Alineacion == null, "ventanas no se solapan");

        var salida = Aceptar(baseValida.Estimar(derecha), "base");
        Muestra ultima = baseValida.Muestras[baseValida.Muestras.Count - 1];
        Exigir(salida.Predecir(ultima, baseValida.UltimoMs + 150, epoca).HuesoAAvatar.HasValue &&
            salida.Predecir(ultima, baseValida.UltimoMs + 151, epoca) == (Rechazo.Caducidad, null) &&
            salida.Predecir(ultima, baseValida.UltimoMs, otraEpoca) == (Rechazo.Epoca, null) &&
            salida.Predecir(Con(ultima, nuevaEpoca: otraEpoca), baseValida.UltimoMs, epoca) == (Rechazo.Epoca, null) &&
            salida.Predecir(baseValida.Muestras[0], 0, epoca) == (Rechazo.Tiempo, null), "vigencia de pose");

        void Corromper(string nombre, Func<Muestra, Muestra> cambiar, Rechazo motivo)
        {
            Traza t = Base();
            int i = t.Bajadas[0].Fin + 3;
            t.Muestras[i] = cambiar(t.Muestras[i]);
            Caso(nombre, t, motivo);
            Exigir(t.Estimar(derecha).Medicion.IndiceFallo == i, "localizar " + nombre);
        }
        Corromper("q nulo fuera de bajada", m => Con(m, q: new Quaternion()), Rechazo.Muestra);
        Corromper("q no finito", m => Con(m, q: new Quaternion(float.NaN, 0, 0, 1)), Rechazo.Muestra);
        Corromper("aceleracion nula", m => Con(m, accel: Vector3.zero), Rechazo.Muestra);
        Corromper("giro infinito", m => Con(m, giro: new Vector3(0, float.PositiveInfinity, 0)), Rechazo.Muestra);
        Corromper("epoca cambia", m => Con(m, nuevaEpoca: otraEpoca), Rechazo.Epoca);
        Corromper("fecha repetida", m => Con(m, ms: m.AdquisicionMs - 100), Rechazo.Tiempo);

        VerificarGestoCoherenteMalEtiquetado();
    }

    private static void VerificarGestoCoherenteMalEtiquetado()
    {
        foreach (Vector3 ejeErroneo in new[] { Vector3.left, Vector3.forward })
        {
            Traza t = Generar(ejeErroneo);
            var alineacion = Aceptar(t.Estimar(derecha), "gesto coherente mal etiquetado");
            Quaternion esperado = Quaternion.AngleAxis(53, Vector3.left);
            var candidata = alineacion.Predecir(Fabricar(t.UltimoMs, esperado), t.UltimoMs, epoca).HuesoAAvatar;
            Exigir(candidata.HasValue && Error(candidata.Value, esperado * derecha.HuesoAAvatar) > 30f,
                "oraculo reservado descubre plano o sentido incorrecto");
        }
    }

    private static Muestra Fabricar(long ms, Quaternion q, int variante = 0)
    {
        if (variante == 1 || (variante == 2 && ms % 200 == 0)) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
        return new Muestra(ms, epoca, Quaternion.Inverse(q) * Vector3.up, Vector3.zero, q);
    }

    private static Muestra Con(Muestra m, long? ms = null, Quaternion? q = null, Vector3? accel = null,
        Vector3? giro = null, Guid? nuevaEpoca = null) =>
        new Muestra(ms ?? m.AdquisicionMs, nuevaEpoca ?? m.Epoca, accel ?? m.AceleracionG,
            giro ?? m.GiroGradosSegundo, q ?? m.SensorAFiltro);

    private static Vector3 IntercambiarYZ(Vector3 v) => new Vector3(v.x, v.z, v.y);
    private static string Csv(Vector3 v) => FormattableString.Invariant($"{v.x:R},{v.y:R},{v.z:R}");

    private static float Error(Quaternion a, Quaternion b)
    {
        double Dot(Quaternion p, Quaternion q) =>
            (double)p.x * q.x + (double)p.y * q.y + (double)p.z * q.z + (double)p.w * q.w;
        double cos = Math.Abs(Dot(a, b)) / Math.Sqrt(Dot(a, a) * Dot(b, b));
        return (float)(2 * Math.Acos(Math.Min(1, cos)) * 180 / Math.PI);
    }

    private static Ajuste Aceptar(Resultado r, string nombre)
    {
        Exigir(r.Motivo == Rechazo.Ninguno && r.Alineacion != null && r.Medicion.Bajadas.Count == 3 &&
            Mathf.Abs(Quaternion.Dot(r.Alineacion.FiltroAAvatar, r.Alineacion.FiltroAAvatar) - 1f) < 1e-5f,
            $"{nombre}: {r.Motivo}, indice={r.Medicion.IndiceFallo}, salto={r.Medicion.SaltoMaxGrados}, deriva={r.Medicion.DerivaPoseGrados}");
        return r.Alineacion;
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new InvalidOperationException(mensaje);
    }
}
