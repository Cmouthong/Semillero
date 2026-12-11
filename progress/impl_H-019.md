# H-019 — README como punto de entrada de SINCO

Archivos de la entrega: `README.md` y `progress/impl_H-019.md`.

## Evidencia por criterio

| Criterio | Resultado |
|---|---|
| 1. Qué es SINCO, para quién y qué permite con fuerza y calistenia | El README presenta el prototipo para entrenamiento de fuerza y estudio del movimiento: avatar, CSV y parecido angular. Los cinco nombres coinciden con los assets del catálogo. Distingue **Sin carga externa**, condición de una sesión que no interviene en DTW, de un movimiento de calistenia distinto, que requiere configuración manual y referencia propia o un nuevo perfil. El ejemplo sintético comprueba el flujo; no acredita técnica, fuerza, carga, potencia ni ritmo. |
| 2. Requisitos, demostración desde la raíz y ruta con hardware | Se cotejaron `ProjectVersion.txt`, la escena inicial y el GUID de la referencia de **Press banca plano** con su `.meta`. `git check-ignore` confirmó que el FBX y su `.meta` quedan fuera de Git. El README incluye preflight, preparación del analizador, demostración en el Editor y comprobación por consola. La ruta física se cotejó con ambos sketches y las guías: ESP-NOW canal 1, 22 bytes, 1 Mbps, COM del CP210x, asignación del nodo, calibración, grabación y comparación. |
| 3. Guías, estado y verificación | Incluye las guías vigentes de usuario, arquitectura, CSV/DTW, verificación, contribución y traslado. Se distinguen el flujo del Editor, la captura física ya documentada, las pausas del sensor #4 y del distribuible, y la aplicación anterior **Tesis MoCap 5.1.2**. `git remote -v` confirmó que `origin` conserva el nombre **Semillero**. La validación local de Markdown resolvió los 25 enlaces relativos, incluidos 11 fragmentos cotejados con los encabezados de destino. |

## Comandos y resultados

- `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1`: código 0 al cierre; H-019 era la única feature `in_progress`. Pasaron las dos suites PowerShell.
- `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1 -RequireUnity`: código 0 antes de editar y al cierre; pasaron el preflight estático y las dos suites. Sin `Tesis.exe`, Arduino CLI, COM3 ni COM6 en este entorno (advertencias).
- `python .\tests\verificar_analizador.py`: **PASS** con los módulos temporales de H-006 en `PYTHONPATH` y `MPLBACKEND=Agg`.
- `python -B <copia temporal de comparar_sesiones.py> <CSV de banca plana> <mismo CSV>`: código 0, 11 muestras por archivo, **100 % global y en ambos hombros y codos**, MAE de 0,00° en cada articulación y cinco PNG. Evidencia: `H019-demo-3422f90b/demo.log`, bajo `%LOCALAPPDATA%/Temp/opencode/`.
- `powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run_perfil_ejercicio.ps1`, con los módulos temporales de H-006 en `PYTHONPATH`: importación en una copia nueva con Unity 6000.5.8f1, **PASS perfiles** (`H009-004e1221/perfiles.log:3663`) y **PASS reinicio** (`H009-004e1221/reinicio.log:929`). El segundo proceso abrió Comparación desde Inicio con **Press banca plano**, usó el ejemplo precargado y comprobó el aviso sintético y las barras. El SHA-256 del CSV evaluado por el banco coincide con el del ejemplo enlazado en el README. El banco alimenta el CSV evaluado al campo; no abre el diálogo nativo para ese paso. Los logs se conservan bajo `%LOCALAPPDATA%/Temp/opencode/`.
- `git diff --check -- README.md` y comprobación de blancos finales en este informe: sin hallazgos.

## Límites

- La demostración numérica se ejecutó con un CSV sintético. La ruta con sensores remite a la evidencia histórica de H-007; aquí no se abrió un puerto, se flasheó hardware ni se validó el sensor #4.
- El Editor se usa solo en el banco aislado; no se abrió el proyecto del usuario ni se modificaron sus PlayerPrefs. No se ejecutaron la app instalada, un build de Windows ni el codificador de MP4.
- Se conservaron los cambios locales del borrador de escena, render, skills y estado de la sesión. No hubo commit ni push.
