# SINCO · criterios de comprobación

Aplica el [ciclo del arnés](docs/harness.md#ciclo-de-una-feature). El revisor comprueba la entrega antes del cierre; el líder comprueba el estado y la publicación después. Usa las secciones que correspondan al cambio y la [matriz de evidencia por área](docs/verification.md#ci-y-evidencia-por-área).

## Arnés

- [ ] Cada criterio del [backlog](feature_list.json) tiene comando u observación reproducible, resultado y límites. Se distinguen pruebas sintéticas, simuladas y físicas.
- [ ] `.\init.ps1` devuelve 0 y pasan las pruebas específicas. Si cambia una validación, se comprueba también el rechazo de un caso inválido.
- [ ] El diff y los archivos nuevos corresponden al alcance; enlaces y referencias entrantes resuelven. No hay secretos ni depuración residual. Se cumplió la [limpieza](AGENTS.md#limpieza-de-verificaciones).
- [ ] Para `done`, existen informes de implementación y revisión independiente aprobada del cambio final.
- [ ] Antes de fusionar la PR, pasan los dos [jobs del último cambio](docs/verification.md#ci-y-evidencia-por-área): `harness` (base y continuidad C#) y `analizador` (wiki, referencias de perfiles y suite CSV/DTW).
- [ ] Si corresponde [retrospectiva](docs/harness.md#retrospectiva), el líder dejó en el historial el corte y cómo verificar la mejora o por qué no procede.
- [ ] Al cerrar, backlog y sesión coinciden, hay como máximo una `in_progress`, constan los bloqueos y se añadió el resumen al historial. Se informa el resultado de publicación o su impedimento.

## Gestor de presets

- [ ] `tests/test_presets.ps1` valida 13 slots, ejercicios de seis y mapas de ejes con signo.
- [ ] `-DryRun` no escribe. En preferencias aisladas, aplicar escribe `MoCap_MapX/Y/Z_<Slot>` y capturar recupera los mapas y marca `calibrated`. Se respeta la protección con `Tesis` abierto salvo `-Force` explícito.

## Firmware y captura física

- [ ] El sketch afectado compila para [su placa y core](AGENTS.md#8-cómo-flashear-y-probar); el destino del emisor coincide con la MAC real del receptor.
- [ ] El receptor entrega `{MAC,timestamp,...}` a 1.000.000 baudios. Se documentan puerto identificado, nodos esperados y observados, muestras y descartes. Si falta un módulo, adjuntar el resultado de la auditoría.
- [ ] SINCO abre el COM solicitado del CP210x. Se comprueban tramas válidas, señal de cada MAC asignada y movimiento del segmento correspondiente.

## Unity y distribución

- [ ] `.\init.ps1 -RequireUnity` pasa. Se documentan importación, compilación, banco aislado y recorrido afectado en el Editor, incluidas transiciones y estado conservado.
- [ ] Para Comparación o CSV, la suite del analizador pasa y, si se actualiza el auxiliar, se prueba también el ejecutable.
- [ ] Para distribución, build desde copia limpia y [pruebas del Player y del instalador](docs/verification.md#distribuible-de-windows), incluido el recorrido Inicio → Captura → Inicio → Comparación.
