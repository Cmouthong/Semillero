# H-021 — Inicio de Estudio de movimiento

Inicio presenta el ejercicio seleccionado como encabezado, con su familia debajo. El modo manual explica que usa la configuración de sensores del usuario. **Preparar captura** es la acción principal; **Comparar archivos** está a su derecha y **Salir** permanece en la cabecera de Tesis MoCap y Semillero GIMATICA.

## Cambios

- `Tesis Unity/Assets/Scenes/MenuPrincipal.unity`: lienzo de referencia 640 × 480 en modo `Expand`, columna centrada de 520 unidades, fondo tinta y acciones con la paleta del piloto H-016. Reutiliza Barlow Semi Condensed e IBM Plex Sans de Comparación. Los botones conservan sus callbacks serializados.
- `Tesis Unity/Assets/Scripts/GestorMenuPrincipal.cs`: construye el encabezado y los selectores con el catálogo de assets validado. La condición de carga se muestra únicamente cuando el asset la admite. Las listas usan filas ajustables a dos líneas, indicadores tipográficos cian, un área visible acotada y desplazamiento para mantener la opción enfocada a la vista. El foco inicial está en el selector de perfil; las flechas recorren los controles, Enter activa y Escape cierra la lista con el foco de vuelta en su selector.
- `tests/VerificarPerfilEjercicio.cs`: añade geometría de Inicio cerrado y de ambas listas abiertas, una variante larga creada en la copia de prueba, raycasts, selección y cancelación con eventos de Unity y recorrido por las acciones de escena. La prueba de Comparación desde Inicio siembra explícitamente un enlace anterior e inspecciona qué campos recibe la escena nueva.

La preferencia sigue identificando el asset elegido. **Sin carga externa** se conserva al regresar al mismo perfil durante la sesión, se restablece al cambiar de perfil y no se persiste al cerrar la aplicación. Comparar desde Inicio puede usar la referencia del perfil global vigente y empieza sin archivo evaluado.

## Verificación

- `.\init.ps1 -RequireUnity` inicial: `[OK] Entorno listo`, dos suites base y preflight de Unity. Advertencias de entorno: aplicación instalada, Arduino CLI y puertos COM3/COM6 ausentes.
- `.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"` (timeout 900 s): importación limpia en Unity 6000.5.8f1, `PASS perfiles` y `PASS reinicio`. La copia usa preferencias independientes, telemetría sintética y callbacks de navegación reales. Los archivos del banco quedan en `%LOCALAPPDATA%\Temp\opencode\H009-518401b1`.
- Sobre la versión final, `repetir-H021.ps1` volvió a ejecutar las fases del mismo banco y reutilizó el proyecto aislado. Se archivaron los CSV de pasadas anteriores en carpetas hermanas para que las comprobaciones de archivos nuevos empezaran limpias. `perfiles-indicadores.log:927,2539,2552,2662,3711` registra los `PASS` de Inicio y de los recorridos H-009/H-013/H-014/H-016. `reinicio-indicadores.log:898,910` registra el `PASS` del botón **Salir** y de la reapertura en otro proceso. La excepción previa de indexación de `UnityEditor.Search.SearchDatabase` no interrumpió el banco.
- El banco base comprueba raycast, foco real y `move`/`submit`/`cancel` en Game View 640 × 480. En esa ejecución también proyecta la geometría a los tres tamaños. En la resolución mínima, la lista de perfiles queda en `(60, 17)` con 520 × 200 px y la de carga en `(60, 53)` con 520 × 100 px. Ambas quedan debajo del control. La última opción queda a la vista y recibe el puntero al alcanzarla con las flechas.
- `.\init.ps1 -RequireUnity` de cierre: `[OK] Entorno listo`, con las mismas advertencias de entorno (`cierre-init-final.log`).
- `git diff --check` pasó en los archivos de H-021.

## Interacción en el Canvas Overlay a 1536 × 864 y 3840 × 1080

Para reproducir la comprobación junto al banco base:

```powershell
.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayInicio -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"
```

