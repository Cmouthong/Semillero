# Documentación Técnica: Flujo de Medición, Cálculo y Exportación Biomecánica (MoCap)

> **Referencia histórica.** Describe una versión anterior del grabador y del analizador. La ruta local de código corresponde a la máquina de origen. Consulta [Registro y análisis de sesiones](../../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md) para los formatos y el proceso actuales.

Este documento detalla la adquisición de datos, el modelado geométrico y el proceso de persistencia que permite registrar el movimiento del ciclista en archivos CSV para su posterior análisis con Inteligencia Artificial.

---

## 1. Flujo de Adquisición de Datos
La captura de movimiento se realiza mediante un flujo híbrido que combina señales físicas inerciales de hardware, cinemática procedural y geometría analítica 3D en Unity:

```mermaid
graph TD
    A["Traje 13 Sensores (ESP8266 + MPU9250)"] -->|1. Cuaterniones Crudos (ESP-NOW)| B["Receptor ESP32"]
    B -->|2. Puerto Serie (921600 baudios)| C["Unity Conexion.cs"]
    C -->|3. Calibración en T-Pose (Tecla C)| D["ControladorHuesosMoCap.cs"]
    D -->|4. Rotación del Avatar 3D (Humanoid)| E["Esqueleto Virtual Orientado"]
    E -->|5. Cálculo Vectorial 3D| F["GrabadorDatosCSV.cs"]
    F -->|6. Búfer en RAM (Evita Stuttering)| G["Memoria List<string>"]
    G -->|7. Exportación al detener grabación| H[("Registros_MoCap/AnalisisPedaleo_*.csv")]
```

---

## 2. Lógica del Cálculo de Ángulos (Unity C#)
En lugar de registrar los cuaterniones crudos de orientación (que son dependientes de la posición global y confundirían a la IA si el ciclista gira la bicicleta), el sistema realiza un **cálculo geométrico vectorial tridimensional** a partir de las articulaciones del avatar calibrado (`HumanBodyBones`):

