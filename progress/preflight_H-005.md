# Preflight de Editor para H-005 y H-006 — 2026-12-04

**Aprobado:** Unity **6000.5.8f1 (5cb7df797b7d)** importó y compiló una copia limpia de `af0ae4e2c81359ef55d81ab01ba599231b3ecc37`. Las tres escenas habilitadas abrieron en el Editor sin scripts ni prefabs faltantes. La escena de captura tiene un avatar humanoide válido. El build y las pruebas del ejecutable de Windows siguen en pausa.

## Evidencia

- Copia validada: `C:\Semillero-local\preflight-H005-af0ae4e\checkout\Tesis Unity`. `git status --porcelain=v1 -- 'Tesis Unity'` devolvió vacío antes y después. Se extrajo `git archive` de HEAD y se comprobó la ausencia de `Library`, `UserSettings`, `Builds`, `Temp` y `Logs` antes de arrancar el Editor.
- `C:\Semillero-local\preflight-H005-af0ae4e\08-clean-short-path.log`: UPM registró **58 paquetes**, no hubo errores de compilación C# ni de shader, y se generaron y cargaron `Assembly-CSharp.dll` y `Assembly-CSharp-Editor.dll`. El verificador terminó con `[MoCap preflight] PASS` y código **0**.
- Se abrieron las escenas, una por una, en el orden de `EditorBuildSettings`: `MenuPrincipal` (17 objetos), `EscenaComparacion` (28) y `EscenaCapturaMoCap` (171). El recorrido incluyó jerarquías inactivas y los cinco prefabs de `Assets/Prefabs`; cada comprobación registró **0 scripts faltantes y 0 prefabs faltantes**. Se observaron componentes MoCap cargados en las tres escenas, incluido `GrabadorDatosCSV` en captura.
- El FBX con GUID `2faa610713d3b3c439473daa55e8c60a` y `Assets/Prefabs/HumanM_Model.prefab` tienen `Avatar.isValid` e `isHuman`. En captura se comprobó el `Animator` humanoide en la instancia de ese prefab, el hueso `Hips`, una malla con huesos y la referencia de `ControladorHuesosMoCap` a `Conexion`.
- `C:\Semillero-local\preflight-H005-af0ae4e\09-init.log`: `init.ps1 -RequireUnity` posterior a la importación terminó con código **0**, las dos suites pasaron y el único aviso del arnés fue COM6 ausente.
- El Editor de trabajo siguió abierto. La comprobación se ejecutó en modo edición sin tocar PlayerPrefs; la comparación del registro de Tesis antes y después de las pruebas de escenas dio valores idénticos. No se creó un build ni un `.exe`.

## Reproducción

Desde `C:\Semillero`, con una carpeta de destino **nueva** y corta fuera del repositorio:

```powershell
git status --porcelain=v1 -- 'Tesis Unity'  # Debe estar vacío.
$root = 'C:\Semillero-local\preflight-H005-repeticion'
$passed = 'C:\Semillero-local\preflight-H005-af0ae4e'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe'
New-Item -ItemType Directory -Path $root -ErrorAction Stop | Out-Null
git archive --format=zip "--output=$root\HEAD.zip" af0ae4e2c81359ef55d81ab01ba599231b3ecc37
Expand-Archive -LiteralPath "$root\HEAD.zip" -DestinationPath "$root\checkout"
$project = "$root\checkout\Tesis Unity"
foreach ($dir in 'Library', 'UserSettings', 'Builds', 'Temp', 'Logs') {
    if (Test-Path -LiteralPath (Join-Path $project $dir)) { throw "La copia contiene $dir" }
}

$fbx = 'Assets\Kevin Iglesias\Human Animations\Models\HumanM_Model.fbx'
New-Item -ItemType Directory -Path (Split-Path "$project\$fbx") -Force | Out-Null
Copy-Item -LiteralPath "Tesis Unity\$fbx", "Tesis Unity\$fbx.meta" -Destination (Split-Path "$project\$fbx")
$include = 'Assets\TextMesh Pro\Shaders\TMPro_Mobile.cginc'
Copy-Item -LiteralPath "$passed\checkout\Tesis Unity\$include", "$passed\checkout\Tesis Unity\$include.meta" `
    -Destination (Split-Path "$project\$include")
Copy-Item -LiteralPath "$passed\CleanMoCapPreflight.cs" -Destination "$project\Assets\Editor"

