# H-020 · Marca SINCO y preparación del renombre

La cabecera de Inicio en Unity muestra **SINCO / Estudio de movimiento**. Preparación, Captura y Comparación ya se identifican por el paso del recorrido y no tenían una marca anterior que reemplazar. El cambio de escena se limitó al texto de la cabecera existente.

## Inventario de nombres

| Uso | Nombre y estado |
|---|---|
| Proyecto y aplicación visibles | **SINCO** en Inicio y en las referencias vigentes de entrada, arquitectura, flujo y traslado. |
| Workspace y GitHub | `C:\MoCap\Semillero`, `Cmouthong/Semillero`; `origin` sigue apuntando a `https://github.com/Cmouthong/Semillero.git`. |
| Proyecto Unity en disco | `Tesis Unity/`, con las mismas escenas y GUID. Las instrucciones usan rutas desde la raíz del repositorio. |
| Instalador y build 5.1.2 | **Tesis MoCap 5.1.2** (`Tesis.exe`), nombre y ruta de instalación conservados. |
| Almacenamiento de Unity | `companyName: DefaultCompany`, `productName: Tesis`, identificador `com.gimatica.tesismocap`. Se mantienen las claves `MoCap_*`, el registro `HKCU\Software\DefaultCompany\Tesis`, `LocalLow\DefaultCompany\Tesis` y los defaults de presets, incluidos sus valores heredados. |
| Grabaciones | `Registros_MoCap` sigue resolviéndose desde `Application.dataPath/..`, junto a `Assets` en el Editor y junto al directorio de datos en el ejecutable. Un renombre de la carpeta padre conservaría los archivos si se mueve la carpeta completa. Una ruta absoluta anotada fuera del proyecto seguiría incluyendo el nombre anterior y se tendría que volver a seleccionar si deja de existir. |
| Crédito y archivo | Se mantienen el crédito Semillero GIMATICA/SINCO, los manuales y referencias históricas, `C:\Semillero-local` y el historial de Git. |

La marca de Inicio no depende de `PlayerSettings`. Mantener esos valores evita crear un espacio de preferencias nuevo o cambiar las ubicaciones de datos; no hay migración necesaria por el cambio de marca.

## Archivos de esta implementación

- `Tesis Unity/Assets/Scenes/MenuPrincipal.unity`: marca de Inicio.
- `tests/VerificarPerfilEjercicio.cs`: verifica el texto de la cabecera en Play Mode dentro del banco existente.
- `README.md`, `AGENTS.md`, `docs/architecture.md`, `docs/app_flow.md` y `docs/traslado-unity.md`: nombre visible, estado actual, rutas relativas y continuidad de almacenamiento.

## Verificación

- `.\init.ps1 -RequireUnity` antes y después en la raíz real: código 0, preflight verde y 2 suites base aprobadas. Advertencias de entorno: sin instalación de `Tesis.exe`, `arduino-cli`, COM3 ni COM6 en este equipo de prueba.
- `.\tests\run_perfil_ejercicio.ps1 -PythonPath "$env:LOCALAPPDATA\Temp\opencode\H006-c3e644ed\python"` desde una fuente temporal llamada `SINCO`, con el runner sin cambios y timeout externo de 1200 s. Unity 6000.5.8f1 importó la copia de ejecución y dio `PASS perfiles` y `PASS reinicio`. En Play Mode, Inicio cargó la cabecera SINCO y pasó la comprobación de texto visible y sin truncamiento. La prueba volvió a cargar en otro proceso el perfil, la MAC editada y los ejes, y verificó la referencia de montaje de prueba. Generó tres CSV sintéticos en `Registros_MoCap`, comparó la captura exacta y resolvió un CSV existente por nombre sin carpeta. El banco aisló PlayerPrefs y desactivó serial y vídeo; no probó las preferencias ni archivos personales del workspace real.
- `python .\tests\verificar_analizador.py` con la misma ruta de módulos y `MPLBACKEND=Agg`: `PASS` para perfiles, ejemplos, CSV legado, gráficas, JSON y errores de entrada.
- Comparación contra `HEAD`: `ProjectSettings.asset`, los defaults de presets y el grabador de vídeo conservan su contenido. El grabador CSV, el grabador de vídeo y Comparación siguen resolviendo la misma carpeta relativa `Registros_MoCap`.
- Portabilidad: el preflight de la copia `SINCO` sin `Library` detectó los GUID de paquetes aún ausentes, como sucede antes de la primera importación. Con `Library/PackageCache` en esa copia, el preflight terminó con código 0. El runner importó por separado su proyecto de ejecución desde cero; el preflight temporal no acredita un clon puro de Git ni un renombre efectivo del repositorio.
- Los 27 enlaces a archivos locales de los documentos tocados resolvieron. `git diff --check` pasó para los archivos de esta implementación. El diff global ya contiene espacios finales en el asset de render sin cambios de H-020.

Evidencia bajo `%LOCALAPPDATA%\Temp\opencode\`: `H020-97aa6697\preflight-SINCO.log`; `H009-e7c39701\importar.log`, `perfiles.log` y `reinicio.log`; y `H009-e7c39701\Proyecto MoCap\Registros_MoCap\`. Se retiró únicamente `Library` de las dos copias temporales.

## Pendientes del renombre real

El editor está abierto sobre `BorradorSesion` en el workspace real y el permiso informado en GitHub es `WRITE`. Queda pendiente coordinar el guardado/cierre de Unity, el renombre del directorio completo conservando `.git`, archivos no confirmados y datos locales, y el renombre del repositorio existente con quien tenga el permiso requerido. Tras el cambio efectivo: actualizar `origin`, registrar el estado definitivo en la documentación, abrir el proyecto en Unity Hub desde la nueva ruta, ejecutar el preflight y comprobar accesos, enlaces y CI bajo el nombre nuevo. La configuración de CI existente ya invoca `.\init.ps1` con una ruta relativa.
