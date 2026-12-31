[CmdletBinding()]
param(
    [string]$Revision = 'HEAD',
    [switch]$IncluirArbolTrabajo,
    [switch]$ConCortes,
    [ValidateRange(1, 10)]
    [int]$Repeticiones = 2,
    [ValidateRange(5, 10)]
    [int]$CalentamientoSegundos = 5,
    [string]$UnityEditorPath = "$env:ProgramFiles\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe"
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$commit = & git -C $root rev-parse --verify "$Revision^{commit}"
if ($LASTEXITCODE -ne 0) { throw "Revision invalida: $Revision" }
$id = [Guid]::NewGuid().ToString('N').Substring(0, 8)
$scratch = Join-Path $env:LOCALAPPDATA "Temp\opencode\H039-$id"
$temporary = Join-Path $scratch 'temporal'
$project = Join-Path $temporary 'Tesis Unity'
$player = Join-Path $temporary 'Player\CapturaH039.exe'
$product = "SINCO_H039_$id"
$prefs = "HKCU:\Software\MoCapHarness\$product"
$data = Join-Path $env:USERPROFILE "AppData\LocalLow\MoCapHarness\$product"
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Invoke-Process([string]$path, [string[]]$arguments, [int]$timeout, [string]$log) {
    $process = Start-Process $path -ArgumentList $arguments -PassThru
    try {
        if (-not $process.WaitForExit($timeout)) { throw "Tiempo agotado: $log" }
        if ($process.ExitCode -ne 0) { throw "Salida $($process.ExitCode): $log" }
    } finally {
        if (-not $process.HasExited) {
            & taskkill.exe /PID $process.Id /T /F | Out-Null
            if (-not $process.HasExited) { $process.Kill() }
            $process.WaitForExit()
        }
        $process.Dispose()
    }
}

function Editar-Copia([string]$archivo, [string]$patron, [string]$reemplazo, [int]$cantidad = 1) {
    $contenido = [IO.File]::ReadAllText($archivo)
    if ([regex]::Matches($contenido, $patron).Count -ne $cantidad) {
        throw "Puntos de instrumentacion cambiaron: $archivo / $patron (se esperaban $cantidad)"
    }
    [IO.File]::WriteAllText($archivo, ($contenido -replace $patron, $reemplazo), $utf8)
}

New-Item $temporary -ItemType Directory | Out-Null
Write-Host "[H-039] Evidencia: $scratch"
try {
    $zip = Join-Path $temporary 'fuentes.zip'
    & git -C $root archive --format=zip "--output=$zip" $commit 'Tesis Unity/Assets' 'Tesis Unity/Packages' 'Tesis Unity/ProjectSettings'
    if ($LASTEXITCODE -ne 0) { throw 'git archive fallo.' }
    & tar.exe -xf $zip -C $temporary
    if ($LASTEXITCODE -ne 0) { throw 'Extraccion de fuentes fallo.' }
    if ($IncluirArbolTrabajo) {
        # Superpone los archivos de trabajo de Assets sobre la exportacion de la revision.
        # Excluye la escena borrador local, que no forma parte del ensayo.
        $assets = 'Tesis Unity/Assets'
        $modificados = @(& git -C $root diff --name-only $commit -- $assets)
        $nuevos = @(& git -C $root ls-files --others --exclude-standard -- $assets)
        $archivos = @($modificados + $nuevos |
            Where-Object { $_ -and $_ -notmatch '(^|/)BorradorSesion\.unity(\.meta)?$' } |
            Sort-Object -Unique)
        $lineas = New-Object System.Collections.Generic.List[string]
        $lineas.Add("revision=$commit")
        $lineas.Add('modo=arbol de trabajo (Tesis Unity/Assets)')
        $lineas.Add('excluidos=BorradorSesion.unity, BorradorSesion.unity.meta')
        $lineas.Add("git diff --stat $commit -- $assets")
        foreach ($linea in @(& git -C $root diff --stat $commit -- $assets)) { $lineas.Add($linea) }
        foreach ($rel in $archivos) {
            $origen = Join-Path $root $rel
            if (-not (Test-Path -LiteralPath $origen)) {
                $lineas.Add("ausente=$rel")
                continue
            }
            $destino = Join-Path $temporary $rel
            New-Item (Split-Path $destino) -ItemType Directory -Force | Out-Null
            Copy-Item -LiteralPath $origen -Destination $destino -Force
            $hash = (Get-FileHash -LiteralPath $origen -Algorithm SHA256).Hash
            $lineas.Add("superpuesto=$rel sha256=$hash")
        }
        [IO.File]::WriteAllLines((Join-Path $scratch 'arbol-trabajo.txt'), $lineas)
    }
    $avatar = 'Assets\Kevin Iglesias\Human Animations\Models\HumanM_Model.fbx'
    $avatarOrigen = Join-Path (Join-Path $root 'Tesis Unity') $avatar
    $avatarDestino = Join-Path $project $avatar
    New-Item (Split-Path $avatarDestino) -ItemType Directory -Force | Out-Null
    Copy-Item -LiteralPath $avatarOrigen, "$avatarOrigen.meta" -Destination (Split-Path $avatarDestino)
    $settings = Join-Path $project 'ProjectSettings\ProjectSettings.asset'
    Editar-Copia $settings '(?m)^  companyName: [^\r\n]*' '  companyName: MoCapHarness'
    Editar-Copia $settings '(?m)^  productName: [^\r\n]*' "  productName: $product"
    $scripts = Join-Path $project 'Assets\Scripts'
    Copy-Item "$PSScriptRoot\PuertoSerieSimulado.cs", "$PSScriptRoot\MedirCapturaH039.cs" -Destination $scripts
    Copy-Item "$PSScriptRoot\CompilarCapturaH039.cs" -Destination (Join-Path $project 'Assets\Editor')
    $conexion = Join-Path $scripts 'Conexion.cs'
    Editar-Copia $conexion 'string chunk = leer\(\);' '$0
                if (!string.IsNullOrEmpty(chunk)) MedirCapturaH039.Leida(chunk);'
    if ([IO.File]::ReadAllText($conexion).Contains('sesion.lineas.Enqueue((lineas[i], llegada));')) {
        Editar-Copia $conexion 'sesion\.lineas\.Enqueue\(\(lineas\[i\], llegada\)\);' '{
                            MedirCapturaH039.Encolada(lineas[i]);
                            $0
                        }'
        if ([IO.File]::ReadAllText($conexion).Contains('registroToma?.OmitirPose(omitida.Texto, omitida.Llegada, "saturacion");')) {
            Editar-Copia $conexion '(?m)^([ \t]*)registroToma\?\.OmitirPose\(omitida\.Texto, omitida\.Llegada, "saturacion"\);' '$0
$1MedirCapturaH039.DescartadaCola(omitida.Texto);'
        } else {
            Editar-Copia $conexion 'while \(sesion\.lineas\.Count > 50 && sesion\.lineas\.TryDequeue\(out _\)\)\s*descartes\.lineasPorSaturacion\+\+;' 'while (sesion.lineas.Count > 50 && sesion.lineas.TryDequeue(out var descartada))
                            {
                                descartes.lineasPorSaturacion++;
                                MedirCapturaH039.DescartadaCola(descartada.Texto);
                            }'
        }
        Editar-Copia $conexion 'try \{ ProcessData\(linea\.Texto\); \}' 'try
            {
                MedirCapturaH039.Procesada(linea.Texto);
                ProcessData(linea.Texto);
            }'
    } else {
        Editar-Copia $conexion 'sesion\.lineas\.Enqueue\(lineas\[i\]\);' '{
                            MedirCapturaH039.Encolada(lineas[i]);
                            sesion.lineas.Enqueue(lineas[i]);
                        }'
        Editar-Copia $conexion 'while \(sesion\.lineas\.Count > 50 && sesion\.lineas\.TryDequeue\(out _\)\)(?: \{ \}|\s*(descartes\.lineasPorSaturacion\+\+;))' 'while (sesion.lineas.Count > 50 && sesion.lineas.TryDequeue(out string descartada))
                            {
                                $1
                                MedirCapturaH039.DescartadaCola(descartada);
                            }'
        Editar-Copia $conexion '(?m)^([ \t]*)ProcessData\(linea\);' '$1{
            MedirCapturaH039.Procesada(linea);
            ProcessData(linea);
        }'
    }
    Editar-Copia $conexion 'if \(sensorData == null\)(?: |\s*\{\s*(descartes\.rechazosDecodificador\+\+;)\s*)return;(?(1)\s*\})' 'if (sensorData == null)
            {
                $1
                MedirCapturaH039.Rechazada(1);
                return;
            }'
    Editar-Copia $conexion 'if \(!float\.IsFinite\(norma\) \|\| norma <= 0f\)(?: |\s*\{\s*(descartes\.rechazosCuaternion\+\+;)\s*)return;(?(1)\s*\})' 'if (!float.IsFinite(norma) || norma <= 0f)
            {
                $1
                MedirCapturaH039.Rechazada(2);
                return;
            }'
    Editar-Copia $conexion '(?m)^( +ultimaTramaValida = Time\.time;)' '$1
            MedirCapturaH039.Aceptada(sensorData.mac);'
    Editar-Copia $conexion '(catch \(Exception ex\)\s*\{\s*(?:descartes\.excepcionesProcesamiento\+\+;\s*)?)(if \(Time\.time - lastParseErrorTime)' '$1MedirCapturaH039.Rechazada(3);
            $2'
    $huesos = Join-Path $scripts 'ControladorHuesosMoCap.cs'
    if ([IO.File]::ReadAllText($huesos).Contains('private void ActualizarPoseFija(')) {
        Editar-Copia $huesos '(?m)^([ \t]*)(?:ActualizarPoseFija\(bone, rotacion, vinculo\)|ActualizarRotacionHueso\(bone, datos, rotacion, vinculo\));' '$0
$1MedirCapturaH039.Aplicada(datos.mac, bone);' 2
    } else {
        Editar-Copia $huesos '(?m)^(\s*tActual\.rotation = .*;)' '$1
                MedirCapturaH039.Aplicada(datos.mac, bone);' 2
    }
    # Igual que la beta: sin MP4. El CSV y las escenas no se parchean.

    $environment = [ordered]@{
        revision = $commit
        arbol_trabajo = [bool]$IncluirArbolTrabajo
        cortes = [bool]$ConCortes
        repeticiones = $Repeticiones
        calentamiento_segundos = $CalentamientoSegundos
        powershell = $PSVersionTable.PSVersion.ToString()
        os = Get-CimInstance Win32_OperatingSystem | Select-Object Caption, Version, BuildNumber
        cpu = @(Get-CimInstance Win32_Processor | Select-Object Name, NumberOfCores, NumberOfLogicalProcessors)
        ram_bytes = (Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory
        video = @(Get-CimInstance Win32_VideoController | Select-Object Name, DriverVersion, CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate)
        power = (& powercfg /getactivescheme | Out-String).Trim()
        packages_lock_sha256 = (Get-FileHash (Join-Path $project 'Packages\packages-lock.json')).Hash
        avatar_sha256 = (Get-FileHash $avatarDestino).Hash
    }
    $environment | ConvertTo-Json -Depth 5 | Set-Content -Encoding UTF8 (Join-Path $scratch 'equipo.json')
    Copy-Item (Join-Path $project 'Packages\packages-lock.json') $scratch
    $buildLog = Join-Path $scratch 'compilar.log'
    Invoke-Process $UnityEditorPath @('-batchmode', '-nographics', '-quit', '-projectPath', "`"$project`"",
        '-logFile', "`"$buildLog`"", '-executeMethod', 'CompilarCapturaH039.Ejecutar', '-salidaH039', "`"$player`"") 1200000 $buildLog
    $escenarios = @('nominal')
    if ($ConCortes) { $escenarios += 'cortes' }
    foreach ($escenario in $escenarios) {
        foreach ($numero in 1..$Repeticiones) {
            $nombreToma = if ($escenario -eq 'cortes') { "toma-cortes-$numero" } else { "toma-$numero" }
            $toma = Join-Path $scratch $nombreToma
            New-Item $toma -ItemType Directory | Out-Null
            $log = Join-Path $toma 'player.log'
            $argumentos = @('-force-d3d11', '-screen-fullscreen', '0', '-screen-width', '1536', '-screen-height', '864',
                '-logFile', "`"$log`"", '-calentamientoH039', "$CalentamientoSegundos", '-sincoH039', "`"$toma`"")
            if ($escenario -eq 'cortes') { $argumentos += '-cortesH039' }
            Invoke-Process $player $argumentos 150000 $log
            if (-not (Select-String -Path $log -SimpleMatch '[H-039] PASS' -Quiet)) { throw "Falta PASS: $log" }
            Get-Content (Join-Path $toma 'resumen.txt')
            Remove-Item -LiteralPath $prefs, $data -Recurse -Force -ErrorAction SilentlyContinue
            if ((Test-Path $prefs) -or (Test-Path $data)) { throw 'No se pudo reiniciar la identidad de prueba.' }
        }
    }
} finally {
    if (Test-Path -LiteralPath $prefs) { Remove-Item -LiteralPath $prefs -Recurse -Force }
    if (Test-Path -LiteralPath $data) { Remove-Item -LiteralPath $data -Recurse -Force }
    if (Test-Path -LiteralPath $temporary) {
        & cmd.exe /d /c ('rd /s /q "\\?\' + $temporary + '"')
        if (Test-Path -LiteralPath $temporary) {
            Write-Warning "No se pudo limpiar la copia temporal: $temporary."
        }
    }
}
