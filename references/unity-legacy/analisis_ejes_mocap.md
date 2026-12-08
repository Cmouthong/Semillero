# Análisis de Ejes y Quiralidad en el Sistema MoCap

> **Referencia histórica.** Describe un flujo anterior de cuaterniones y mapeo global. La ruta local a `Conexion.cs` corresponde a la máquina de origen.

Este documento detalla el diagnóstico del comportamiento de los ejes tridimensionales al realizar pruebas con el simulador y con el hardware real (microcontroladores ESP32/ESP8266 e IMUs `GY-ICM20948V2`).

---

## 1. Discrepancia del Sistema de Coordenadas
Al realizar pruebas de captura de movimiento inercial, el problema más común es que el avatar en Unity se deforme, gire incontroladamente o doble las articulaciones en ejes equivocados (por ejemplo, que el brazo se mueva lateralmente cuando físicamente se flexiona hacia adelante). Esto se debe a tres marcos de referencia en conflicto:

### A. Sistema del Sensor Físico (Mano Derecha)
Según la serigrafía visible en la placa morada del sensor (`guia sensores ejes.jpeg`):
*   **Eje X:** Apunta horizontalmente a la derecha.
*   **Eje Y:** Apunta verticalmente hacia arriba (en dirección a los pines de alimentación y al ESP-01S).
*   **Eje Z:** Apunta perpendicularmente hacia afuera de la placa (saliendo del circuito).

### B. Sistema del Algoritmo de Fusión (Filtro Madgwick en Emisor)
El firmware del emisor procesa los datos de los 9 ejes de la IMU para calcular la orientación.
*   **Referencia Terrestre:** Madgwick usa la Gravedad como vector hacia abajo (eje vertical de la Tierra) y el Campo Magnético como vector hacia el Norte (eje horizontal de la Tierra).
*   **Eje de Gravedad:** Tradicionalmente, las librerías IMU de Arduino asumen que el eje de gravedad por defecto es el **Eje Z** (el sensor plano sobre la mesa).
*   **Orientación Vertical de Colocación:** Según la foto `guia de como se usan .jpeg`, la placa en la frente está colocada de forma **vertical** (con la clema azul abajo y el ESP-01S arriba).
    *   En esta posición, la gravedad física actúa sobre el **Eje Y** de la placa (en dirección negativa), no sobre el eje Z.
    *   Si el firmware de Arduino no reordena los ejes de la IMU antes de pasárselos al Filtro Madgwick, el cuaternión calculado asumirá que la placa está inclinada 90 grados.

### C. Sistema de Unity (Mano Izquierda)
Unity opera en un espacio de la mano izquierda donde $+Y$ es arriba, $+X$ es derecha y $+Z$ es adelante.

---

## 2. Diagnóstico del Código en Unity (`Conexion.cs`)

Actualmente, en [Conexion.cs](file:///d:/Creacion%20de%20juegos/Tesis/Assets/Scripts/Conexion.cs#L211-L222) se aplica el mismo mapeo y conversión de forma global para todos los sensores activos:

```csharp
// 1. Mapeo dinámico de ejes a partir de la configuración del Inspector
float mqx = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mapX);
float mqy = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mapY);
float mqz = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mapZ);
float mqw = GetMappedAxis(qwRaw, qxRaw, qyRaw, qzRaw, mapW);

// 2. Conversión final a mano izquierda (Unity)
sensorData.qw = mqw;
sensorData.qx = -mqx;
sensorData.qy = -mqy;
sensorData.qz = mqz;
```

### El Problema de la Configuración Global:
*   Si `mapX`, `mapY`, `mapZ` y `mapW` se configuran en el Inspector de Unity de forma general (ej: `mapX="x"`, `mapY="y"`, `mapZ="z"`, `mapW="w"`), se asume que todos los sensores se colocan en la misma orientación física exacta en el cuerpo.
*   **Conflicto de Colocación Física:**
    *   El sensor de la **cabeza** se coloca en la frente (vertical, mirando al frente).
    *   El sensor de la **cadera** se suele colocar en el sacro (vertical, mirando hacia atrás).
    *   Los sensores de las **piernas y brazos** se colocan en las caras laterales (verticales u horizontales, mirando hacia los lados).
*   Debido a que la cara externa de los brazos y piernas apunta en direcciones opuestas y ortogonales con respecto a la frente, sus ejes de rotación locales están rotados. Aunque la calibración en T-Pose (tecla `C`) cancela la rotación inicial para que el avatar empiece derecho, **no corrige los ejes de rotación dinámicos**.
*   Si doblas la rodilla (rotación alrededor del eje X del avatar), el sensor de la pierna (que está colocado de lado) registrará una rotación alrededor de su eje Z físico. Al multiplicarse por el offset global de Unity, la rodilla intentará doblarse lateralmente en lugar de hacia atrás.

---

## 3. Propuesta de Solución sin Modificar Código

Para lograr que los ejes de rotación coincidan perfectamente durante las pruebas con la arquitectura actual (mapeo global), se debe seguir una **regla estricta de colocación física** basada en los vectores locales de la IMU:

1.  **Orientación Homogénea:** Todos los sensores del cuerpo deben alinearse de tal forma que sus ejes locales coincidan con la orientación de la placa en la cabeza (frente):
    *   **Clema azul / cables:** Deben apuntar hacia abajo (hacia los pies).
    *   **Sensor morado y ESP-01S:** Deben mirar hacia afuera de la articulación (perpendicular a la piel).
2.  **Alineación en las Extremidades:**
    *   *Brazos:* Placas montadas en la cara externa de los brazos, con la clema apuntando a la muñeca.
    *   *Piernas (Muslos y Tibias):* Placas montadas en la cara lateral externa, con la clema apuntando al pie.
    *   *Torso y Cadera:* Placas montadas en el pecho y el coxis (sacro) con la clema apuntando al suelo.

Si se respeta esta regla, el desfase entre las placas físicas será constante y el offset de calibración de la T-Pose (tecla `C`) alineará al avatar correctamente, permitiendo giros coherentes en todas las articulaciones.

---

## 4. Propuesta de Solución mediante Modificación de Código (Futuro)

Si la colocación homogénea es imposible por ergonomía o diseño del traje, la solución arquitectónica correcta es **individualizar el mapeo de ejes por sensor**:

1.  **Ampliar `SensorConfig` (ScriptableObject):** Agregar campos de mapeo (`mapX`, `mapY`, `mapZ`, `mapW`) a cada sensor en lugar de tenerlos globales en `Conexion.cs`.
2.  **Modificar `Conexion.cs`:** Al recibir los datos de un sensor específico por su MAC, buscar su mapeo correspondiente en la configuración de ese sensor y aplicar la traducción de ejes de forma individualizada.
