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

    [Header("Mapeo Personalizado de Ejes (Estándar ICM-20948)")]
    public string mapX = "x";
    public string mapY = "y";
    public string mapZ = "z";
    public string mapW = "w";
}

// Esto nos permite crear archivos de configuración directamente desde el menú de Unity
[CreateAssetMenu(fileName = "ConfiguracionSensores", menuName = "MoCap/Configuración de Sensores", order = 1)]
public class SensorConfig : ScriptableObject
{
    [Header("Lista de Sensores del Traje MoCap")]
    [Tooltip("Agrega aquí los 16 sensores con sus respectivas direcciones MAC")]
    public List<SensorSlot> sensores = new List<SensorSlot>();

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