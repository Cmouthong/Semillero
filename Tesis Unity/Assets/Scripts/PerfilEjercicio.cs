using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Nuevo ejercicio", menuName = "MoCap/Perfil de ejercicio")]
public class PerfilEjercicio : ScriptableObject
{
    [Serializable]
    private class SlotConfig
    {
        [Tooltip("Nombre exacto del slot en ConfiguracionSensores. Conserva su hueso y su vínculo de montaje.")]
        public string slot;
        [Min(0)] public int numeroSensor;
        [Tooltip("Opcional: MAC explícita en lugar del número del inventario.")]
        public string mac;
        public string mapX = "x";
        public string mapY = "z";
        public string mapZ = "-y";
    }

    [Serializable]
    private class DefinicionRepeticiones
    {
        public string columnaPrincipal;
        [Tooltip("1 si el ángulo aumenta en la ida, -1 si disminuye.")]
        public int sentido;
        public float anguloBase = 0;
        public float toleranciaBase = 0;
        public float excursionMinima = 0;
        public string faseIda;
        public string faseVuelta;
    }

    [SerializeField] private string nombre;
    [SerializeField] private string familia;
    [SerializeField] private bool admiteSinCargaExterna;
    [SerializeField] private SlotConfig[] slots = new SlotConfig[6];

    [Header("Comparación")]
    [Tooltip("CSV de referencia obligatorio, sin datos personales. Se puede elegir otro archivo en Comparación.")]
    public TextAsset referenciaCsv;
    public bool referenciaSintetica;
    [Tooltip("Columnas de ángulos que se resaltan si están presentes en ambos CSV (ej. Codo_Izq(deg)).")]
    public string[] articulacionesDestacadas;
    [SerializeField, Tooltip("Opcional: serie principal y fases descriptivas para la sesión evaluada.")]
    private DefinicionRepeticiones repeticiones;

    internal string SerializarRepeticiones() =>
        string.IsNullOrWhiteSpace(repeticiones?.columnaPrincipal) ? "{}" : JsonUtility.ToJson(repeticiones);

    [Header("Captura")]
    public ControladorVistaCamara.TipoVista vistaInicial;
    [Min(0.1f)] public float distanciaCamara = 8.2f;
    public float alturaCamara = 2.8f;

    [Header("Guía angular")]
    [SerializeField, Tooltip("Opcional. Una fila por articulación y fase, de 0 a 180 grados con hasta tres decimales. Una lista vacía conserva la vista habitual.")]
    private RangoGuiaAngular[] rangosGuiaAngular = Array.Empty<RangoGuiaAngular>();

    public string Nombre => string.IsNullOrWhiteSpace(nombre) ? name : nombre;
    public string Familia => string.IsNullOrWhiteSpace(familia) ? "Otros" : familia;
    public bool AdmiteSinCargaExterna => admiteSinCargaExterna;

    public bool TryObtenerGuiaAngular(out IReadOnlyList<RangoGuiaAngular> rangos, out string error)
    {
        bool valida = ReglasPerfilEjercicio.TryValidarGuiaAngular(Nombre, rangosGuiaAngular, out error);
        rangos = valida && rangosGuiaAngular != null ? rangosGuiaAngular : Array.Empty<RangoGuiaAngular>();
        return valida;
    }

    public bool TryValidarReferencia(out string error) =>
        ReglasPerfilEjercicio.TryValidarReferencia(Nombre, referenciaCsv != null ? referenciaCsv.text : null, out error);

    public bool TryResolverSlots(SensorConfig configuracion, out List<SensorSlot> resultado, out string error)
    {
        resultado = new List<SensorSlot>();
        if (configuracion == null || slots == null)
        {
            error = $"El perfil «{Nombre}» debe tener seis slots.";
            return false;
        }

        var entradas = new List<EntradaSlotPerfil>(slots.Length);
        foreach (var entrada in slots)
        {
            entradas.Add(entrada == null ? null : new EntradaSlotPerfil
            {
                Slot = entrada.slot,
                NumeroSensor = entrada.numeroSensor,
                Mac = entrada.mac,
                MapX = entrada.mapX,
                MapY = entrada.mapY,
                MapZ = entrada.mapZ
            });
        }

        var catalogo = new List<SlotCatalogoPerfil>();
        if (configuracion.sensores != null)
        {
            foreach (var sensor in configuracion.sensores)
            {
                if (sensor == null) continue;
                catalogo.Add(new SlotCatalogoPerfil
                {
                    Nombre = sensor.Nombre,
                    Hueso = (int)sensor.HuesoAsociado,
                    MapW = sensor.mapW
                });
            }
        }

        bool valido = ReglasPerfilEjercicio.TryResolverSlots(Nombre, entradas, catalogo,
            configuracion.ObtenerMacPorNumero, out var resueltos, out error);

        // La salida pública conserva los slots resueltos antes del primer error.
        foreach (var resuelto in resueltos)
        {
            resultado.Add(new SensorSlot
            {
                Nombre = resuelto.Nombre,
                HuesoAsociado = (HumanBodyBones)resuelto.Hueso,
                MacAddress = resuelto.Mac,
                mapX = resuelto.MapX,
                mapY = resuelto.MapY,
                mapZ = resuelto.MapZ,
                mapW = resuelto.MapW
            });
        }
        return valido;
    }

    public static bool EsMacValida(string mac) => ReglasPerfilEjercicio.EsMacValida(mac);
    public static bool EsEjeValido(string eje) => ReglasPerfilEjercicio.EsEjeValido(eje);
}
