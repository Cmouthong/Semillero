# H-061 — Contrato de sesión y lógica pura C# en CI

Implementación de la versión 1 del contrato de sesión y análisis y extracción de lógica pura C# sin dependencias de Unity. **H-061 permanece `in_progress`** en `feature_list.json`; la revisión independiente y el cierre corresponden al líder. No se modificaron `feature_list.json`, `progress/current.md`, `progress/history.md` ni `progress/review_H-061.md`, ni se hizo commit, push o cambio de rama.

## Archivos escritos

- **Lógica pura C# (nuevos, con `.cs.meta` `fileFormatVersion: 2` y GUID único):**
  - `Tesis Unity/Assets/Scripts/ContratoSesion.cs`: `ContratoSesion` (versión 1, versión de diagnóstico 1, 12 columnas de sesión, 11 angulares, 4 campos JSON del analizador, marca `SinCargaExterna`), `EsquemaAngulos` (plan de columnas por señal y huesos existentes), `EsquemaSesion` (cabecera y saneado de sensores) y tipos auxiliares.
  - `Tesis Unity/Assets/Scripts/TomaCsv.cs`: almacenamiento por bloques de 256 filas, recorte, escritura CSV invariante `F3`/`F2` y sufijo `,1` de `SinCargaExterna`.
  - `Tesis Unity/Assets/Scripts/ReglasPerfilEjercicio.cs`: validación de referencia, MAC, ejes y resolución de los seis slots con los mensajes existentes.
- **Adaptadores de Unity (modificados):**
  - `Tesis Unity/Assets/Scripts/GrabadorDatosCSV.cs`: delega cabecera, plan de ángulos y formato en los módulos puros; conserva `DiagnosticoToma`, `JsonUtility`, publicación atómica, reintento, fórmulas 3D y las líneas exactas `pendiente.Escribir(salida);` y `File.Move(temporal, destino);` para el banco.
  - `Tesis Unity/Assets/Scripts/PerfilEjercicio.cs`: conserva `ScriptableObject`, `[SerializeField]`, nombres serializados y API pública; delega en `ReglasPerfilEjercicio`.
- **Pruebas y proyecto:**
  - `tests/VerificarLogicaPura.cs` (nuevo): pruebas positivas y negativas de contrato, plan de ángulos, cabecera, `TomaCsv` y perfiles; ejecuta también `VerificarContinuidadToma.Ejecutar`; con `--emitir <carpeta>` escribe `contrato.json`, `sesion_completa.csv` y `sesion_parcial.csv`.
  - `tests/ContinuidadToma.csproj`: añade los tres módulos puros y `VerificarLogicaPura.cs`, y fija `StartupObject` a `VerificarLogicaPura`.
  - `tests/verificar_contrato.py` (nuevo): ejecuta la emisión `dotnet` en un temporal aislado, compara constantes y CSV con el lector Python, prueba CSV legados y casos negativos y ejecuta `comparar_sesiones.py` para comprobar las cuatro claves JSON.
  - `Tesis Unity/codigos python/calcular_dtw.py`: añade `VERSION_CONTRATO = 1` y `CAMPOS_JSON_ANALIZADOR` sin cambiar el cálculo.
  - `.github/workflows/ci.yml`: el job `harness` ejecuta el proyecto `dotnet` ampliado; el job `analizador` instala SDK .NET 10 (`actions/setup-dotnet@v5`) y ejecuta `python -B tests/verificar_contrato.py`, conservando las acciones y `persist-credentials: false`.
- **Documentación:**
  - `docs/contrato-sesion.md` (nuevo): contrato versionado con cabeceras CSV, columnas angulares, sensores Euler, `SinCargaExterna`, `.diagnostico.json`, JSON del analizador, compatibilidad legada, lógica pura, extensiones y versionado.
  - Enlaces añadidos en `docs/architecture.md` y `Tesis Unity/Documentacion/manual_calculo_angulos_y_ia.md`; actualización de `docs/verification.md`.
  - Wiki: `docs/wiki/captura-y-diagnostico.md`, `docs/wiki/comparacion-angular.md`, `docs/wiki/salud-arquitectonica.md` y entrada final en `docs/wiki/log.md` con `## [2026-12-16] revisión | Contrato de sesión y lógica pura en CI (H-061)`. No se reescribió `docs/evaluacion-arquitectura.md`.
  - `progress/impl_H-061.md`: este informe.

No se movieron carpetas ni se añadieron contenedores globales. Se conservaron los cambios locales ajenos (`UniversalRenderPipelineGlobalSettings.asset`, `QualitySettings.asset`, `BorradorSesion.unity*`, `.agents/skills/`, `skills-lock.json` y el estado previo del backlog y de `progress/current.md`).

## Decisiones

