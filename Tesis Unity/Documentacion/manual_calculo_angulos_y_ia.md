# Manual Técnico: Cálculo de Ángulos Articulares e Integración de IA (Random Forest)

Este manual detalla el funcionamiento biomecánico, las formulaciones matemáticas y la arquitectura de comunicación que permite capturar el movimiento de pedaleo con el traje de 13 sensores, transformarlo en ángulos articulares en Unity, registrarlo en archivos CSV y compararlo mediante un clasificador adversarial de Inteligencia Artificial.

---

## 1. Sensores del Traje MoCap Necesarios
Para analizar el gesto técnico del pedaleo (tren inferior y flexión del abdomen/pelvis), el sistema requiere **7 sensores inerciales** activos de la configuración de 13 sensores establecida en el proyecto. 

| Sensor Físico | Hueso Asociado (Unity Humanoid) | Dirección MAC de Referencia | Región Anatómica |
| :--- | :--- | :--- | :--- |
| **Cadera** | `Hips` (Hueso 0) | `84:CC:A8:12:34:50` | Abdomen / Pelvis |
| **Muslo Izquierdo** | `LeftUpperLeg` (Hueso 1) | `84:CC:A8:12:34:57` | Muslo Izquierdo (Fémur) |
| **Pierna Izquierda** | `LeftLowerLeg` (Hueso 3) | `84:CC:A8:12:34:58` | Pierna Izquierda (Tibia/Canilla) |
| **Pie Izquierdo** | `LeftFoot` (Hueso 5) | `84:CC:A8:12:34:59` | Pie Izquierdo |
| **Muslo Derecho** | `RightUpperLeg` (Hueso 2) | `84:CC:A8:12:34:60` | Muslo Derecho (Fémur) |
| **Pierna Derecha** | `RightLowerLeg` (Hueso 4) | `84:CC:A8:12:34:61` | Pierna Derecha (Tibia/Canilla) |
| **Pie Derecho** | `RightFoot` (Hueso 6) | `84:CC:A8:12:34:62` | Pie Derecho |

---

## 2. Asociación de Sensores por Articulación
El cálculo del ángulo de flexión/extensión requiere contrastar la orientación de dos segmentos corporales adyacentes:

*   **Cadera / Flexión Abdomen-Piernas (2 sensores por lado):**
    *   *Izquierda:* `Cadera` + `Muslo Izquierdo`
    *   *Derecha:* `Cadera` + `Muslo Derecho`
*   **Rodilla / Flexión Muslo-Pierna (2 sensores por lado):**
    *   *Izquierda:* `Muslo Izquierdo` + `Pierna Izquierda`
    *   *Derecha:* `Muslo Derecho` + `Pierna Derecha`
*   **Tobillo / Flexión Pierna-Pie (2 sensores por lado):**
    *   *Izquierda:* `Pierna Izquierda` + `Pie Izquierdo`
    *   *Derecha:* `Pierna Derecha` + `Pie Derecho`

---

## 3. Lógica y Formulaciones Matemáticas para el Cálculo
Existen dos metodologías para calcular los ángulos articulares a partir de la orientación 3D (cuaterniones) de los sensores físicos:

### Método A: Diferencia de Cuaterniones Directa
Calcula la rotación relativa entre la orientación del sensor padre ($q_{\text{padre}}$) y el sensor hijo ($q_{\text{hijo}}$) en el espacio tridimensional:
$$q_{\text{rel}} = q_{\text{padre}}^{-1} \cdot q_{\text{hijo}}$$
El ángulo absoluto de flexión (desviación angular en grados) se obtiene mediante:
$$\theta = 2 \cdot \arccos(|q_{\text{rel}}.w|) \cdot \frac{180}{\pi}$$
En Unity C#, este cálculo es directo:
```csharp
float angulo = Quaternion.Angle(rotacionSensorPadre, rotacionSensorHijo);
```

### Método B: Ángulo Vectorial 3D sobre Avatar Calibrado (Implementado)
Es la metodología implementada en `GrabadorDatosCSV.cs`. Los cuaterniones leídos del traje inercial actualizan la rotación de los huesos del avatar `Humanoid` a través de `ControladorHuesosMoCap.cs`, aplicando el offset calculado con la T-Pose (tecla `C`). 
Una vez que el esqueleto está orientado en el espacio virtual, se calculan los vectores tridimensionales entre las articulaciones:

1.  **Ángulo de Rodilla:** Mide la flexión del muslo respecto a la pierna.
    ```csharp
    Vector3 vectorMuslo = tPierna.position - tMuslo.position; // De cadera a rodilla
    Vector3 vectorPierna = tPie.position - tPierna.position;   // De rodilla a tobillo
    float anguloRodilla = Vector3.Angle(vectorMuslo, vectorPierna);
    ```
2.  **Ángulo de Cadera (Abdomen-Piernas):** Mide la flexión del torso respecto al muslo.
    ```csharp
    Vector3 vectorTorso = tCadera.position - tEspalda.position; // Línea media del abdomen
    Vector3 vectorMuslo = tRodilla.position - tMuslo.position;  // Línea del muslo
    float anguloCadera = Vector3.Angle(vectorTorso, vectorMuslo);
    ```
