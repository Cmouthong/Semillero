# Implementación H-023 — Estado y recuperación del receptor

## Entrega

- `Tesis Unity/Assets/Scripts/Conexion.cs`: abre exclusivamente el COM solicitado. Cada intento posee su hilo, puerto y cola. El mismo componente espera a que el intento anterior libere el puerto antes de abrirlo de nuevo. El transporte distingue apertura, fallo y puerto abierto; solo las tramas aceptadas por el parser cuentan como recepción. Un código de uso compartido de Windows permite mostrar «ocupado»; un error de acceso ambiguo se presenta como «no abierto».
- `Tesis Unity/Assets/Scripts/GestorConfiguracionInicial.cs`, `VistaCapturaMoCap.cs` y `Controlador_paneles.cs`: Preparación restaura el COM guardado y permite escribirlo o elegirlo de la lista. **Reintentar puerto** no guarda el borrador ni recarga la escena. **Guardar e iniciar** confirma la selección y conserva la reinicialización de orientación que corresponde a guardar MAC y mapas. Captura ofrece reintento sobre ese COM fuera de la grabación y el cierre del vídeo; si falta un segmento, lo nombra, y si faltan varios, señala las tarjetas **Sin señal** de la lista.
- `tests/run_perfil_ejercicio.ps1`, `tests/PuertoSerieSimulado.cs`, `tests/VerificarPerfilEjercicio.cs` y `tests/VerificarVistaCaptura.cs`: el banco sustituye solo las llamadas de enumeración y apertura/lectura de sistema en la copia aislada de Unity. El caso de conexión usa los callbacks y el hilo, la cola y el parser reales de la aplicación.
- `docs/app_flow.md`, `docs/architecture.md` y `Tesis Unity/Documentacion/Perfiles de ejercicio.md`: pasos de recuperación y responsabilidades, sobre las guías locales de H-018.

## Comandos

Desde la raíz:

```powershell
.\init.ps1 -RequireUnity
.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayCaptura -PythonPath <directorio-con-fastdtw>
git diff --check -- 'Tesis Unity/Assets/Scripts' 'Tesis Unity/Documentacion/Perfiles de ejercicio.md' docs/app_flow.md docs/architecture.md tests
```

El `python.exe` global no trae FastDTW. Se comprobó `import fastdtw,numpy,pandas,scipy,matplotlib` con el directorio temporal `H006-c3e644ed\python` bajo `%LOCALAPPDATA%\Temp\opencode`. La ejecución de Unity se hizo con la identidad de prueba `MoCapHarness` del banco.

La primera ejecución (`H009-75a9d857`) detectó que se recortaba la temperatura de la tarjeta a 640 × 480. Tras ajustar esa área, `H009-c1a38536` completó el banco en las tres resoluciones. Una comprobación añadida del nombre y la MAC de la tarjeta faltante detectó otro recorte en `H009-4aa8d09c`; se ajustó la altura y el autoajuste de ese título, y se repitieron los tres overlays.

## Evidencia por criterio

| Criterio | Comprobación |
|---|---|
| 1 · Selección explícita y persistencia | El banco comienza con COM23 guardado y ausente, y enumera COM24 y COM25. El test comprueba que solo se intenta COM23, que una entrada vacía no provoca otro intento, que elegir COM24 no lo abre ni lo guarda y que únicamente **Guardar e iniciar** actualiza la preferencia. |
| 2 · Estado y disponibilidad de señal | COM24 ocupado, liberación y apertura del mismo COM; fallo de lectura en Captura y reintento; el texto sigue esperando tramas válidas ante bytes y líneas inválidas. Un nodo no asignado marca recepción y mantiene 0/6. Se comprueban 5/6 con el nombre del segmento faltante y 6/6 a partir de una trama fragmentada. |
| 3 · Reintento, montaje y grabación | El borrador de MAC, el perfil y su referencia de montaje sobreviven al reintento. Se bloquea el intento sin señal, se permite grabar con señal parcial y el fallo de lectura termina y guarda el tramo. Comparación recibe exactamente ese CSV y la referencia del perfil. |
| 4 · Foco y disposición | Overlay nativo en escritorio Windows aislado: selección de puerto por navegación y submit, foco visible en el reintento, avatar y controles sin solapamiento, estado de guardado y tarjeta de sensor legibles. |

**Resultado antes de la revisión:** en `H009-4aa8d09c`, el banco aislado importó con Unity 6000.5.8f1 y obtuvo `PASS perfiles` y `PASS reinicio`. Para verificar el ajuste visual en esa misma copia, se actualizó `VistaCapturaMoCap.cs` y se repitieron los tres overlays con el mismo `Invoke-UnityDesktop.ps1`, modo de prueba y render D3D11 del runner. Los logs `captura-final-640x480.log`, `captura-final-1536x864.log` y `captura-final-3840x1080.log` contienen `PASS Overlay` (H-022) y `PASS Connection` (H-023) para las dimensiones efectivas de cada Game View.

`.\init.ps1 -RequireUnity` de inicio y cierre: código 0, dos suites PowerShell y preflight de Unity correctos. `git diff --check` acotado a los archivos de la entrega: sin errores.

