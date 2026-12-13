# H-041 — Estado del segmento y detalles del sensor

Base: `60ba003`. Editor: Unity 6000.5.8f1; Python 3.13.5 con FastDTW 0.3.4 de la caché local.

## Presentación y teclado

- Cada tarjeta de Captura antepone el nombre del segmento y su estado textual. «Fuera de línea» indica que aún no hay una lectura; «Sin señal», que se recibió una lectura que ya venció; «En línea», que la lectura sigue vigente. Una entrada precargada con valor nulo no cuenta como lectura.
- **Detalles del sensor** abre una hoja de 176 unidades útiles en la columna de sesión. Mantiene visibles el montaje, el avatar y la grabación: un detalle en línea tendría que compartir un visor de solo 86 unidades de alto con el resto de la lista. La hoja muestra MAC, los cuatro componentes del cuaternión y temperatura; la variación térmica de al menos 4 °C sigue indicada en texto y coral.
- Al recorrer la lista con el teclado se revela la tarjeta completa. Al abrir el detalle se enfoca **Cerrar** y salen del recorrido los controles que la hoja cubre. Escape y **Cerrar** pliegan la hoja y devuelven el foco al botón de origen. Regenerar las tarjetas o salir a Ejes también pliega la hoja.
- Los datos técnicos se formatean solo para el detalle abierto o para la presentación legada. Captura conserva la misma consulta de frescura; el transporte, la fusión, la orientación y el grabador no se modificaron.

## Verificación

El banco descrito en [docs/verification.md](../docs/verification.md#unity) añade la prueba sin escena de textos y formatos y el recorrido de tarjeta, detalle y foco durante la grabación en tres tamaños. La toma simulada mantiene el mismo recorrido de corte por desconexión, reintento y entrega del CSV a Comparación. Se comprueba que el CSV conserva muestras antes, durante y después del detalle.

En la primera ejecución que llegó a Captura (`H009-89011dc1`), a 640 × 480, pasaron los estados, el detalle y el regreso de foco; el CSV registró 33 filas alrededor de la interacción y una brecha máxima de 21 ms. El recorrido heredado de reintento aún suponía que «Detener» seguía enfocado. El banco ahora vuelve a «Detener» con navegación direccional después de verificar por separado el retorno del foco a la tarjeta.

La corrida completa (`%LOCALAPPDATA%\Temp\opencode\H009-19760459`) importó desde cero, pasó las pruebas de perfiles y reinicio y completó los tres recorridos de Captura. Los tres logs confirman que el CSV del tramo se reintentó sin cambios y llegó a Comparación. Las brechas del Editor incluyen la actividad del banco de capturas: la prueba acredita continuidad en el recorrido, no equivalencia de latencia con el Player de H-039.

La repetición `captura-final-*.log`, con las capturas separadas por fotograma, terminó con código 0 y todos los marcadores de Captura, montaje, puerto y H-041:

| Tamaño efectivo | Filas del CSV alrededor del detalle | Brecha máxima |
|---|---:|---:|
| 640 × 480 | 56 | 20 ms |
| 1536 × 864 | 50 | 45 ms |
| 3840 × 1080 | 57 | 122 ms |

Se comprobó visualmente la hoja a 25 °C, la alerta de +5 °C y el regreso a la tarjeta enfocada en los nueve PNG nativos (`H022-PNG/detalle-sensor*`; resumen `H041-detalles.png`). Se conservaron logs, PNG y CSV, y se eliminaron la copia del proyecto con su caché y las preferencias de prueba. La prueba usa telemetría simulada y el ajuste gráfico local del workspace (antialiasing 0); la configuración gráfica no forma parte del cambio.
