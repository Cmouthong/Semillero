# Guía de usuario de SINCO

SINCO captura el movimiento del avatar a partir de sensores corporales, guarda la sesión y compara sus ángulos con los de una referencia. Esta guía corresponde al proyecto `Tesis Unity/` abierto en el Editor de Windows. La aplicación instalada **Tesis MoCap 5.1.2** es una entrega anterior y sus pantallas pueden ser distintas. El nuevo distribuible de Windows está en pausa.

## Empezar y elegir un perfil

Con el proyecto listo según la [guía técnica](../../docs/architecture.md#arranque-desde-una-copia-limpia), abre `Assets/Scenes/MenuPrincipal.unity`, pulsa **Play** en Unity y usa la pestaña **Game**. En Inicio, **Cambiar perfil de ejercicio** ofrece:

| Familia | Ejercicio | Slots de captura |
|---|---|---|
| Empuje | Press banca plano, Press banca inclinado, Press de hombros de pie | Cadera, Pecho, ambos brazos y antebrazos |
| Sentadilla | Sentadilla | Cadera, Pecho, ambos muslos y piernas |
| Bisagra de cadera | Peso muerto | Cadera, Pecho, ambos muslos y piernas |
| — | Configuración manual | Hasta 13 slots, con asignaciones y ejes propios |

Un perfil precarga los segmentos, asignaciones, ejes, vista del avatar y referencia. SINCO recuerda el último perfil y los ajustes guardados de cada uno. **Sin carga externa** identifica un ensayo sin peso añadido o un gesto con peso corporal del mismo ejercicio. Si usas una barra, aunque esté vacía, deja **Carga externa: sin indicar**. La condición se mantiene al volver a Inicio con el mismo perfil, se reinicia al cambiar de perfil o cerrar y no altera el análisis. Elige una referencia apropiada para el ejercicio, variante y condición de tu sesión. Para un movimiento de calistenia distinto, como una flexión en el suelo, usa una referencia propia y configuración manual o [crea un perfil](../../docs/architecture.md#añadir-un-perfil).

## Demostración sin sensores

1. En Inicio, pulsa **Probar sin sensores**. Se cargan una referencia y una sesión evaluada sintéticas de press banca plano. El perfil, sus asignaciones y la condición de carga se conservan. Para usar el Editor, prepara primero [el analizador](manual_calculo_angulos_y_ia.md#preparar-el-analizador).
2. Pulsa **Iniciar comparación** para ver la similitud angular de dos señales distintas, las barras de hombros y codos y el informe. Ambos CSV llevan la etiqueta de demostración en la selección y en Resultados. Los ejemplos vienen con SINCO; las gráficas se guardan en `Graficos`, dentro de la carpeta de registros.
3. Con **Cambiar archivos** puedes sustituir cualquiera de los dos CSV. Para empezar con la referencia de tu perfil (o sin referencia si trabajas en modo manual), vuelve a Inicio y elige **Comparar archivos**.

## Preparar y comprobar los sensores

1. Conecta por USB el receptor ESP32 y comprueba su puerto en el Administrador de dispositivos de Windows (`COM3` en el banco documentado; en otro equipo puede variar). Cierra el Monitor Serie de Arduino y cualquier programa que use ese puerto. Desconecta el flasher si no lo estás usando.
2. Usa los segmentos del perfil. Monta los sensores firmes, sin que giren con el movimiento: sobre esternón y sacro para pecho y cadera; en la cara lateral de brazos, antebrazos, muslos y segmentos inferiores de la pierna, alejados de la articulación. Marca el lado y el sentido de montaje para repetirlo. Déjalos quietos desde el encendido hasta que termine la calibración de arranque. Si vas a reutilizar una referencia guardada, mantén la misma pose y orientación al entrar en Preparación y al pulsar **Guardar e iniciar**: la recepción puede comenzar en las dos pantallas.
3. En Inicio, pulsa **Preparar captura**. SINCO recupera el puerto guardado. Si necesitas cambiarlo, elige uno en **Puertos detectados** o escribe el **Puerto del receptor**. Pulsa **Reintentar puerto** para probarlo antes de guardar. En **MAC o número del sensor**, registra la MAC del nodo de cada segmento (`AA:BB:CC:DD:EE:FF`) o su número en el inventario de SINCO. La MAC del receptor no se asigna a un segmento. Si no sabes qué nodo corresponde a una MAC, identifícalo de a uno con la [receta de diagnóstico](../../docs/architecture.md#diagnóstico-del-enlace-serie).
4. Pulsa **Guardar e iniciar** o usa la opción de continuar con los sensores en línea cuando el perfil tenga señal parcial. Puedes dejar sin asignar los segmentos que no vas a usar. En Captura, comprueba **En línea** para los sensores que vas a grabar y mueve un segmento a la vez para confirmar que responde el hueso esperado. Puedes abrir **Ajustar ejes** desde Preparación o Captura. **Aplicar a todos** cambia el borrador de esa apertura. Pulsa **Guardar ejes y volver** para aplicar los cambios o **Cancelar** para volver sin modificar mapas ni perder lo que escribiste en puerto y MAC.
5. En Captura, con los sensores en línea, abre los brazos en cruz (T-pose) y quédate inmóvil. Pulsa **Calibrar montaje (C)**, o la tecla **C** con el foco en **Game** y fuera de campos de edición. El resultado junto al botón indica qué se guardó o qué faltó. Si solo se guardó parte del montaje, el resto conserva su referencia anterior. Calibra antes de grabar o espera a que termine el vídeo. Repite si cambias la orientación de montaje o instalas otro sensor en ese segmento. La [guía técnica](../../docs/architecture.md#calibración) explica la condición de arranque y el límite de rumbo.

## Consultar una guía angular

Si el perfil tiene objetivos configurados, en Captura pulsa **Ángulos (F9)** o la tecla **F9**. Usa **Elegir fase** para recorrer las fases disponibles. La selección es manual. La guía muestra el intervalo configurado para cada articulación y el ángulo solo cuando hay cobertura suficiente.

Los intervalos son configurables. Por sí solos no indican una ejecución correcta ni segura. El [ensayo físico de precisión angular](../../docs/protocolo-precision-angular.md) y la validación con participantes nuevos de H-047 siguen pendientes. Los perfiles sin objetivos conservan la superposición habitual.

## Grabar y comparar

1. Comprueba la señal de los segmentos que necesitas y pulsa **Grabar**. La toma fija los sensores que transmiten en ese momento; los que se conecten después quedan para la siguiente toma. Captura indica cuántos ángulos puede registrar. Por ejemplo, para registrar un codo necesitas el brazo y el antebrazo del mismo lado.
2. Pulsa **Detener** al terminar. Captura muestra el CSV en `Registros_MoCap/`; si preparaste el codificador, el MP4 del avatar queda en `Videos/`. Si la toma guardó ángulos, pulsa **Comparar esta sesión** cuando termine el vídeo. Unity abre el CSV como **Sesión evaluada** y, si usaste un perfil, su ejemplo como **Referencia**. En **Configuración manual**, selecciona tú la referencia. Si Captura indica **Solo telemetría**, guardó las orientaciones de los sensores, pero esa toma no se puede comparar por ángulos.
3. Revisa ambas filas y sustituye los ejemplos por grabaciones propias cuando quieras comparar ejecuciones reales. Puedes escribir la ruta o usar **Elegir CSV**. Cancelar el diálogo conserva la selección. Para quitar un CSV, enfoca su campo, pulsa `Ctrl+A` y borra el texto; **Iniciar comparación** te indica qué falta y conserva el otro.
4. Pulsa **Iniciar comparación**. Mientras dice **Analizando las sesiones…**, puedes pulsar **Cancelar análisis** para conservar ambos CSV y volver a intentar. **Volver al inicio** también cancela si el análisis sigue en curso.
5. En **Resultados**, lee el porcentaje junto con la **cobertura de la referencia** y la **duración registrada**. Por ejemplo, **100 % con 1 de 4 series angulares** solo describe la serie que entró en la comparación. El reporte lista las series de referencia que quedaron fuera y el error angular medio de las comparadas. Los destacados del perfil ayudan a localizarlas. Una referencia sintética se identifica como tal.

Las duraciones se muestran por separado cuando los CSV tienen tiempos utilizables. Aunque varíen, el análisis alinea las secuencias y el porcentaje puede seguir siendo alto: el ritmo no forma parte del puntaje. El resultado tampoco mide carga, fuerza, potencia ni calidad técnica validada. Consulta el [contrato CSV y los límites de DTW](manual_calculo_angulos_y_ia.md#qué-compara-el-analizador) si falta una barra o necesitas interpretar las gráficas.

## Exportar un informe de sesión

Después de una comparación correcta, pulsa **Exportar informe** en **Resultados**. SINCO indica dónde guardó el archivo `.html` en `Registros_MoCap/Informes/`. Puedes abrirlo en el navegador sin conexión, imprimirlo o compartirlo. Cada exportación crea un archivo nuevo.

El informe identifica la referencia y la sesión evaluada, marca si son de demostración y muestra los resultados disponibles junto con su cobertura. Una métrica ausente no equivale a cero. El informe no incluye los CSV ni las gráficas originales; si no se puede guardar, puedes reintentar sin repetir el análisis.

## Consultar el progreso

En **Inicio**, abre **Historial** y elige un perfil. Busca dos fechas con la misma condición de carga. Compara las repeticiones completas y la amplitud media del movimiento (ROM) de la misma articulación y lado. Por ejemplo, si el codo izquierdo pasa de 40° a 45°, su recorrido medio aumentó 5°. Eso por sí solo no indica una mejora técnica.

Para comparar porcentajes de similitud, usa la misma referencia y revisa la cobertura. Una nueva comparación de un CSV local actualiza la similitud y la cobertura. Las repeticiones y el ROM solo se actualizan cuando se analiza con el perfil con que se grabó la sesión. Una métrica ausente no equivale a cero.

Busca en **Sin perfil** las grabaciones antiguas sin ejercicio identificado. Puedes consultar el historial sin conexión. Los datos se guardan en el equipo, en `Registros_MoCap/Historial/`.

## Recuperar fallos habituales

| Si ocurre esto | Cómo continuar |
|---|---|
| Puerto ocupado, no disponible o no abierto | Conecta el receptor USB y cierra los programas que usan ese COM. Pulsa **Reintentar puerto**. En Captura, espera a que termine la grabación y el vídeo antes de reintentar. Para cambiar de COM desde Captura, pulsa **Reiniciar**, indica el puerto correcto en Preparación y guarda. |
| **Esperando tramas válidas** | El puerto está abierto. Comprueba que corresponda al receptor y que los nodos estén encendidos y hayan terminado de arrancar. |
| Configuración rechazada, **Sin señal**, **Sin sensores asignados** o **Señal parcial** | Revisa asignaciones, MAC, alimentación y arranque de los nodos. Con señal parcial puedes conservar el perfil y grabar con los sensores disponibles. Las partes del avatar sin señal pueden mostrar una pose estimada; el CSV solo incluye ángulos respaldados por los sensores de la toma. Si se guarda solo telemetría, el CSV no ofrece **Comparar esta sesión**. |
| **Tramo guardado** o **Sin muestras para guardar** | Si un sensor de la toma deja de transmitir, SINCO detiene la grabación, indica el segmento que faltó y conserva solo el tramo previo si tiene muestras. Al iniciar sin señal no se crea un CSV. Recupera la señal y vuelve a grabar si necesitas el movimiento completo. |
| No se guardó el CSV o no salió el MP4 | Verifica espacio y permisos de escritura en la carpeta del proyecto y revisa la consola (`[CSV]` o `[VIDEO ENCODER]`). Tras un intento sin CSV no se ofrece uno anterior como si fuera nuevo. Si sí hay CSV, puedes seleccionarlo por separado; para recuperar el vídeo consulta el [codificador](manual_calculo_angulos_y_ia.md#preparar-el-codificador-de-vídeo). |
| La comparación no arranca o rechaza los datos | Corrige las filas marcadas y comprueba que los CSV tengan ángulos numéricos finitos en columnas compatibles. Si falla el auxiliar, consulta `[COMPARADOR]` en el log, comprueba el [analizador y el `PATH`](manual_calculo_angulos_y_ia.md#preparar-el-analizador) y vuelve a iniciar. Reinicia Unity si cambiaste el entorno. |
