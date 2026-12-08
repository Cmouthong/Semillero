# Verificación

## Obligatoria al iniciar y al cerrar

```powershell
.\init.ps1
```

Debe terminar con `[OK] Entorno listo` y código de salida 0.

`init.ps1` comprueba:

- PowerShell 5.1+.
- Archivos base del arnés.
- `feature_list.json` bien formado, IDs únicos, al menos un criterio de aceptación no vacío por feature y máximo una feature `in_progress`.
- `presets/presets_ejes.json` con 13 slots y ejercicios de 6 slots.
- `tests/run_all.ps1` ejecuta las pruebas de presets y de verificación estática de Unity.
- Presencia de `Tesis.exe`, `arduino-cli`, COM3 y COM6 (solo advertencias).

## CI y evidencia por área

[GitHub Actions](../.github/workflows/ci.yml) ejecuta la verificación base en Windows para cada `push` y `pull_request`. Para reproducir el paso desde la raíz del repositorio:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1
```

El resultado de CI cubre el arnés, los presets en un registro temporal y las pruebas del verificador estático con datos de prueba. La importación del proyecto real, el analizador y las pruebas físicas se verifican aparte según el cambio:

| Área cambiada | Evidencia adicional para el cierre |
|---|---|
| Arnés o presets | Prueba del comportamiento que cambió. Si se modifica una validación, comprobar también que un caso inválido falle. |
| Escenas, scripts o perfiles de Unity | `.\init.ps1 -RequireUnity`, banco de perfiles en una copia aislada y resultado del recorrido afectado en el Editor. |
| Comparación DTW o compatibilidad de CSV | `python .\tests\verificar_analizador.py`. Si se entrega un auxiliar actualizado, repetir con `--ejecutable`. |
| Firmware, enlace serial o montaje físico | Compilación para la placa afectada y mediciones del banco aplicable: puerto, nodos, muestras, descartes o ángulos, según los criterios de la tarea. |
| Distribuible de Windows | Build en copia limpia y [prueba del ejecutable](#distribuible-de-windows). |

En el informe de revisión, asocia cada criterio de aceptación a un comando u observación y su resultado. Indica qué quedó sin verificar y por qué. Cuando la prueba use telemetría sintética, deja explícito qué parte del recorrido se ejercitó. Para citar CI como evidencia, enlaza una ejecución del mismo commit.

## Todos los tests

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run_all.ps1
```

## Tests del gestor de presets

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\test_presets.ps1
```

Cubre:

- Estructura del JSON.
- Ejercicios de 6 slots, sin duplicados y con slots existentes.
- Mapas válidos.
- Resolución de nombres sin distinguir mayúsculas.
- Dry-run de aplicación.
- Round-trip de registro temporal.
- Captura de calibración.
- Aplicación a un registro temporal.

## Dry-run manual

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\aplicar_preset_ejes.ps1 `
  -Ejercicio "Press banca plano" -DryRun
