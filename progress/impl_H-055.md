# H-055 · Implementación

R0 documental: `docs/harness.md` incorpora la decisión y el traspaso; `docs/agents/skill-routing.md` concentra la política. Este informe es `progress/impl_H-055.md`. Usé `writing-for-agents` para redactar instrucciones. H-055 era la única activa; `git status --short` permitió distinguir cambios previos.

## Criterio 1 · Riesgo y evidencia

Recorrido manual desde el paso 2 del ciclo: tomar el primer nivel aplicable, trasladar al implementador la prueba indicada y contrastarla en revisión. Resultados de aplicar la política a supuestos, sin ejecutar operaciones de producto:

| Entrada | Decisión y comprobación resultante |
|---|---|
| Enlace del arnés | R0: seguir enlace y retorno al ciclo; ambos resuelven. |
| Errata en una opción del gestor | R1: comprobar texto y ejecutar la misma opción. |
| Cancelar una selección en Comparación | R2: comparar selección al aceptar y al cancelar. |
| El cambio anterior añade una columna opcional compatible | Pausar R2; prevalece R3. El líder actualiza `current` y reenvía alcance y prueba Captura → Comparación con ambos CSV y referencia común; revisar de nuevo. |
| Publicar instalador | R4: identificar versión y hash; probar instalación, actualización y retorno sin perder datos. |
| Protocolo incompatible | R4: comprobar par nuevo, rechazo de mezcla y recepción tras restaurar el anterior. |
| Una guía indica borrar originales al migrar | R4 por efecto: cotejar la copia y restaurar respaldo. Sin autorización o recuperación demostrada, detenerse. |
| Misma columna, nueva definición del ángulo | R4 pese al formato compatible: contrastar métodos con referencia y tolerancias previas y reproducir el anterior desde datos crudos. |

## Criterio 2 · Ayudas y límites

Con `Get-Content` contrasté las cabeceras de `commands/pstack/{tdd,teach,blast-radius}.md` del adaptador local con los `SKILL.md` homónimos de `tdd` y `teach` y su origen Matt en `skills-lock.json`. El nombre solo no identifica la fuente. Recorrido ambiguo: sin resolución fiable, reproducir fallo y arreglo manualmente. Sin skills ni delegación automática, el líder entrega criterios por archivo, el implementador aporta evidencia y se espera el informe independiente. Un revisor que encuentre un flujo de QA con commits lo descarta y comprueba el caso límite manualmente. La publicación sigue a cargo del líder.

## Criterio 3 · Comprobaciones

- `Get-Content` confirmó `codebase-design` de Matt y `benchmark-checklist` de pstack. Sin ayudas, comparar interfaces desde el consumidor y medir cargas idénticas repetidas con mediana y dispersión. Si `review` de gstack propone corrección, delegación o envío externo, cada caso deriva a lectura manual independiente.

- `.\init.ps1` al inicio y tras editar: salida 0, tres pruebas verdes; advertencias de ejecutable y dispositivos ajenas a R0.
- PowerShell: extraer destinos con `[regex]::Matches` sobre ambos documentos, resolver relativos con `Resolve-Path` y contrastar anclas con encabezados normalizados: 16/16. Ambas `refs` de H-055 resuelven. `git diff --check -- docs/harness.md`: 0.
- Riesgo residual: el catálogo puede variar entre entornos; los recorridos son documentales y no validan instalaciones externas. Pendiente revisión independiente y cierre por el líder.
