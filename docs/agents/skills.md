# Catálogo opcional de instrucciones de SINCO

Para trabajar sin instalar nada, sigue la columna **Sin skills** del [enrutamiento por rol](skill-routing.md). `init.ps1` y CI usan una muestra local de prueba. No necesitan este catálogo, GitHub ni una cuenta de OpenCode.

## Preparar desde un clon

Requiere Windows PowerShell 5.1, Git para Windows en `PATH` y, solo para la primera descarga, HTTPS a GitHub. Usa una ruta corta y permisos de escritura en el clon y `%TEMP%\opencode`. Desde la raíz:

```powershell
.\scripts\skills.ps1 -Modo Preparar
.\scripts\skills.ps1 -Modo Verificar
```

Para ensayar fuera del proyecto, añade `-Raiz $carpeta` a ambos comandos, donde `$carpeta` es un directorio existente y propio. El inventario siempre se lee junto al script. La única instalación es `.opencode/skills/sinco/` bajo esa raíz. No apuntes al perfil. Antes de preparar, comprueba que no haya otros proveedores con los mismos ID `sinco-*`.

**Resultado:** 313 archivos verificados, incluidas 111 entradas `SKILL.md`. `Preparar` descarga en repositorios temporales las revisiones exactas, extrae solo las rutas enumeradas a una carpeta oculta y la renombra tras comprobar los SHA-256. Si el destino existe, solo verifica, sin red. `Verificar` es el modo por defecto: falla ante ausencia, alteración, enlaces o contenido ajeno. En caso de conflicto, conserva el árbol y prueba en otra raíz; no mezcles versiones. Una interrupción puede dejar directorios `.sinco-<GUID>` en el padre o en `%TEMP%\opencode`; identifica los del ensayo antes de retirarlos.

## Elegir el ID en OpenCode V2

El [descubrimiento de V2](https://opencode.ai/docs/skills) usa la carpeta inmediata de `SKILL.md`, no el campo `name` ni la carpeta de agrupación `sinco`. Usa `@sinco-pstack-tdd` o el ID exacto en la herramienta `skill`. Para comprobar la integración, pide cargar solo las instrucciones y coteja el directorio base con el destino del inventario. Si falta, revisa permisos y fuentes explícitas que puedan prevalecer. Los controles de invocación originales se conservan: `disable-model-invocation: true` oculta entradas como las de pstack de la lista automática.

| Fuente | ID para `tdd` | ID para `teach` |
|---|---|---|
| Matt Pocock | `sinco-matt-tdd` | `sinco-matt-teach` |
| pstack | `sinco-pstack-tdd` | `sinco-pstack-teach` |

Los nombres cortos de instalaciones previas, los ejemplos `/comando` y las referencias entre skills dentro de los textos originales no se traducen automáticamente. Resuelve cada referencia por fuente. Si requiere ejecutar herramientas, editar, enviar datos o delegar fuera del rol, usa el recorrido manual.

## Procedencia y alcance

El [inventario](skills.json) fija repositorio GitHub, commit, ruta original `from`, destino relativo `to` y SHA-256 de cada archivo, sin adaptar su contenido. Se conservan los Markdown de las carpetas seleccionadas y las licencias MIT de cada fuente (`LICENSE-matt`, `LICENSE-pstack`, `LICENSE-gstack`). Revisa también atribuciones y condiciones de terceros en la revisión de origen antes de reutilizar materiales. El repositorio de SINCO guarda el inventario, no las copias.

| Selección | Adaptación |
|---|---|
| [mattpocock/skills](https://github.com/mattpocock/skills), 39 del lock de referencia | `sinco-matt-<carpeta>`, incluidas las experimentales. No se lee ni se necesita `skills-lock.json`. |
| [cursor/plugins](https://github.com/cursor/plugins), `pstack/skills`, 60 de pstack 0.15.51 | `sinco-pstack-<carpeta>`. No instala el plugin ni configura modelos por rol. |
| [garrytan/gstack](https://github.com/garrytan/gstack), selección de 12 | `sinco-gstack` para el `SKILL.md` raíz; `sinco-gstack-<carpeta>` para las demás, sin duplicar `gstack-` en `upgrade`. |

Son instrucciones de referencia. Se usan originales Git, no las transformaciones del instalador local. Faltan recursos externos a esas carpetas, ejecutables, plantillas de generación, hooks, agentes, comandos, navegador y runtimes. Por ejemplo, cargar `sinco-gstack-review` no prepara sus auxiliares Bash ni habilita automatización. `frontend-design` de Anthropic, otras extensiones, guías privadas, credenciales, preferencias y configuración global quedan fuera; requieren evaluación y licencias propias.

## Retirar, actualizar o ampliar

1. Verifica y cierra los consumidores. Mueve solo `.opencode/skills/sinco` a un respaldo propio **fuera de las rutas de descubrimiento**. Si la verificación falla, revisa las diferencias antes de mover nada. Comprueba que `Verificar` informa ausencia y que `.\init.ps1` funciona. Para volver, repón el respaldo en la ruta libre con su inventario correspondiente.
2. Para actualizar, revisa en una copia aislada el commit y las licencias. Registra el SHA completo y las rutas de cada archivo, con alias único por skill y referencias relativas conservadas. Calcula `Get-FileHash -Algorithm SHA256` sobre los bytes Git sin conversión de finales de línea (`git -c core.autocrlf=false` en checkout nuevo). Revisa cambios de instrucciones y herramientas antes de aceptar los hashes.
3. Ajusta selección y recuentos aquí y en [la prueba](../../tests/test_skills.ps1). Ensaya ambos comandos en una raíz nueva, repite `Preparar`, comprueba el rechazo de un archivo alterado y ejecuta `.\init.ps1`. Solo entonces prepara el destino libre. Conserva el respaldo hasta comprobar la nueva versión.