```

No escribe en el registro. Si quieres aplicar de verdad, cierra `Tesis` y quita `-DryRun`.

## Hardware

1. `macs_esp01.ps1 -Modo Receptor -Segundos 30` debe detectar los 6 nodos (o los que estén encendidos).
2. `macs_esp01.ps1 -Modo Auditoria` compara la captura con cada módulo leído en el flasher.
3. Monitor Serie de Arduino a 1.000.000: deben salir líneas `{MAC,...}`.
4. `Tesis MoCap`: COM3, MACs correctas, `SENSOR FUERA DE LÍNEA` desaparece.
5. `Player.log` no debe mostrar `Conectado ... COM4/COM5/COM6`.

Para verificar descartes en H-007, captura 32 s de COM3 a 1.000.000 baudios con los seis nodos transmitiendo. Comprueba que las seis MAC esperadas aparecen en las tramas y que `rx` avanza en los informes `[STATS]` de cada nodo. Registra los contadores globales de descartes por tamaño y por cola llena: ambos deben indicar cero durante la prueba. Si el firmware no muestra un contador, su ausencia no demuestra que esté en cero.

## Unity

Para tareas del proyecto Unity, al iniciar y al cerrar:

```powershell
.\init.ps1 -RequireUnity
```

Verifica los archivos de proyecto, la versión exacta del editor de `ProjectVersion.txt`, la lista de escenas habilitadas y las referencias externas por GUID de escenas y prefabs. Usa `-UnityEditorPath` con la ruta completa a `Unity.exe` si el editor correcto no está bajo la ruta predeterminada de Unity Hub. Las dependencias deben estar presentes localmente para resolver sus GUID; en una copia recién clonada, Unity todavía tiene que descargar los paquetes del manifiesto.

Para verificar cambios en el Editor:

1. Usa un clon o copia de trabajo nueva, sin `Library`, `UserSettings` ni builds. Instala la versión declarada por el proyecto con Unity Hub, activa la licencia del editor y recupera los assets faltantes con sus `.meta` según [el inventario](unity-roadmap.md).
2. Abre `Tesis Unity/` con la versión declarada por el proyecto. Deja que el editor resuelva paquetes e importe assets. Comprueba que no haya errores de compilación ni componentes o prefabs faltantes. Ejecuta `.\init.ps1 -RequireUnity` tras la importación.

El chequeo estático no inicia el editor ni acredita una compilación. Mientras falten los originales, registra la comprobación como bloqueada.

Para probar el catálogo sin sensores, ejecuta `.\tests\run_perfil_ejercicio.ps1` con las dependencias de [Registro y análisis de sesiones](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md) accesibles para `python.exe`. El banco crea una copia de Unity con PlayerPrefs independientes y bloquea solo en la copia la apertura serial y el vídeo. Verifica navegación, ampliación por asset, persistencia, montaje de prueba, captura CSV, comparación y copia de auxiliares sin generar un build. También comprueba que el catálogo rechace una referencia nula o con solo cabecera.

Para repetir la comprobación de foco, listas y navegación de Inicio a 1536 × 864 y 3840 × 1080, añade `-VerificarOverlayInicio`. El banco comprueba las dimensiones efectivas del Game View en un escritorio Windows aislado y envía eventos de Unity; la prueba base ya cubre 640 × 480. Al terminar las pruebas y cerrar los procesos de la copia, se puede eliminar su `Library` conservando logs y capturas.

Para repetir el recorrido de Preparación y Captura con telemetría sintética en el Game View efectivo de 640 × 480, 1536 × 864 y 3840 × 1080, añade `-VerificarOverlayCaptura`. Comprueba puertos y MAC como campos editables, ejes, foco, atajos con teclado sintético, encuadre del avatar y entrega del CSV a Comparación. El banco simula la espera de vídeo y comprueba un fotograma de cámara; no codifica un MP4.

Para comprobar los resultados de DTW con los ejemplos y CSV antiguos, ejecuta `python .\tests\verificar_analizador.py`. Añade `--ejecutable <ruta-al-analizador_mocap_dtw.exe>` para repetir la prueba con una copia del auxiliar empaquetado. La prueba cubre una muestra frente a sí misma y frente a varias, y sigue rechazando CSV sin muestras o con valores no finitos.

### Distribuible de Windows

1. En la copia limpia, abre el perfil de build de Windows y comprueba que el menú sea la escena inicial y estén habilitadas las escenas de captura y comparación. Genera el ejecutable en `Tesis Unity/Builds/`.
2. Abre el ejecutable y prueba **menú → captura → menú → comparación**. En comparación, selecciona dos CSV de prueba y pulsa **Iniciar**: comprueba que aparezcan el reporte y las barras para las articulaciones presentes en ambos archivos. Registra versión del editor, resultado y errores en `progress/`. Verifica la captura con sensores por separado, según la sección de hardware.

## Criterio de done

Una feature solo se marca `done` si:

- `init.ps1` pasa.
- El test específico pasa.
- `progress/impl_<id>.md` y `progress/review_<id>.md` existen.
- Se cumplen los puntos de `CHECKPOINTS.md` aplicables a la entrega.
- No hay archivos temporales ni debug sin contexto.

## Cómo agregar un test

1. Crea `tests/test_<tema>.ps1`.
2. Usa assertions simples con `[OK]`/`[FAIL]` y `exit 1` si falla.
3. Agrégalo a `init.ps1` o a `tests/run_all.ps1`.
4. Documenta el comando en este archivo.
