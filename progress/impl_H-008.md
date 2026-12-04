# H-008 — Actualizar manuales y README del proyecto

## Cambios

- `README.md`: arranque y verificación, una feature por sesión, uso de presets, hardware y captura, enlaces a los manuales y estado de Unity 6000.5.8f1. Retirada la afirmación de que el repositorio carece de remoto; `git remote get-url origin` confirmó que existe.
- `docs/manuales/Manual de Usuario Semillero.docx`: receptor ESP32 DevKit V1 y nodos ESP-01S con ICM-20948, paquetes ESP-NOW de 22 bytes y serial CSV `{MAC,timestamp,ax,ay,az,gx,gy,gz,mx,my,mz,t}` a 1.000.000 baudios. Corregido el modelo del receptor en el índice y en el texto. La nota de la figura 2 distingue la carga de firmware a 921600 de la captura a 1.000.000, y la nota de la figura 4 identifica COM5 y las MAC de la captura como ejemplos.
- `docs/manuales/Manual de Sistema_Semillero_GIMATICA.docx`: corregidos el flujo operativo, glosario, restricciones y tablas de componentes. El receptor transforma ESP-NOW binario de 22 bytes en líneas CSV a 1.000.000 baudios; Unity estima la orientación con Madgwick 6-DoF. El firmware de 20 bytes es incompatible. Se identificaron las figuras 4 y 5 como históricas porque dibujan la transmisión de cuaterniones de 16 bytes y una trama serial de orientación; la figura 5 también contiene una capacidad y un puerto virtual ilustrativos. Se distinguió la figura 3 conceptual de la cadencia fijada por el firmware.
- `AGENTS.md` y `docs/architecture.md`: reconciliadas las notas sobre los manuales y el protocolo. `AGENTS.md` indica que existe `origin`, confirmado con `git remote`.

## Verificación

- `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1` pasó al inicio y al cierre: dos suites verdes, H-008 como única feature `in_progress`. COM3 presente; advertencia no bloqueante por COM6 ausente. La política de PowerShell impidió la invocación directa de `.\init.ps1`, por lo que se usó `Bypass` solo para el proceso.
- Verificación específica con Python (`zipfile` y `xml.etree.ElementTree`, scripts temporales fuera del repo): ZIP íntegros; XML y relaciones analizables; únicamente cambió el texto de `word/document.xml`. Se conservaron estructura, estilo de párrafos, tablas, secciones, encabezados, pies y archivos gráficos. Manual de sistema: 55 párrafos editados de 458, 8 tablas y 9 recursos gráficos intactos. Manual de usuario: 15 de 222, 2 tablas y 10 recursos intactos. Comprobados el protocolo, las notas de las figuras, la ausencia de las referencias obsoletas en el texto operativo y los enlaces del README.
- `git diff --check` pasó. No se ejecutó ningún build.

## Correcciones tras la primera revisión

- Se corrigió «dise?o conceptual» a «diseño conceptual» en la presentación de la figura 3.
- Se probó `UpdatePageNumbers()` de Word sobre copias temporales. Word trató los cuatro índices numerados como tablas de contenido y reemplazó los marcadores originales de sus entradas. Se descartaron esas copias para conservar títulos, vínculos y estructura.
- Para cada enlace original, se abrió el manual en Word en **Diseño de impresión**, se ejecutó `Repaginate()` y se leyó el número de página según la numeración del documento con `Range.Information(1)` al inicio del marcador. Se sustituyeron únicamente los números incorrectos en el resultado guardado de cada índice. Se volvieron a abrir y repaginar tanto las copias corregidas como los archivos definitivos en solo lectura. La comparación XML con los archivos previos a esta corrección confirmó que solo cambiaron los 34 números y la errata; títulos, destinos, campos, figuras y demás partes del paquete se conservaron.

| Manual e índice | Verificadas | Números corregidos | Desajustes al reabrir |
|---|---:|---:|---:|
| Sistema — contenido | 21 | 15 | 0 |
| Sistema — tablas | 2 | 0 | 0 |
| Sistema — figuras | 2 | 1 | 0 |
| Usuario — contenido | 36 | 18 | 0 |
| Usuario — figuras | 8 vínculos sin número | 0 | 0 vínculos sin destino |

Ejemplos verificados en Word: Sistema — «Directrices arquitectónicas» 15 → 16, «Diseño del sistema» 24 → 32, «Vista de desarrollo» 29 → 36, «Anexos» 30 → 40 y figura 3 20 → 21. Usuario — «Captura de datos» 9 → 10 y «Solución de problemas» 14 → 15. `init.ps1` volvió a pasar al iniciar y cerrar la corrección, con las dos suites en verde.

## Pendiente

Nueva revisión independiente. H-008 sigue `in_progress`.