## Límites

El equipo no expuso COM3/COM6 ni el receptor físico durante estas pruebas. El banco no acredita cómo presenta los errores el controlador CP210x de una instalación real, la recuperación del rumbo si se reinicia o se mueve un nodo, ni la integración con seis módulos físicos. Los errores ambiguos se muestran como «no abierto». La prueba de vídeo comprueba el encuadre de un fotograma y simula la espera; no se codifica un MP4 ni se genera el distribuible de Windows.

## Correcciones de la revisión

- **Tramas.** Se contrasta el CSV actual de `sketch_oct23a`, ICM-20948 histórico (`references/firmware-legacy/ICM20948/Receptor.cpp`) y MPU9250 (`references/firmware-legacy/MPU9250/Emisor.cpp`) con los cuaterniones de `references/unity-legacy/regla.md` y los JSON compactos de `tests/H005CapturaEditor.cs`. El parser exige que el formato CSV consuma todos sus campos: cuaternión (5), IMU mínima (7), MPU9250 (10, giroscopio en rad/s), crudo (11, distingue timestamp entero de aceleración decimal) e ICM-20948 (12, timestamp entero). Solo admite llaves emparejadas y el prefijo histórico `[OK]` pegado a la trama. JSON exige un objeto plano completo, con miembros conocidos, únicos y valores del tipo correcto y finitos; conserva las componentes cero implícitas del cuaternión compacto que usan los simuladores y exige los seis ejes en JSON crudo.
- **Entrega del COM.** La reserva por nombre se comparte entre instancias de la escena y se libera en el hilo lector tras cerrar y disponer. Unity cancela sin esperar con `Join`; la nueva escena sigue mostrando que está abriendo hasta poder reservar el COM. Solo el hilo principal publica cambios de estado del intento vigente.
- **Asignaciones.** Preparación y Guardar usan la misma evaluación de MAC normalizada, tanto con perfil como en modo manual. No se cuentan las asignaciones duplicadas y todas las filas implicadas se marcan; Guardar enfoca la primera que requiere corrección. El estado por fila permite consultar los varios segmentos sin señal en el scroll existente. Un slot vacío es opcional en modo manual y es obligatorio en un perfil.
- **Verificación.** `docs/verification.md` describe las operaciones de E/S simuladas y los dos marcadores exigidos a cada tamaño. No se modificaron el informe de revisión ni el backlog.

### Resultado final tras las correcciones

`.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayCaptura -PythonPath <directorio-con-fastdtw>` terminó con código 0 en una copia limpia importada por Unity 6000.5.8f1. En `%LOCALAPPDATA%\Temp\opencode\H009-52b9ee96` quedan `importar.log`, `perfiles.log`, `reinicio.log`, los tres `captura-*.log` y las capturas. Pasaron `perfiles`, `reinicio`, H-022 Overlay y H-023 Connection en **640 × 480, 1536 × 864 y 3840 × 1080**.

| Criterio | Resultado de la regresión |
|---|---|
| 1 · Puerto guardado y entrega al reiniciar | **Pasa.** Se cancela una apertura pendiente y se instancia otra escena con el mismo COM guardado. El simulador mantiene el cierre de la instancia anterior por al menos 750 ms después de entrar en `Dispose`, más que el `Join(200)` previo; ambos puntos de espera tienen un límite interno. Antes de liberar no hay un intento adicional ni log de éxito viejo; después se observa un único intento y un único log de éxito de la conexión nueva. |
| 2 · Validez y disponibilidad | **Pasa.** Los CSV de 8, 9 y 13 campos, los descartes JSON (miembro ausente, sobrante o duplicado, coma final, tipo, número RFC inválido y desbordamiento) y las demás líneas mal formadas del slot asignado no dan señal ni renuevan su última lectura. Pasan los formatos legados enumerados, incluido el factor rad/s a °/s, el prefijo histórico y los JSON completos y compactos, además de la trama actual fragmentada. Duplicar una MAC recibida en todo un perfil no da 6/6. Restaurar las seis MAC distintas muestra 1/6 con los nombres y estados en sus filas; el modo manual marca como duplicadas dos grafías de la misma MAC no inventariada. |
| 3 · Recuperación y grabación | **Pasa.** Guardar con duplicados queda en Preparación y enfoca la fila a corregir. Reintentar conserva el borrador, perfil y montaje; se mantiene el bloqueo sin señal, la grabación parcial y el guardado del tramo del que Comparación recibe el CSV exacto. |
| 4 · Disposición y entorno | **Pasa.** Se comprobaron rótulos de fila, scroll/foco, tarjetas, avatar y controles en los tres overlays. `preparacion-640x480.png` muestra el 1/6 y los estados de cada fila visible sin solapamiento. El preflight de inicio y cierre pasó, incluidas las dos suites PowerShell. `git diff --check` acotado a scripts, guías y pruebas terminó sin errores. |

Los límites físicos y de vídeo indicados arriba se mantienen. En CSV legado de 11 campos el segundo valor es ambiguo por diseño: se conserva la convención existente de usar entero no negativo para el timestamp y aceleración decimal cuando no hay timestamp.
