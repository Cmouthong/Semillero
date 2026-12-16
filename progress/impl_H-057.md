# H-057 · Implementación

R2: cambia la decisión de publicación. Usé `writing-for-agents` para separar las instrucciones de contribución del ciclo interno. H-057 era la única `in_progress` al inicio y al cierre.

## Evidencia por criterio

1. **Entrada y especificación.** En `.github/ISSUE_TEMPLATE/{error,propuesta}.md` comprobé con `python -B -` y `yaml.safe_load` (PyYAML 6.0.2) el front matter, `name`, `about`, `needs-triage` y cuerpos sin H obligatoria. Contrasté por script las cinco parejas rol/etiqueta con el inventario confirmado. En `docs/agents/{issue-tracker,triage-labels,domain}.md` seguí el caso de un fallo sin pasos: pedir información, reevaluar, acordar criterios, buscar H previa y enlazar `refs` e incidencia. La selección sigue en manos del líder.
2. **Entrega.** Recorrí en seco `docs/harness.md` y `.github/pull_request_template.md` contra `.github/workflows/ci.yml` (`push` y `pull_request`, jobs `harness` y `analizador`). Comprobé por script las cuatro secciones y sus comentarios.
   - Enlace roto interno R0, `WRITE`, `main` sin protección: revisión, cierre local, commit directo y verificación del push. Si falla el envío queda pendiente.
   - Cancelación de análisis R2: rama corta y PR. CI roja impide fusionar; ante defecto se retoma la H, se corrige y se repiten pruebas y revisión. Si falla tras integrar, se comunica el fallo, se detienen entregas y se corrige o revierte. El hash final se comunica fuera del commit.
   - Enlace roto externo sin escritura: fork y PR aunque sea R0. Sin triaje de PR; si el líder no puede añadir el cierre en origen, usa una rama de integración enlazada. La revisión independiente se acredita con informe.
3. **Uso desde el clon de trabajo.** Desde `README.md` y `CONTRIBUTING.md` seguí los recorridos sin invocar skills de gestión. `python -B -` con `pathlib`, `urllib.parse` y expresiones regulares resolvió 57 enlaces locales, incluidas 17 anclas, en los nueve archivos de entrega. `.\init.ps1` pasó al arrancar y al cerrar (4 pruebas; solo avisos de ejecutable histórico, Arduino y puertos).

## Pendiente

El líder incorpora la sección local de `CLAUDE.md` y debe incluir los tres documentos de configuración en la entrega. Falta comprobar el conjunto publicado desde un clon limpio, la aparición de las plantillas en GitHub y la CI real. No se crearon incidencias ni PR de prueba.
