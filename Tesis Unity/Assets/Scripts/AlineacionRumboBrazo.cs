using System;
using System.Collections.Generic;
using UnityEngine;

public static class AlineacionRumboBrazo
{
    private const long MaxIntervaloMs = 150;
    private const float MaxSaltoGrados = 25f;
    private const float MargenAngular = 0.001f;
    private static readonly float cosCono = Mathf.Cos(15f * Mathf.Deg2Rad);

    public enum Lado { Izquierdo = 1, Derecho }
    public enum Rechazo
    {
        Ninguno, Ventanas, ReferenciaT, Muestra, Epoca, Tiempo, Caducidad, Hueco, Salto,
        Quietud, VerticalReposo, InicioBajada, Movimiento, EjeVertical, Ambiguedad, Consenso
    }

    public readonly struct Muestra
    {
        public readonly long AdquisicionMs;
        public readonly Guid Epoca;
        public readonly Vector3 AceleracionG, GiroGradosSegundo;
        public readonly Quaternion SensorAFiltro;

        public Muestra(long adquisicionMs, Guid epoca, Vector3 aceleracionG, Vector3 giroGradosSegundo,
            Quaternion sensorAFiltro)
        {
            AdquisicionMs = adquisicionMs;
            Epoca = epoca;
            AceleracionG = aceleracionG;
            GiroGradosSegundo = giroGradosSegundo;
            SensorAFiltro = sensorAFiltro;
        }
    }

    public readonly struct BrazoEnT
    {
        public readonly Lado Lado;
        public readonly Quaternion HuesoAAvatar;
        public readonly Vector3 HombroACodoAvatar;

        public BrazoEnT(Lado lado, Quaternion huesoAAvatar, Vector3 hombroACodoAvatar)
        {
            Lado = lado;
            HuesoAAvatar = huesoAAvatar;
            HombroACodoAvatar = hombroACodoAvatar;
        }
    }

    public readonly struct Ventana
    {
        public readonly int Inicio, Fin;

        public Ventana(int inicio, int finInclusivo)
        {
            Inicio = inicio;
            Fin = finInclusivo;
        }
    }

    public struct MedidasBajada
    {
        public float ArcoGrados { get; internal set; }
        public float ArcoNetoGrados { get; internal set; }
        public float FraccionFueraDelCono { get; internal set; }
        public float FraccionRetroceso { get; internal set; }
        public float InclinacionGrados { get; internal set; }
    }

    public sealed class Metricas
    {
        public int? IndiceFallo { get; internal set; }
        public long? EdadMs { get; internal set; }
        public long? HuecoMaxMs { get; internal set; }
        public float? SaltoMaxGrados { get; internal set; }
        public long? ReposoMs { get; internal set; }
        public float? GiroRms { get; internal set; }
        public float? GiroPico { get; internal set; }
        public float? DesvioAceleracionG { get; internal set; }
        public float? DerivaPoseGrados { get; internal set; }
        public float? DerivaVerticalGrados { get; internal set; }
        public float? VerticalReposoGrados { get; internal set; }
        public float? SeparacionMaxGrados { get; internal set; }
        public IReadOnlyList<MedidasBajada> Bajadas { get; internal set; } = Array.Empty<MedidasBajada>();
    }

    public sealed class Resultado
    {
        public Ajuste Alineacion { get; }
        public Rechazo Motivo { get; }
        public Metricas Medicion { get; }

        internal Resultado(Rechazo motivo, Metricas medicion, Ajuste alineacion = null)
        {
            Motivo = motivo;
            Medicion = medicion;
            Alineacion = alineacion;
        }
    }

    public sealed class Ajuste
    {
        public Quaternion FiltroAAvatar { get; }
        public Quaternion SensorAFiltroEnT { get; }
        public BrazoEnT ReferenciaT { get; }
        public Guid Epoca { get; }
        public long ReferenciaMs { get; }

        internal Ajuste(Quaternion h, Quaternion q0, BrazoEnT referencia, Guid epoca, long referenciaMs)
        {
            FiltroAAvatar = h;
            SensorAFiltroEnT = q0;
            ReferenciaT = referencia;
            Epoca = epoca;
            ReferenciaMs = referenciaMs;
        }

