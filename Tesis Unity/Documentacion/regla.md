# Reglas del Proyecto MoCap (Tesis 2026)

Este documento establece las directivas técnicas, restricciones de arquitectura y estándares de desarrollo obligatorios para el sistema de captura de movimiento (13 sensores). Cualquier modificación o adición al código debe respetar estrictamente estas reglas.

---

## 1. Parámetros de Comunicación Serie (COM)
*   **Velocidad de Transmisión (Baud Rate):** 
    *   **Hardware Real (ESP32):** `1.000.000` baudios (1 MHz) para manejar el tráfico concurrente de 13 sensores sin latencia.
    *   **Simulador (C#):** `115.200` baudios.
*   **Control de Flujo:** Las señales `DtrEnable` y `RtsEnable` de la conexión serie en Unity deben permanecer estrictamente en `false` para evitar el reinicio físico del receptor ESP32 al abrir el puerto.
*   **Lectura por Fragmentos (`ReadExisting`):** Unity no debe esperar tramas completas de forma síncrona. La lectura debe ser asíncrona mediante un hilo de fondo (`Thread`) que almacena fragmentos en un búfer dinámico, procesando la trama únicamente cuando se detecta un salto de línea (`\n`).

---

## 2. Formato e Integridad de Datos
*   **Trama de Datos Oficial:** El canal serie transporta cuaterniones de orientación precalculados por el hardware en formato de texto plano:
    `{MAC,QW,QX,QY,QZ}\n`
*   **Compatibilidad JSON:** El sistema debe dar soporte secundario para tramas JSON estructuradas si se requiere para simulaciones:
    `{"mac":"...", "qw":..., "qx":..., "qy":..., "qz":...}\n`
*   **Tolerancia a Desconexión:** Los sensores deben operar con total independencia. Si una dirección MAC está mal escrita, vacía o un sensor se apaga durante las pruebas, el sistema **no debe crashear**. El sensor afectado se marcará en rojo como `"SENSOR FUERA DE LÍNEA"`, permitiendo que el resto del traje siga animando.
*   **Nombres en la Estructura `IMUData`:** No modificar los campos de la clase serializable `IMUData` para evitar romper el parser JSON nativo de Unity.

---

## 3. Arquitectura del Avatar y Animación Procedural
*   **Tipo de Rig:** El modelo 3D del avatar en Unity debe configurarse estrictamente como **Humanoid**. La animación procedural no funciona en modelos con rig tipo Generic.
*   **Actualización en Orden Jerárquico:** Las rotaciones globales de los huesos deben actualizarse de forma secuencial desde la raíz hasta las extremidades para evitar interferencias jerárquicas:
    `Cadera (Hips) -> Espalda/Pecho -> Cabeza/Extremidades superiores -> Extremidades inferiores`.
*   **Calibración en T-Pose (Tecla [C]):**
    *   Al inicio de la escena, el usuario debe pararse en posición "T".
    *   Al presionar `C`, se calculan y guardan los *Offsets* de calibración comparando la orientación del sensor físico contra la rotación original del rig guardada en `Start()`. Esto compensa cualquier desviación de colocación física.

---

## 4. Mapeo de Ejes y Quiralidad
*   **Conversión de Mano Derecha a Mano Izquierda:** Para trasladar las rotaciones del espacio del sensor (Mano Derecha) al espacio de Unity (Mano Izquierda), se debe aplicar la negación de los componentes vectoriales $X$ e $Y$:
    $$q_{unity} = (-qx_{raw}, -qy_{raw}, qz_{raw}, qw_{raw})$$
*   **Alineación de Gravedad:** El simulador y el firmware deben coincidir en el eje vertical asumido. Si el algoritmo de fusión física calcula la orientación con gravedad en Z (Z-Up) y Unity asume Y-Up sin intercambio de ejes, se producirán desviaciones de rotación cruzada (cabeceo mapeado a guiñada o viceversa).

---

## 5. Captura Biomecánica y Exportación de Datos
*   **Cálculo de Ángulos:** Los ángulos de flexión articular (cadera, rodilla, codo, tobillo) se calculan mediante vectores de posición 3D en el espacio mundial (`Vector3.Angle`) entre las articulaciones del rig Humanoid calibrado, evitando usar rotaciones locales propensas a Gimbal Lock.
*   **Optimización de Grabación (RAM a Disco):** Durante el pedaleo, los datos biomecánicos se almacenan en una lista dinámica en memoria RAM a 60 FPS. Solo al presionar "Detener Grabación" se realiza la escritura asíncrona del archivo `.csv` en la carpeta `Registros_MoCap` en la raíz del proyecto para evitar caídas de rendimiento (*stuttering*).
*   **Navegación Desacoplada:** El script `GestorMenuPrincipal.cs` debe encargarse de la transición de escenas de forma independiente, asegurando que al salir de la captura se ejecute `OnDestroy()` en `Conexion.cs` para cerrar hilos y puertos serie de forma segura.
