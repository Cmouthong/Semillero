# Arnés de trabajo — SINCO

Este workspace usa un arnés inspirado en `ejemplo-harness-subagentes-main`, adaptado a Windows/PowerShell y a un proyecto de hardware + Unity.

## Principios

1. **El repositorio es el sistema.** Durante cada sesión, actualiza `progress/current.md` con el avance, las decisiones y los bloqueos. Añade los resultados relevantes a `progress/history.md` sin reescribir entradas anteriores, y sincroniza `feature_list.json` y la documentación afectada cuando cambien.
2. **Divulgación progresiva.** `AGENTS.md` es el mapa; los detalles viven en `docs/` y se leen bajo demanda.
3. **Una feature por sesión, hasta completarla.** `feature_list.json` no puede tener más de una `in_progress`, y la sesión trabaja esa feature hasta cerrarla o declararla `blocked`. No se empieza otra feature en la misma sesión ni se mezcla trabajo de features distintas: si aparece algo fuera de alcance, se anota como feature nueva o como pendiente y se retoma en otra sesión.
4. **Verificación ejecutable.** `init.ps1` corre validaciones y tests reales. GitHub Actions repite la verificación base en Windows; la revisión incorpora [evidencia específica por área](verification.md#ci-y-evidencia-por-área).
5. **Anti teléfono descompuesto.** Los subagentes escriben su resultado en `progress/` y devuelven una referencia, no el contenido completo.
6. **Líder, implementador y revisor.** El líder orquesta; el implementador escribe; el revisor valida. Nadie se autoaprueba.

## Arranque de una sesión

```powershell
.\init.ps1
```

Si `init.ps1` falla, no se avanza. Después:

1. Leer `progress/current.md`.
2. Leer `feature_list.json`.
3. Elegir una feature `pending` de menor `id`.
4. Cambiar su estado a `in_progress`.
5. Anotar el plan en `progress/current.md`.

Para tareas Unity, usa `.\init.ps1 -RequireUnity` al iniciar y al cerrar. Hay una comprobación estática y una aceptación por importación y build desde una copia limpia; ver [verificación de Unity](verification.md#unity). El entorno base sigue disponible para presets y firmware.

## Mapa de archivos

| Ruta | Uso |
|---|---|
| `AGENTS.md` | Contexto del proyecto y mapa del arnés |
| `README.md` | Entrada para humanos |
| `init.ps1` | Verificación obligatoria |
| `feature_list.json` | Fuente de verdad del backlog, el estado y los criterios de aceptación |
| `.github/workflows/ci.yml` | Verificación base en Windows para pushes y pull requests |
| `CHECKPOINTS.md` | Criterios de "estado final correcto" |
| `progress/current.md` | Sesión viva |
| `progress/history.md` | Bitácora append-only |
| `progress/impl_<id>.md` | Reporte del implementador |
| `progress/review_<id>.md` | Reporte del revisor |
| `docs/architecture.md` | Arquitectura del sistema |
| `docs/app_flow.md` | Recorrido de la aplicación, estados de la interfaz y alcance de cada entrega de navegación |
| `docs/conventions.md` | Convenciones de código y datos |
| `docs/verification.md` | Cómo verificar |
| `docs/presets.md` | Gestor de ejes |
| `docs/unity-roadmap.md` | Trabajo futuro en Unity |
| `.agents/` | Roles de subagentes |
| `scripts/` | Automatización |
| `presets/` | Base de presets de ejes |
| `tests/` | Pruebas ejecutables |

## Ciclo de una feature

Una sesión equivale a una feature. Se abre al elegir la feature `pending` de menor `id` y se cierra cuando esa feature queda `done` (con review y `init.ps1` verde) o `blocked` con el motivo escrito. Mientras la sesión esté abierta no se implementa trabajo de otra feature; si aparece algo fuera de alcance, se anota como feature nueva o pendiente y se retoma en otra sesión.

1. **Líder** elige la feature y escribe el plan en `progress/current.md`.
2. **Implementador** cambia a `in_progress`, implementa, corre `init.ps1`, escribe `progress/impl_<id>.md` y devuelve `done -> progress/impl_<id>.md`.
3. **Revisor** lee el reporte, revisa el diff y los apartados aplicables de `CHECKPOINTS.md`, y registra un resultado por criterio en `progress/review_<id>.md`.
4. **Líder** actualiza `feature_list.json` y añade el resumen a `progress/history.md`. En `progress/current.md` deja el estado de la sesión y los bloqueos que sigan vigentes, con enlaces a la evidencia.
5. **Líder** publica cada feature al cerrarla como `done`: prepara solo los archivos de esa entrega, crea el commit y hace `push` a la rama remota de seguimiento. Informa el commit y el resultado del push. Los cambios locales ajenos a la feature quedan fuera.

De Tailr se adopta la verificación automática en Windows y el cierre con evidencia por criterio. MoCap mantiene un solo backlog editable; el plan técnico se enlaza desde los criterios o desde `refs` cuando necesita más detalle.

## Regla anti teléfono descompuesto

Los subagentes no devuelven código ni informes largos por chat. Escriben en:

- `progress/impl_<id>.md`
- `progress/review_<id>.md`
- `progress/explore_<tema>.md`

y devuelven solo la ruta. El líder lee el archivo.

## Cómo hacer crecer el arnés

- Nueva funcionalidad: agrega una feature a `feature_list.json` con `acceptance` como lista de resultados observables. Para cada resultado, debe quedar claro cómo comprobarlo.
- Cambio de navegación: enlaza el recorrido afectado en `docs/app_flow.md`. Verifica la transición y el estado que se conserva entre vistas; revisa por separado que los controles se entiendan y se puedan usar en el Editor.
- Nueva decisión técnica: documéntala en `docs/` y enlázala desde `AGENTS.md`.
- Nueva automatización: `scripts/<nombre>.ps1` + test en `tests/`.
- Nuevo rol: `.agents/<rol>.md`.
- Nueva verificación: `CHECKPOINTS.md` + `init.ps1`.

## Relación con DSH

En DeepSeek Harness el líder puede usar `subagent` o `subagent_fork` para lanzar implementador/revisor. Los prompts de rol están en `.agents/`. En Claude Code se pueden copiar a `.claude/agents/`; el contenido es el mismo.