        public (Rechazo Motivo, Quaternion? HuesoAAvatar) Predecir(Muestra muestra, long ahoraMs, Guid epocaVigente)
        {
            if (muestra.Epoca != Epoca || epocaVigente != Epoca) return (Rechazo.Epoca, null);
            if (muestra.AdquisicionMs < ReferenciaMs || ahoraMs < muestra.AdquisicionMs)
                return (Rechazo.Tiempo, null);
            if (ahoraMs - muestra.AdquisicionMs > MaxIntervaloMs) return (Rechazo.Caducidad, null);
            if (!Valida(muestra)) return (Rechazo.Muestra, null);
            Quaternion d = muestra.SensorAFiltro.normalized * Quaternion.Inverse(SensorAFiltroEnT);
            Quaternion h = FiltroAAvatar;
            return (Rechazo.Ninguno, (h * d * Quaternion.Inverse(h) * ReferenciaT.HuesoAAvatar).normalized);
        }
    }

    public static Resultado Estimar(IReadOnlyList<Muestra> traza, BrazoEnT brazo, Ventana reposo,
        Ventana primera, Ventana segunda, Ventana tercera, long ahoraMs, Guid epoca)
    {
        var m = new Metricas();
        Resultado Fallo(Rechazo motivo, int? indice = null)
        {
            m.IndiceFallo = indice;
            return new Resultado(motivo, m);
        }

        Ventana[] bajadas = { primera, segunda, tercera };
        if (traza == null || reposo.Inicio != 0 || !VentanaValida(reposo, traza.Count) ||
            !VentanaValida(primera, traza.Count) || !VentanaValida(segunda, traza.Count) ||
            !VentanaValida(tercera, traza.Count) || reposo.Fin >= primera.Inicio ||
            primera.Fin >= segunda.Inicio || segunda.Fin >= tercera.Inicio)
            return Fallo(Rechazo.Ventanas);

        Vector3 lateral = brazo.Lado == Lado.Izquierdo ? Vector3.left : Vector3.right;
        if ((brazo.Lado != Lado.Izquierdo && brazo.Lado != Lado.Derecho) ||
            !RotacionValida(brazo.HuesoAAvatar) || !VectorNoNulo(brazo.HombroACodoAvatar) ||
            Angulo(brazo.HombroACodoAvatar.normalized, lateral) > 10f + MargenAngular)
            return Fallo(Rechazo.ReferenciaT);
        if (epoca == Guid.Empty) return Fallo(Rechazo.Epoca);

        var q = new Quaternion[traza.Count];
        m.HuecoMaxMs = 0;
        m.SaltoMaxGrados = 0;
        for (int i = 0; i < traza.Count; i++)
        {
            Muestra actual = traza[i];
            if (!Valida(actual)) return Fallo(Rechazo.Muestra, i);
            if (actual.Epoca != epoca) return Fallo(Rechazo.Epoca, i);
            if (actual.AdquisicionMs < 0 || actual.AdquisicionMs > ahoraMs)
                return Fallo(Rechazo.Tiempo, i);
            q[i] = actual.SensorAFiltro.normalized;
            if (i == 0) continue;
            long hueco = actual.AdquisicionMs - traza[i - 1].AdquisicionMs;
            if (hueco <= 0) return Fallo(Rechazo.Tiempo, i);
            m.HuecoMaxMs = Math.Max(m.HuecoMaxMs.Value, hueco);
            if (hueco > MaxIntervaloMs) return Fallo(Rechazo.Hueco, i);
            float salto = Incremento(q[i], q[i - 1]).magnitude;
            m.SaltoMaxGrados = Mathf.Max(m.SaltoMaxGrados.Value, salto);
            if (salto > MaxSaltoGrados + MargenAngular) return Fallo(Rechazo.Salto, i);
        }

        m.EdadMs = ahoraMs - traza[traza.Count - 1].AdquisicionMs;
        if (m.EdadMs > MaxIntervaloMs) return Fallo(Rechazo.Caducidad, traza.Count - 1);

        var (q0, vertical) = MedirReposo(traza, reposo, q, m);
        if (m.ReposoMs < 3000 || m.GiroRms > 2f || m.GiroPico > 5f ||
            m.DesvioAceleracionG > 0.080001f || m.DerivaPoseGrados > 2f + MargenAngular ||
            m.DerivaVerticalGrados > 2f + MargenAngular)
            return Fallo(Rechazo.Quietud);
        if (m.VerticalReposoGrados > 3f + MargenAngular) return Fallo(Rechazo.VerticalReposo);

        Vector3 sumaEjes = Vector3.zero;
        var ejes = new Vector3[bajadas.Length];
        var medidas = new List<MedidasBajada>(bajadas.Length);
        m.Bajadas = medidas.AsReadOnly();
        for (int i = 0; i < bajadas.Length; i++)
        {
            Ventana bajada = bajadas[i];
            if (Incremento(q[bajada.Inicio], q0).magnitude > 5f + MargenAngular)
                return Fallo(Rechazo.InicioBajada, bajada.Inicio);
            var (motivo, eje, metricas) = MedirBajada(q, bajada, vertical);
            medidas.Add(metricas);
            if (motivo != Rechazo.Ninguno) return Fallo(motivo, bajada.Inicio);
            ejes[i] = eje;
            sumaEjes += eje;
            for (int j = 0; j < i; j++)
                m.SeparacionMaxGrados = Mathf.Max(m.SeparacionMaxGrados ?? 0f, Angulo(eje, ejes[j]));
        }
        if (m.SeparacionMaxGrados > 12f + MargenAngular) return Fallo(Rechazo.Consenso);

        Vector3 ejeAvatar = Vector3.Cross(brazo.HombroACodoAvatar.normalized, Vector3.down).normalized;
        Quaternion baseAvatar = Quaternion.LookRotation(ejeAvatar, Vector3.up);
        Quaternion baseFiltro = Quaternion.LookRotation(sumaEjes.normalized, vertical);
        Quaternion h = (baseAvatar * Quaternion.Inverse(baseFiltro)).normalized;
        var referencia = new BrazoEnT(brazo.Lado, brazo.HuesoAAvatar.normalized, brazo.HombroACodoAvatar.normalized);
        return new Resultado(Rechazo.Ninguno, m, new Ajuste(h, q0, referencia, epoca, traza[reposo.Fin].AdquisicionMs));
    }

