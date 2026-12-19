# H-071 · Alineación de rumbo de un brazo superior

## Entrega

- `AlineacionRumboBrazo.cs` y su `.meta` añaden el cálculo puro. No cambian Captura, los mapas manuales, el filtro ni las preferencias.
- `H071RumboEditor.cs` verifica los umbrales, una matriz ideal y otra que usa el decodificador y el Madgwick de montaje.
- `unity_h005.ps1` añade `-VerificarAlineacionRumbo` sin cambiar la selección de H-069 ni las dos fases de H-005.
- [Verificación](../docs/verification.md#unity) documenta el contrato, los umbrales y el comando.

## Decisiones

La traza abarca reposo, bajadas y muestras intermedias. Así se detectan saltos, pérdidas o reinicios fuera de las ventanas que votan. La T inicial aporta la vertical y `Q0`; solo las tres bajadas aportan sus ejes firmados. Cada ajuste pondera los incrementos por arco, reajusta el eje con los incrementos dentro del cono y contrasta el eje final con toda la bajada. La corrección entrega la pose de avatar mediante una sola conjugación. La raíz se aplica fuera del módulo.

El riesgo es numérico y de marcos. El banco genera poses antes de simular el montaje y compara el resultado contra esas poses, incluidas dos direcciones óseas en mundo con raíz rotada. Compara por separado la rama ideal y la rama filtrada. No se cambian los umbrales físicos de otra calibración.

Foundational Thinking y Boundary Discipline guiaron el contrato de una sola traza fechada, validada antes de ajustar. Laziness Protocol limitó el cambio al cálculo puro y al banco existente. Test Behavior, Not Implementation y Prove It Works guiaron los gestos reservados y la ejecución con el Madgwick real. Explain the Number separó el error geodésico en avatar de la comparación de ejes en mundo y de la rama filtrada.

## Verificación

```powershell
.\tests\unity_h005.ps1 -Directorio <ruta-nueva-y-corta> -VerificarAlineacionRumbo -CaracterizarRumbo
.\init.ps1 -RequireUnity
```

Evidencia retenida en `$env:LOCALAPPDATA\Temp\opencode\H71-a98`. El runner terminó con código 0 en Unity 6000.5.8f1, revisión `5cb7df797b7d`.
`Init.log:41–44` confirma las seis suites y el preflight de cierre. Los avisos de hardware no afectan al banco sintético.

| Criterio | Evidencia |
|---|---|
| Ventanas, muestras y rechazos | `Verificar.log:372–1131`. Edad y hueco aceptan 149 y 150 ms y rechazan 151 ms. Quietud, inclinación, movimiento, ambigüedad y consenso aceptan sus cotas y rechazan el caso inmediato fuera. También se probaron un salto fuera de las bajadas, fechas inválidas, un cambio de época y referencias `B_T` inválidas. |
| Sentido, plano y orden de corrección | `H071-reservados.csv` conserva 2409 filas de 32 casos ideales y uno extra con montaje invertido y vertical del filtro inclinada. El error geodésico máximo en avatar fue 0,000025°. El máximo al comparar los dos ejes en mundo fue 0,028°, limitado por la resolución de `Vector3.Angle` cerca de cero. Se comprobó la equivalencia de `q` y `−q`, otro rumbo libre, elevaciones laterales y frontales y un giro compuesto. |
| Tramas crudas y Madgwick | `H071-reservados.csv` conserva 9344 filas de 32 casos filtrados. El máximo fue 1,0778° en avatar y 1,0777° en mundo frente a la cota sintética de 2,5°. El conjunto ideal mantiene la cota geodésica estricta de 1°. |
| Regresiones | `[H071] PASS verificar` (`Verificar.log:2130`), `[H069] PASS caracterizar` (`Caracterizar.log:12734`), `[H005] PASS guardar` (`Guardar.log:1381`) y `[H005] PASS recuperar` (`Recuperar.log:1218`). No quedan el proyecto `P` ni las preferencias del producto aislado. |

El líder repitió el comando tras los cambios de legibilidad del fixture. En `H71-final-d1c13a` pasaron de nuevo H-071, H-069 y ambas fases H-005. Los máximos geodésicos del CSV en avatar fueron 0,000025° ideal y 1,07893° con Madgwick. La copia `P` se retiró.

## Límites

El tiempo y las etiquetas de fase vienen del llamador. El módulo no distingue un gesto sistemáticamente mal etiquetado de un cambio de rumbo; los gestos reservados cubren esa limitación. El banco no valida precisión física, deriva en sesiones largas ni el flujo de Captura. Esos pasos quedan fuera de H-071.
