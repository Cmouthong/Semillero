# H-016 — Estudio de movimiento: Comparación

## Entrega

- `Tesis Unity/Assets/Scenes/EscenaComparacion.unity`: selección en dos filas, acceso a Inicio en ambas vistas, aviso coral de demostración y vista de resultados con dos paneles de lectura. El lienzo usa una base lógica de 640 × 480 y un ancho de lectura de 608 unidades centrado.
- `Tesis Unity/Assets/Scripts/ComparadorSesionesMoCap.cs`: alterna selección y resultados, conserva los CSV al volver a **Cambiar archivos** y muestra su procedencia. El reporte conserva las rutas completas y admite desplazamiento por rueda y barra. Usa los callbacks existentes de selección, ejecución y navegación.
- `Tesis Unity/Assets/Scripts/GraficoSimilitudMoCap.cs`: barras de similitud angular, porcentajes alineados a la derecha y énfasis en las articulaciones destacadas del perfil.
- `Tesis Unity/Assets/Comparacion/Tipografia/`: [Barlow Semi Condensed SemiBold](https://github.com/google/fonts/tree/main/ofl/barlowsemicondensed) para encabezados e [IBM Plex Sans Regular](https://github.com/IBM/plex/tree/master/packages/plex-sans) para controles y lectura. TTF oficiales, licencias SIL OFL y dos fuentes TMP dinámicas generadas con Unity 6000.5.8f1; referencias confinadas a Comparación.
- `tests/VerificarPerfilEjercicio.cs`: añade geometría, foco, submit, raycast, rueda, porcentajes, procedencia y aviso de demostración al recorrido real de comparación.

## Verificación

- `.\init.ps1 -RequireUnity`: verificación estática y las dos pruebas base aprobadas al inicio y al cierre.
- Banco aislado: `.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"` pasó `perfiles` y `reinicio`. El `perfiles.log` de `%LOCALAPPDATA%\Temp\opencode\H009-a5e6e9a8` registra `[H-013] PASS`, `[H-014] PASS` y `[H-016] PASS`. La geometría se comprobó en el Game View de 640 × 480 y por proyección a 640 × 480, 1536 × 864 y 3840 × 1080. También se comprobaron el aviso sintético, foco, submit, raycast, desplazamiento, porcentajes y las once filas de la gráfica, además de precarga con telemetría sintética, deselección, cancelación y archivos homónimos. El diálogo recibe el resultado del selector por el mecanismo de prueba del banco; la ejecución DTW y los callbacks son los reales.
- Render aislado en `%LOCALAPPDATA%\Temp\opencode\H016-visual` con `Unity.exe -batchmode -force-d3d11 -projectPath <copia> -executeMethod CapturarH016.Ejecutar`: revisadas seis imágenes (`seleccion-<resolución>.png` y `resultados-<resolución>.png`), con filas separadas, aviso visible, barras y porcentajes legibles y reporte con barra de desplazamiento. El auxiliar de la copia renderiza el Canvas en una textura de cada resolución, con la misma escala del diseño y DTW ejecutado sobre un CSV de demostración. La interacción con el Canvas en modo normal se prueba en el banco de perfiles. El render salió con código 0; `render-final.log` registra una excepción de indexación de `UnityEditor.Search` al iniciar el editor de la copia, antes de las seis capturas.

## Ajuste tras la revisión

Eliminadas exclusivamente las dos entradas duplicadas `m_ShouldActivateOnSelect: 1` de `EscenaComparacion.unity`. Referencia y Sesión evaluada conservan una entrada `m_ShouldActivateOnSelect: 0` cada una. La comparación byte a byte con la escena revisada confirma que el delta se limita a esas dos eliminaciones. `.\init.ps1 -RequireUnity` pasó después del ajuste.

`ProbeH016.Ejecutar` pasó en la copia aislada con Unity 6000.5.8f1: ambos campos se deserializaron con `shouldActivateOnSelect=False`, el foco inicial quedó en Referencia sin activar la edición y la flecha derecha seleccionó **Elegir referencia**. Evidencia: `%LOCALAPPDATA%\Temp\opencode\H016-visual\probe-foco-sin-duplicados.log`.
