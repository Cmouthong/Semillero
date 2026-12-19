# H-069 · Banco del rumbo en montaje estático (R2)

## Entrega

- `tests/H069CapturaEditor.cs`: simula un nodo rígido durante reposo en T, elevación lateral y retorno. Llama al decodificador y a `LateUpdate` de la escena real de Captura, con `Conexion` desactivada y sin abrir el puerto. Solicita la calibración **C** y exige la referencia de montaje persistida. La sensibilidad 100 aplica el objetivo directamente sobre el `Transform`.
- `tests/unity_h005.ps1`: `-CaracterizarRumbo` ejecuta H-069 y los dos procesos de H-005 en la misma copia. Usa una identidad aleatoria de preferencias y conserva logs y CSV al retirar el proyecto y sus preferencias. En ese modo excluye escenas y ajustes de proyecto no rastreados y toma de `HEAD` los dos assets de renderizado con cambios locales. Usa el avatar original restaurado y las fuentes de trabajo.
- `docs/verification.md`: comando, alcance y lectura de CSV y logs.

## Oráculos y etapa observada

La elevación ideal es una rotación de 36° sobre `+Z` para el brazo derecho y `−Z` para el izquierdo en el marco del avatar. Se aplica al neutro del modelo y al vector hombro–codo de T. El umbral ideal es un error geodésico máximo menor de 1°. La caracterización estática tiene su propia predicción geométrica: con rumbo inicial `h`, el eje de la elevación aparece girado `−h` respecto a la vertical. El banco evalúa esa firma y la altura con tolerancias de 1,5° y 0,027 longitudes de brazo. Ambas expectativas se construyen desde el movimiento de entrada, sin consultar el filtro.

El CSV registra la orientación fija publicada por `Conexion`. La candidata pre se reconstruye con la relativa que `ControladorHuesosMoCap` guarda justo antes de restringir y el neutro de montaje persistido: en mundo es `(raíz · relativa · inv(raíz)) · (raíz · neutro)`. El CSV registra `relativa · neutro` en marco avatar, el post leído de `rotacionesObjetivoEstables`, y la pose leída del `Transform`. Mide además la dirección visible con las posiciones reales de hombro y codo. Comprueba la identidad de la restricción de `UpperArm` y la coincidencia con la pose aplicada.

## Verificación

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1 -RequireUnity
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\unity_h005.ps1 -Directorio C:\MoCap\H69c -CaracterizarRumbo
```

El preflight de Unity y las seis suites de `init.ps1 -RequireUnity` pasaron al iniciar y al cerrar. Las advertencias corresponden al hardware y al ejecutable histórico. El banco final, en Unity 6000.5.8f1, salió con código 0:

| Criterio | Evidencia en `C:\MoCap\H69c` |
| --- | --- |
| Recorrido real, candidata y pose | `Caracterizar.log:12727`, `[H069] PASS caracterizar`; `H069-traza.csv` conserva entradas, salida de Madgwick y las tres etapas del brazo. |
| Firma del rumbo | Ocho casos por rumbo, con ambos lados representados; resultados en la tabla siguiente. |
| Diferenciar el ideal y conservar regresión | `Guardar.log:1382`, `[H005] PASS guardar`; `Recuperar.log:1213`, `[H005] PASS recuperar`, en procesos separados. Máximo de 0,557° en los giros de montaje H-005. Se verificó que quedaran el CSV y los tres logs, y se retiraran `P`, las claves y los directorios de preferencias de prueba. |

El primer intento (`H69a/Caracterizar.log`) detectó que los campos de la orientación fija y el indicador de trama cruda son `internal`. El fixture los lee por reflexión desde el ensamblado Editor. El runner espera al Editor por PID: esperar al árbol completo aplazaba la limpieza al quedar activo el compilador compartido de Roslyn. También se provocó un fallo de arranque con una ruta de Editor inexistente (`H69e`); el comando falló y retiró `P`. Se conservaron las evidencias disponibles de los intentos anteriores.

### Firma reproducida

En `H69c/H069-traza.csv` se verificaron 3104 filas de 56 columnas, incluidas 768 tramas quietas previas a **C** y 32 picos. Los intervalos reúnen ambos brazos, las inclinaciones de montaje 0° y 30° y las raíces a 0° y 37°. El incremento de altura ideal en el pico fue +0,600 longitudes de brazo. La traza `H69b/H069-traza.csv` reprodujo la misma firma.

| Rumbo inicial | Giro pre en elevación | Giro pre en el eje de cruce | Cambio de altura visible | Error de pose frente al ideal |
| --- | ---: | ---: | ---: | ---: |
| 0° | +36,56 a +36,62° | ≈0° | +0,608 a +0,609 | 0,55–0,62° |
| 45° | +25,88 a +25,90° | +25,88 a +25,90° | +0,427 a +0,442 | 27,39–27,40° |
| 90° | ≈0° | +36,59 a +36,62° | +0,004 a +0,024 | 50,89–50,92° |
| 180° | −36,62 a −36,56° | ≈0° | −0,581 a −0,580 | 72,56–72,62° |

El máximo en los ocho controles alineados fue 0,618° y los 24 rumbos desviados quedaron fuera del criterio ideal. Los 32 retornos quedaron a menos de 0,389° de T. En la traza final, pre/post y post/pose difirieron menos de 0,001° en todas las filas con montaje aplicado.

## Límites

`diagnosing-bugs`: construcción del caso reproducible y observación de las etapas entre decodificación y pose. El encargo termina en la caracterización; la estimación/corrección de rumbo corresponde a H-071. Este banco de Editor usa tramas ideales y no prueba puerto, hardware, teclado ni suavizado de Play Mode. La reconstrucción pre depende de la ubicación de la relativa en el controlador; si esa ruta cambia, hay que cotejarla con el nuevo punto inmediatamente anterior a la restricción.
