# Documentación de Actualizaciones - Sistema MoCap y Biomecánica (Tesis 2026)

> **Bitácora histórica.** Documenta componentes de una versión anterior. La aplicación vigente y sus funciones se describen en [Entrenamiento en Tesis MoCap](../../Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md) y [Registro y análisis de sesiones](../../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md).

Este documento detalla las nuevas características, scripts y correcciones de estabilidad implementadas en el proyecto de captura de movimiento (MoCap) para optimizar el análisis biomecánico del ciclista y la persistencia de datos.

---

## 1. Rediseño del Grabador Biomecánico (`GrabadorDatosCSV.cs`)

El script encargado del registro biomecánico ha sido reestructurado para permitir una exportación de datos de **alta fidelidad y resolución individual por sensor**.

### Características Principales:
*   **Integración Dinámica con el Traje (`SensorConfig`):** Se añadió soporte para leer el ScriptableObject de configuración del traje. Al iniciar una captura, el sistema detecta de forma automática los sensores inerciales activos (MACs) asignados al avatar.
*   **Volcado Dinámico de Sensores en el CSV:** El archivo de salida ya no se limita a las 7 columnas originales de flexiones articulares. Ahora concatena dinámicamente tres columnas por cada sensor activo de tu traje para sus rotaciones en ángulos de Euler globales (`EulerX`, `EulerY`, `EulerZ`), logrando una tabla de datos completa.
*   **Estructura Simétrica de Columnas:** En caso de que un sensor configurado esté fuera de línea o ausente en el avatar, el sistema rellena automáticamente sus columnas correspondientes con `0.00,0.00,0.00`, evitando el desfase de celdas en hojas de cálculo (Excel).
*   **Guardado y Exportación Automáticos:** Al presionar "Detener Grabación" en la interfaz de captura, el sistema ejecuta de inmediato el guardado offline seguro en la carpeta `Registros_MoCap` en la raíz del proyecto.
*   **Optimización del Rendimiento (RAM):** Para evitar la pérdida de fotogramas (*stuttering*) provocada por la escritura directa a disco a 60 FPS, todos los registros de ángulos se acumulan temporalmente en memoria RAM durante el pedaleo, volcándose a disco únicamente al finalizar la sesión.

---

## 2. Calculador de Talla y Ergonomía (`CalculadorTallaBicicleta.cs`)

Se ha diseñado un nuevo sistema interactivo para evaluar la correspondencia entre la estatura del ciclista y la talla de su cuadro en pulgadas.

### Flujo de Interfaz en Unity (Canvas):
1.  **Entrada de Estatura:** El ciclista introduce su estatura en centímetros a través de un `TMP_InputField`.
2.  **Entrada de Talla del Marco:** Se introduce el tamaño del cuadro en pulgadas a evaluar.
3.  **Text Area de Respuesta (`Respuesta`):** Espacio dinámico que recibe un reporte ergonómico detallado utilizando texto enriquecido coloreado en base a los límites físicos.

### Lógica de Evaluación Biomecánica:
*   **Determinación de Rangos de Talla Estándar (MTB):** El script evalúa los límites de tamaño en pulgadas correspondientes a la estatura del usuario basándose en los estándares de Biciclub:
    *   *XS (148 a 157 cm):* 13" a 14"
    *   *S (158 a 167 cm):* 15" a 16"
    *   *M (168 a 177 cm):* 17" a 18"
    *   *L (178 a 184 cm):* 19" a 20"
    *   *XL (185 a 192 cm):* 21" a 22"
    *   *XXL (>= 193 cm):* 23" a 24"
*   **Estimación Biomecánica de Sillín y Manillar:**
    *   **Sillín (Fórmula SVG):** Estima la entrepierna (`47%` de la estatura) y calcula la altura ideal de sillín aplicando el factor **`0.885`** obtenido directamente del diagrama SVG `ajuste_sillin_manillar_bicicleta.svg`.
    *   **Manillar:** Sugiere la caída vertical ideal del manillar (entre 2 y 4 cm por debajo del sillín) según el SVG.
*   **Advertencia Ergonómica Detallada:**
    *   **Talla Óptima:** Muestra en color verde una confirmación de éxito junto al rango recomendado y consejos de ajuste vertical.
    *   **Talla Muy Pequeña:** Muestra una alerta en rojo advirtiendo sobre la sobreelevación excesiva del sillín (inestabilidad del centro de gravedad) y la reducción del alcance (*reach*), lo que encorva la espalda y sobrecarga las cervicales.
    *   **Talla Muy Grande:** Advierte en amarillo sobre la imposibilidad física de bajar el sillín al nivel óptimo de extensión de la rodilla (riesgo de tendinitis por balanceo de cadera) y el estiramiento forzado de brazos que anula la amortiguación natural de los codos.
