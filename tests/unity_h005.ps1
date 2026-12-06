param(
    [Parameter(Mandatory = $true)][string]$Directorio,
    [string]$UnityEditorPath = 'C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe',
    [string]$CsvReposo
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$source = Join-Path $repo 'Tesis Unity'
$root = [IO.Path]::GetFullPath($Directorio)
if ($root.StartsWith("$repo\", [StringComparison]::OrdinalIgnoreCase) -or $root -eq $repo) {
    throw 'Usa una ruta corta fuera del repositorio.'
}
if (Test-Path -LiteralPath $root) { throw "El directorio de destino debe ser nuevo: $root" }
$project = Join-Path $root 'P'
$null = New-Item -ItemType Directory -Path $project

$files = @(git -C $repo -c core.quotepath=false ls-files --cached --others --exclude-standard -- 'Tesis Unity/Assets' 'Tesis Unity/Packages' 'Tesis Unity/ProjectSettings')
if ($LASTEXITCODE -ne 0) { throw 'No se pudo listar el proyecto de Unity.' }
$files = $files | ForEach-Object { $_.Substring('Tesis Unity/'.Length) } |
    Where-Object { Test-Path -LiteralPath (Join-Path $source $_) -PathType Leaf }
$fbx = 'Assets/Kevin Iglesias/Human Animations/Models/HumanM_Model.fbx'
$shader = 'Assets/TextMesh Pro/Shaders/TMPro_Mobile.cginc'
foreach ($relative in ($files + @($fbx, "$fbx.meta", $shader, "$shader.meta") | Sort-Object -Unique)) {
    $target = Join-Path $project $relative
    $null = New-Item -ItemType Directory -Path (Split-Path $target) -Force
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination $target
}

$product = "TesisHarnessTest_H005_$([Guid]::NewGuid().ToString('N'))"
$settings = Join-Path $project 'ProjectSettings/ProjectSettings.asset'
$contents = [IO.File]::ReadAllText($settings)
$contents = $contents -replace '(?m)^  productName: .*$', "  productName: $product"
$contents = $contents -replace '(?m)^  companyName: .*$', '  companyName: MoCapHarness'
[IO.File]::WriteAllText($settings, $contents)
$editorScripts = Join-Path $project 'Assets/Editor'
$null = New-Item -ItemType Directory -Path $editorScripts -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'H005CapturaEditor.cs') -Destination $editorScripts

$phases = @('Guardar', 'Recuperar')
if ($CsvReposo) {
    $env:MOCAP_H005_REPOSO_CSV = (Get-Item -LiteralPath $CsvReposo).FullName
    $phases += 'ReproducirReposo'
}
foreach ($phase in $phases) {
    $log = Join-Path $root "$phase.log"
    $process = Start-Process -FilePath $UnityEditorPath -Wait -PassThru -ArgumentList (
        "-batchmode -nographics -projectPath `"$project`" " +
        "-executeMethod H005CapturaEditor.$phase -logFile `"$log`"")
    if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch "[H005] PASS $($phase.ToLowerInvariant())" -Quiet)) {
        throw "Unity $phase fallo ($($process.ExitCode)); consultar $log"
    }
    Select-String -LiteralPath $log -SimpleMatch '[H005] ' | ForEach-Object { $_.Line }
}
