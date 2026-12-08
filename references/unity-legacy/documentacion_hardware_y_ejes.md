# Documentación: Protocolo MoCap Directo por Puerto Serie y Mapeo de Ejes

> **Referencia histórica.** La trama de cuaterniones que aparece aquí fue reemplazada por la telemetría descrita en [Arquitectura](../../docs/architecture.md).

Este manual documenta el protocolo de comunicación de alta velocidad (1.000.000 baudios) implementado entre el receptor de hardware ESP32 y el entorno Unity, detallando el formato de cuaterniones directo y la conversión del sistema de coordenadas.

---

## 1. Parámetros de Comunicación Serie (COM)

Para lograr una captura de movimiento inercial fluida de alta fidelidad, la transmisión opera bajo los siguientes parámetros de hardware:
*   **Velocidad de transmisión (Baud Rate):** `1.000.000` baudios (1 MHz). *Es mandatorio que coincida tanto en el firmware del ESP32, el panel HTML (Three.js) y el componente Conexion en Unity.*
*   **Señales de control de flujo:** `DTR` y `RTS` desactivadas (`false`) para evitar que el receptor ESP32 físico se reinicie físicamente al conectar la aplicación de Unity o el navegador web.
*   **Frecuencia de datos:** `60Hz` por cada sensor. Para un traje de 13 sensores, el flujo total en el puerto serie es de aproximadamente **780 tramas por segundo**, lo cual requiere una tasa de muestreo del búfer en Unity a intervalos de `1ms` (`Thread.Sleep(1)` en el hilo de lectura).

---

## 2. Formato de la Trama de Datos `{MAC,QW,QX,QY,QZ}`

El receptor ESP32 fusiona y procesa localmente los datos de la IMU en el firmware. El formato transmitido por puerto serie es texto plano delimitado por llaves `{}` con salto de línea `\n`:

`{MAC,QW,QX,QY,QZ}`

### Ejemplo de Trama Real:
`{84:CC:A8:87:DB:90,0.9998,-0.0184,0.0024,-0.0071}`

### Componentes de la Trama:
1.  **MAC (String):** Identificador físico del sensor de 6 bytes en hexadecimal (ej. `84:CC:A8:87:DB:90`).
2.  **QW (Float):** Componente escalar del cuaternión de orientación.
3.  **QX (Float):** Componente vectorial X.
4.  **QY (Float):** Componente vectorial Y.
5.  **QZ (Float):** Componente vectorial Z.

---

## 3. Conversión de Sistemas de Coordenadas

### Problema de Quiralidad (Mano Derecha vs Mano Izquierda)
*   **Emisor / Three.js:** Trabaja en un sistema de coordenadas vertical en Y y de la **mano derecha** (*Right-Handed*).
*   **Unity:** Trabaja en un sistema de coordenadas de la **mano izquierda** (*Left-Handed*).

Para que la orientación tridimensional calculada en el hardware coincida perfectamente y rote de manera correcta sobre el rig procedural humanoid de Unity sin producir desviaciones axiales, se aplica la conversión de quiralidad inercial negando los componentes vectoriales $X$ e $Y$:

$$q_{unity} = (-qx_{raw}, -qy_{raw}, qz_{raw}, qw_{raw})$$

### Lógica implementada en Unity (`Conexion.cs`):
```csharp
// MAPEO DE EJES: Convertir de Mano Derecha (Three.js/Sensor) a Mano Izquierda (Unity)
sensorData.qw = qwRaw;
sensorData.qx = -qxRaw;
sensorData.qy = -qyRaw; // Sin intercambio incorrecto con el eje Z
sensorData.qz = qzRaw;  // Sin intercambio incorrecto con el eje Y
```

Esta conversión directa conserva la correcta verticalidad (Y-Up) de las placas físicas y se alinea al 100% con la visualización de referencia del rig de Three.js en la página web HTML.
