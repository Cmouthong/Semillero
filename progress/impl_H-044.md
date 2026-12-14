# H-044 · Ventana compacta, teclado y contraste

Base `f2c60d7`. Unity 6000.5.8f1. Se conservaron Estudio de movimiento, uGUI y TextMesh Pro, con Barlow Semi Condensed para los encabezados e IBM Plex Sans para los controles y la lectura.

## Implementación

- `ControladorModoVentana.cs`, `GestorMenuPrincipal.cs`, `VistaCapturaMoCap.cs` y `ComparadorSesionesMoCap.cs`: **Modo de pantalla (F11)** es un botón uGUI en la zona de acciones de cada vista. En Comparación permanece fijo en el pie; en Selección, el estado dispone de su propia columna. En Resultados, el resumen y el botón quedan fuera del visor de barras e informe.
- `FocoCapturaMoCap.cs`: el foco se muestra con cian hacia las superficies oscuras y un borde interior tinta hacia los rellenos claros. Tab y Mayús+Tab usan un orden por vista y omiten controles inactivos o no interactuables. Los campos conservan la activación y cancelación de TMP. Las listas desplegadas conservan flechas y Escape; el detalle del sensor vuelve al botón de origen y omite la lista cubierta mientras está abierto.
- `GraficoSimilitudMoCap.cs`: el asterisco y su leyenda identifican las series destacadas del perfil, además del color. Se conservan los nombres, valores, cálculo y reporte.
- `tests/VerificarPerfilEjercicio.cs`, `tests/VerificarVistaCaptura.cs`, `tests/VerificarVistaComparacion.cs` y `tests/run_perfil_ejercicio.ps1`: recorrido en tres tamaños efectivos, contraste y foco con eventos de teclado en el banco existente. `docs/app_flow.md` y `docs/verification.md` describen el uso y la verificación.

El primer banco (`H009-15325b5b/perfiles.log`) terminó con código 1: en Inicio, al aparecer la condición de carga, el nuevo botón invadía el borde de **Comparar archivos** en 640 × 480. El botón bajó dentro del área de Inicio; se mantiene el ancho y la ubicación de las acciones principales. La primera ronda completa pasó el banco, pero el muestreo de PNG mostró dos problemas de contraste: `ColorTint` teñía también el contorno de **Cambiar archivos** (1,73:1 sobre la superficie exterior y 1,26:1 frente al relleno), y en **Detener** apenas se alcanzaban 4,42:1 en los píxeles más oscuros del glifo. El marco usa ahora imágenes uGUI con su propio `CanvasRenderer`, y la acción de grabación usa IBM Plex Sans en negrita. Se conservaron las dos capturas iniciales en `H044-evidencia/antes-*.png`.

## Reproducción

Con avatar restaurado, módulos de análisis y PyInstaller accesibles a `python.exe`:

```powershell
.\preparar_desarrollo.ps1 -DryRun
.\init.ps1 -RequireUnity
.\tests\run_perfil_ejercicio.ps1 -VerificarOverlayInicio -VerificarOverlayCaptura `
    -VerificarOverlayComparacion -PythonPath '<directorio(s) de módulos>'