- Las constantes canónicas viven en `ContratoSesion.cs` y en `calcular_dtw.py`; la prueba de contrato las compara y verifica qué pares de CSV de Captura ya emitidos por C# admite DTW, además de la tolerancia con CSV legados.
- La extracción se limitó a esquema/ángulos, `TomaCsv`, perfiles y continuidad. No se extrajeron fórmulas geométricas 3D, no se cambió DTW, ni el formato CSV, ni la captura, ni los contratos de escenas, ni los campos serializados.
- `GrabadorDatosCSV` mantiene la instantánea y publicación del diagnóstico con `JsonUtility`; `PerfilEjercicio` mantiene la serialización y los textos de error exactos.
- Los módulos puros no usan `using UnityEngine` y se compilan sin Editor, avatar ni hardware mediante `dotnet`.

## Evidencia por criterio

1. **Contrato de sesión y análisis documentado y versionado, con prueba C#–Python y CSV legados.**
   - `docs/contrato-sesion.md` documenta la versión 1 y sus límites; `ContratoSesion.Version == 1` y `VERSION_CONTRATO == 1`; el diagnóstico conserva esquema 1 y `comparar_sesiones.py` conserva exactamente las cuatro claves `similitud`, `nombre_sesion`, `carpeta_graficos`, `importancias`.
   - `dotnet run --project tests/ContinuidadToma.csproj` y `python -B tests/verificar_contrato.py` verifican: cabecera exacta, orden de columnas angulares, plan por señal y huesos existentes, sensores saneados, sufijo `,1`, lectura por pandas/DTW, CSV legados sin tiempo/con caderas laterales/cadera bilateral, casos negativos (sin muestras, no finito, booleano textual, fila incompleta y sin ángulos comunes) y las cuatro claves JSON de `comparar_sesiones.py`.
2. **Lógica pura compilada y probada con `dotnet` en CI sin Editor, avatar ni hardware; negativos en copias aisladas.**
   - `tests/ContinuidadToma.csproj` compila `ContinuidadToma.cs`, `ContratoSesion.cs`, `TomaCsv.cs`, `ReglasPerfilEjercicio.cs`, `VerificarContinuidadToma.cs` y `VerificarLogicaPura.cs`; el job `harness` lo ejecuta con `--artifacts-path` temporal.
   - `VerificarLogicaPura` cubre los casos negativos de perfiles (slots incompletos, desconocidos o repetidos, hueso fuera de rango, MAC inválida o repetida, eje inválido) y de contrato; `verificar_contrato.py` trabaja en un `TemporaryDirectory` y ejecuta la emisión `--emitir` en carpeta temporal.
3. **Contratos existentes, suites y preflight estático.**
   - Se preservaron las fórmulas de ángulos, DTW, formato CSV legado, comportamiento de captura, datos de usuario, contratos de escenas, campos serializados y las líneas de escritura que parchea `tests/run_perfil_ejercicio.ps1`.
   - Evidencia final: `init.ps1` y `init.ps1 -RequireUnity` verdes; `tests/run_all.ps1` 5/5; suite Python (`verificar_wiki`, `verificar_referencias`, `verificar_analizador`, `verificar_contrato`) verde; `git diff --check` limpio.

## Comandos y resultados de la implementación inicial

- `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1 -RequireUnity -UnityEditorPath 'C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe'`: salida 0, `[OK] Entorno listo`; 67 features, `in_progress=1`; preflight de Unity verde. Advertencias esperadas de `Tesis.exe`, `arduino-cli` y COM3/COM6 ausentes.
- `powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run_all.ps1`: `[OK] Todos los tests pasaron (5)`.
- `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>`: salida 0; `[H-037] PASS continuidad de la toma sin escena` y `[H-061] PASS contrato de sesion y logica pura`.
- `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal> -- --emitir <carpeta>`: salida 0; `[H-061] PASS contrato emitido`; escribe `contrato.json`, `sesion_completa.csv` y `sesion_parcial.csv`.
- `python -B tests/verificar_contrato.py` (en entorno virtual temporal con dependencias del analizador): 5/5 `PASS` (CSV completa y parcial, legados, negativos y claves JSON); el temporal se eliminó.
- `python -B tests/verificar_referencias.py`: 3/3 OK (5 perfiles y variantes de fixture).
- `python -B tests/verificar_analizador.py`: `PASS` de cálculo directo y suite DTW, CSV legado, gráficas, JSON y errores de entrada.
- `python -B tests/verificar_wiki.py`: 2/2 OK (árbol real y wiki temporal).
- `git status --short`: solo cambios de la entrega más los cambios locales ajenos preservados. `git diff --check` sobre los archivos de la entrega: limpio (salida 0). El mismo comando global informa espacios finales en `Tesis Unity/Assets/UniversalRenderPipelineGlobalSettings.asset`, cambio local ajeno que no se modificó.

## Pruebas pendientes y límites

- No se abrió Unity ni se ejecutó el banco aislado `run_perfil_ejercicio.ps1` en esta entrega; el preflight estático `-RequireUnity` sí pasó. La importación, la compilación y el recorrido de Captura y perfiles se verifican en el banco aislado del líder.
- La prueba de contrato se ejecutó localmente con un entorno virtual temporal y el SDK .NET disponible; en CI el job `analizador` usa Python 3.13 con `requirements-analizador.txt` y SDK .NET 10.
- H-061 no se marca como `done`; quedan la revisión independiente y el cierre por el líder.

