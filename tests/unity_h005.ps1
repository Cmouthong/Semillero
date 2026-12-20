[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Directorio,
    [string]$UnityEditorPath = 'C:\Program Files\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe',
    [string]$CsvReposo,
    [switch]$CaracterizarRumbo,
    [switch]$VerificarAlineacionRumbo
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$source = Join-Path $repo 'Tesis Unity'
$root = [IO.Path]::GetFullPath($Directorio).TrimEnd('\', '/')
if ($root.StartsWith("$repo\", [StringComparison]::OrdinalIgnoreCase) -or $root -eq $repo) {
    throw 'Usa una ruta corta fuera del repositorio.'
}
$project = Join-Path $root 'P'
$product = "TesisHarnessTest_H005_$([Guid]::NewGuid().ToString('N'))"
$csvPath = if ($CsvReposo) { (Get-Item -LiteralPath $CsvReposo).FullName }
$previousCsv = $env:MOCAP_H005_REPOSO_CSV
$previousTrace = $env:MOCAP_H069_EVIDENCIA
$previousAlignment = $env:MOCAP_H071_EVIDENCIA
# Create the evidence directory first, without reusing an existing destination.
if (Test-Path -LiteralPath $root) { throw "El directorio de destino debe ser nuevo: $root" }
$null = New-Item -ItemType Directory -Path $root

function Invoke-Banco($phase, $fixture, $tag) {
    $log = Join-Path $root "$phase.log"
    $process = Start-Process -FilePath $UnityEditorPath -PassThru -ArgumentList (
        "-batchmode -nographics -projectPath `"$project`" " +
        "-executeMethod $fixture.$phase -logFile `"$log`"")
    try {
        # Wait for the Editor itself. Unity can leave shared compiler/licensing services running.
        $null = $process.Handle # Retain the handle for ExitCode after Wait-Process.
        Wait-Process -InputObject $process
    }
    finally {
        if (!$process.HasExited) {
            Stop-Process -InputObject $process
            $process.WaitForExit()
        }
    }
    if ($process.ExitCode -ne 0 -or !(Test-Path -LiteralPath $log) -or
        !(Select-String -LiteralPath $log -SimpleMatch "[$tag] PASS $($phase.ToLowerInvariant())" -Quiet)) {
        throw "Unity $phase fallo ($($process.ExitCode)); consultar $log"
    }
    Select-String -LiteralPath $log -SimpleMatch "[$tag] " -Encoding UTF8 | ForEach-Object { $_.Line }
}

try {
    $null = New-Item -ItemType Directory -Path $project
    $areas = @('Tesis Unity/Assets', 'Tesis Unity/Packages', 'Tesis Unity/ProjectSettings')
    $files = @(git -C $repo -c core.quotepath=false ls-files --cached -- @areas)
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo listar el proyecto de Unity.' }
    $newFiles = @(git -C $repo -c core.quotepath=false ls-files --others --exclude-standard -- @areas)
    if ($LASTEXITCODE -ne 0) { throw 'No se pudieron listar los nuevos archivos del proyecto de Unity.' }
    if ($CaracterizarRumbo -or $VerificarAlineacionRumbo) {
        $newFiles = @($newFiles | Where-Object { $_ -notlike 'Tesis Unity/Assets/Scenes/*' -and
            $_ -notlike 'Tesis Unity/ProjectSettings/*' })
        # Use committed rendering settings for this headless characterization.
        $committedSettings = @('Tesis Unity/Assets/UniversalRenderPipelineGlobalSettings.asset',
            'Tesis Unity/ProjectSettings/QualitySettings.asset')
        $files = @($files | Where-Object { $_ -notin $committedSettings })
        $archive = Join-Path $project 'rendering.tar'
        git -C $repo archive --format=tar "--output=$archive" HEAD -- @committedSettings
        if ($LASTEXITCODE -ne 0) { throw 'No se pudo extraer la configuracion de renderizado de HEAD.' }
        tar.exe -xf $archive -C $project --strip-components 1
        if ($LASTEXITCODE -ne 0) { throw 'No se pudo copiar la configuracion de renderizado de HEAD.' }
        Remove-Item -LiteralPath $archive
    }
    $files = ($files + $newFiles) | ForEach-Object { $_.Substring('Tesis Unity/'.Length) } |
        Where-Object { Test-Path -LiteralPath (Join-Path $source $_) -PathType Leaf }
    $fbx = 'Assets/Kevin Iglesias/Human Animations/Models/HumanM_Model.fbx'
    $shader = 'Assets/TextMesh Pro/Shaders/TMPro_Mobile.cginc'
    foreach ($relative in ($files + @($fbx, "$fbx.meta", $shader, "$shader.meta") | Sort-Object -Unique)) {
        $target = Join-Path $project $relative
        $null = New-Item -ItemType Directory -Path (Split-Path $target) -Force
        Copy-Item -LiteralPath (Join-Path $source $relative) -Destination $target
    }

    $settings = Join-Path $project 'ProjectSettings/ProjectSettings.asset'
    $contents = [IO.File]::ReadAllText($settings)
    $contents = $contents -replace '(?m)^  productName: .*$', "  productName: $product"
    $contents = $contents -replace '(?m)^  companyName: .*$', '  companyName: MoCapHarness'
    [IO.File]::WriteAllText($settings, $contents)
    $editorScripts = Join-Path $project 'Assets/Editor'
    $null = New-Item -ItemType Directory -Path $editorScripts -Force
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'H005CapturaEditor.cs') -Destination $editorScripts
    if ($CaracterizarRumbo) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'H069CapturaEditor.cs') -Destination $editorScripts
        $env:MOCAP_H069_EVIDENCIA = $root
        Invoke-Banco 'Caracterizar' 'H069CapturaEditor' 'H069'
    }
    if ($VerificarAlineacionRumbo) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'H071RumboEditor.cs') -Destination $editorScripts
        $env:MOCAP_H071_EVIDENCIA = $root
        Invoke-Banco 'Verificar' 'H071RumboEditor' 'H071'
    }

    Invoke-Banco 'Guardar' 'H005CapturaEditor' 'H005'
    Invoke-Banco 'Recuperar' 'H005CapturaEditor' 'H005'
    if ($csvPath) {
        $env:MOCAP_H005_REPOSO_CSV = $csvPath
        Invoke-Banco 'ReproducirReposo' 'H005CapturaEditor' 'H005'
    }
}
finally {
    $env:MOCAP_H005_REPOSO_CSV = $previousCsv
    $env:MOCAP_H069_EVIDENCIA = $previousTrace
    $env:MOCAP_H071_EVIDENCIA = $previousAlignment
    $cleanupErrors = @()
    foreach ($path in @($project, "HKCU:\Software\MoCapHarness\$product",
            "HKCU:\Software\Unity\UnityEditor\MoCapHarness\$product",
            "$env:USERPROFILE\AppData\LocalLow\MoCapHarness\$product",
            "$env:LOCALAPPDATA\Temp\MoCapHarness\$product")) {
        if (Test-Path -LiteralPath $path) {
            Remove-Item -LiteralPath $path -Recurse -Force -ErrorAction Continue -ErrorVariable +cleanupErrors
        }
    }
    Write-Host "Evidencia: $root"
    if ($cleanupErrors.Count) { throw "No se pudo completar la limpieza del banco; evidencia: $root" }
}