```

El Player nativo se reproduce desde la raíz con `& "$env:LOCALAPPDATA\Temp\opencode\H044-evidencia\run-player.ps1"`. La sonda de H-042 se extendió para leer el HWND y DPI del Player, enviar los dos eventos F11 por Input System y conservar las capturas. El selector llama a la implementación Win32 real y opera los diálogos de dos botones con mensajes Win32. La identidad temporal de las preferencias es `MoCapHarness/SINCO_H044_<id>`.

## Evidencia de Windows y contraste

Las rutas de evidencia son relativas a `%LOCALAPPDATA%\Temp\opencode`. El Player final (`H044-evidencia/nativo-28b28fab/player.log`) registró `GetDpiForWindow=120` y conciencia por monitor (`awareness=2`); `GetDpiForSystem` y el DPI efectivo del monitor también dieron 120. El área cliente y `Screen` coincidieron a 640 × 480 en el contexto original y al leer desde Per-Monitor V2. `dpi-hkcu.txt` registra `AppliedDPI=120` (125 %) antes y después. F11 pasó de ventana a pantalla completa (1920 × 1080) y regresó a ventana (1280 × 720, tamaño previsto por el controlador) con el mismo control seleccionado. Cada diálogo nativo canceló con su precarga, eligió un archivo homónimo y canceló de nuevo, conservando la selección y el foco. Se conservan los cuatro PNG del Player, el log de compilación y `paridad-fuentes.txt`, con las huellas SHA-256 de los seis scripts de producción idénticas a las del árbol de trabajo.

Para los colores de la paleta se usa luminancia relativa sRGB. Sobre pizarra, blanco **11,74:1**, gris azulado **6,42:1**, coral **5,57:1** y cian de foco **7,69:1**. El banco verificó además el texto del campo con foco (**4,58:1**) y la ruta seleccionada (**5,72:1**). En los PNG finales se midieron **15,87:1** para el título grande de Comparación, **10,39:1** para **Iniciar comparación**, **5,49:1** para el aviso de demo y **7,43:1** para **Detener** con el ajuste tipográfico. El foco de **Modo de pantalla** dio **7,58:1** respecto de la superficie exterior y **7,95:1** respecto del relleno. `H044-evidencia/contraste-pixeles.txt` registra los RGB de las superficies y del interior de los glifos.

## Banco del Editor

`H009-190e6d27` importó una copia limpia, pasó las fases sin escena, el recorrido base de perfiles y su reinicio. En los tres tamaños efectivos, `overlay-*.log` confirma Tab y Mayús+Tab desde el selector de perfil, con la carga visible, pasando por ambas acciones, modo de pantalla y Salir. Pasaron también las flechas del selector, la cancelación y la navegación a Captura y Comparación de H-021. `inicio-foco-*.png` conserva la separación entre las acciones y el nuevo botón.

En Comparación, `resultado-640x480.png` ya muestra el foco de **Cambiar archivos** con **10,39:1** frente a la superficie exterior y **4,74:1** frente al relleno seleccionado. El visor se desplaza dejando fijos el resumen y **Modo de pantalla (F11)**. En `cancelado-640x480.png`, el estado de cancelación se lee en dos renglones junto al control de pantalla; las filas conservan los archivos.

El banco de Captura usa telemetría sintética. En la primera pasada completa, `captura-*.log` registró los recorridos de Preparación, Captura, montaje, detalle y traspaso del CSV de H-022/H-023/H-025/H-038/H-041/H-042 a 640 × 480, 1536 × 864 y 3840 × 1080. Los PNG de `H022-PNG` permiten cotejar el avatar, el receptor, la señal, el tramo guardado y sus acciones. La hoja de detalle deja a la vista el avatar y la acción de grabación. El ensayo mueve el foco entre **Cerrar** y **Detener** con Tab y Mayús+Tab y comprueba el retorno al origen con Escape y con **Cerrar**.

En la repetición de Captura a 1536 × 864, una lectura térmica válida en vuelo coincidió con la comprobación de que las tramas mal formadas no renuevan la señal. El banco ahora espera una marca posterior en la misma cola serie antes de fijar el instante de comparación. La producción conserva el mismo transporte y parser.

| Recorrido final | 640 × 480 | 1536 × 864 | 3840 × 1080 |
|---|---|---|---|
| Inicio | Código 0, H-021 y 1 recorrido Tab/Mayús+Tab | Igual | Igual |
| Preparación, Captura y detalle | Código 0, 3 recorridos y regresiones de puerto, montaje, captura y CSV | Igual | Igual |
| Archivos y Resultados | Código 0, 2 recorridos, H-024, H-042 y H-043 | Igual | Igual |

`H044-evidencia/marcadores-finales.txt` reúne los marcadores y las líneas de los nueve logs. `dimensiones-y-sha256-png.txt` acredita el tamaño efectivo y la huella de los 18 PNG de las seis vistas; `vistas-*.png` reúne esas capturas por tamaño. `sesiones/` conserva un CSV sintético publicado por Captura en cada tamaño y su huella. `paridad-final.txt` coteja las fuentes del Editor y del Player con el árbol de trabajo; el único gancho del comparador del Editor es el retorno emulado del selector. El selector real se verificó por separado en el Player.

`init.ps1 -RequireUnity` pasó las tres suites del arnés y el preflight final. Se retiraron las copias, cachés, binarios y preferencias de ensayo (`H044-evidencia/limpieza.log`); se conservaron los logs, PNG y CSV de evidencia. No se usó hardware físico.