## Corrección tras la revisión H-061 (R2)

1. **CSV de Captura y requisitos del par.** `docs/contrato-sesion.md` y `docs/wiki/comparacion-angular.md` distinguen una toma válida de solo telemetría de un par comparable. El contrato precisa la señal de pelvis, muslo y huesos auxiliares por lado para cadera, el promedio bilateral y los campos que el lector legado ignora. `docs/wiki/log.md` registra la revisión.
2. **Diagnóstico v1.** El contrato documenta los ocho enteros de `descartesPlayer` como deltas de la ventana y `versionUnity` como versión del motor (`Application.unityVersion`). El manifiesto `contrato.json` es de prueba. La serialización mediante `JsonUtility` sigue en producción y su comprobación corresponde al recorrido H-053 del banco aislado sobre el candidato del líder.
3. **Resolución de perfiles.** `PerfilEjercicio.cs` adapta la lista devuelta por `ReglasPerfilEjercicio` también cuando falla la validación, preservando en la API pública los slots válidos anteriores al primer error, su orden y el error original. `tests/VerificarLogicaPura.cs` comprueba la salida parcial de la regla sin Editor.
4. **Recuento en Preparación.** `GrabadorDatosCSV.cs` usa una sola adaptación de huesos para consultar señal y existencia, con delegados estáticos reutilizados. `ContratoSesion.cs` comparte las reglas entre grabación y recuento. Preparación consulta directamente su conjunto de señal, sin crear conjuntos ni una lista de columnas, y consulta el `Animator` solo si la señal cumple el requisito de un ángulo. La consulta de espalda se reutiliza dentro del mismo recuento. La prueba pura comprueba cero consultas de existencia con solo el muslo, y nueve con señal completa (una de espalda), con el mismo recuento que el plan. No se midió el tiempo de fotograma.

`tests/VerificarLogicaPura.cs` y `tests/verificar_contrato.py` ahora ejercitan cuatro CSV del escritor de producción. La CLI compara dos tomas distintas, completa y parcial (4 de 9 series y cuatro claves JSON), y rechaza los pares con una toma de solo telemetría o con ángulos disjuntos. También rechaza muestras angulares inválidas o ausentes, con código 1, sin `__JSON_DATA__` ni gráficas. Se comprueba `Cadera_Der(deg)` emitida en C# contra un CSV legado y se cubre la tolerancia de una fila corta en campos ignorados.

Los cambios se limitaron a código, pruebas y documentación de H-061; se mantienen el formato CSV/JSON, las fórmulas, DTW y los perfiles y assets. Verificación local con el arnés del repositorio, sin ayudas adicionales ni ejecución del Editor.

### Verificación de la corrección

- `.\init.ps1` y `.\init.ps1 -RequireUnity` al arrancar; `.\init.ps1 -RequireUnity` al terminar: 5/5 comprobaciones del arnés, preflight estático verde y avisos de hardware no bloqueantes. `.\preparar_desarrollo.ps1 -DryRun` reconoció el par original del avatar.
- `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` con SDK 11.0.100: `[H-037] PASS` y `[H-061] PASS`.
- `python -B tests/verificar_contrato.py`: 7/7 comprobaciones, incluida la emisión .NET de los cuatro CSV, la cobertura 4 de 9 del par positivo y los seis rechazos por CLI sin JSON.
- `python -B tests/verificar_referencias.py`: 3/3; cinco perfiles reales y variantes aisladas. `python -B tests/verificar_analizador.py`: cálculo directo y suite del analizador desde fuente verdes. Ambas y la prueba de contrato se ejecutaron en un entorno temporal Python 3.13.5 con las dependencias fijadas, `PyYAML==6.0.2` y `MPLBACKEND=Agg`.
- `python -B tests/verificar_wiki.py`: 2/2. Se eliminaron y se comprobó la ausencia de los temporales de .NET y Python de esta corrección.

### Comprobación final del líder

- `powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\run_perfil_ejercicio.ps1`, Unity 6000.5.8f1 en una copia aislada: código 0. Pasaron importación y compilación, perfiles y reinicio, guardado H-029 y las seis marcas H-053: nominal, pérdida selectiva, ausencia de archivos sin muestras, fallo del auxiliar, reintento con colisiones y traspaso exacto. Se leyó el `.diagnostico.json` real producido por el grabador. Logs conservados en `%LOCALAPPDATA%\Temp\opencode\H009-3e238208`; copia, preferencias de prueba y entorno virtual retirados.
- Reproducción de .NET y las cuatro suites Python en verde. `.\init.ps1 -RequireUnity` volvió a pasar después del banco.
- El resultado del banco cumple la condición restante de la [segunda revisión independiente](review_H-061.md#segunda-revisión-candidato-corregido). Esta evidencia local no cubre hardware ni un auxiliar empaquetado nuevo.
