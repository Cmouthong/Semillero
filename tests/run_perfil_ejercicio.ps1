[CmdletBinding()]
param(
    [string]$UnityEditorPath = "$env:ProgramFiles\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe",
    [string]$PythonPath,
    [string]$AuxiliarAnterior,
    [switch]$VerificarOverlayInicio,
    [switch]$VerificarOverlayCaptura,
    [switch]$VerificarOverlayComparacion,
    [switch]$OmitirMontaje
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

# The fixture registers the test transport before scene load; Conexion.cs is used as copied.
Copy-Item (Join-Path $PSScriptRoot 'PuertoSerieSimulado.cs') (Join-Path $project 'Assets\Scripts\PuertoSerieSimulado.cs')
Copy-Item (Join-Path $PSScriptRoot 'VerificarDecodificadorTelemetria.cs') (Join-Path $project 'Assets\Scripts\VerificarDecodificadorTelemetria.cs')
Copy-Item (Join-Path $PSScriptRoot 'VerificarContinuidadToma.cs') (Join-Path $project 'Assets\Scripts\VerificarContinuidadToma.cs')
Copy-Item (Join-Path $PSScriptRoot 'VerificarPoliticaIntervaloMuestra.cs') (Join-Path $project 'Assets\Scripts\VerificarPoliticaIntervaloMuestra.cs')
Copy-Item (Join-Path $PSScriptRoot 'VerificarIntervalosSesionesLargas.cs') (Join-Path $project 'Assets\Scripts\VerificarIntervalosSesionesLargas.cs')
Copy-Item (Join-Path $PSScriptRoot 'VerificarPresentacionSensores.cs') (Join-Path $project 'Assets\Scripts\VerificarPresentacionSensores.cs')
Copy-Item (Join-Path $PSScriptRoot 'VerificarTrabajoComparacion.cs') (Join-Path $project 'Assets\Scripts\VerificarTrabajoComparacion.cs')

# The CSV path is tested in headless mode without frame rendering or video encoding.
$video = Join-Path $project 'Assets\Scripts\GrabadorVideoMoCap.cs'
$content = [IO.File]::ReadAllText($video)
$pattern = 'void IniciarGrabacionVideo\(string timestamp = null\)\s*\{'
if ([regex]::Matches($content, $pattern).Count -ne 1) { throw 'Expected one video-start method.' }
$content = $content -replace $pattern, '$0
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mocapPerfilTest") >= 0) return;'
$pattern = 'void FinalizarVideo\(string idSesion\)\s*\{'
if ([regex]::Matches($content, $pattern).Count -ne 1) { throw 'Expected one video-finalization method.' }
$content = $content -replace $pattern, '$0
        GuardadoCsvSimulado.IdVideo = idSesion;'
[IO.File]::WriteAllText($video, $content, $utf8)

# Pause or fail the CSV worker after it closes the temporary file, before File.Move.
$csv = Join-Path $project 'Assets\Scripts\GrabadorDatosCSV.cs'
$content = [IO.File]::ReadAllText($csv)
$pattern = 'pendiente\.Escribir\(salida\);'
if ([regex]::Matches($content, $pattern).Count -ne 1) { throw 'Expected one CSV write.' }
$content = $content -replace $pattern, '$0
            GuardadoCsvSimulado.AntesDePublicar(temporal);'
[IO.File]::WriteAllText($csv, $content, $utf8)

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
Copy-Item (Join-Path $PSScriptRoot 'VerificarVistaCaptura.cs') (Join-Path $project 'Assets\Editor\VerificarVistaCaptura.cs')
Copy-Item (Join-Path $PSScriptRoot 'VerificarVistaComparacion.cs') (Join-Path $project 'Assets\Editor\VerificarVistaComparacion.cs')
if ($PythonPath) { $env:PYTHONPATH = (@($PythonPath, $env:PYTHONPATH) | Where-Object { $_ }) -join ';' }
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

function Invoke-OverlayUnity([string[]]$arguments) {
    # A closed editor can leave scene-recovery state that opens a modal on the next inactive desktop.
    $temp = Join-Path $project 'Temp'
    if (Test-Path $temp) {
        Move-Item -LiteralPath $temp -Destination (Join-Path $scratch ("Temp-" + [Guid]::NewGuid().ToString('N')))
    }
    & (Join-Path $PSScriptRoot 'Invoke-UnityDesktop.ps1') -UnityEditorPath $UnityEditorPath -Arguments $arguments -TimeoutMs 220000
}

$null = Invoke-Unity 'importar' @('-quit')
$log = Invoke-Unity 'telemetria' @('-executeMethod', 'VerificarDecodificadorTelemetria.Ejecutar', '-quit')
if (-not (Select-String -Path $log -Pattern '[H-032] PASS decodificacion' -SimpleMatch -Quiet)) {
    throw "Missing H-032 PASS in $log"
}
Write-Host '[H-032] PASS decodificacion'
$log = Invoke-Unity 'continuidad-toma' @('-executeMethod', 'VerificarContinuidadToma.Ejecutar', '-quit')
if (-not (Select-String -Path $log -Pattern '[H-037] PASS continuidad de la toma' -SimpleMatch -Quiet)) {
    throw "Missing H-037 PASS in $log"
}
Write-Host '[H-037] PASS continuidad de la toma'
$log = Invoke-Unity 'intervalo-muestra' @('-executeMethod', 'VerificarPoliticaIntervaloMuestra.Ejecutar', '-quit')
if (-not (Select-String -Path $log -Pattern '[H-040] PASS politica de intervalo sin escena' -SimpleMatch -Quiet)) {
    throw "Missing H-040 PASS in $log"
}
Write-Host '[H-040] PASS politica de intervalo sin escena'
$log = Invoke-Unity 'intervalos-largos' @('-executeMethod', 'VerificarIntervalosSesionesLargas.Ejecutar', '-quit')
if (-not (Select-String -Path $log -Pattern '[H-040] PASS intervalos de sesiones largas' -SimpleMatch -Quiet)) {
    throw "Missing H-040 intervalos PASS in $log"
}
Write-Host '[H-040] PASS intervalos de sesiones largas'
$log = Invoke-Unity 'presentacion-sensores' @('-executeMethod', 'VerificarPresentacionSensores.Ejecutar', '-quit')
if (-not (Select-String -Path $log -Pattern '[H-041] PASS estado y detalle sin escena' -SimpleMatch -Quiet)) {
    throw "Missing H-041 PASS in $log"
}
Write-Host '[H-041] PASS estado y detalle sin escena'
$log = Invoke-Unity 'trabajo-comparacion' @('-executeMethod', 'VerificarTrabajoComparacion.Ejecutar', '-quit')
if (-not (Select-String -Path $log -Pattern '[H-033] PASS orquestacion DTW' -SimpleMatch -Quiet) -or
    -not (Select-String -Path $log -Pattern '[H-043] PASS lector' -SimpleMatch -Quiet)) {
    throw "Missing DTW or result reader PASS in $log"
}
Write-Host '[H-033] PASS orquestacion DTW'
$testArgs = @('-executeMethod', 'VerificarPerfilEjercicio.Ejecutar', '-mocapPerfilTest')
if ($OmitirMontaje) { $testArgs += '-mocapOmitirMontaje' }
foreach ($phase in @('perfiles', 'reinicio')) {
    $arguments = $testArgs
    if ($phase -eq 'reinicio') { $arguments += '-mocapPerfilReabrir' }
    $log = Invoke-Unity $phase $arguments
    if (-not (Select-String -Path $log -Pattern '\[H-009\] PASS flujo de perfiles' -Quiet)) {
        throw "Missing H-009 PASS in $log"
    }
    if ($phase -eq 'perfiles' -and -not (Select-String -Path $log -Pattern '\[H-029\] PASS' -Quiet)) {
        throw "Missing H-029 PASS in $log"
    }
    Write-Host "[H-009] PASS $phase"
}

if ($VerificarOverlayInicio) {
    # Batch mode has a fixed 640x480 game surface. Use a Game View on a separate, inactive desktop.
    foreach ($size in @('640x480', '1536x864', '3840x1080')) {
        $log = Join-Path $scratch "overlay-$size.log"
        $arguments = @('-force-d3d11', '-projectPath', "`"$project`"", '-logFile', "`"$log`"") +
            $testArgs + @('-mocapInicioOverlay', $size)
        $code = Invoke-OverlayUnity $arguments
        if ($code -ne 0 -or -not (Select-String -Path $log -Pattern "[H-021] PASS Overlay $size" -SimpleMatch -Quiet) -or
            -not (Select-String -Path $log -Pattern "[H-044] PASS teclado $size" -SimpleMatch -Quiet)) {
            throw "Overlay $size failed (Unity exit $code). See $log"
        }
        Write-Host "[H-021] PASS Overlay $size"
    }
}

if ($VerificarOverlayCaptura) {
    foreach ($size in @('640x480', '1536x864', '3840x1080')) {
        $log = Join-Path $scratch "captura-$size.log"
        $arguments = @('-force-d3d11', '-projectPath', "`"$project`"", '-logFile', "`"$log`"") +
            $testArgs + @('-mocapCapturaOverlay', $size)
        $code = Invoke-OverlayUnity $arguments
        if ($code -ne 0 -or -not (Select-String -Path $log -Pattern "[H-022] PASS Overlay $size" -SimpleMatch -Quiet) -or
            -not (Select-String -Path $log -Pattern "[H-023] PASS Connection $size" -SimpleMatch -Quiet) -or
            -not (Select-String -Path $log -Pattern "[H-038] PASS Captura $size" -SimpleMatch -Quiet) -or
            -not (Select-String -Path $log -Pattern "[H-041] PASS tarjeta y detalle $size" -SimpleMatch -Quiet) -or
            -not (Select-String -Path $log -Pattern "[H-042] PASS precarga desde Captura $size" -SimpleMatch -Quiet) -or
            @(Select-String -Path $log -Pattern "[H-044] PASS teclado $size" -SimpleMatch).Count -lt 3 -or
            (-not $OmitirMontaje -and -not (Select-String -Path $log -Pattern "[H-025] PASS Captura $size" -SimpleMatch -Quiet))) {
            throw "Captura Overlay $size failed (Unity exit $code). See $log"
        }
        Write-Host "[H-022] PASS Overlay $size"
        Write-Host "[H-023] PASS Connection $size"
        Write-Host "[H-038] PASS Captura $size"
        Write-Host "[H-041] PASS tarjeta y detalle $size"
        Write-Host "[H-042] PASS precarga desde Captura $size"
        if (-not $OmitirMontaje) { Write-Host "[H-025] PASS Captura $size" }
    }
}

if ($VerificarOverlayComparacion) {
    $fixture = Join-Path $scratch 'auxiliar'
    $env:MOCAP_H024_FIXTURE = Join-Path $fixture 'analizador_mocap_dtw.exe'
    $env:MOCAP_H024_EVIDENCIA = $scratch
    $env:MOCAP_H043_AUXILIAR = if ($AuxiliarAnterior) { (Resolve-Path -LiteralPath $AuxiliarAnterior).Path }
    $logEmpaquetado = Join-Path $scratch 'auxiliar.log'
    $python = (Get-Command python.exe -CommandType Application).Source
    $empaquetador = Start-Process $python -WorkingDirectory $scratch -ArgumentList @('-m', 'PyInstaller', '--onefile',
        '--name', 'analizador_mocap_dtw', '--distpath', "`"$fixture`"",
        "`"$(Join-Path $PSScriptRoot 'analizador_h024_lento.py')`"") -PassThru `
        -RedirectStandardError $logEmpaquetado -RedirectStandardOutput (Join-Path $scratch 'auxiliar-stdout.log')
    # Windows PowerShell puede perder ExitCode si no abre el handle antes de esperar.
    $null = $empaquetador.Handle
    $empaquetador.WaitForExit()
    if ($empaquetador.ExitCode -ne 0 -or -not (Test-Path $env:MOCAP_H024_FIXTURE)) {
        throw "Could not build H-024 onefile fixture. See $logEmpaquetado"
    }

    foreach ($size in @('640x480', '1536x864', '3840x1080')) {
        $log = Join-Path $scratch "comparacion-$size.log"
        $arguments = @('-force-d3d11', '-projectPath', "`"$project`"", '-logFile', "`"$log`"") +
            $testArgs + @('-mocapComparacionOverlay', $size)
        $code = Invoke-OverlayUnity $arguments
        if ($code -ne 0 -or -not (Select-String -Path $log -Pattern "[H-024] PASS Overlay $size" -SimpleMatch -Quiet) -or
            -not (Select-String -Path $log -Pattern "[H-042] PASS archivos $size" -SimpleMatch -Quiet) -or
            -not (Select-String -Path $log -Pattern "[H-043] PASS resumen $size" -SimpleMatch -Quiet) -or
            @(Select-String -Path $log -Pattern "[H-044] PASS teclado $size" -SimpleMatch).Count -lt 2 -or
            ($size -eq '640x480' -and (
                -not (Select-String -Path $log -Pattern '[H-043] PASS duraciones cortas' -SimpleMatch -Quiet) -or
                ($AuxiliarAnterior -and
                    -not (Select-String -Path $log -Pattern '[H-043] PASS auxiliar anterior' -SimpleMatch -Quiet))))) {
            throw "Comparacion Overlay $size failed (Unity exit $code). See $log"
        }
        Write-Host "[H-024] PASS Overlay $size"
        Write-Host "[H-042] PASS archivos $size"
        Write-Host "[H-043] PASS resumen $size"
    }
}
