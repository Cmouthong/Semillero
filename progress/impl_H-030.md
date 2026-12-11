# H-030 — Preparación de un clon para desarrollo

Estado: `in_progress`, para revisión.

## Entrega

- `preparar_desarrollo.ps1`: detecta un par existente o restaura `HumanM_Model.fbx` y su `.meta` desde un `.unitypackage` local, el FBX o una carpeta autorizada. `-DryRun` comprueba sin escribir en el proyecto.
- `docs/recursos-desarrollo.json`: inventario que consume el script (origen autorizado, ruta, GUID, versión observada y huella del FBX local), paquetes gestionados por Unity y recursos según el uso.
- `README.md`, `docs/architecture.md`, `docs/traslado-unity.md` y `docs/verification.md`: adquisición oficial, ejemplos, comprobaciones y apertura del clon con Unity Hub. Se documentó el alcance de la auditoría de referencias: solo el FBX está referenciado entre los assets de Kevin Iglesias, EasyChart y RayznGames que se cotejaron.
- `tests/test_preparar_desarrollo.ps1`: prueba focal incluida por `tests/run_all.ps1`. Usa datos de prueba generados, sin recursos de terceros en Git.

## Decisiones

- Se conserva el avatar del proyecto. El `.meta` se copia byte a byte. El SHA‑256 se obtuvo del FBX local de 935 856 bytes; `AssetOrigin` en el `.meta` local identificaba Human Basic Motions FREE 2.4.2. Se aceptan variantes del `.meta` con el GUID original y los ajustes requeridos de importación, y cualquier edición oficial que mantenga los mismos bytes del FBX. Un FBX distinto requiere volver a comprobar sus enlaces en Unity antes de incorporarlo al inventario.
- `tar.exe` lista el archivo para comprobar que cada entrada esperada sea única y regular. Solo transmite por stdout los tres contenidos del GUID y se comprueba la ruta interna fija antes de instalar. Las entradas ajenas no se materializan.
- Un destino completo y válido se conserva. En un par incompleto solo se añade el archivo faltante si el otro coincide byte a byte. Se preparan las copias antes de publicar, se mueve cada archivo sin sobreescritura y ante un fallo se retiran los publicados por esa ejecución. El script indica que se prepare antes de abrir Unity.

## Comprobaciones

- Inicio y cierre: `.\init.ps1 -RequireUnity`, correctos. El cierre ejecutó los tres tests de `tests/run_all.ps1`.
- `.\tests\test_preparar_desarrollo.ps1`: faltante, GUID/hash/importador erróneos, `-DryRun`, par parcial compatible, colisiones (archivo o carpeta), reejecución, entradas duplicadas, ruta interna incompatible y paquete con una entrada ajena. La prueba verifica el resultado byte a byte y retira su carpeta.
- Clon local aislado con `git clone --local --no-hardlinks`: al inicio, el FBX no estaba. Se probó la colisión, la instalación con un paquete de prueba creado a partir del par real y la reejecución desde el FBX directo; se conservaron hashes y fecha de modificación. Una primera ejecución del preflight del clon antes de importar detectó GUID de paquetes de Unity pendientes de resolver. La guía ordena abrir el Editor antes del preflight del clon.
- En ese clon Unity **6000.5.8f1** resolvió los paquetes, importó el proyecto y compiló. Una comprobación de Editor en batch abrió las tres escenas habilitadas (`MenuPrincipal`, `EscenaComparacion`, `EscenaCapturaMoCap`) sin componentes con script faltante. Confirmó GUID y `fileID` de `GameObject` y `Transform` (`919132149155446097` y `-8679921383154817045`), malla con huesos, `Animator` Humanoid válido y controlador en el prefab y su instancia de Captura. El proceso salió con código 0 y luego pasó `.\init.ps1 -RequireUnity` en el clon. Fue una prueba de importación y carga de escenas en el Editor, sin Play Mode, hardware, análisis CSV ni build.
- Se retiraron el clon, su caché, el paquete reconstruido y el comprobador temporal del Editor. Evidencia resumida: `%LOCALAPPDATA%\Temp\opencode\H030-avatar-smoke.log`.
- La entrada oficial `.unitypackage` descargada de Asset Store no estaba disponible localmente. Se ejercitó la extracción tanto con un paquete generado con un FBX sintético como con el par real archivado para el ensayo; no se redistribuyó el asset.