$batch = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList (
    "-batchmode -nographics -projectPath `"$project`" " +
    "-executeMethod CleanMoCapPreflight.Schedule -logFile `"$root\editor.log`"")
if ($batch.ExitCode -ne 0) { throw "Unity devolvió $($batch.ExitCode); consultar editor.log" }
Select-String -LiteralPath "$root\editor.log" -Pattern '\[MoCap (preflight|diagnostic)\]|error CS\d+|Shader error'
& powershell -NoProfile -ExecutionPolicy Bypass -File "$root\checkout\init.ps1" `
    -RequireUnity -UnityEditorPath $unity *> "$root\init.log"
if ($LASTEXITCODE -ne 0) { throw "init.ps1 devolvió $LASTEXITCODE; consultar init.log" }
```

El verificador termina el proceso batch con `EditorApplication.Exit`. Se conservaron el script y los logs fuera del repositorio.

## Faltantes y diferencias entre las copias

- El FBX y su `.meta` están ignorados por Git; se restauraron desde el proyecto local. Son los únicos assets externos al proyecto y a sus paquetes que hicieron falta.
- El primer arranque con solo el FBX reveló que `TMP_SDF-Mobile SSD.shader` incluye `TMPro_Mobile.cginc`, ausente en HEAD. Se restauraron solo el include y su `.meta` (GUID `c334973cef89a9840b0b0c507e0377ab`) desde `Package Resources\TMP Essential Resources.unitypackage` de `com.unity.ugui@2.5.0`. Para que el checkout funcione sin este paso manual, falta incorporar ambos archivos al proyecto o documentar su restauración. No fue necesario editar escenas, prefabs ni scripts del proyecto.
- En la primera copia, lanzada bajo `%TEMP%\opencode\Semillero-H005-af0ae4e-clean` con el alias de Windows `CARLOS~1`, se llegó a compilar, pero `MonoScript.GetClass()` devolvió `null` para los scripts MoCap comprobados, incluso tras reimportarlos. El preflight estático con PowerShell 5.1 también emitió avisos leyendo rutas largas del caché. El mismo verificador y los mismos assets pasaron desde una segunda extracción limpia en `C:\Semillero-local`, sin esos síntomas. No se aisló si el problema del Editor dependía de la longitud, del alias o de otra característica de la ruta inicial. Logs de esa primera copia: `01-import.log`, `02-scenes.log`, `03-init.log`, `06-reimport.log` y `07-delayed.log`.

## Corrección y repetición desde el workspace — 2026-12-04

**Aprobado sin restaurar TMP durante la importación.** Se incorporaron a `Tesis Unity/Assets/TextMesh Pro/Shaders/` los originales `TMPro_Mobile.cginc` y `TMPro_Mobile.cginc.meta` de **UGUI 2.5.0 / TMP Essential Resources**, ya verificados en la copia corta anterior. Se conservó el GUID `c334973cef89a9840b0b0c507e0377ab`. Los SHA-256 del include y del `.meta` coinciden byte por byte con los originales:

| Archivo | SHA-256 |
|---|---|
| `TMPro_Mobile.cginc` | `d9d43ddd9810476162f21b42477d9ce2cdc4e6cc7571d354c3253aafc6673ead` |
| `TMPro_Mobile.cginc.meta` | `2e16fa15ef884a60a402d8b696f8b09e5315cbb468ba223d256030c7fe2b0667` |

La nueva copia quedó en `C:\Semillero-local\H005-assets\checkout\Tesis Unity`. El arnés procede de `git archive HEAD`; el proyecto base se armó con **214 archivos en total** del workspace: los enumerados por `git ls-files` y el par nuevo. La base no contenía `Library`, `UserSettings`, `Builds`, `Temp` ni `Logs`. El script de copia `C:\Semillero-local\H005-assets\snapshot.py` y `01-snapshot.log` registran la selección y los hashes del par antes de abrir Unity. Después de formar esa base se añadieron únicamente `HumanM_Model.fbx` con su `.meta` y el verificador temporal.

Se repitió el comando batch `-executeMethod CleanMoCapPreflight.Schedule` de arriba con `-projectPath "C:\Semillero-local\H005-assets\checkout\Tesis Unity"` y `-logFile "C:\Semillero-local\H005-assets\02-editor.log"`. Unity **6000.5.8f1** registró **58 paquetes**, compiló y cargó ambas assemblies y verificó que el shader TMP Mobile SSD no tiene errores. Abrieron `MenuPrincipal` (17 objetos), `EscenaComparacion` (28) y `EscenaCapturaMoCap` (171), con **0 scripts y 0 prefabs faltantes**; los cinco prefabs examinados también quedaron en cero. El avatar de captura pasó la comprobación de `Animator` humanoide, `Hips`, malla con huesos y conexión del controlador. El Editor devolvió **0** y `[MoCap preflight] PASS`.

`init.ps1 -RequireUnity` pasó en el workspace y, tras la importación, en la copia (**0** y dos suites verdes en ambos casos; único aviso: COM6 ausente). Evidencia: `03-init-workspace.log` y `04-init-copy.log`. `02-prefs.log` confirma valores de PlayerPrefs idénticos antes y después. El Editor de trabajo siguió abierto y no se generó un build de Windows.
