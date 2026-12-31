[CmdletBinding()]
param(
    [string]$UnityEditorPath = "$env:ProgramFiles\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe",
    [string]$PythonPath,
    [string]$AuxiliarAnterior,
    [switch]$VerificarOverlayInicio,
    [switch]$VerificarOverlayCaptura,
    [switch]$VerificarOverlayComparacion,
    [switch]$OmitirMontaje,
    [switch]$VerificarVariante,
    [string]$AuxiliarActual,
    [switch]$VerificarHistorial,
    [switch]$VerificarGuiaAngular,
    [switch]$VerificarPreferencias,
    [switch]$VerificarContinuidad
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$id = [Guid]::NewGuid().ToString('N').Substring(0, 8)
$banco = if ($VerificarContinuidad) { 'H080' } elseif ($VerificarPreferencias) { 'H067' } elseif ($VerificarGuiaAngular) { 'H065' } elseif ($VerificarHistorial) { 'H064' } elseif ($VerificarVariante) { 'H045' } else { 'H009' }
$scratch = Join-Path $env:LOCALAPPDATA "Temp\opencode\$banco-$id"
$project = Join-Path $scratch 'Proyecto MoCap'
$product = "MoCapHarnessH009_$id"
New-Item $project -ItemType Directory | Out-Null
Write-Host "[$banco] Working copy and logs: $scratch"

$utf8 = New-Object System.Text.UTF8Encoding($false)

function Initialize-Banco {
    $source = Join-Path $root 'Tesis Unity'
    if ($VerificarPreferencias) {
        # Use Unity's actual store without importing scenes, packages or the Avatar.
        New-Item (Join-Path $project 'ProjectSettings'), (Join-Path $project 'Packages'),
            (Join-Path $project 'Assets\Scripts') -ItemType Directory -Force | Out-Null
        Copy-Item (Join-Path $source 'ProjectSettings\ProjectSettings.asset'),
            (Join-Path $source 'ProjectSettings\ProjectVersion.txt') (Join-Path $project 'ProjectSettings')
        [IO.File]::WriteAllText((Join-Path $project 'Packages\manifest.json'),
            '{"dependencies":{"com.unity.modules.animation":"1.0.0"}}', $utf8)
        foreach ($script in @('PreferenciasMoCap.cs', 'SensorConfig.cs', 'ReglasPerfilEjercicio.cs', 'ContratoSesion.cs')) {
            Copy-Item (Join-Path $source "Assets\Scripts\$script") (Join-Path $project 'Assets\Scripts')
        }
        Copy-Item (Join-Path $PSScriptRoot 'VerificarPreferenciasMoCap.cs') (Join-Path $project 'Assets\Scripts')
    }
    else {
        # Preserve ignored third-party assets needed by the Avatar and import from scratch.
        foreach ($directory in @('Assets', 'Packages', 'ProjectSettings', 'codigos python')) {
            & robocopy (Join-Path $source $directory) (Join-Path $project $directory) /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP /XF analizador_mocap_dtw.exe BorradorSesion.unity BorradorSesion.unity.meta Untitled.unity Untitled.unity.meta
            if ($LASTEXITCODE -gt 7) { throw "robocopy failed: $LASTEXITCODE ($directory)" }
        }
    }

    $settings = Join-Path $project 'ProjectSettings\ProjectSettings.asset'
    $yaml = [IO.File]::ReadAllText($settings) -replace '(?m)^  companyName: .*$', '  companyName: MoCapHarness'
    $yaml = $yaml -replace '(?m)^  productName: .*$', "  productName: $product"
    [IO.File]::WriteAllText($settings, $yaml, $utf8)
    if ($VerificarPreferencias) { return }

    Copy-Item (Join-Path $PSScriptRoot 'PuertoSerieSimulado.cs') (Join-Path $project 'Assets\Scripts\PuertoSerieSimulado.cs')
    Copy-Item (Join-Path $PSScriptRoot 'DiagnosticoSerieSimulado.cs') (Join-Path $project 'Assets\Scripts\DiagnosticoSerieSimulado.cs')
    Copy-Item (Join-Path $PSScriptRoot 'VerificarHistorial.cs') (Join-Path $project 'Assets\Scripts\VerificarHistorial.cs')
    foreach ($script in @('VerificarPerfilEjercicio.cs', 'VerificarMontajeFijo.cs', 'VerificarBrazoDerecho.cs', 'VerificarVarianteH045.cs',
            'VerificarVistaCaptura.cs', 'VerificarVistaComparacion.cs', 'VerificarVistaHistorial.cs', 'VerificarGuiaAngular.cs')) {
        Copy-Item (Join-Path $PSScriptRoot $script) (Join-Path $project "Assets\Editor\$script")
    }
}

function Invoke-Unity([string]$name, [string[]]$extra) {
    $log = Join-Path $scratch "$name.log"
    $arguments = @('-batchmode', '-nographics', '-projectPath', "`"$project`"", '-logFile', "`"$log`"") + $extra
    $process = Start-Process $UnityEditorPath -ArgumentList $arguments -PassThru
    $null = $process.Handle
    if (-not $process.WaitForExit(600000)) {
        # Bee and IL Post Processing can keep the isolated Library locked.
        & taskkill.exe /PID $process.Id /T /F 2>$null | Out-Null
        if (-not $process.HasExited) { $process.Kill() }
        $process.WaitForExit()
        throw "Unity timed out. See $log"
    }
    if ($process.ExitCode -ne 0) { throw "Unity exit $($process.ExitCode). See $log" }
    return $log
}

$previousPythonPath = $env:PYTHONPATH
$previousBackend = $env:MPLBACKEND
if ($PythonPath) { $env:PYTHONPATH = (@($PythonPath, $env:PYTHONPATH) | Where-Object { $_ }) -join ';' }
$env:MPLBACKEND = 'Agg'

function Invoke-OverlayUnity([string[]]$arguments) {
    # A closed editor can leave scene-recovery state that opens a modal on the next inactive desktop.
    $temp = Join-Path $project 'Temp'
    if (Test-Path $temp) {
        $dest = if ($VerificarHistorial -or $VerificarGuiaAngular) { $project } else { $scratch }
        Move-Item -LiteralPath $temp -Destination (Join-Path $dest ("Temp-" + [Guid]::NewGuid().ToString('N')))
    }
    & (Join-Path $PSScriptRoot 'Invoke-UnityDesktop.ps1') -UnityEditorPath $UnityEditorPath -Arguments $arguments -TimeoutMs 220000
}

function Disable-BancoVideo {
    $video = Join-Path $project 'Assets\Scripts\GrabadorVideoMoCap.cs'
    $content = [IO.File]::ReadAllText($video)
    $pattern = 'void IniciarGrabacionVideo\(string timestamp = null\)\s*\{'
    if ([regex]::Matches($content, $pattern).Count -ne 1) { throw 'Expected one video-start method.' }
    $content = $content -replace $pattern, '$0
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mocapPerfilTest") >= 0) return;'
    [IO.File]::WriteAllText($video, $content, $utf8)
}

function Instrumentar-GuardadoCsv {
    # Fail after closing the continuity file but before publishing the CSV.
    $csv = Join-Path $project 'Assets\Scripts\GrabadorDatosCSV.cs'
    $content = [IO.File]::ReadAllText($csv)
    $pattern = 'File\.Move\(temporal, ruta\);'
    if ([regex]::Matches($content, $pattern).Count -ne 1) { throw 'Expected one CSV publish.' }
    $content = $content -replace $pattern, 'GuardadoCsvSimulado.AntesDePublicar(temporal, ruta, continuidad);
                    $0'
    $pattern = 'File\.Move\(temporal, destino\);'
    if ([regex]::Matches($content, $pattern).Count -ne 1) { throw 'Expected one diagnostic publish.' }
    $content = $content -replace $pattern, 'GuardadoCsvSimulado.AntesDePublicarDiagnostico(destino);
            $0'
    [IO.File]::WriteAllText($csv, $content, $utf8)
}

if ($VerificarVariante -or $VerificarHistorial -or $VerificarGuiaAngular -or $VerificarPreferencias -or $VerificarContinuidad) {
    $previousMplConfig = $env:MPLCONFIGDIR
    try {
        if ($VerificarOverlayInicio -or $VerificarOverlayCaptura -or $VerificarOverlayComparacion -or
            (@(@($VerificarVariante, $VerificarHistorial, $VerificarGuiaAngular, $VerificarPreferencias, $VerificarContinuidad) | Where-Object { $_ }).Count -gt 1)) {
            throw 'Run variant, history, angular guide, preferences, continuity and general overlays separately.'
        }
        Initialize-Banco
        $env:MPLCONFIGDIR = Join-Path $project '.matplotlib'
        if ($VerificarContinuidad) {
            Disable-BancoVideo
            Instrumentar-GuardadoCsv
            Copy-Item (Join-Path $PSScriptRoot 'VerificarTrabajoComparacion.cs') (Join-Path $project 'Assets\Scripts')
            $env:MOCAP_H080_AUXILIAR = Join-Path $project 'AuxiliarProtocoloH080.exe'
            Add-Type -OutputAssembly $env:MOCAP_H080_AUXILIAR -OutputType ConsoleApplication -TypeDefinition @'
using System;
public static class AuxiliarProtocoloH080
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);
        string modo = Environment.GetEnvironmentVariable("MOCAP_H080_AUX_MODO");
        if (args.Length == 4 && args[0] == "--continuidad-v1")
        {
            if (modo == "legado")
            {
                Console.WriteLine("Error: la sesi\u00f3n evaluada contiene \u00e1ngulos no num\u00e9ricos.");
                return 1;
            }
            Console.WriteLine("__SINCO_CONTINUIDAD_V1__");
            if (modo == "sin_datos")
            {
                Console.WriteLine("Error: No hay series biomec\u00e1nicas comunes con muestras observadas en ambos CSV.");
                return 1;
            }
        }
        Console.WriteLine("__JSON_DATA__:{\"similitud\":78,\"importancias\":{\"Codo_Izq(deg)\":78}}");
        return 0;
    }
}
'@
            $null = Invoke-Unity 'importar' @('-quit')
            $protocolo = Invoke-Unity 'protocolo-comparacion' @('-executeMethod', 'VerificarTrabajoComparacion.Ejecutar', '-quit')
            if (-not (Select-String -Path $protocolo -Pattern '[H-080] PASS protocolo auxiliar' -SimpleMatch -Quiet)) {
                throw "Missing comparison protocol PASS in $protocolo"
            }
            $log = Invoke-Unity 'continuidad' @('-executeMethod', 'VerificarPerfilEjercicio.Ejecutar', '-mocapPerfilTest', '-mocapH080')
            foreach ($marca in @('[H-080] PASS 1 ', '[H-080] PASS 3 ', '[H-080] PASS 6 ',
                    '[H-080] PASS limites', '[H-080] PASS arranque tardio', '[H-080] PASS reintento', '[H-080] PASS Resultados')) {
                if (-not (Select-String -Path $log -Pattern $marca -SimpleMatch -Quiet)) { throw "Missing $marca in $log" }
                Write-Host $marca
            }
            return
        }
        if ($VerificarPreferencias) {
            $argumentos = @('-executeMethod', 'VerificarPreferenciasMoCap.Ejecutar', '-quit')
            foreach ($fase in @('preferencias', 'reinicio')) {
                $log = if ($fase -eq 'preferencias') { Invoke-Unity $fase $argumentos }
                    else { Invoke-Unity $fase ($argumentos + '-mocapPreferenciasReabrir') }
                $marca = "[H-067] PASS $fase"
                if (!(Select-String -LiteralPath $log -Pattern $marca -SimpleMatch -Quiet)) {
                    throw "Missing $marca in $log"
                }
                Write-Host $marca
            }
            return
        }
        if ($VerificarHistorial -or $VerificarGuiaAngular) {
            if ($VerificarGuiaAngular) { Disable-BancoVideo }
            $recorrido = if ($VerificarGuiaAngular) { 'guia-angular' } else { 'historial' }
            $argRecorrido = if ($VerificarGuiaAngular) { '-mocapGuiaAngular' } else { '-mocapHistorial' }
            $marca = if ($VerificarGuiaAngular) { '[H-065] PASS Guia angular' } else { '[H-064] PASS Historial' }
            # No search database exists in the new copy. Avoid indexing it on Editor startup.
            $userSettings = Join-Path $project 'UserSettings'
            New-Item $userSettings -ItemType Directory -Force | Out-Null
            [IO.File]::WriteAllText((Join-Path $userSettings 'Search.settings'), "indexOnEditorStartup = false`n", $utf8)
            $exception = '^\s*(?:[\w.]+Exception|Exception):'
            $import = Invoke-Unity 'importar' @('-quit')
            if (Select-String -LiteralPath $import -Pattern $exception -Quiet) { throw "Exception in $import" }
            foreach ($size in @('640x480', '1536x864', '3840x1080')) {
                $log = Join-Path $scratch "$recorrido-$size.log"
                $arguments = @('-force-d3d11', '-projectPath', "`"$project`"", '-logFile', "`"$log`"",
                    '-executeMethod', 'VerificarPerfilEjercicio.Ejecutar', '-mocapPerfilTest', $argRecorrido,
                    '-mocapInicioOverlay', $size)
                $code = Invoke-OverlayUnity $arguments
                if ($code -ne 0 -or (Select-String -LiteralPath $log -Pattern $exception -Quiet) -or
                    !(Select-String -LiteralPath $log -Pattern "$marca $size" -SimpleMatch -Quiet -Encoding UTF8)) {
                    throw "$recorrido $size failed (Unity exit $code). See $log"
                }
                Write-Host "$marca $size"
            }
            return
        }
        Copy-Item (Join-Path $PSScriptRoot 'fixtures\h045\*') (Join-Path $project 'Assets\Resources\PerfilesEjercicio')
        $null = Invoke-Unity 'importar' @('-quit')
        $argsH045 = @('-executeMethod', 'VerificarPerfilEjercicio.Ejecutar', '-mocapPerfilTest', '-mocapVarianteH045')
        $log = Invoke-Unity 'variante' $argsH045
        foreach ($marker in @('[H-045] PASS Inicio y Captura', '[H-045] PASS Resultados DTW', '[H-045] PASS manual y navegacion')) {
            if (-not (Select-String -LiteralPath $log -Pattern $marker -SimpleMatch -Quiet -Encoding UTF8)) {
                throw "Missing $marker in $log"
            }
        }
        $log = Invoke-Unity 'variante-reinicio' ($argsH045 + '-mocapReabrirH045')
        if (-not (Select-String -LiteralPath $log -Pattern '[H-045] PASS reinicio' -SimpleMatch -Quiet)) {
            throw "Missing H-045 restart PASS in $log"
        }
        Write-Host '[H-045] PASS variante, DTW, manual y reinicio'
    }
    finally {
        $env:PYTHONPATH = $previousPythonPath
        $env:MPLBACKEND = $previousBackend
        $env:MPLCONFIGDIR = $previousMplConfig
        if ($VerificarContinuidad) {
            Remove-Item Env:MOCAP_H080_AUXILIAR -ErrorAction SilentlyContinue
            $registros = Join-Path $project 'Registros_MoCap'
            if (Test-Path -LiteralPath $registros) { Move-Item -LiteralPath $registros -Destination $scratch }
        }
        # PackageCache can contain paths longer than MAX_PATH.
        if ([IO.Directory]::Exists($project)) { [IO.Directory]::Delete(('\\?\' + $project), $true) }
        foreach ($path in @("HKCU:\Software\MoCapHarness\$product",
                "HKCU:\Software\Unity\UnityEditor\MoCapHarness\$product",
                "$env:USERPROFILE\AppData\LocalLow\MoCapHarness\$product",
                "$env:LOCALAPPDATA\Temp\MoCapHarness\$product")) {
            if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force }
        }
        Write-Host "[$banco] Isolated project and preferences removed. Evidence: $scratch"
    }
    return
}

Initialize-Banco
Copy-Item (Join-Path $PSScriptRoot 'VerificarDecodificadorTelemetria.cs') (Join-Path $project 'Assets\Scripts\VerificarDecodificadorTelemetria.cs')
Copy-Item (Join-Path $PSScriptRoot 'VerificarContinuidadToma.cs') (Join-Path $project 'Assets\Scripts\VerificarContinuidadToma.cs')
Copy-Item (Join-Path $PSScriptRoot 'VerificarPoliticaIntervaloMuestra.cs') (Join-Path $project 'Assets\Scripts\VerificarPoliticaIntervaloMuestra.cs')
Copy-Item (Join-Path $PSScriptRoot 'VerificarIntervalosSesionesLargas.cs') (Join-Path $project 'Assets\Scripts\VerificarIntervalosSesionesLargas.cs')
Copy-Item (Join-Path $PSScriptRoot 'VerificarPresentacionSensores.cs') (Join-Path $project 'Assets\Scripts\VerificarPresentacionSensores.cs')
Copy-Item (Join-Path $PSScriptRoot 'VerificarTrabajoComparacion.cs') (Join-Path $project 'Assets\Scripts\VerificarTrabajoComparacion.cs')

# The CSV path is tested in headless mode without frame rendering or video encoding.
Disable-BancoVideo
$video = Join-Path $project 'Assets\Scripts\GrabadorVideoMoCap.cs'
$content = [IO.File]::ReadAllText($video)
$pattern = 'void FinalizarVideo\(string idSesion\)\s*\{'
if ([regex]::Matches($content, $pattern).Count -ne 1) { throw 'Expected one video-finalization method.' }
$content = $content -replace $pattern, '$0
        GuardadoCsvSimulado.IdVideo = idSesion;'
[IO.File]::WriteAllText($video, $content, $utf8)

Instrumentar-GuardadoCsv

# Feed the native selector's result to the normal scene callbacks without opening a modal in batch mode.
$comparator = Join-Path $project 'Assets\Scripts\ComparadorSesionesMoCap.cs'
$content = [IO.File]::ReadAllText($comparator)
$pattern = 'string OpenFileDialogWin32\(string titulo, string carpetaInicial\)\s*\{'
if ([regex]::Matches($content, $pattern).Count -ne 1) { throw 'Expected one file-dialog method.' }
$content = $content -replace $pattern, '$0
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mocapPerfilTest") >= 0)
            return System.Environment.GetEnvironmentVariable("MOCAP_TEST_CSV");'
[IO.File]::WriteAllText($comparator, $content, $utf8)

$null = Invoke-Unity 'importar' @('-quit')
$log = Invoke-Unity 'telemetria' @('-executeMethod', 'VerificarDecodificadorTelemetria.Ejecutar', '-quit')
if (-not (Select-String -Path $log -Pattern '[H-032] PASS decodificacion' -SimpleMatch -Quiet)) {
    throw "Missing H-032 PASS in $log"
}
Write-Host '[H-032] PASS decodificacion'
$log = Invoke-Unity 'continuidad-toma' @('-executeMethod', 'VerificarContinuidadToma.Ejecutar', '-quit')
if (-not (Select-String -Path $log -Pattern '[H-080] PASS continuidad de la toma' -SimpleMatch -Quiet)) {
    throw "Missing H-080 PASS in $log"
}
Write-Host '[H-080] PASS continuidad de la toma'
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
    -not (Select-String -Path $log -Pattern '[H-043] PASS lector' -SimpleMatch -Quiet) -or
    -not (Select-String -Path $log -Pattern '[H-062] PASS lector' -SimpleMatch -Quiet) -or
    -not (Select-String -Path $log -Pattern '[H-062] PASS respaldo' -SimpleMatch -Quiet) -or
    -not (Select-String -Path $log -Pattern '[H-063] PASS lector' -SimpleMatch -Quiet) -or
    -not (Select-String -Path $log -Pattern '[H-063] PASS respaldo' -SimpleMatch -Quiet)) {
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
    if ($phase -eq 'perfiles') {
        if (-not (Select-String -Path $log -Pattern '[H-078] PASS mapa fijo' -SimpleMatch -Quiet)) {
            throw "Missing H-078 PASS in $log"
        }
        if (-not (Select-String -Path $log -Pattern '[H-079] PASS brazo derecho' -SimpleMatch -Quiet)) {
            throw "Missing H-079 PASS in $log"
        }
        foreach ($case in @('nominal', 'perdida selectiva', 'sin archivos', 'fallo auxiliar', 'reintento y colisiones', 'handoff exacto')) {
            if (-not (Select-String -Path $log -Pattern "[H-053] PASS $case" -SimpleMatch -Quiet)) {
                throw "Missing H-053 PASS $case in $log"
            }
        }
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
            -not (Select-String -Path $log -Pattern "[H-044] PASS teclado $size" -SimpleMatch -Quiet) -or
            -not (Select-String -Path $log -Pattern "[H-046] PASS Inicio" -SimpleMatch -Quiet)) {
            throw "Overlay $size failed (Unity exit $code). See $log"
        }
        Write-Host "[H-021] PASS Overlay $size"
        Write-Host "[H-046] PASS Inicio y seleccion $size"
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
            -not (Select-String -Path $log -Pattern "[H-051] PASS perfil parcial $size" -SimpleMatch -Quiet) -or
            @(Select-String -Path $log -Pattern "[H-044] PASS teclado $size" -SimpleMatch).Count -lt 3 -or
            (-not $OmitirMontaje -and -not (Select-String -Path $log -Pattern "[H-025] PASS Captura $size" -SimpleMatch -Quiet))) {
            throw "Captura Overlay $size failed (Unity exit $code). See $log"
        }
        Write-Host "[H-022] PASS Overlay $size"
        Write-Host "[H-023] PASS Connection $size"
        Write-Host "[H-038] PASS Captura $size"
        Write-Host "[H-041] PASS tarjeta y detalle $size"
        Write-Host "[H-042] PASS precarga desde Captura $size"
        Write-Host "[H-051] PASS perfil parcial $size"
        if (-not $OmitirMontaje) { Write-Host "[H-025] PASS Captura $size" }
    }
}

