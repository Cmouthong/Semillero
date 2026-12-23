using UnityEngine;
using System.Collections.Generic;

// Definimos la estructura de un "Slot" o espacio para cada sensor
[System.Serializable]
public class SensorSlot
{
    [Tooltip("Nombre legible para humanos (ej. 'Muslo Derecho')")]
    public string Nombre;

    [Tooltip("La dirección MAC única de este sensor (ej. '84:CC:A8:12:34:56')")]
    public string MacAddress;

    [Tooltip("Selecciona a qué hueso del modelo Humanoid afectará este sensor")]
    public HumanBodyBones HuesoAsociado = HumanBodyBones.LastBone;

    [Header("Mapeo Personalizado de Ejes")]
    public string mapX = EjeXPredeterminado;
    public string mapY = EjeYPredeterminado;
    public string mapZ = EjeZPredeterminado;
    public string mapW = EjeWPredeterminado;

    [Header("Mapa fijo del avatar (vacío: usa el mapa del catálogo)")]
    public string mapaFijoX;
    public string mapaFijoY;
    public string mapaFijoZ;

    internal const string EjeXPredeterminado = "x";
    internal const string EjeYPredeterminado = "z";
    internal const string EjeZPredeterminado = "-y";
    internal const string EjeWPredeterminado = "w";

    public SensorSlot Copiar() => (SensorSlot)MemberwiseClone();
}

[System.Serializable]
public class SensorNumerado
{
    [Min(1)] public int numero;
    public string mac;
}

// Esto nos permite crear archivos de configuración directamente desde el menú de Unity
[CreateAssetMenu(fileName = "ConfiguracionSensores", menuName = "MoCap/Configuración de Sensores", order = 1)]
public class SensorConfig : ScriptableObject
{
    [Header("Inventario físico (independiente de los slots)")]
    [Tooltip("Conserva este número al cambiar de parte del cuerpo. Usa números y MAC únicos.")]
    [SerializeField] private List<SensorNumerado> inventario = new List<SensorNumerado>();

    [Header("Lista de Sensores del Traje MoCap")]
    [Tooltip("Agrega aquí los 16 sensores con sus respectivas direcciones MAC")]
    public List<SensorSlot> sensores = new List<SensorSlot>();

    public int ObtenerNumeroSensor(string mac)
    {
        string clave = NormalizarMac(mac);
        if (clave.Length != 12) return 0;
        return inventario.Find(sensor => sensor != null && NormalizarMac(sensor.mac) == clave)?.numero ?? 0;
    }

    public string ObtenerMacPorNumero(int numero)
    {
        if (numero <= 0) return null;
        return inventario.Find(sensor => sensor != null && sensor.numero == numero)?.mac;
    }

    private static string NormalizarMac(string mac)
    {
        return (mac ?? "").Replace(":", "").Replace("-", "").Replace(".", "").Replace(" ", "").ToUpperInvariant();
    }

    /// <summary>
    /// Busca un sensor en la configuración por su dirección MAC.
    /// </summary>
    public SensorSlot ObtenerSensorPorMac(string mac)
    {
        // Convertimos a mayúsculas para evitar errores tipográficos
        string macLimpia = mac.Trim().ToUpper();

        foreach (var sensor in sensores)
        {
            if (sensor.MacAddress.Trim().ToUpper() == macLimpia)
            {
                return sensor;
            }
        }
        return null; // No se encontró ningún sensor con esa MAC
    }

    /// <summary>
    /// Busca un sensor en la configuración por su nombre o hueso asociado.
    /// </summary>
    public SensorSlot ObtenerSensorPorNombre(string nombre)
    {
        if (string.IsNullOrEmpty(nombre)) return null;
        string nombreLimpio = nombre.Trim().ToLower();

        foreach (var sensor in sensores)
        {
            if (!string.IsNullOrEmpty(sensor.Nombre) && sensor.Nombre.Trim().ToLower() == nombreLimpio)
            {
                return sensor;
            }
            if (sensor.HuesoAsociado.ToString().Trim().ToLower() == nombreLimpio)
            {
                return sensor;
            }
        }
        return null;
    }
}
