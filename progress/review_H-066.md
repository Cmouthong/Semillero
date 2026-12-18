# Revisión independiente H-066 · Exportar un informe de sesión

**Veredicto final: aprobado para cierre local.** El banco aislado `H009-6f0e286f` del líder pasó con ambos analizadores y en los tres tamaños. Cotejé su evidencia y la copia que ejecutó con el código final. El `.meta` corregido, las pruebas puras y el preflight también pasan.

## Alcance

Base `1c6d6c2895579fc9f6f324f4dd170fcb47658d25`; comparé el árbol de trabajo y el índice (vacío) con la base, además de los archivos nuevos. Cotejé [el backlog](../feature_list.json), [el plan](current.md), [el informe del implementador](impl_H-066.md) y los [checkpoints](../CHECKPOINTS.md). Confirmo R2: escritura local explícita y aditiva, sin cambios en la medición ni en el protocolo del analizador. Separé del alcance `UniversalRenderPipelineGlobalSettings.asset`, `QualitySettings.asset`, `BorradorSesion.unity` y su `.meta`, `.agents/skills/` y `skills-lock.json`. La revisión no alteró estos cambios ni el índice.

## Evidencia por criterio

| Criterio de H-066 | Resultado de revisión |
| --- | --- |
| Informe autocontenido, sin red, con métricas, procedencia y límites | **Pasa en .NET y en el banco.** El código conserva el resultado y la procedencia aceptados; **Cambiar archivos** los libera. El HTML toma los nombres base, las etiquetas de procedencia aceptadas, las claves angulares del contrato y el texto de movimiento validado. La prueba pura verifica escape, exclusión de rutas y texto libre, degradación de extensiones inválidas y cero frente a dato ausente. Cotejé los diez HTML del banco con los publicados en `Informes`: UTF‑8 válido, CSS interno de impresión y CSP restrictiva, sin rutas privadas ni referencias externas. Las muestras distinguen demo completa, referencia sintética con sesión externa, 100 % con 1 de 4 series, duraciones ausentes y cobertura insuficiente para repeticiones. El PDF de Edge conserva los resultados y sus límites en dos páginas. |
| Funciona con Python y el auxiliar autónomo, conservando PNG/CSV y sin dependencias nuevas | **Pasa en el banco.** `informe-h066-respaldo-python.html` e `informe-h066-auxiliar-actual.html` coinciden byte a byte: 38,77 %, 2 de 4 series, una repetición con pausa de 0,250 s, ROM de 40° y diferencia bilateral media de 7°, con cadera ausente. El banco retira `comparar_sesiones.py` para el tramo del auxiliar real. En ambos tramos compara los bytes de los CSV y PNG de prueba antes y después. El lector conserva su contrato y la exportación solo usa bibliotecas del runtime. |
| Sesión sintética, CSV legado y fallo independiente de la comparación y de los artefactos | **Pasa en .NET y en el banco.** A 640×480 el banco obstruye `Informes` con un archivo, verifica el aviso y conserva foco, selección, texto, gráfico, desplazamiento y los CSV/PNG cotejados. Quita la obstrucción y exporta los mismos Resultados sin repetir el análisis. Pasa también la demo desde Inicio, el CSV legado sin tiempo (DTW válido; duración y métricas de ciclo no disponibles) y la salida legada (73,25 % con campos faltantes). La prueba pura comprueba reintento, nombres únicos y publicación sin temporales sobrantes. |

## Pruebas y límites

- `.\init.ps1`, `.\preparar_desarrollo.ps1 -DryRun` y `.\init.ps1 -RequireUnity` al abrir/cerrar: avatar válido, cinco pruebas base y preflight verdes; sin Editor. Advertencias ajenas de COM, Arduino CLI y ejecutable histórico.
- `dotnet run --project tests/ContinuidadToma.csproj --artifacts-path <temporal>` con SDK 11.0.100 y `TEMP`/`TMP` aislados: pasó, incluido `[H-066] PASS informe puro` y las regresiones H-043/H-061/H-062/H-063/H-064/H-065. Retiré los directorios temporales de la revisión.
- `python -B tests/verificar_wiki.py` y `python -B tests/verificar_referencias.py`: pasan (2 y 3 pruebas). El análisis sintáctico PowerShell de `tests/run_perfil_ejercicio.ps1` y `git diff --check 1c6d6c2` restringido a scripts, pruebas y documentación de la entrega pasan.
- `python -B tests/verificar_analizador.py` y `python -B tests/verificar_contrato.py`: pasan con las dependencias del entorno virtual ya preparado por el líder (la instalación global no tiene `fastdtw`). Verifican los cálculos del analizador de fuente, la segmentación, el informe/JSON y las gráficas, y el contrato C#–Python para CSV completos, parciales, legados e inválidos. Ambas ejecuciones usaron un temporal propio que se retiró. Son independientes del banco de Unity.
- Banco del líder: `.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayComparacion -AuxiliarActual <exe>`, evidencia bajo `%LOCALAPPDATA%\Temp\opencode\H009-6f0e286f`. `comparacion-640x480.log` contiene las marcas H-066 de fallo/reintento, ambos analizadores, CSV legado y demo completa. Los tres `comparacion-*.log` contienen las marcas de foco/geometría H-066 y teclado H-044 en Resultados; el banco verifica flechas, Tab/Mayús+Tab, puntero, ausencia de solapamientos y ruta completa para las rutas ensayadas. Las tres capturas `resultado-final-informe-*.png` muestran la ruta y el foco en **Exportar informe**. Los diez archivos finales bajo `Informes` son `.html`. No abrí el Editor durante la revisión.
- `impresion-h066.pdf` (Edge, 43 936 bytes, SHA-256 `1bcf3952bcf94ec1579b01b0c9201e4efc53e24e63013706cc2754d07d995327`): confirmé las dos páginas y su texto, incluida la pausa, el ROM y la diferencia bilateral en la segunda. No hice una prueba con impresora física.

