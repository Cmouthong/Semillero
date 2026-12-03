# Subagentes del arnés

| Rol | Archivo | Responsabilidad |
|---|---|---|
| Líder | `leader.md` | Orquesta, elige feature, no implementa |
| Implementador | `implementer.md` | Implementa una feature y escribe su reporte |
| Revisor | `reviewer.md` | Valida contra checkpoints y escribe su reporte |

## Uso en DSH

El líder puede lanzar:

```
subagent(description="Implementar H-007", prompt=<contenido de implementer.md + feature>)
subagent(description="Revisar H-007", prompt=<contenido de reviewer.md + feature>)
```

El implementador escribe `progress/impl_<id>.md`; el revisor, `progress/review_<id>.md`. El líder lee esos archivos y actualiza `feature_list.json`.

## Uso en Claude Code

Copia el contenido a `.claude/agents/leader.md`, `implementer.md` y `reviewer.md`. El arnés no depende de la herramienta: depende de los archivos y del ciclo de revisión.
