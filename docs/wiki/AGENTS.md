# Cómo mantener la wiki de SINCO

La wiki es una síntesis navegable. El código y los assets definen el comportamiento de una revisión; `docs/` fuera de la wiki contiene los contratos y procedimientos; `progress/` documenta decisiones y ensayos; `feature_list.json` define el estado de cada tarea. Los releases publicados se comprueban en GitHub. Usa esas fuentes en su sitio y en modo lectura cuando trabajes en la wiki. Las grabaciones, los logs locales y el avatar autorizado permanecen donde ya están.

## Ingestar

1. Lee [el índice](index.md), las páginas afectadas y la fuente completa. Identifica la revisión o versión que describe y el alcance de la prueba: sintética, simulada, física, con participantes o en una instalación limpia.
2. Actualiza la página temática que ya responde a la pregunta. Crea otra solo si aporta una síntesis reutilizable. Usa enlaces Markdown relativos a páginas e informes del repositorio. Cita la fuente junto a cada conclusión que dependa de ella. Si la evidencia primaria está fuera del repositorio, enlaza el informe rastreado que indica su ubicación y di si solo consultaste ese informe.
3. Si dos fuentes difieren, identifica sus revisiones y condiciones antes de decidir si se contradicen. Indica qué comportamiento cambió y qué sigue pendiente; si las fuentes no permiten resolverlo, deja la discrepancia explícita. No copies CSV, MAC de participantes, capturas privadas ni rutas personales.
4. Actualiza el índice cuando cambie la navegación y añade una entrada al [log](log.md) con el formato `## [AAAA-MM-DD] ingesta | Tema`, las fuentes incorporadas y las páginas afectadas. Si tu trabajo cambia código o pruebas, sigue además el [arnés](../harness.md).

## Consultar

Abre el índice y sigue las páginas relevantes. Verifica en la fuente correspondiente antes de responder sobre una versión concreta, una cifra o un pendiente. Distingue lo observado, lo inferido y lo que falta medir. Si la consulta produce una síntesis que valga la pena conservar, intégrala en una página y registra `consulta | Tema`; las respuestas rutinarias no se archivan.

## Revisar

Comprueba enlaces relativos, páginas sin entrada en el índice, cifras sin fuente, referencias obsoletas y conclusiones que excedan la evidencia. Coteja el estado de tareas con el backlog y el de instaladores con los releases cuando la página haga afirmaciones sobre su vigencia. Registra `revisión | Tema` si la revisión cambió una conclusión o dejó una discrepancia abierta. El log es cronológico y se amplía al final.