## Cotejo de la copia aislada y hallazgos

- SHA-256: coinciden los scripts productivos de H-066, su `.meta`, `EscenaComparacion.unity` y las seis pruebas copiadas a `Assets/Editor`, salvo `ComparadorSesionesMoCap.cs` (copia: `f7efc3d08ddd675e318035046dcb9d96ae92a010cd70bd0a6a927319b58c717f`). `git diff --no-index` confirma dos líneas añadidas únicamente en `OpenFileDialogWin32`: con `-mocapPerfilTest` devuelven el CSV fijado por `MOCAP_TEST_CSV`. La acción de exportación y la aceptación del resultado coinciden con el producto; el diálogo nativo real queda fuera de esta prueba. El cotejo de todos los scripts también detectó las inyecciones del banco en `GrabadorDatosCSV.cs` y `GrabadorVideoMoCap.cs` (ganchos para publicar CSV/diagnóstico y simular vídeo), ajenas al recorrido de Comparación; `RutasMoCap` coincide. Los scripts Python copiados coinciden con la fuente.
- Los logs tienen una excepción al arrancar el indexador `UnityEditor.Search`, fuera del código de SINCO; las pruebas llegaron a sus marcas de éxito. El fallo de E/S de `Informes` a 640×480 corresponde a la obstrucción deliberada y fue seguido por la exportación exitosa.
- **Bajo, diagnóstico de escritura.** Si falla la publicación y además falla el borrado del `.tmp`, la excepción de limpieza puede ocultar la causa inicial en el log. Se conserva la invariancia importante: `CreateNew` y `File.Move` sin reemplazo en la misma carpeta impiden sobrescritura o publicación de un HTML sin cerrar. El error aún llega al aviso de Resultados y los originales siguen fuera de esa operación. El caso de obstrucción probado falla antes de abrir el temporal.
- El líder puede limpiar la copia aislada conservando logs, HTML, PDF y capturas. Los checkpoints de publicación (CI de `harness` y `analizador` del último cambio y verificación posterior en `main`) quedan pendientes; no hubo cambios de firmware, hardware ni distribuible de SINCO.

## Huellas SHA-256 de los archivos revisados

Bytes del árbol de trabajo. El primer banco detectó un GUID de 31 caracteres en la `.meta` nueva. La corrección a `9af075150f6f4f0eb23ee0a08f26173c` figura en las huellas y se importó en el banco aprobado; el GUID anterior no tiene referencias.

```text
d804b488b37309a04e192a10e5f1c71ff61f08a91170673c1d37f49cbd0cdbc5  Tesis Unity/Assets/Scripts/ComparadorSesionesMoCap.cs
e43db6b77661e1eb2c93255e6f67684f7b0d45f783a430909bdf4244e62942a9  Tesis Unity/Assets/Scripts/MovimientoSesion.cs
6d4b00c649cdcc7e80ff121f5ab5377bb6e6f4dbb516ea0cc5261da61b8160ea  Tesis Unity/Assets/Scripts/ResultadoComparacion.cs
5efb7ad21d90acb320b745de82abfd4fc6f00532faf3cdfca17a0854a3ee2fb6  Tesis Unity/Assets/Scripts/InformeSesion.cs
f259f542a804e6b9b91634b7f94278c38d88afd0ab1c85987b500f7058fd5447  Tesis Unity/Assets/Scripts/InformeSesion.cs.meta
77697fead8e1104e540b69764972d69488dfc1e108877be920ca4a57266df08a  tests/ContinuidadToma.csproj
1c81ac75637886c0b790aaf9c6817012fd0f8de4dd6272ce4d173dc9cdf907b7  tests/VerificarLogicaPura.cs
b97f628995d1640216d04890c82d442ec6c06c439d6b7494069d0bf51bbb0dfd  tests/VerificarPerfilEjercicio.cs
32c232eec8b1c53b9350d6da05480a2f27d6a45db3d4c66e7c2d176b21c4644f  tests/VerificarTrabajoComparacion.cs
3f9fa0f85833c0a864e2e537c06fba0467bdc02de508feffccf387d18ae1dfd4  tests/VerificarVistaComparacion.cs
52f623c73ceaea8c8d2d11ad3c0dce47229f1b4b4bf0521d45fa3601938d26bc  tests/run_perfil_ejercicio.ps1
c57ab4a62bf9120c7502977b210b589f0910585ee827fb4c68eaa12e1107ed17  tests/VerificarInformeSesion.cs
```