    private static (Quaternion q0, Vector3 vertical) MedirReposo(IReadOnlyList<Muestra> traza, Ventana reposo,
        Quaternion[] q, Metricas m)
    {
        m.ReposoMs = traza[reposo.Fin].AdquisicionMs - traza[0].AdquisicionMs;
        Vector4 sumaQ = Vector4.zero;
        Vector3 sumaVertical = Vector3.zero;
        Vector3 verticalInicial = q[0] * traza[0].AceleracionG.normalized;
        double sumaGiro2 = 0;
        float pico = 0f, desvioG = 0f, derivaPose = 0f, derivaVertical = 0f;
        for (int i = 0; i <= reposo.Fin; i++)
        {
            long anterior = traza[Mathf.Max(0, i - 1)].AdquisicionMs;
            long siguiente = traza[Mathf.Min(reposo.Fin, i + 1)].AdquisicionMs;
            long pesoDoble = siguiente - anterior;
            float peso = (float)(pesoDoble / (2.0 * m.ReposoMs.Value));
            Vector3 vertical = q[i] * traza[i].AceleracionG.normalized;
            float giro2 = traza[i].GiroGradosSegundo.sqrMagnitude;
            Vector4 componentes = new Vector4(q[i].x, q[i].y, q[i].z, q[i].w);
            sumaQ += componentes * (Quaternion.Dot(q[0], q[i]) < 0 ? -peso : peso);
            sumaVertical += vertical * peso;
            sumaGiro2 += (double)giro2 * pesoDoble;
            pico = Mathf.Max(pico, Mathf.Sqrt(giro2));
            desvioG = Mathf.Max(desvioG, Mathf.Abs(traza[i].AceleracionG.magnitude - 1f));
            derivaPose = Mathf.Max(derivaPose, Incremento(q[i], q[0]).magnitude);
            derivaVertical = Mathf.Max(derivaVertical, Angulo(vertical, verticalInicial));
        }
        m.GiroRms = (float)Math.Sqrt(sumaGiro2 / (2.0 * m.ReposoMs.Value));
        m.GiroPico = pico;
        m.DesvioAceleracionG = desvioG;
        m.DerivaPoseGrados = derivaPose;
        m.DerivaVerticalGrados = derivaVertical;
        Vector3 arriba = sumaVertical.normalized;
        m.VerticalReposoGrados = Angulo(arriba, Vector3.up);
        return (new Quaternion(sumaQ.x, sumaQ.y, sumaQ.z, sumaQ.w).normalized, arriba);
    }

