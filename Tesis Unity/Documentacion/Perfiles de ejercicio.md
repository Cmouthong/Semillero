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

1. Con el [analizador preparado](manual_calculo_angulos_y_ia.md#preparar-el-analizador) y la escena de Inicio en **Play**, elige **Empuje · Press banca plano** y pulsa **Comparar archivos**. La fila **Referencia** queda precargada y aparece el aviso de demostración.
2. En **Sesión evaluada**, pulsa **Elegir CSV** y abre [Ejemplo sintetico - Press banca.csv](../Assets/Resources/PerfilesEjercicio/Ejemplo%20sintetico%20-%20Press%20banca.csv) desde `Assets/Resources/PerfilesEjercicio/` dentro del proyecto.
3. Pulsa **Iniciar comparación**. Debes ver 100 % porque comparaste la misma señal sintética consigo misma, con barras de hombros y codos y un reporte desplazable. Las gráficas quedan en `Registros_MoCap/Graficos/`, junto a `Assets` en el proyecto. Pulsa **Cambiar archivos** para repetir o **Volver al inicio** para regresar. Si quieres probar dos señales distintas sin abrir Unity, usa la [receta por consola](manual_calculo_angulos_y_ia.md#probar-el-analizador-sin-sensores).

## Preparar y comprobar los sensores

1. Conecta por USB el receptor ESP32 y comprueba su puerto en el Administrador de dispositivos de Windows (`COM3` en el banco documentado; en otro equipo puede variar). Cierra el Monitor Serie de Arduino y cualquier programa que use ese puerto. Desconecta el flasher si no lo estás usando.
2. Usa los segmentos del perfil. Monta los sensores firmes, sin que giren con el movimiento: sobre esternón y sacro para pecho y cadera; en la cara lateral de brazos, antebrazos, muslos y segmentos inferiores de la pierna, alejados de la articulación. Marca el lado y el sentido de montaje para repetirlo. Déjalos quietos desde el encendido hasta que termine la calibración de arranque. Si vas a reutilizar una referencia guardada, mantén la misma pose y orientación al entrar en Preparación y al pulsar **Guardar e iniciar**: la recepción puede comenzar en las dos pantallas.
3. En Inicio, pulsa **Preparar captura**. SINCO recupera el puerto guardado. Si necesitas cambiarlo, elige uno en **Puertos detectados** o escribe el **Puerto del receptor**. Pulsa **Reintentar puerto** para probarlo antes de guardar. En **MAC o número del sensor**, registra la MAC del nodo de cada segmento (`AA:BB:CC:DD:EE:FF`) o su número en el inventario de SINCO. La MAC del receptor no se asigna a un segmento. Si no sabes qué nodo corresponde a una MAC, identifícalo de a uno con la [receta de diagnóstico](../../docs/architecture.md#diagnóstico-del-enlace-serie).
4. Pulsa **Guardar e iniciar**. En Captura, comprueba **En línea** para todos los sensores necesarios y mueve un segmento a la vez para confirmar que responde el hueso esperado. Puedes abrir **Ajustar ejes** desde Preparación o Captura. **Aplicar a todos** cambia el borrador de esa apertura. Pulsa **Guardar ejes y volver** para aplicar los cambios o **Cancelar** para volver sin modificar mapas ni perder lo que escribiste en puerto y MAC.
5. En Captura, con los sensores en línea, abre los brazos en cruz (T-pose) y quédate inmóvil. Pulsa **Calibrar montaje (C)**, o la tecla **C** con el foco en **Game** y fuera de campos de edición. El resultado junto al botón indica qué se guardó o qué faltó. Si solo se guardó parte del montaje, el resto conserva su referencia anterior. Calibra antes de grabar o espera a que termine el vídeo. Repite si cambias la orientación de montaje o instalas otro sensor en ese segmento. La [guía técnica](../../docs/architecture.md#calibración) explica la condición de arranque y el límite de rumbo.

## Grabar y comparar

1. Comprueba la señal de los segmentos que necesitas y pulsa **Grabar**. La toma fija los sensores que transmiten en ese momento; los que se conecten después quedan para la siguiente toma. Captura indica cuántos ángulos puede registrar. Por ejemplo, para registrar un codo necesitas el brazo y el antebrazo del mismo lado.
2. Pulsa **Detener** al terminar. Captura muestra el CSV en `Registros_MoCap/`; si preparaste el codificador, el MP4 del avatar queda en `Videos/`. Si la toma guardó ángulos, pulsa **Comparar esta sesión** cuando termine el vídeo. Unity abre el CSV como **Sesión evaluada** y, si usaste un perfil, su ejemplo como **Referencia**. En **Configuración manual**, selecciona tú la referencia. Si Captura indica **Solo telemetría**, guardó las orientaciones de los sensores, pero esa toma no se puede comparar por ángulos.
3. Revisa ambas filas y sustituye los ejemplos por grabaciones propias cuando quieras comparar ejecuciones reales. Puedes escribir la ruta o usar **Elegir CSV**. Cancelar el diálogo conserva la selección. Para quitar un CSV, enfoca su campo, pulsa `Ctrl+A` y borra el texto; **Iniciar comparación** te indica qué falta y conserva el otro.
4. Pulsa **Iniciar comparación**. Mientras dice **Analizando las sesiones…**, puedes pulsar **Cancelar análisis** para conservar ambos CSV y volver a intentar. **Volver al inicio** también cancela si el análisis sigue en curso.
5. En **Resultados**, lee el porcentaje junto con la **cobertura de la referencia** y la **duración registrada**. Por ejemplo, **100 % con 1 de 4 series angulares** solo describe la serie que entró en la comparación. El reporte lista las series de referencia que quedaron fuera y el error angular medio de las comparadas. Los destacados del perfil ayudan a localizarlas. Una referencia sintética se identifica como tal.

Las duraciones se muestran por separado cuando los CSV tienen tiempos utilizables. Aunque varíen, el análisis alinea las secuencias y el porcentaje puede seguir siendo alto: el ritmo no forma parte del puntaje. El resultado tampoco mide carga, fuerza, potencia ni calidad técnica validada. Consulta el [contrato CSV y los límites de DTW](manual_calculo_angulos_y_ia.md#qué-compara-el-analizador) si falta una barra o necesitas interpretar las gráficas.

## Recuperar fallos habituales

| Si ocurre esto | Cómo continuar |
|---|---|
| Puerto ocupado, no disponible o no abierto | Conecta el receptor USB y cierra los programas que usan ese COM. Pulsa **Reintentar puerto**. En Captura, espera a que termine la grabación y el vídeo antes de reintentar. Para cambiar de COM desde Captura, pulsa **Reiniciar**, indica el puerto correcto en Preparación y guarda. |
| **Esperando tramas válidas** | El puerto está abierto. Comprueba que corresponda al receptor y que los nodos estén encendidos y hayan terminado de arrancar. |
| Configuración rechazada, **Sin señal**, **Sin sensores asignados** o **Señal parcial** | Revisa asignaciones, MAC, alimentación y arranque de los nodos. En Captura, el resumen identifica un segmento faltante; si faltan varios, busca **Sin señal** en sus tarjetas. Las partes del avatar sin señal pueden mostrar una pose estimada; el CSV solo incluye ángulos respaldados por los sensores de la toma. |
| **Tramo guardado** o **Sin muestras para guardar** | Si un sensor de la toma deja de transmitir, SINCO detiene la grabación, indica el segmento que faltó y conserva solo el tramo previo si tiene muestras. Al iniciar sin señal no se crea un CSV. Recupera la señal y vuelve a grabar si necesitas el movimiento completo. |
| No se guardó el CSV o no salió el MP4 | Verifica espacio y permisos de escritura en la carpeta del proyecto y revisa la consola (`[CSV]` o `[VIDEO ENCODER]`). Tras un intento sin CSV no se ofrece uno anterior como si fuera nuevo. Si sí hay CSV, puedes seleccionarlo por separado; para recuperar el vídeo consulta el [codificador](manual_calculo_angulos_y_ia.md#preparar-el-codificador-de-vídeo). |
| La comparación no arranca o rechaza los datos | Corrige las filas marcadas y comprueba que los CSV tengan ángulos numéricos finitos en columnas compatibles. Si falla el auxiliar, consulta `[COMPARADOR]` en el log, comprueba el [analizador y el `PATH`](manual_calculo_angulos_y_ia.md#preparar-el-analizador) y vuelve a iniciar. Reinicia Unity si cambiaste el entorno. |
