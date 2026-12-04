# H-008 — Revisión independiente

**Veredicto final: aprobado. Recomendación: `done`.** Se cumplen los tres criterios de aceptación. Los 61 números de página guardados coinciden con sus destinos, y los ocho vínculos sin número conducen al pie de figura correspondiente.

## Segunda revisión — cierre de hallazgos

Reabrí los dos `.docx` definitivos en Word en solo lectura, en vista Diseño de impresión, y ejecuté `Repaginate()`. Comparé cada número guardado con `Range.Information(1)` al inicio del marcador de destino. En el índice de figuras del usuario comprobé que cada vínculo carece de número de página y que su marcador apunta al pie de la figura indicada. Cerré ambos documentos sin guardar.

| Manual e índice | Entradas verificadas | Desajustes |
|---|---:|---:|
| Sistema, contenido | 21 | 0 |
| Sistema, tablas | 2 | 0 |
| Sistema, figuras | 2 | 0 |
| Usuario, contenido | 36 | 0 |
| Usuario, figuras | 8 vínculos sin número | 0 |

- **Índices:** en el sistema, «Diseño del sistema» coincide en la página 32, «Vista de desarrollo» en la 36, «Anexos» en la 40 y la figura 3 en la 21. En el usuario, «Captura de datos» coincide en la 10 y «Solución de problemas» en la 15.
- **Errata:** el párrafo de presentación de la figura 3 dice «La Figura 3 presenta el diseño conceptual»; `dise?o` ya no aparece en el manual de sistema.
- **Marcadores y estructura:** frente a `HEAD`, confirmé con `zipfile.testzip()` y `ElementTree` que únicamente varía texto `w:t` de `word/document.xml`. Los elementos, atributos, identificadores y destinos de marcadores y vínculos, campos, secciones, relaciones y archivos gráficos se conservan. El sistema mantiene 36 pares de marcadores, 458 párrafos, 8 tablas y 9 recursos gráficos. El usuario mantiene 44 pares de marcadores, 222 párrafos, 2 tablas y 10 recursos gráficos. Los 34 números que difieren de `HEAD` se distribuyen en 16 del sistema y 18 del usuario.
- **Remoto:** el encabezado de `AGENTS.md` ya indica `origin`, de acuerdo con `git remote`.
- **Arnés:** `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1` volvió a terminar con código 0, con las dos suites verdes y H-008 como única feature `in_progress`. COM3 está presente; la ausencia de COM6 genera una advertencia no bloqueante. `git diff --check` pasó. No se ejecutó un build de Windows.

## Síntesis de la primera revisión

La primera revisión verificó los criterios de contenido, pero recomendó `blocked`: había 15 números incorrectos en el índice de contenido del sistema, uno en su índice de figuras y 18 en el índice de contenido del usuario. También señaló la errata «dise?o» y la afirmación preexistente sobre la ausencia de remoto en `AGENTS.md`. Los tres hallazgos quedaron resueltos.

- **README:** reúne arranque, arnés, presets y hardware. Verifiqué los 16 enlaces Markdown, incluidos ambos `.docx` con espacios codificados y el ancla `docs/verification.md#unity`.
- **Protocolo de ambos manuales:** describen ESP-01S con ICM-20948, ESP32 DevKit V1, ESP-NOW de 22 bytes en canal 1 a unos 60 Hz y serial CSV a 1.000.000 baudios con `{MAC,timestamp,ax,ay,az,gx,gy,gz,mx,my,mz,t}`. Coincide con el paquete y el período de `sketch_oct23b/sketch_oct23b.ino:44–74`, y con la estructura, la MAC del emisor, el reloj y el `Serial.printf` de `sketch_oct23a/sketch_oct23a.ino:25–45,98–130,157–169`. La nota de la figura 2 del usuario distingue `Upload Speed: 921600` de la captura a 1.000.000; la figura 4 identifica COM5 y las MAC mostradas como ejemplos.
- **Referencias históricas:** el texto operativo de los manuales no presenta JSON ni cuaterniones de 16 bytes como protocolo actual. En el sistema, la figura 3 se identifica como conceptual; los pies y el texto contiguo de las figuras 4 y 5 identifican el formato de orientación histórico, y la figura 5 distingue el puerto virtual y la capacidad ilustrados. El manual ubica Madgwick 6-DoF en la aplicación. Los cambios de protocolo en `AGENTS.md` y `docs/architecture.md` son coherentes con los manuales y los sketches.
- Los cambios previos de firmware, verificación de descartes y evidencias de H-007 quedan fuera de este veredicto.
