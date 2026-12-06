# H-011 — Revisión independiente

**Veredicto: `aprobado`. Recomendación: `done`.** Ambos codos de la referencia sintética de banca plana siguen la convención de Captura. El Editor precargó y analizó la referencia corregida, y las grabaciones compatibles conservaron sus ángulos.

## Hallazgos por severidad

- **Alta, media y baja:** ninguno atribuible a H-011.
- **Fuera de alcance:** `git diff --check` señala diez espacios finales en `Tesis Unity/Assets/UniversalRenderPipelineGlobalSettings.asset`; el asset es idéntico al de la copia anterior a H-011. Excluyendo ese archivo, el chequeo del diff pasa.

## Convención y alcance del cambio

- `Tesis Unity/Assets/Scripts/GrabadorDatosCSV.cs:219–238,472–483` usa la misma función en ambos lados. Mide el ángulo entre hombro→codo y codo→mano con `Vector3.Angle`; en extensión ambos vectores apuntan en el mismo sentido y el ángulo se acerca a 0°. Así lo documenta también `Tesis Unity/Documentacion/manual_calculo_angulos_y_ia.md:10`.
- Reconstruí byte a byte `Tesis Unity/Assets/Resources/PerfilesEjercicio/Ejemplo sintetico - Press banca.csv` desde la copia de H-010 anterior a H-011 (`%LOCALAPPDATA%\Temp\opencode\H009-ad4d4063\Proyecto`), sustituyendo exclusivamente los dos codos por `180 − valor anterior`. El resultado coincidió en las 11 filas, incluida la cabecera, los tiempos, ambas señales de hombro, el orden de las columnas y los finales de línea. En ambos codos, el mínimo es 15° al inicio y al final (0 y 2 s), y el máximo es 92° a 1 s. La copia anterior tenía 165° en los extremos y 88° a 1 s.
- `Press banca plano.asset`, su `.meta` y el `.meta` del CSV conservaron sus bytes. El enlace `referenciaCsv` conserva `fileID: 4900000` y el GUID `1de650df5d774fa69aafa2e2cdff7187`; el GUID del perfil sigue siendo `788e4d74f08345399fbd802a8178ff4f`. Los otros perfiles y CSV del catálogo también coincidieron con la copia anterior; los recursos adicionales de esa copia son fixtures del banco.
- En el diff amplio, H-011 aporta el CSV y la aserción de mínimos en `tests/verificar_analizador.py:80–85`. H-010 aporta la selección y validación de columnas del DTW y el promedio de cadera; H-012 aporta los cambios de recencia y detención de Captura y sus pruebas. Comparación, su escena y la lógica de selección del perfil son idénticas a las de la copia anterior a H-011. Los demás cambios del catálogo y el arnés preceden a esta corrección; el diff no toca firmware ni presets.

## Compatibilidad de grabaciones

Ejecuté el analizador fuente con un evaluado de control en la convención de Captura. Contra la referencia anterior dio 50 % global (0 % en cada codo y 100 % en cada hombro); contra la corregida dio 100 % global y en las cuatro articulaciones. En pruebas separadas, un CSV compatible de nombre legado con valores distintos en ambos codos y un CSV efectivamente exportado por `GrabadorDatosCSV` en el banco H-012 con telemetría sintética dieron 100 % contra sí mismos. En todos los casos verifiqué que los valores numéricos recibidos por el FastDTW real coincidieran muestra a muestra con el CSV y que los bytes de entrada quedaran intactos. El complemento se aplica al recurso de demostración; no hay conversión de codos durante la lectura de grabaciones.

## Verificaciones y límites

- `.\init.ps1 -RequireUnity`: código 0 en ambas ejecuciones; las dos suites de PowerShell y el preflight estático pasaron. H-011 era la única feature `in_progress`. La ausencia de la aplicación instalada, `arduino-cli` y puertos solo produjo advertencias.
- `python .\tests\verificar_analizador.py` con `PYTHONPATH=%LOCALAPPDATA%\Temp\opencode\H006-c3e644ed\python`: `PASS` (DTW, CSV legados, gráficas, JSON y errores).
- `.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"`: Unity 6000.5.8f1 importó y compiló la copia aislada; `PASS perfiles` y `PASS reinicio`. Logs en `%LOCALAPPDATA%\Temp\opencode\H009-2e415963` (`perfiles.log:2291`, `reinicio.log:739`). Tras reiniciar, el banco recuperó **Press banca plano**, navegó del menú a Comparación, comprobó el nombre precargado en el campo base y pulsó **Iniciar** (`tests/VerificarPerfilEjercicio.cs:289–336`).
- Verifiqué los bytes usados por el Editor: `ComparadorSesionesMoCap` escribió la referencia de su `TextAsset` en `%LOCALAPPDATA%\Temp\MoCapHarness\MoCapHarnessH009_2e415963\MoCap\Referencias\Ejemplo sintetico - Press banca.csv` antes de invocar el analizador. Ese archivo y el evaluado que el banco exportó desde el mismo `TextAsset` tienen el SHA-256 del CSV corregido (`8735DF3D681C7594FD612CCDAC6669FE93EEFD948A7B802C668D9C4CD13F5241`). El recorrido produjo las cuatro gráficas articulares y la consolidada.
- Sin apertura de puertos, sin sensor #4 y sin build distribuible. Los CSV de prueba no acreditan validez biomecánica ni resultados sobre una sesión física.