La opción abre dos procesos del Editor fuera de batch, uno por tamaño, mediante `tests/Invoke-UnityDesktop.ps1`. El lanzador crea un escritorio de Windows aparte y no lo activa. El banco registra un tamaño fijo en `GameViewSizes` solo en memoria y lo selecciona mediante `GameView.SizeSelectionCallback`. En cada paso de Inicio exige `Screen.width/height`, `Canvas.pixelRect` y las esquinas del `RectTransform` en pantalla a las dimensiones esperadas, y comprueba que el Canvas sigue siendo `ScreenSpaceOverlay`, sin cámara asignada.

En ambos tamaños, `EventSystem.RaycastAll` comprobó los controles y la última opción visible tras desplazar la lista. Con `ExecuteEvents` se verificaron el foco inicial, `move`/`submit`/`cancel`, selección de la variante larga, selección de **Sin carga externa**, devolución de foco, conservación de perfil y carga al regresar, y navegación real mediante **Preparar captura** y **Comparar archivos**. Captura recibió el perfil y la condición; Comparación abrió la referencia vigente con el evaluado vacío.

| Game View efectivo | Lista de perfil (x, y; ancho × alto en px) | Lista de carga | Evidencia inicial |
|---|---|---|---|
| 1536 × 864 | (300, 30,60; 936 × 360) | (300, 95,40; 936 × 180) | `overlay-1536x864.log:550,627,785,1063` |
| 3840 × 1080 | (1335, 38,25; 1170 × 450) | (1335, 119,25; 1170 × 225) | `overlay-3840x1080.log:566,643,797,1073` |

La sonda en batch seleccionó 3840 × 1080, pero `Screen` y el Canvas se mantuvieron en 640 × 480 aun tras invocar `SetMainPlayModeViewSize`, `SetPlayModeViewSize` y `SetDisplayViewSize` (`overlay-sonda.log:926,938,950`). La sonda del escritorio aislado confirmó `Screen=3840x1080` y `Canvas.pixelRect` exacto (`overlay-sonda-desktop.log:843,855`). Esta comprobación usa la superficie real del Game View y eventos de Unity; los PNG y las proyecciones se conservaron como evidencia visual separada.

Repetí en el scratch `H009-518401b1` las cuatro fases con los mismos argumentos del banco y el lanzador de `tests/`: `PASS perfiles` (`overlay-banco-perfiles.log:3694`), `PASS reinicio` (`overlay-banco-reinicio.log:910`), `PASS Overlay 1536x864` (`overlay-banco-1536x864.log:1115,1163`) y `PASS Overlay 3840x1080` (`overlay-banco-3840x1080.log:1025,1072`). `.\init.ps1 -RequireUnity` al cerrar volvió a dar `[OK] Entorno listo` (`overlay-init-cierre.log`).

## Render y limpieza

- `%LOCALAPPDATA%\Temp\opencode\H009-518401b1\render-final\`: 18 originales, `variante-*`, `perfiles-*`, `carga-*`, `manual-*`, `etiqueta-larga-*` y `lista-larga-*`, cada uno a `640x480`, `1536x864` y `3840x1080`. Las tres hojas `detalle-*.png` reúnen los estados. Revisé el foco y los indicadores cian, el texto largo en dos líneas, los estados manual y sin carga, la barra de la lista y el espacio libre hasta el borde de la pantalla.
- `CapturarH021.cs` abrió Inicio en Play Mode batch D3D11 y renderizó el Canvas en una cámara temporal a un `RenderTexture` con las dimensiones exactas. El script comprobó los límites proyectados por esa cámara para los controles y las listas abiertas; `render-H021-final.log:875` confirma su conclusión. `mediciones-render-final.log` registra la paleta y la visibilidad de la flecha en cada PNG. Contraste nominal: texto sobre fondo **15,66:1**, texto sobre superficie **11,74:1**, secundario sobre superficie **6,42:1**, tinta sobre CTA **10,26:1** e indicador cian sobre superficie **7,69:1**.
- Alcance: la interacción se inyectó por eventos del `EventSystem`, sin teclado físico. No se usó el Editor del usuario, sensores ni build.
- `limpieza-H021.log` y `limpieza-overlay-H021.log`: cero procesos Unity de esta copia antes de eliminar exclusivamente `H009-518401b1\Proyecto MoCap\Library` en cada pasada. Se verificó que esa carpeta quedó ausente y que `Tesis Unity\Library` sigue presente. Se conservaron los logs, PNG, scripts y CSV de prueba.
