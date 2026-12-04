# Revisión independiente — H-007 (2026-12-04)

**Veredicto: aprobado. Recomendación: `done`.**

## Criterios de aceptación

1. **6/6 MAC detectadas con `macs_esp01.ps1 -Modo Receptor`.** `macs_detectadas.csv`, exportado el 2026-12-03 según `progress/history.md`, contiene las seis MAC del inventario, numeradas del 1 al 6, con 1.237–1.338 paquetes por nodo. La captura instrumentada posterior confirma las mismas seis MAC, con 1.317–1.962 tramas por nodo.
2. **Cada nodo está vinculado al slot correcto y mueve el avatar.** Los logs del Editor en `C:\Semillero-local\unity-build-ugui-final\` registran conexión por COM3 a 1.000.000 baudios y pruebas de movimiento completadas en dos tandas:

   | Nodo | MAC | Slot | Giro |
   |---|---|---|---:|
   | 1 | `5C:CF:7F:12:80:EF` | Antebrazo izquierdo | 12,3° |
   | 2 | `5C:CF:7F:12:85:17` | Antebrazo derecho | 10,8° |
   | 3 | `A4:CF:12:E8:A8:EA` | Brazo izquierdo | 15,8° |
   | 4 | `CC:50:E3:3B:C4:81` | Cadera (`Hips`) | 5,1° |
   | 5 | `CC:50:E3:6E:56:C8` | Brazo derecho | 8,2° |
   | 6 | `D8:F1:5B:15:3D:F1` | Pecho | 6,1° |

   `movimiento-115151.log` (líneas 731–791) acredita los nodos 1, 2, 3, 5 y 6; `cadera-20261204-102423.log` (719–756) acredita el nodo 4 y su vínculo con `Hips`. No se encontraron mensajes `[PARSE]` en esas pruebas. `flujo-completo.log:999` confirma además que la comparación de grabaciones con cinco nodos produjo un reporte y cuatro barras.
3. **Cero descartes por tamaño o por cola llena.** `%LOCALAPPDATA%\Temp\opencode\H007-instrumentado-20261204-110000.log` contiene tres reportes completos en 32 s: los seis contadores `rx` avanzaron entre reportes y los dos contadores globales fueron `0` en cada uno. La captura termina al comenzar un cuarto reporte, que no se contabilizó. Los 5–8 saltos de secuencia por nodo ya figuraban en el primer reporte y no aumentaron en los siguientes. `progress/current.md` y `progress/history.md` registran la carga por Arduino CLI con `--verify` al receptor `68:09:47:9E:79:6C`.

## Verificación independiente

- `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1 -RequireUnity`, al iniciar y al cerrar: código 0, dos suites verdes y preflight estático de Unity aprobado. H-007 es la única feature `in_progress`. La ausencia de COM6 fue una advertencia.
- `arduino-cli compile --fqbn esp32:esp32:esp32 --build-path <directorio temporal> .\sketch_oct23a\sketch_oct23a.ino`: código 0 con Arduino CLI 1.6.0 y core ESP32 3.3.12; 880.448 bytes de flash (67 %) y 46.080 bytes de RAM (14 %). El emisor no cambió y conserva la MAC de destino correcta; no se recompiló, pues el core ESP8266 no está instalado.
- La comprobación offline con `python -` cruzó las MAC del CSV, la captura instrumentada y los resultados de Unity; validó los tres reportes y comparó con `HEAD` el paquete, el formato CSV, los baudios, el canal y el periodo de estadísticas. El código generado para la carga coincide con el sketch revisado, salvo las adiciones del preprocesador de Arduino. El binario de confirmación y su copia `sketch_oct23a.ino_flashed.bin` tienen el mismo SHA-256 (`EED35448F525D2CAB6FA51E31F61795317F26BE56496DCE574E95F6306E803E7`). La recompilación tiene otra hora de compilación embebida y sus correspondientes diferencias de integridad.
- `git diff --check`: código 0. El cambio de firmware queda en el receptor; conserva el paquete de 22 bytes y el formato serial. Los contadores se actualizan y se leen bajo el mismo bloqueo; el callback no imprime ni espera espacio de cola. El lote acotado permite evaluar el temporizador con tráfico continuo. `docs/verification.md` documenta la prueba. No se detectaron secretos, archivos temporales versionados ni cambios fuera del alcance en el diff revisado.
- La revisión usó capturas ya registradas y una compilación local del receptor; no abrió puertos, cargó firmware ni ejecutó un build de Windows.

## Hallazgos por severidad

- **Bloqueantes:** ninguno.
- **Menores:** hay notas intermedias en `progress/current.md` y `progress/impl_H-007.md` que aún presentan como pendiente la captura instrumentada; la evidencia posterior la confirma. Los registros de Unity contienen una excepción en `UnityEditor.Search.SearchDatabase` al inicio; los resultados de movimiento y comparación se emitieron después y las pruebas terminaron.
