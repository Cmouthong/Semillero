# Salud arquitectónica y prioridades deportivas

**Veredicto:** la base de SINCO es sólida (contratos explícitos, perfiles por datos, captura tolerante a fallos, CI del arnés y documentación con evidencia). La deuda principal **no es un bug**: es el **coste de cambiar**. Antes de acumular métricas deportivas conviene resolver dos habilitadores: **H-061** (contrato de sesión y pruebas de lógica pura C# en CI) y **H-067** (composición de UI y acceso a preferencias). La evaluación completa, con método, límites y criterios observables, está en la [evaluación arquitectónica](../evaluacion-arquitectura.md).

**Revisión y límites:** base `a21712d` con CI de `main` verde (run 49910873717). Fue una evaluación de lectura de código, documentos y CI; no se ejecutaron Unity, hardware ni usuarios. Las líneas son un proxy de tamaño y acoplamiento, no una auditoría de bugs.

## Tres deudas principales

1. **Contrato de sesión y análisis duplicado.** Las cabeceras y columnas viven a la vez en [GrabadorDatosCSV.cs](../../Tesis%20Unity/Assets/Scripts/GrabadorDatosCSV.cs) y en [calcular_dtw.py](../../Tesis%20Unity/codigos%20python/calcular_dtw.py); extender una métrica obliga a tocar escritor, lector, informe, UI, docs y pruebas. Es el habilitador principal de las métricas nuevas. [Detalle](../evaluacion-arquitectura.md#1-contrato-de-sesión-y-análisis-implícito-y-duplicado).
2. **Lógica C# pura sin compilación ni pruebas en CI.** La CI solo compila `ContinuidadToma.cs` con [ContinuidadToma.csproj](../../tests/ContinuidadToma.csproj); el resto del C# runtime (captura, serial, ángulos, UI) no se compila en CI y el preflight de Unity es estático. [Detalle](../evaluacion-arquitectura.md#2-lógica-c-pura-sin-compilación-ni-pruebas-en-ci).
3. **UI híbrida escena + código y monolitos.** Las escenas contienen UI serializada que convive con construcción dinámica y helpers duplicados; archivos de UI/escena suman 3.053 de las 10.676 líneas runtime y los mayores monolitos superan 750 líneas con responsabilidades mezcladas. Es deuda de mantenimiento, no un bug funcional afirmado. [Detalle](../evaluacion-arquitectura.md#3-ui-híbrida-escena--código-y-helpers-duplicados) · [Monolitos](../evaluacion-arquitectura.md#4-monolitos-y-responsabilidades-mezcladas).

La lista completa de las diez deudas, con evidencia, consecuencia, recomendación y esfuerzo/riesgo, está en la [deuda técnica priorizada](../evaluacion-arquitectura.md#deuda-técnica-priorizada).

## Prioridades deportivas (H-061 a H-067)

Estados y criterios completos en el [backlog](../../feature_list.json). El orden es la recomendación de la [evaluación](../evaluacion-arquitectura.md#funcionalidades-deportivas-priorizadas).

| Orden | H | Prioridad | Una línea |
|---:|---|---|---|
| 0 | H-061 | P1 | Habilitador: contrato de sesión/análisis versionado y lógica pura C# compilada y probada en CI. |
| 1 | H-062 | P1 | Primera funcionalidad deportiva: repeticiones, fases y tempo en los cinco ejercicios de fuerza, con articulación principal declarada por datos. |
| 2 | H-063 | P1 | ROM (mínimo, máximo, amplitud) y simetría bilateral por repetición; reutiliza las fases de H-062 y no cambia DTW. |
| 3 | H-067 | P2 | Habilitador de UI: disposición estable en escena/prefab o compositor único, estilos reutilizados y preferencias centralizadas en un adaptador. |
| 4 | H-064 | P2 | Historial local de sesiones y progreso; necesita métricas estables de H-062/H-063 y persistencia de H-067. |
| 5 | H-066 | P3 | Informe de sesión autocontenido y sin red; bajo riesgo científico porque exporta métricas ya calculadas con límites y procedencia. |
| 6 | H-065 | P2 | Objetivos angulares por perfil en la superposición de Captura como guía configurable; condicionada a H-047 y H-050. |

**Dependencia científica de H-065:** la validación con usuarios nuevos ([H-047](../../feature_list.json), 3–5 participantes) sigue pendiente y la ejecución física del [protocolo de precisión angular](../protocolo-precision-angular.md) (H-050) sigue aplazada. Hasta entonces, la superposición con rangos por perfil solo puede presentarse como guía configurable, no como evaluación técnica, de seguridad ni de precisión. Tampoco deben añadirse carga en kg, ciclismo, detección automática de ejercicio, feedback en vivo ni infraestructura de microservicios o base de datos.

## Enlaces de trabajo

- [Evaluación arquitectónica completa](../evaluacion-arquitectura.md)
- [Plan incremental de calidad y arquitectura](../plan-calidad-arquitectura.md) · [Plan de usabilidad y front end](../plan-usabilidad-frontend.md)
- [Arquitectura de SINCO](../architecture.md) · [Backlog](../../feature_list.json)
- [CI](../../.github/workflows/ci.yml) · [Informe de implementación de H-060](../../progress/impl_H-060.md)