if ($VerificarOverlayComparacion) {
    $fixture = Join-Path $scratch 'auxiliar'
    $env:MOCAP_H024_FIXTURE = Join-Path $fixture 'analizador_mocap_dtw.exe'
    $env:MOCAP_H024_EVIDENCIA = $scratch
    $env:MOCAP_H043_AUXILIAR = if ($AuxiliarAnterior) { (Resolve-Path -LiteralPath $AuxiliarAnterior).Path }
    $env:MOCAP_H062_AUXILIAR = if ($AuxiliarActual) { (Resolve-Path -LiteralPath $AuxiliarActual).Path }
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
            -not (Select-String -Path $log -Pattern "[H-066] PASS exportaci" -SimpleMatch -Quiet) -or
            -not (Test-Path -LiteralPath (Join-Path $scratch "informe-h066-parcial-$size.html")) -or
            -not (Test-Path -LiteralPath (Join-Path $scratch "informe-h066-salida-legada-$size.html")) -or
            @(Select-String -Path $log -Pattern "[H-044] PASS teclado $size" -SimpleMatch).Count -lt 2 -or
            ($size -eq '640x480' -and (
                 -not (Select-String -Path $log -Pattern '[H-043] PASS duraciones cortas' -SimpleMatch -Quiet) -or
                   -not (Select-String -Path $log -Pattern '[H-062] PASS Resultados' -SimpleMatch -Quiet) -or
                   -not (Select-String -Path $log -Pattern '[H-063] PASS Resultados respaldo Python' -SimpleMatch -Quiet) -or
                   -not (Select-String -Path $log -Pattern '[H-066] PASS fallo de escritura' -SimpleMatch -Quiet) -or
                   -not (Select-String -Path $log -Pattern '[H-066] PASS informe respaldo Python' -SimpleMatch -Quiet) -or
                   -not (Select-String -Path $log -Pattern '[H-066] PASS CSV legado sin tiempo' -SimpleMatch -Quiet) -or
                   -not (Select-String -Path $log -Pattern '[H-066] PASS demostraci' -SimpleMatch -Quiet) -or
                   ($AuxiliarActual -and
                       (-not (Select-String -Path $log -Pattern '[H-063] PASS Resultados auxiliar actual' -SimpleMatch -Quiet) -or
                        -not (Select-String -Path $log -Pattern '[H-066] PASS informe auxiliar actual' -SimpleMatch -Quiet))) -or
                  ($AuxiliarAnterior -and
                      -not (Select-String -Path $log -Pattern '[H-063] PASS auxiliar anterior' -SimpleMatch -Quiet))))) {
            throw "Comparacion Overlay $size failed (Unity exit $code). See $log"
        }
        Write-Host "[H-024] PASS Overlay $size"
        Write-Host "[H-042] PASS archivos $size"
        Write-Host "[H-043] PASS resumen $size"
        Write-Host "[H-066] PASS report export $size"
    }
}
