# H-065 · Guía angular en Captura

## Implementación

- `Tesis Unity/Assets/Scripts/PerfilEjercicio.cs`, `ReglasPerfilEjercicio.cs` e `InspectorPerfilEjercicio.cs` añaden la lista opcional validada por fila. Se usan los identificadores laterales de `ColumnaAngular` (`CaderaPromedio` queda fuera), con `Inicio`, `Ida` o `Vuelta` y límites finitos ordenados en 0–180°. La lista vacía conserva la ruta anterior; un error señala el perfil y la fila y desactiva toda la guía sin invalidar las demás funciones.
- `VistaCapturaMoCap.cs` y `SuperposicionAngulosArticulares.cs` muestran la guía solo en Captura para un perfil configurado. El botón **Ángulos (F9)** alterna la tarjeta con Montaje y devuelve el foco al botón si se cierra desde dentro de la tarjeta. **Elegir fase** recorre explícitamente las fases configuradas y la selección vacía. Los rangos pueden paginarse y se muestran con lectura neutra, cobertura parcial, señal ausente o lectura no disponible. Cambiar la fase o perder la señal descarta los trazos sin respaldo. `GrabadorDatosCSV.cs` expone para la guía su comprobación de orientación aplicable y vigencia; `ControladorHuesosMoCap.cs` permite que la guía optativa se inicialice sin habilitar superposiciones legadas. No se cambiaron las fórmulas, el CSV, el analizador, las escenas, las plantillas ni los perfiles de producción.
- `tests/VerificarLogicaPura.cs`, `tests/VerificarGuiaAngular.cs`, `tests/VerificarPerfilEjercicio.cs` y `tests/run_perfil_ejercicio.ps1` incorporan la fixture de validación y el recorrido gráfico aislado. La arquitectura y el comando están en `docs/architecture.md` y `docs/verification.md`.
- **Corrección de [revisión](review_H-065.md):** la validación admite hasta milésimas, comparando cada `float` con el `float` representable de la milésima, no con un decimal exacto. La tarjeta reserva una línea para el intervalo, con punto decimal y sin notación científica ni elipsis; muestra dos objetivos por página. .NET coteja `89.999°–90.001°` y `0.001°–179.999°`, y rechaza una cuarta cifra decimal. El banco busca ambos extremos de `89.999°–90.001°` y de `178.999°–179.001°` en las mallas renderizadas y comprueba que caben en el control.
- **Diagnóstico del primer banco:** `H065-51dbf8ff/guia-angular-640x480.log:743` registra «COM24: Puerto ocupado en el banco» antes del fallo de Preparación de la línea 756. `PuertoSerieSimulado` inicia ese puerto como ocupado; la fixture H-065 selecciona ahora su COM25 alternativo. La prueba sigue usando el hilo, el parser y la orientación de producción a partir de tramas sintéticas.
- `H065-ceda0e42/guia-angular-640x480.log:739` confirmó la apertura de COM25 y el recorrido pasó a Captura. Allí la prueba detectó el recorte del texto inicial (línea 932); se acortó a «Sin fase elegida». En `H065-ad4a6994/guia-angular-640x480.log:991`, la segunda página detectó que `Rango:` y el intervalo largo requerían juntos 151,32 puntos. El rótulo «Rango» pasó al encabezado de cada fila para reservar los 140 puntos de la segunda línea a los dos extremos.

## Evidencia

Desde la raíz:

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
$artefactos = Join-Path $env:LOCALAPPDATA ('Temp\opencode\H065-dotnet-' + [guid]::NewGuid().ToString('N'))
try {
    dotnet run --project tests/ContinuidadToma.csproj --artifacts-path $artefactos
    if ($LASTEXITCODE -ne 0) { throw '.NET: fallo la suite' }
} finally {
    if (Test-Path -LiteralPath $artefactos) { Remove-Item -LiteralPath $artefactos -Recurse -Force }
}
```

- Avatar original ya preparado. `init.ps1 -RequireUnity` de arranque y cierre: preflight y cinco pruebas PowerShell verdes; avisos no bloqueantes de herramientas y COM. .NET SDK 11.0.100: `[H-065] PASS validacion de guia angular` y suite existente verde; artefactos del comando eliminados. Windows PowerShell 5.1 aceptó el script del banco y una comprobación adicional recorrió las 180 001 milésimas válidas de `0°` a `180°` sin rechazar su `float` canónico.
- **Banco aislado:** `.\tests\run_perfil_ejercicio.ps1 -VerificarGuiaAngular`. Exige `[H-065] PASS Guia angular` en 640×480, 1536×864 y 3840×1080. La evidencia queda en la carpeta temporal `H065-*`: `importar.log`, `guia-angular-*.log`, `H022-PNG/h065-*.png` y seis CSV en `H065-CSV/`. Comprueba asset sintético, duplicado y degradación, F9/Tab/Mayús+Tab/Enter, fases sin inferencia, paginación, foco y disposición, pérdida de uno y ambos segmentos tras una lectura completa, retorno a perfil sin objetivos y modo manual, más cabecera y filas numéricas nominales con y sin guía. No codifica vídeo y no requiere Python ni hardware. El banco elimina la copia de Unity y los datos y preferencias de prueba; conserva la evidencia.
- **Primera matriz verde:** `H065-86bc3b00/`, Unity 6000.5.8f1. Pasaron los tres tamaños. El cotejo adicional contó 24 columnas y 6 filas de datos en cada uno de los seis CSV, con cabecera idéntica por pareja. Se comprobó la ausencia de la copia, la caché, las preferencias y los datos de prueba de esa ejecución. En la revisión de PNG, se detectó que la toma de «Sin señal» se guardaba después del F9 de cierre; el banco espera ahora un fotograma renderizado antes de enviar F9.
- **Evidencia visual:** `H065-8f89b6e5/` volvió a pasar los tres tamaños con cabeceras idénticas por pareja (24 columnas y seis filas de datos por archivo). `h065-ausente-640x480.png` conserva la tarjeta con rango y «Sin señal» sin trazos. En los PNG de Ida, el valor 3D del hombro izquierdo pisaba el rótulo del codo; se amplió la separación de los rótulos vecinos solo en la guía y se añadió al banco una comparación de sus rectángulos proyectados.
- **Matriz final:** `%LOCALAPPDATA%\Temp\opencode\H065-93d0a1f9\`. `importar.log` y los tres `guia-angular-*.log` corresponden a la corrección final: `[H-065] PASS Guia angular` en 640×480, 1536×864 y 3840×1080. Los PNG de intervalos tienen esas dimensiones efectivas. En 640×480, `h065-intervalo-640x480.png` muestra `89.999°–90.001°` completo y los rótulos del hombro y el codo separados; `h065-ausente-640x480.png` conserva el rango sin medida ni trazos. `H065-CSV/` conserva los seis CSV: cabecera de 24 columnas idéntica con y sin guía por tamaño, seis filas numéricas por archivo. Verifiqué que quedaron cero procesos Unity de esta ejecución y que se eliminaron el proyecto, su caché, los registros de preferencias y los datos de prueba. Se conservan los logs, PNG y CSV de evidencia.

## Límites

R2. Implementación inicial manual sin skills opcionales; diagnóstico posterior con `diagnosing-bugs`. H-047 y el ensayo físico de H-050 siguen pendientes; los rangos del banco son sintéticos y la guía no evalúa técnica, seguridad ni precisión angular.
