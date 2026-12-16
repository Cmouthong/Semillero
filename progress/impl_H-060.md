# H-060 — Implementación R1

**Feature:** H-060 «Evaluar la arquitectura y priorizar las próximas funcionalidades deportivas». **Riesgo:** R1 (solo documentación y backlog). **Ayuda usada:** guía `codebase-design` para el vocabulario de módulos, interfaz, implementación, seam y adaptador. **Estado:** H-060 permanece `in_progress`; la revisión independiente y el cierre corresponden al líder.

## Archivos escritos

- [docs/evaluacion-arquitectura.md](../docs/evaluacion-arquitectura.md) (nuevo): resumen ejecutivo, alcance y límites, mapa de módulos, fortalezas, deuda técnica priorizada, funcionalidades H-061–H-067, secuencia recomendada e indicadores.
- [docs/wiki/salud-arquitectonica.md](../docs/wiki/salud-arquitectonica.md) (nuevo): síntesis navegable con veredicto, tres deudas principales, tabla H-061–H-067 y dependencias pendientes de H-047/H-050.
- [docs/wiki/index.md](../docs/wiki/index.md): fila de entrada a la nueva página.
- [docs/wiki/log.md](../docs/wiki/log.md): ingesta `## [2026-12-16] ingesta | Evaluación arquitectónica y prioridades deportivas` al final, con fuentes y páginas afectadas.
- [docs/architecture.md](../docs/architecture.md): bullet de la evaluación en **Referencias de trabajo**.
- `progress/impl_H-060.md`: este informe.

No se modificaron `feature_list.json`, `progress/current.md` ni `progress/history.md`; el líder ya los actualizó. Tampoco se tocaron `Tesis Unity`, `.agents/skills`, `skills-lock.json` ni `BorradorSesion`. No se ejecutaron comandos de Git ni se hizo commit o push.

## Decisiones

- La evaluación se apoya en la revisión base `a21712d`, con CI de `main` verde (run 49910873717, jobs `harness` y `analizador`), y cita las fuentes con enlaces relativos rastreados.
- Se usó el vocabulario de `codebase-design` (módulo, interfaz, implementación, seam, adaptador) y se evitó «componente» o «servicio» como nivel de diseño.
- Se distinguen **observado** (código, assets, CI y documentos) de **inferido** (consecuencia sobre coste de cambio), y las líneas se tratan como proxy, no como auditoría de bugs.
- La deuda se ordena por impacto en el cambio; las funcionalidades deportivas se ordenan con H-061 como habilitador previo, H-062 como primera funcionalidad deportiva y H-067 como segundo habilitador de UI/preferencias. No se añadieron carga en kg ni ciclismo.
- H-065 se condiciona explícitamente a H-047 (3–5 participantes nuevos) y a la ejecución física de H-050 (aplazada) para no prometer precisión.
- La wiki sintetiza y enlaza a la evaluación sin duplicar el informe; el log se amplió al final en orden cronológico.

## Evidencia por criterio de H-060

