# H-011 — Convención de codo en la referencia de banca plana

Se convirtió cada muestra de `Codo_Izq(deg)` y `Codo_Der(deg)` del CSV sintético de banca plana a `180° − ángulo anterior`. Ambos codos cambian de `15°` en la pose más extendida a `92°` en la de mayor flexión, como espera el cálculo de Captura. Los tiempos, los hombros, las cabeceras y el enlace al asset se conservaron.

En la reproducción de la revisión, el mismo gesto en la convención de Captura dio `50 %` global con la referencia anterior (`0 %` en ambos codos) y `100 %` con la corregida (`100 %` también en ambos codos). Se comprobó que el complemento era el único cambio entre los datos anteriores y actuales. Se añadió al banco del analizador una comprobación de que ambos codos están en su ángulo mínimo al principio y al final de la repetición sintética.

El preflight de inicio y de cierre (`init.ps1 -RequireUnity`) y la suite completa del analizador fuente pasaron. El banco en Unity dio `PASS perfiles` y `PASS reinicio` en la copia limpia `%LOCALAPPDATA%\Temp\opencode\H009-cda801ef`.
