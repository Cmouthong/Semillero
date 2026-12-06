[CmdletBinding()]
param(
    [string]$UnityEditorPath = "$env:ProgramFiles\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe",
    [string]$PythonPath
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$id = [Guid]::NewGuid().ToString('N').Substring(0, 8)
$scratch = Join-Path $env:LOCALAPPDATA "Temp\opencode\H009-$id"
$project = Join-Path $scratch 'Proyecto MoCap'
$product = "MoCapHarnessH009_$id"
New-Item $project -ItemType Directory | Out-Null
Write-Host "[H-009] Working copy and logs: $scratch"

# Preserve ignored third-party assets needed by the Avatar and import from scratch.
$source = Join-Path $root 'Tesis Unity'
foreach ($directory in @('Assets', 'Packages', 'ProjectSettings', 'codigos python')) {
    & robocopy (Join-Path $source $directory) (Join-Path $project $directory) /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP /XF analizador_mocap_dtw.exe BorradorSesion.unity BorradorSesion.unity.meta Untitled.unity Untitled.unity.meta
    if ($LASTEXITCODE -gt 7) { throw "robocopy failed: $LASTEXITCODE ($directory)" }
}

$utf8 = New-Object System.Text.UTF8Encoding($false)
$settings = Join-Path $project 'ProjectSettings\ProjectSettings.asset'
$yaml = [IO.File]::ReadAllText($settings) -replace '(?m)^  companyName: .*$', '  companyName: MoCapHarness'
$yaml = $yaml -replace '(?m)^  productName: .*$', "  productName: $product"
[IO.File]::WriteAllText($settings, $yaml, $utf8)

# Disable actual serial IO in the copy only. Keep the runtime lifecycle and parser.
$connection = Join-Path $project 'Assets\Scripts\Conexion.cs'
$content = [IO.File]::ReadAllText($connection)
$pattern = 'void ConnectToPort\(\)\s*\{'
if ([regex]::Matches($content, $pattern).Count -ne 1) { throw 'Expected one serial-opening method.' }
$content = $content -replace $pattern, '$0
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mocapPerfilTest") >= 0) return;'
[IO.File]::WriteAllText($connection, $content, $utf8)

# The CSV path is tested in headless mode without frame rendering or video encoding.
$video = Join-Path $project 'Assets\Scripts\GrabadorVideoMoCap.cs'
$content = [IO.File]::ReadAllText($video)
$pattern = 'void IniciarGrabacionVideo\(string timestamp = null\)\s*\{'
if ([regex]::Matches($content, $pattern).Count -ne 1) { throw 'Expected one video-start method.' }
$content = $content -replace $pattern, '$0
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mocapPerfilTest") >= 0) return;'
[IO.File]::WriteAllText($video, $content, $utf8)

# Feed the native selector's result to the normal scene callbacks without opening a modal in batch mode.
$comparator = Join-Path $project 'Assets\Scripts\ComparadorSesionesMoCap.cs'
$content = [IO.File]::ReadAllText($comparator)
$pattern = 'string OpenFileDialogWin32\(string titulo, string carpetaInicial\)\s*\{'
if ([regex]::Matches($content, $pattern).Count -ne 1) { throw 'Expected one file-dialog method.' }
$content = $content -replace $pattern, '$0
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mocapPerfilTest") >= 0)
            return System.Environment.GetEnvironmentVariable("MOCAP_TEST_CSV");'
[IO.File]::WriteAllText($comparator, $content, $utf8)

Copy-Item (Join-Path $PSScriptRoot 'VerificarPerfilEjercicio.cs') (Join-Path $project 'Assets\Editor\VerificarPerfilEjercicio.cs')
if ($PythonPath) { $env:PYTHONPATH = $PythonPath }
$env:MPLBACKEND = 'Agg'

function Invoke-Unity([string]$name, [string[]]$extra) {
    $log = Join-Path $scratch "$name.log"
    $arguments = @('-batchmode', '-nographics', '-projectPath', "`"$project`"", '-logFile', "`"$log`"") + $extra
    $process = Start-Process $UnityEditorPath -ArgumentList $arguments -PassThru
    if (-not $process.WaitForExit(600000)) {
        $process.Kill()
        throw "Unity timed out. See $log"
    }
    if ($process.ExitCode -ne 0) { throw "Unity exit $($process.ExitCode). See $log" }
    return $log
}

$null = Invoke-Unity 'importar' @('-quit')
$testArgs = @('-executeMethod', 'VerificarPerfilEjercicio.Ejecutar', '-mocapPerfilTest')
foreach ($phase in @('perfiles', 'reinicio')) {
    $arguments = $testArgs
    if ($phase -eq 'reinicio') { $arguments += '-mocapPerfilReabrir' }
    $log = Invoke-Unity $phase $arguments
    if (-not (Select-String -Path $log -Pattern '\[H-009\] PASS flujo de perfiles' -Quiet)) {
        throw "Missing H-009 PASS in $log"
    }
    Write-Host "[H-009] PASS $phase"
}