1. **«La evaluación describe módulos, interfaces, datos y acoplamientos con evidencia rastreada, distingue observado de inferido y declara límites: sin ejecución de Unity, hardware ni usuarios.»**
   - [Mapa de módulos](../docs/evaluacion-arquitectura.md#mapa-de-módulos): módulos de interfaz pequeña (`ContinuidadToma`, `DecodificadorTelemetria`, `PoliticaIntervaloMuestra`, `PerfilEjercicio`, `ResultadoComparacion`, `TrabajoComparacion`) y de interfaz grande/difusa (`Conexion`, `GrabadorDatosCSV`, `ComparadorSesionesMoCap`, `ControladorHuesosMoCap`, vistas y gestores), con tamaños y enlaces a fuentes.
   - [Alcance, método y límites](../docs/evaluacion-arquitectura.md#alcance-método-y-límites) y [Resumen ejecutivo](../docs/evaluacion-arquitectura.md#resumen-ejecutivo): base `a21712d`, CI verde, sin Unity, hardware, usuarios ni perfilado; observado vs. inferido.
   - [Deuda técnica priorizada](../docs/evaluacion-arquitectura.md#deuda-técnica-priorizada): diez puntos con evidencia, consecuencia, recomendación, esfuerzo/riesgo y tipo; incluye UI híbrida descrita como deuda de mantenimiento y no como bug funcional.
2. **«La deuda técnica se prioriza por impacto en el cambio y se vincula a recomendaciones concretas; las funcionalidades deportivas se ordenan con dependencias, riesgo y criterios observables sin añadir carga externa ni ciclismo.»**
   - [Deuda técnica priorizada](../docs/evaluacion-arquitectura.md#deuda-técnica-priorizada): contrato C#/Python, lógica pura sin CI, UI híbrida/helpers, monolitos, estado estático y acoplamiento a escena, `PlayerPrefs`, pruebas Unity fuera de CI, `.exe` fuera de CI, rendimiento sin línea base automatizada, puente MCP protegido y deriva docs/código.
   - [Funcionalidades deportivas priorizadas](../docs/evaluacion-arquitectura.md#funcionalidades-deportivas-priorizadas): tabla H-061 a H-067 con orden, prioridad, valor, dependencia, riesgo y criterios observables; razones de H-062 como primera funcionalidad, H-061 como habilitador, reutilización de fases en H-063, estabilidad de métricas en H-064, dependencia de H-047/H-050 en H-065, bajo riesgo científico de H-066 y reducción de coste de UI de H-067; sección **Qué no hacer todavía** sin carga en kg ni ciclismo.
   - [Secuencia recomendada](../docs/evaluacion-arquitectura.md#secuencia-recomendada) e [Indicadores para la próxima retrospectiva](../docs/evaluacion-arquitectura.md#indicadores-para-la-próxima-retrospectiva).
3. **«La wiki enlaza la síntesis reutilizable, el backlog registra H-060 y las siguientes funcionalidades como pendientes, y pasan init.ps1 y los controles aplicables.»**
   - [Salud arquitectónica y prioridades deportivas](../docs/wiki/salud-arquitectonica.md) enlaza a `../evaluacion-arquitectura.md`, `../../feature_list.json`, `../plan-calidad-arquitectura.md` y `../architecture.md`; [index.md](../docs/wiki/index.md) la incluye y [log.md](../docs/wiki/log.md) registra la ingesta.
   - El backlog (no modificado en esta entrega) registra H-060 `in_progress` y H-061 a H-067 `pending`; `init.ps1` confirmó 67 features y `in_progress=1`.
   - Comprobaciones de esta entrega: `python -B tests/verificar_wiki.py` y `python -B tests/verificar_referencias.py` verdes; `.\init.ps1` verde.

## Comandos y resultados

- `powershell -NoProfile -ExecutionPolicy Bypass -File .\init.ps1`: salida 0; `[OK] Entorno listo`; 67 features, `in_progress=1`; cinco suites de `tests/run_all.ps1` aprobadas; advertencias esperadas por `Tesis.exe` histórico, `arduino-cli` y COM3/COM6 ausentes, sin impacto documental.
- `python -B tests/verificar_wiki.py`: 2/2 pruebas OK en la verificación final (incluye navegación del árbol real y wiki temporal con casos negativos). La primera ejecución falló solo porque `progress/impl_H-060.md` aún no existía; se creó y se repitió.
- `python -B tests/verificar_referencias.py`: 3/3 pruebas OK; 5 perfiles de `PerfilesEjercicio` verificados, además de las variantes de fixture.
- No se ejecutó Unity, hardware ni pruebas con usuarios. No se reejecutó la suite CSV/DTW ni el banco Unity porque el cambio es documental y no modifica código, assets ni pruebas.

## Riesgos y pruebas pendientes

- Las cifras de líneas y recuentos son estáticas y de la revisión `a21712d`; no miden calidad ni defectos en ejecución. Las consecuencias sobre coste de cambio son inferidas y deben contrastarse al implementar H-061 y H-067.
- Quedan pendientes la revisión independiente de H-060 y el cierre por el líder; H-060 no se marca como `done`.
- Siguen fuera de esta evaluación el ensayo físico de H-050, la ronda con usuarios de H-047 y la comprobación del `.exe` del analizador empaquetado, ya señalados como límites y trabajo futuro en la propia evaluación.