3.  **Ángulo de Tobillo:** Mide la flexión de la pierna respecto al pie.
    ```csharp
    Vector3 segmentoTibia = tPie.position - tPierna.position; // De rodilla a tobillo
    Vector3 segmentoPie = tDedos.position - tPie.position;    // De tobillo a punta del pie
    float anguloTobillo = Vector3.Angle(segmentoTibia, segmentoPie);
    ```

**Ventaja del Método B:** La calibración inicial en T-Pose elimina el error de colocación física de los sensores sobre el ciclista, aislando los ángulos puros del esqueleto.

---

## 4. Estructura del Archivo CSV de Registro Biomecánico
En lugar de grabar 52 columnas correspondientes a los cuaterniones crudos de los 13 sensores (que contienen información redundante y dependiente de la rotación global), el sistema registra únicamente los **ángulos articulares procesados**. 

El archivo se exporta de manera asíncrona a la carpeta `Registros_MoCap` con la siguiente estructura de 7 columnas:

```csv
Tiempo(s),Cadera_Izq(deg),Rodilla_Izq(deg),Tobillo_Izq(deg),Cadera_Der(deg),Rodilla_Der(deg),Tobillo_Der(deg)
0.000,54.80,49.65,100.00,54.70,99.00,98.00
0.050,64.08,63.88,101.50,45.82,85.37,97.80
0.100,71.38,80.48,102.10,38.92,69.37,97.20
```

### Beneficios para el Modelo de Inteligencia Artificial:
*   **Invarianza Rotacional:** Si el ciclista gira la bicicleta en el espacio virtual, los cuaterniones de orientación de los sensores cambian por completo, pero los ángulos articulares permanecen idénticos. Esto previene falsos negativos en el entrenamiento.
*   **Reducción de Dimensionalidad:** Facilita el aprendizaje estadístico al comprimir los datos crudos a variables fisiológicas directas.

---

## 5. Integración de Inteligencia Artificial en Unity
La escena de comparación utiliza un flujo asíncrono y desacoplado para invocar al pipeline de Machine Learning en Python:

```mermaid
graph TD
    A["Usuario (Presiona Iniciar)"] --> B["ComparadorSesionesMoCap.cs (Corrutina C#)"]
    B -->|Lanza Subproceso Oculto| C["python.exe comparar_sesiones.py"]
    C -->|Carga de Datasets| D[("Sesion_Referencia.csv & Sesion_Evaluado.csv")]
    C -->|Entrenamiento Adversarial| E["Random Forest Classifier (100 Estimadores)"]
    E -->|Mide Similitud % y Feature Importance| F["Consola StandardOutput (Reporte)"]
    E -->|Genera Gráfico Matplotlib| G["comparacion_biomecanica.png"]
    F -->|Lee y Formatea Rich Text| H["TextMeshPro UI (Panel Izquierdo)"]
    G -->|Importa como Textura 2D| I["RawImage UI (Panel Derecho)"]
```

### A. Subprocesamiento Silencioso (C#)
El script `ComparadorSesionesMoCap.cs` utiliza `System.Diagnostics.Process` configurando:
*   `CreateNoWindow = true`: Evita desplegar la terminal de comandos (CMD) de Windows.
*   `UseShellExecute = false`: Permite redirigir la salida estándar de texto e interceptar errores de ejecución.
*   `StartCoroutine`: Corre el subproceso en un hilo de fondo sin congelar la renderización 3D del juego.

### B. Mapeo Dinámico de la Gráfica en Pantalla
Cuando Python finaliza la renderización con Matplotlib, Unity localiza el archivo `comparacion_biomecanica.png`, lee sus bytes a memoria RAM y los aplica a un componente `RawImage`:
```csharp
byte[] fileData = File.ReadAllBytes(rutaImagen);
Texture2D texture = new Texture2D(2, 2);
if (texture.LoadImage(fileData))
{
    imageGrafica.texture = texture;
}
```

---

## 6. Módulo de Clasificación Adversarial (Python)
El script [comparar_sesiones.py](file:///D:/Creacion%20de%20juegos/Tesis/Registros_MoCap/comparar_sesiones.py) implementa una **Validación Adversarial con Random Forest (100 estimadores)** para medir el parecido técnico entre dos sesiones de pedaleo:

1.  **Etiquetado de Datos:** La sesión óptima de referencia se etiqueta como `Target = 0` y la sesión evaluada como `Target = 1`.
2.  **Entrenamiento:** El clasificador de Machine Learning intenta entrenarse para distinguir a cuál sesión pertenece cada muestra de ángulos.
3.  **Fórmula de Similitud:**
    *   Si el clasificador no puede distinguir las muestras y su precisión de predicción (*accuracy*) es del `50%` (adivinación aleatoria), significa que ambos datasets son cinemáticamente idénticos. La similitud es del **`100%`**.
    *   Fórmula matemática:
        $$\text{Similitud (\%)} = \text{Max}\left(0.0, 1.0 - (\text{Accuracy} - 0.5) \times 2.0\right) \times 100.0$$
4.  **Extracción de Desviaciones (Feature Importance):** Extrae la importancia que cada articulación tuvo para que el modelo lograra diferenciar los datasets, indicando al ciclista en qué articulación radica su mayor desviación ergonómica.
