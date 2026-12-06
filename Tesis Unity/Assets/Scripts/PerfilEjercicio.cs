using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

[CreateAssetMenu(fileName = "Nuevo ejercicio", menuName = "MoCap/Perfil de ejercicio")]
public class PerfilEjercicio : ScriptableObject
{
    private static readonly Regex FormatoMac = new Regex(@"^[0-9A-F]{2}(:[0-9A-F]{2}){5}$");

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

    [Header("Captura")]
    public ControladorVistaCamara.TipoVista vistaInicial;
    [Min(0.1f)] public float distanciaCamara = 8.2f;
    public float alturaCamara = 2.8f;

    public string Nombre => string.IsNullOrWhiteSpace(nombre) ? name : nombre;
    public string Familia => string.IsNullOrWhiteSpace(familia) ? "Otros" : familia;
    public bool AdmiteSinCargaExterna => admiteSinCargaExterna;

    public bool TryValidarReferencia(out string error)
    {
        if (referenciaCsv == null || string.IsNullOrWhiteSpace(referenciaCsv.text))
        {
            error = $"Falta asignar un CSV de referencia con datos al perfil «{Nombre}».";
            return false;
        }

        using (var lector = new StringReader(referenciaCsv.text))
        {
            lector.ReadLine();
            string linea;
            while ((linea = lector.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(linea)) continue;
                error = null;
                return true;
            }
        }

        error = $"El CSV de referencia del perfil «{Nombre}» solo tiene cabecera. Añade al menos una muestra.";
        return false;
    }

    public bool TryResolverSlots(SensorConfig configuracion, out List<SensorSlot> resultado, out string error)
    {
        resultado = new List<SensorSlot>();
        error = $"El perfil «{Nombre}» debe tener seis slots.";
        if (configuracion == null || slots == null || slots.Length != 6) return false;

        var nombres = new HashSet<string>();
        var huesos = new HashSet<HumanBodyBones>();
        var macs = new HashSet<string>();
        foreach (var entrada in slots)
        {
            var original = configuracion.sensores.Find(slot => slot != null && slot.Nombre == entrada?.slot);
            if (original == null || string.IsNullOrWhiteSpace(original.Nombre) ||
                !nombres.Add(original.Nombre) || !huesos.Add(original.HuesoAsociado) ||
                original.HuesoAsociado < HumanBodyBones.Hips || original.HuesoAsociado >= HumanBodyBones.LastBone)
            {
                error = $"Slot o hueso desconocido o repetido en «{Nombre}»: {entrada?.slot}.";
                return false;
            }

            string mac = (string.IsNullOrWhiteSpace(entrada.mac) ?
                configuracion.ObtenerMacPorNumero(entrada.numeroSensor) : entrada.mac)?.Trim().ToUpperInvariant();
            if (!EsMacValida(mac) || !macs.Add(mac))
            {
                error = $"MAC inválida o repetida en «{Nombre}», slot {original.Nombre}.";
                return false;
            }

            if (!EsEjeValido(entrada.mapX) || !EsEjeValido(entrada.mapY) || !EsEjeValido(entrada.mapZ))
            {
                error = $"Mapa de ejes inválido en «{Nombre}», slot {original.Nombre}.";
                return false;
            }

            resultado.Add(new SensorSlot
            {
                Nombre = original.Nombre,
                HuesoAsociado = original.HuesoAsociado,
                MacAddress = mac,
                mapX = entrada.mapX,
                mapY = entrada.mapY,
                mapZ = entrada.mapZ,
                mapW = original.mapW
            });
        }

        error = null;
        return true;
    }

    public static bool EsMacValida(string mac) => mac != null && FormatoMac.IsMatch(mac);
    public static bool EsEjeValido(string eje) => eje is "x" or "-x" or "y" or "-y" or "z" or "-z";
}
