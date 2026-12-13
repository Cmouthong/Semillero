using UnityEngine;
using System.Collections.Generic;

public class GestorUI_MoCap : MonoBehaviour
{
    [Header("Configuración")]
    [Tooltip("El archivo de configuración de los sensores")]
    public SensorConfig configuracionSensores;

    [Tooltip("El Prefab que creaste que contiene el script Mostrar_dato.cs")]
    public GameObject panelSensorPrefab;

    [Tooltip("El objeto 'Content' dentro del Scroll View donde se acomodarán los paneles")]
    public Transform contenedorPaneles;

    void Start()
    {
        GenerarPaneles();
    }

    public void GenerarPaneles()
    {
        if (configuracionSensores == null || panelSensorPrefab == null || contenedorPaneles == null)
        {
            Debug.LogError("Faltan referencias en el GestorUI_MoCap. Asigna el Config, el Prefab y el Contenedor.");
            return;
        }

        var vista = GetComponent<VistaCapturaMoCap>();

        // 1. Cerrar el detalle antes de destruir su tarjeta de origen.
        vista?.CerrarDetalleSensor(false);

        // 2. Limpiar paneles antiguos
        foreach (Transform child in contenedorPaneles)
        {
            Destroy(child.gameObject);
        }

        // 3. Leer cada sensor del archivo de configuración y crear un panel para él si tiene MAC
        foreach (var slot in configuracionSensores.sensores)
        {
            if (!string.IsNullOrEmpty(slot.MacAddress))
            {
                string macLimpia = slot.MacAddress.Trim().ToUpper();

                GameObject nuevoPanel = Instantiate(panelSensorPrefab, contenedorPaneles);
                nuevoPanel.name = $"Panel_{slot.Nombre}_{macLimpia}";

                Mostrar_dato scriptMostrar = nuevoPanel.GetComponent<Mostrar_dato>();
                if (scriptMostrar != null)
                {
                    scriptMostrar.MAC_Asignada = macLimpia;
                    scriptMostrar.vista = vista;
                    if (vista != null)
                    {
                        scriptMostrar.PresentacionCompacta = true;
                        vista.EstilizarSensor(scriptMostrar);
                    }
                }
            }
        }
    }
}