    private static (Rechazo motivo, Vector3 eje, MedidasBajada metricas) MedirBajada(Quaternion[] q,
        Ventana bajada, Vector3 vertical)
    {
        var medidas = new MedidasBajada();
        var incrementos = new Vector3[bajada.Fin - bajada.Inicio];
        Vector3 resultante = Vector3.zero;
        for (int i = 0; i < incrementos.Length; i++)
        {
            int j = bajada.Inicio + i;
            Vector3 paso = Incremento(q[j + 1], q[j]);
            incrementos[i] = paso;
            resultante += paso;
            medidas.ArcoGrados += paso.magnitude;
        }
        if (medidas.ArcoGrados < 25f - MargenAngular) return (Rechazo.Movimiento, default, medidas);

        Vector3 semilla = resultante.normalized;
        Vector3 refit = Vector3.zero;
        foreach (Vector3 paso in incrementos)
            if (Vector3.Dot(paso, semilla) >= paso.magnitude * cosCono) refit += paso;
        if (refit.sqrMagnitude == 0f) return (Rechazo.Ambiguedad, default, medidas);

        Vector3 eje = refit.normalized;
        float fuera = 0f, avance = 0f, retroceso = 0f;
        foreach (Vector3 paso in incrementos)
        {
            float arco = paso.magnitude;
            float proyeccion = Vector3.Dot(paso, eje);
            if (proyeccion < arco * cosCono) fuera += arco;
            avance += Mathf.Max(0f, proyeccion);
            retroceso += Mathf.Max(0f, -proyeccion);
        }
        medidas.ArcoNetoGrados = avance - retroceso;
        medidas.FraccionFueraDelCono = fuera / medidas.ArcoGrados;
        medidas.FraccionRetroceso = retroceso / (avance + retroceso);
        medidas.InclinacionGrados = Mathf.Asin(Mathf.Clamp01(Mathf.Abs(Vector3.Dot(eje, vertical)))) * Mathf.Rad2Deg;
        if (medidas.FraccionFueraDelCono > 0.15001f || medidas.FraccionRetroceso > 0.10001f)
            return (Rechazo.Ambiguedad, default, medidas);
        if (medidas.ArcoNetoGrados < 25f - MargenAngular || medidas.ArcoNetoGrados > 110f + MargenAngular)
            return (Rechazo.Movimiento, default, medidas);
        if (medidas.InclinacionGrados > 20f + MargenAngular) return (Rechazo.EjeVertical, default, medidas);
        return (Rechazo.Ninguno, Vector3.ProjectOnPlane(eje, vertical).normalized, medidas);
    }

    private static Vector3 Incremento(Quaternion actual, Quaternion anterior)
    {
        Quaternion d = actual * Quaternion.Inverse(anterior);
        Vector3 v = new Vector3(d.x, d.y, d.z);
        if (d.w < 0f) v = -v;
        float norma = v.magnitude;
        return norma == 0f ? Vector3.zero : v * (2f * Mathf.Atan2(norma, Mathf.Abs(d.w)) * Mathf.Rad2Deg / norma);
    }

    private static float Angulo(Vector3 a, Vector3 b) =>
        Mathf.Atan2(Vector3.Cross(a, b).magnitude, Vector3.Dot(a, b)) * Mathf.Rad2Deg;

    private static bool VentanaValida(Ventana v, int n) => v.Inicio >= 0 && v.Inicio < v.Fin && v.Fin < n;
    private static bool Finito(float x) => !float.IsNaN(x) && !float.IsInfinity(x);
    private static bool VectorNoNulo(Vector3 v) => v.sqrMagnitude > 1e-10f && Finito(v.sqrMagnitude);
    private static bool Valida(Muestra m) => VectorNoNulo(m.AceleracionG) &&
        Finito(m.GiroGradosSegundo.sqrMagnitude) && RotacionValida(m.SensorAFiltro);

    private static bool RotacionValida(Quaternion q)
    {
        float norma2 = Quaternion.Dot(q, q);
        return norma2 >= 0.98f * 0.98f && norma2 <= 1.02f * 1.02f;
    }
}
