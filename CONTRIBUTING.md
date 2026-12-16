# Contribuir a SINCO

## Informar de un error o proponer una mejora

Busca el caso en [GitHub Issues](https://github.com/Cmouthong/Semillero/issues). Si existe, añade tu ejemplo. Si es nuevo, [elige una plantilla](https://github.com/Cmouthong/Semillero/issues/new/choose): [error](.github/ISSUE_TEMPLATE/error.md) o [propuesta](.github/ISSUE_TEMPLATE/propuesta.md). Basta con describir el caso; el equipo se encarga de las etiquetas y del ID interno.

Para un cambio funcional, acuerda primero el alcance y un ejemplo de aceptación en la incidencia. Por ejemplo: «Con dos CSV seleccionados, al cancelar el análisis vuelvo a Comparación con ambos archivos seleccionados». Para corregir un enlace basta una PR.

## Enviar un cambio

1. Crea una rama corta desde `main` actualizada, en tu fork si careces de escritura. En Windows PowerShell, desde la raíz del clon, ejecuta `.\init.ps1`. Para Unity consulta antes la [preparación del proyecto](AGENTS.md#preparar-un-clon-para-trabajar-en-unity).
2. Limita el cambio a un propósito. Sigue las [convenciones](docs/conventions.md), ejecuta las [pruebas del área](docs/verification.md#ci-y-evidencia-por-área) y repite `.\init.ps1`. Si te falta equipo, indica qué queda por probar.
3. Abre una [PR](.github/pull_request_template.md) hacia `Cmouthong/Semillero:main` con el resultado y los riesgos. Excluye datos personales y recursos de terceros sin permiso. Si falla la CI, consulta el job y sube la corrección a la misma rama.

El líder coordina la [selección, revisión e integración](docs/harness.md#ciclo-de-una-feature). Deja al equipo el backlog y los informes internos. Puedes contribuir sin instalar skills.
