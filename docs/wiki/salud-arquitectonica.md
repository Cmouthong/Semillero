# Salud arquitectónica y prioridades deportivas

**Veredicto de la evaluación base:** SINCO tenía contratos explícitos, perfiles por datos, captura tolerante a fallos y CI. La deuda principal era el coste de cambiar. La [evaluación arquitectónica](../evaluacion-arquitectura.md) priorizó dos habilitadores: **H-061** para el contrato de sesión y la lógica pura C#, y **H-067** para la composición de UI y el acceso a preferencias.

**Revisión y límites:** base `a21712d` con CI de `main` verde (run 49910873717). Fue una evaluación de lectura de código, documentos y CI; no se ejecutaron Unity, hardware ni usuarios. Las líneas son un proxy de tamaño y acoplamiento, no una auditoría de bugs.

## Tres deudas principales

1. **Contrato de sesión y análisis duplicado (evaluación base).** Las cabeceras y columnas vivían a la vez en [GrabadorDatosCSV.cs](../../Tesis%20Unity/Assets/Scripts/GrabadorDatosCSV.cs) y en [calcular_dtw.py](../../Tesis%20Unity/codigos%20python/calcular_dtw.py); extender una métrica obligaba a tocar escritor, lector, informe, UI, docs y pruebas. H-061 documenta y versiona el [contrato de sesión y análisis, versión 1](../contrato-sesion.md) y añade una prueba de contrato C#–Python con CSV legados. [Detalle de la evaluación](../evaluacion-arquitectura.md#1-contrato-de-sesión-y-análisis-implícito-y-duplicado).
2. **Lógica C# pura sin compilación ni pruebas en CI (evaluación base).** La CI solo compilaba `ContinuidadToma.cs` con [ContinuidadToma.csproj](../../tests/ContinuidadToma.csproj). H-061 añade `ContratoSesion.cs`, `TomaCsv.cs`, `ReglasPerfilEjercicio.cs` y `VerificarLogicaPura.cs` al proyecto `dotnet` y al job `harness`; el resto del C# runtime (captura con Unity, serial, UI) sigue fuera de CI y el preflight de Unity es estático. [Detalle de la evaluación](../evaluacion-arquitectura.md#2-lógica-c-pura-sin-compilación-ni-pruebas-en-ci).
3. **UI híbrida escena + código y monolitos (evaluación base).** La UI serializada convivía con construcción dinámica y helpers duplicados. Los archivos de UI/escena sumaban 3.053 de las 10.676 líneas runtime y los mayores monolitos superaban 750 líneas. [Detalle](../evaluacion-arquitectura.md#3-ui-híbrida-escena--código-y-helpers-duplicados) · [Monolitos](../evaluacion-arquitectura.md#4-monolitos-y-responsabilidades-mezcladas).

La lista completa de las diez deudas, con evidencia, consecuencia, recomendación y esfuerzo/riesgo, está en la [deuda técnica priorizada](../evaluacion-arquitectura.md#deuda-técnica-priorizada).

## Prioridades deportivas (H-061 a H-067)

Estados y criterios completos en el [backlog](../../feature_list.json). El orden es la recomendación de la [evaluación](../evaluacion-arquitectura.md#funcionalidades-deportivas-priorizadas).

| Orden | H | Prioridad | Una línea |
|---:|---|---|---|
| 0 | H-061 | P1 | Habilitador: contrato de sesión/análisis versionado y lógica pura C# compilada y probada en CI. |
| 1 | H-062 | P1 | Primera funcionalidad deportiva: repeticiones, fases y tempo en los cinco ejercicios de fuerza, con articulación principal declarada por datos. |
| 2 | H-063 | P1 | ROM (mínimo, máximo, amplitud) y simetría bilateral por repetición; reutiliza las fases de H-062 y no cambia DTW. |
| 3 | H-067 | P2 | Habilitador de UI: disposición estable en escena/prefab o compositor único, estilos reutilizados y preferencias centralizadas en un adaptador. |
| 4 | H-064 | P2 | Historial local de sesiones y progreso por perfil con las métricas de H-062/H-063. |
| 5 | H-066 | P3 | Informe de sesión autocontenido y sin red; bajo riesgo científico porque exporta métricas ya calculadas con límites y procedencia. |
| 6 | H-065 | P2 | Guía angular configurable por perfil y fase en la superposición de Captura. |

**Límites de H-065.** La [guía angular](../architecture.md#guía-angular-por-perfil-h-065) consulta intervalos configurados para una fase elegida manualmente y distingue la cobertura de cada lectura. Los perfiles de producción no declaran objetivos. La validación con usuarios nuevos ([H-047](../../feature_list.json), 3–5 participantes) y la ejecución física del [protocolo de precisión angular](../protocolo-precision-angular.md) (H-050) siguen pendientes. Los intervalos no evalúan técnica, seguridad ni precisión.

**Por qué el historial pudo adelantarse a H-067.** La evaluación proponía centralizar las preferencias primero. H-064 guarda el índice y una ficha por sesión [junto a los registros](../architecture.md#historial-local-h-064), sin claves nuevas de preferencias. Si se pierde el índice, las fichas recuperan el perfil y el último análisis. El CSV por sí solo no contiene esos datos: elegir un perfil hoy no identifica el ejercicio de una toma antigua. La [prueba de recuperación](../../tests/VerificarHistorial.cs) usa archivos sintéticos.

**Qué cambia con H-067.** La [composición de las vistas](../architecture.md#composición-de-las-vistas-h-067) asigna el layout estable a la escena o al compositor compartido. Las vistas conservan sus estados y el adaptador preserva las claves de preferencias legadas. El [banco de preferencias](../../progress/impl_H-067.md#evidencia-y-reproducción) comprueba lectura, escritura y reinicio con una identidad de Unity aislada; no prueba una actualización de un Player instalado.

## Enlaces de trabajo

- [Evaluación arquitectónica completa](../evaluacion-arquitectura.md)
- [Plan incremental de calidad y arquitectura](../plan-calidad-arquitectura.md) · [Plan de usabilidad y front end](../plan-usabilidad-frontend.md)
- [Arquitectura de SINCO](../architecture.md) · [Backlog](../../feature_list.json)
- [CI](../../.github/workflows/ci.yml) · [Informe de implementación de H-060](../../progress/impl_H-060.md)