El cálculo se realiza en tiempo real a 60 FPS en el método `RegistrarFrame()` de [GrabadorDatosCSV.cs](file:///D:/Creacion%20de%20juegos/Tesis/Assets/Scripts/GrabadorDatosCSV.cs):

### A. Ángulo de Rodilla (Flexión Muslo-Pierna)
Mide la flexión relativa de la pierna superior con la inferior. Se calcula obteniendo las posiciones tridimensionales de la articulación de la cadera (`LeftUpperLeg`/`RightUpperLeg`), rodilla (`LeftLowerLeg`/`RightLowerLeg`) y tobillo (`LeftFoot`/`RightFoot`):
*   **Vector Muslo:** $\vec{V}_{\text{muslo}} = \text{Posición}_{\text{rodilla}} - \text{Posición}_{\text{cadera}}$
*   **Vector Pierna:** $\vec{V}_{\text{pierna}} = \text{Posición}_{\text{tobillo}} - \text{Posición}_{\text{rodilla}}$
*   **Ángulo:** Ángulo vectorial puro entre ambos vectores. En extensión completa se aproxima a los $180^\circ$.
```csharp
Vector3 vectorMuslo = tPierna.position - tMuslo.position;
Vector3 vectorPierna = tPie.position - tPierna.position;
float anguloRodilla = Vector3.Angle(vectorMuslo, vectorPierna);
```

### B. Ángulo de Cadera (Flexión Torso-Muslo)
Mide el ángulo entre el torso del ciclista y el muslo. Compara la vertical del abdomen con la inclinación del fémur:
*   **Vector Torso:** $\vec{V}_{\text{torso}} = \text{Posición}_{\text{cadera}} - \text{Posición}_{\text{espalda}}$
*   **Vector Muslo:** $\vec{V}_{\text{muslo}} = \text{Posición}_{\text{rodilla}} - \text{Posición}_{\text{muslo}}$
```csharp
Vector3 vectorTorso = tCadera.position - tEspalda.position;
Vector3 vectorMuslo = tRodilla.position - tMuslo.position;
float anguloCadera = Vector3.Angle(vectorTorso, vectorMuslo);
```

### C. Ángulo de Tobillo (Flexión Pierna-Pie)
Mide la flexión entre la tibia y el pie. Utiliza la punta de los dedos del pie (`LeftToes`/`RightToes`) para obtener la dirección del empeine:
*   **Vector Tibia:** $\vec{V}_{\text{tibia}} = \text{Posición}_{\text{tobillo}} - \text{Posición}_{\text{rodilla}}$
*   **Vector Pie:** $\vec{V}_{\text{pie}} = \text{Posición}_{\text{dedos}} - \text{Posición}_{\text{tobillo}}$ (Si no hay dedos configurados, se utiliza la dirección de avance local del hueso del pie `tPie.forward`).
```csharp
Vector3 segmentoTibia = tPie.position - tPierna.position;
Vector3 segmentoPie = tDedos.position - tPie.position; // o tPie.forward
float anguloTobillo = Vector3.Angle(segmentoTibia, segmentoPie);
```

---

## 3. Formato y Estructura del Archivo de Salida (CSV)
Los datos de la medición se guardan en un archivo de formato **`CSV`** (valores separados por comas, que es un archivo de texto plano estructurado). 

### Ubicación Física
Se guardan de forma portable dentro de la carpeta local de la tesis:
`D:\Creacion de juegos\Tesis\Registros_MoCap\AnalisisPedaleo_YYYY-MM-DD_HH-mm-ss.csv`

### Estructura de Columnas
El archivo CSV se compone de dos secciones de datos:

1.  **Cabecera Biomecánica Principal (7 Columnas Base):**
    Ángulos de articulaciones calculados geométricamente en grados sexagesimales (`deg`):
    *   `Tiempo(s)`: Marca de tiempo relativa (ej. `0.050`, `0.100`, `0.150`...).
    *   `Cadera_Izq(deg)` / `Cadera_Der(deg)`
    *   `Rodilla_Izq(deg)` / `Rodilla_Der(deg)`
    *   `Tobillo_Izq(deg)` / `Tobillo_Der(deg)`
2.  **Sensores en Ángulos de Euler (Columnas Dinámicas):**
    Al final de cada fila, se añaden las rotaciones globales absolutas expresadas en **Ángulos de Euler (X, Y, Z)** de cada sensor inercial activo del traje. Se transforman los cuaterniones del hardware (`qx, qy, qz, qw`) a Euler antes del guardado. Esto añade 3 columnas adicionales por cada sensor configurado:
    *   `[Nombre_Sensor]_EulerX(deg)`
    *   `[Nombre_Sensor]_EulerY(deg)`
    *   `[Nombre_Sensor]_EulerZ(deg)`

### Ejemplo del Contenido de un Archivo CSV:
```csv
Tiempo(s),Cadera_Izq(deg),Rodilla_Izq(deg),Tobillo_Izq(deg),Cadera_Der(deg),Rodilla_Der(deg),Tobillo_Der(deg),Cadera_EulerX(deg),Cadera_EulerY(deg),Cadera_EulerZ(deg),Muslo_Izq_EulerX(deg)...
0.000,54.80,49.65,100.00,54.70,99.00,98.00,12.54,4.24,98.22,45.22...
0.050,64.08,63.88,101.50,45.82,85.37,97.80,12.60,4.30,98.15,44.90...
0.100,71.38,80.48,102.10,38.92,69.37,97.20,12.65,4.35,98.08,44.50...
```

---

## 4. Ventajas de esta Arquitectura frente a Cuaterniones Crudos
*   **Invarianza Rotacional (Independiente del Espacio):** Si el ciclista o la bicicleta rotan en el espacio, los cuaterniones globales cambian por completo, pero los ángulos articulares relativos de flexión permanecen idénticos. Esto evita falsos negativos y lecturas erróneas del Random Forest.
*   **Reducción de Dimensionalidad:** Facilita el aprendizaje y el entrenamiento de la Inteligencia Artificial al reducir 52 variables complejas (cuaterniones crudos) a 6 ángulos críticos y legibles.
*   **Optimización de Rendimiento:** La grabación almacena los frames de forma síncrona en una lista en memoria RAM y realiza la escritura física en disco en un hilo secundario únicamente cuando se presiona **Detener Grabación**, garantizando $0\%$ de pérdida de fotogramas (*stuttering*) durante el pedaleo.