*   **Filtro de Alturas Fuera de Rango (>230 cm):** Si el usuario introduce una estatura superior a los 230 cm, el script interrumpe de forma segura los cálculos comerciales e informa en rojo que no hay marcos estándar disponibles en el mercado y que debe mandar a construir uno a la medida con un solador especializado.

---

## 3. Módulo de Inteligencia Artificial - Comparador de Sesiones (`comparar_sesiones.py` & `ComparadorSesionesMoCap.cs`)

Se ha diseñado e implementado una herramienta analítica avanzada basada en **Inteligencia Artificial (Machine Learning)** para comparar patrones cinemáticos de pedaleo entre dos archivos CSV de MoCap directamente desde la interfaz de Unity.

### Metodología: Clasificación Adversarial con Random Forest
Para determinar la similitud real entre dos conjuntos de datos multivariables (flexiones de codos, rodillas y caderas en movimiento), el script utiliza un enfoque de validación cruzada adversarial:
1.  **Etiquetado de Clases:** Se carga la sesión de pedaleo óptimo de referencia (`Sesion_Referencia.csv`) como **Clase 0** y la sesión del ciclista evaluado (`Sesion_Evaluado.csv`) como **Clase 1**.
2.  **Entrenamiento:** Un modelo **Random Forest Classifier (100 árboles de decisión)** se entrena e intenta aprender a distinguir de manera estadística las muestras de ambos datasets.
3.  **Cálculo de Similitud Porcentual:**
    *   Si el clasificador no puede distinguir las muestras y su precisión de predicción (*accuracy*) es de `50%` (adivinación al azar), significa que las sesiones son cinemáticamente idénticas. La similitud es de **`100%`**.
    *   **Fórmula:** `Similitud (%) = Max(0.0, 1.0 - (Accuracy - 0.5) * 2.0) * 100`

### Integración en Unity (`ComparadorSesionesMoCap.cs`):
El análisis biomecánico se ejecuta e integra en la escena `EscenaComparacion` de Unity mediante una arquitectura de subprocesos asíncronos y refresco dinámico de texturas:
*   **Ejecución Silenciosa:** Al presionar "Iniciar", Unity arranca una corrutina que abre un subproceso de C# (`System.Diagnostics.Process`) para correr `comparar_sesiones.py`. Se deshabilita la creación de ventanas (`CreateNoWindow = true`), ocultando la terminal de CMD del usuario.
*   **Captura de Resultados de Texto:** La salida estándar de Python (similitud, importancia de variables y diagnóstico cinemático) se lee y se proyecta directamente sobre el componente **TextMeshPro (Text Area)** del panel izquierdo.
*   **Renderizado de la Gráfica en Pantalla:** Una vez finalizada la clasificación de Random Forest, Unity localiza la gráfica generada (`comparacion_biomecanica.png`), la carga en memoria como array de bytes (`File.ReadAllBytes`) y la convierte de forma asíncrona en una textura 2D (`Texture2D.LoadImage`). Esta textura se asigna inmediatamente al componente **`RawImage`** del panel derecho del Canvas, mostrando la gráfica de barras de contribución e histogramas en tiempo real.

---

## 4. Correcciones de Estabilidad y Robustez

Durante las pruebas en Unity, se diagnosticaron y resolvieron advertencias críticas de consola para garantizar una ejecución profesional:

### A. Limpieza de Glifos en TextMeshPro (`LiberationSans SDF`)
*   **Síntoma:** Advertencias en consola indicando que el carácter Unicode de verificación (`✔` o `\u2714`) y el emoji de peligro (`⚠️`) no existían en el atlas de fuentes SDF por defecto de Unity, sustituyéndolos por cuadros vacíos `□`.
*   **Solución:** Se depuraron todos los scripts de C# (`CalculadorTallaBicicleta.cs` y `GrabadorDatosCSV.cs`), removiendo estos glifos inestables y sustituyéndolos por formatos de texto limpio estándar (`[OK]`, `[ADVERTENCIA]`), eliminando por completo los logs de advertencia de la consola de Unity.

### B. Corrección de Mismatch de Unity Cloud / Plastic SCM
*   **Síntoma:** Advertencia indicando discrepancias de vinculación de almacenamiento entre la organización del publicador (`gpplay02-as-publisher`) y la cuenta personal del proyecto local (`gybramllamasp`).
*   **Solución Permanente:** Desvincular el ID de proyecto local en Unity (**Edit** > **Project Settings** > **Services** > **Unlink project**) y volver a conectarlo seleccionando la organización que contiene el repositorio activo (`gpplay02-as-publisher`).
