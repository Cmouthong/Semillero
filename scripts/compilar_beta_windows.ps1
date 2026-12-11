[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Salida,
    [Parameter(Mandatory)][string]$IsccPath,
    [string]$PythonPath = 'python.exe',
    [string]$UnityEditorPath = "$env:ProgramFiles\Unity\Hub\Editor\6000.5.8f1\Editor\Unity.exe"
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$salidaFinal = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Salida)
if ($salidaFinal.TrimEnd('\') -ieq $repo -or $salidaFinal.StartsWith("$repo\", [StringComparison]::OrdinalIgnoreCase)) {
    throw 'La salida debe estar fuera del repositorio.'
}
if (Test-Path -LiteralPath $salidaFinal) { throw "Usa una carpeta de salida nueva: $salidaFinal" }
$iscc = Get-Item -LiteralPath $IsccPath
$unity = (Resolve-Path -LiteralPath $UnityEditorPath).Path
$versionEditor = (Get-Item -LiteralPath $unity).VersionInfo.ProductVersion -replace '_.*$', ''
if ($versionEditor -ne '6000.5.8f1') { throw "Usa Unity 6000.5.8f1; el editor indicado informa $versionEditor." }
$python = Get-Command -Name $PythonPath -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Source
if (-not $python) { throw "No se encontro Python: '$PythonPath'. Indica la ruta a CPython 3.13.5 x64 con -PythonPath." }
$receta = Join-Path $PSScriptRoot 'distribucion'

function Invoke-Herramienta([string]$programa, [string[]]$argumentos, [string]$nombre, [int]$minutos = 25) {
    $log = Join-Path $salidaFinal "$nombre.log"
    $errores = Join-Path $salidaFinal "$nombre.stderr.log"
    $argsTexto = ($argumentos | ForEach-Object { '"' + $_ + '"' }) -join ' '
    $proceso = Start-Process -FilePath $programa -ArgumentList $argsTexto -PassThru `
        -RedirectStandardOutput $log -RedirectStandardError $errores
    try {
        $null = $proceso.Handle
        if (-not $proceso.WaitForExit($minutos * 60000)) {
            & taskkill.exe /T /F /PID $proceso.Id | Out-Null
            throw "Tiempo de espera agotado: $nombre. Revisa $log."
        }
        if ($proceso.ExitCode -ne 0) { throw "$nombre fallo ($($proceso.ExitCode)). Revisa $log y $errores." }
    } finally {
        $proceso.Dispose()
    }
}

function Get-Aviso([string]$url, [string]$destino, [string]$sha256) {
    $ProgressPreference = 'SilentlyContinue'
    Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $destino
    if ((Get-FileHash -LiteralPath $destino -Algorithm SHA256).Hash -ne $sha256) {
        throw "Huella inesperada del aviso: $url"
    }
}

# El recurso se valida en la fuente y se restaura otra vez en la copia descartable.
& (Join-Path $repo 'preparar_desarrollo.ps1') -DryRun
$inventario = Get-Content -LiteralPath (Join-Path $repo 'docs\recursos-desarrollo.json') -Raw | ConvertFrom-Json
$avatar = (Resolve-Path -LiteralPath (Join-Path (Join-Path $repo $inventario.avatar.proyecto) $inventario.avatar.rutaAsset)).Path
$basePython = & $python -I -c 'import sys,ssl; assert sys.version_info[:3]==(3,13,5) and sys.maxsize>2**32 and ssl.OPENSSL_VERSION_INFO[:4]==(3,0,0,16); print(sys.base_prefix)'
if ($LASTEXITCODE) { throw 'Usa CPython oficial para Windows 3.13.5 x64 (OpenSSL 3.0.16).' }

$null = New-Item -ItemType Directory -Path $salidaFinal
# Unity y sus paquetes contienen rutas largas. Mantener el trabajo en una ruta corta,
# independiente de la profundidad de la carpeta de entrega.
$trabajo = Join-Path ([IO.Path]::GetTempPath()) ('sinco-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
$null = New-Item -ItemType Directory -Path $trabajo
$variables = @{}
foreach ($nombre in @('TEMP', 'TMP', 'PYINSTALLER_CONFIG_DIR', 'MPLCONFIGDIR', 'PYTHONUTF8', 'PYTHONPATH', 'PYTHONHOME')) {
    $variables[$nombre] = [Environment]::GetEnvironmentVariable($nombre, 'Process')
}
try {
    $copia = Join-Path $trabajo 'fuentes'
    $proyecto = Join-Path $copia 'Tesis Unity'
    $player = Join-Path $trabajo 'Player'
    $null = New-Item -ItemType Directory -Path $player, "$trabajo\tmp"
    $env:TEMP = $env:TMP = "$trabajo\tmp"
    $env:PYINSTALLER_CONFIG_DIR = "$trabajo\pyinstaller"
    $env:MPLCONFIGDIR = "$trabajo\matplotlib"
    $env:PYTHONUTF8 = '1'
    Remove-Item Env:PYTHONPATH, Env:PYTHONHOME -ErrorAction SilentlyContinue

    # Solo archivos de Git: las escenas locales, Library y auxiliares viejos quedan fuera.
    $codificacion = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = [Text.Encoding]::UTF8
        $archivos = & git -C $repo -c core.quotePath=false ls-files -- 'Tesis Unity/Assets' `
            'Tesis Unity/Packages' 'Tesis Unity/ProjectSettings' 'Tesis Unity/codigos python' `
            'preparar_desarrollo.ps1' 'docs/recursos-desarrollo.json'
        if ($LASTEXITCODE -ne 0 -or -not $archivos) { throw 'No se pudo enumerar la fuente de Git.' }
    } finally { [Console]::OutputEncoding = $codificacion }
    & {
        foreach ($relativa in $archivos) {
            $destino = Join-Path $copia $relativa
            $null = [IO.Directory]::CreateDirectory((Split-Path -Parent $destino))
            Copy-Item -LiteralPath (Join-Path $repo $relativa) -Destination $destino
            $hash = (Get-FileHash -LiteralPath $destino -Algorithm SHA256).Hash
            "$hash  $relativa"
        }
    } | Set-Content -LiteralPath (Join-Path $salidaFinal 'fuentes.sha256') -Encoding UTF8
    & (Join-Path $copia 'preparar_desarrollo.ps1') -OrigenAvatar $avatar

    $versionProyecto = Get-Content -LiteralPath (Join-Path $proyecto 'ProjectSettings\ProjectVersion.txt') -Raw
    if ($versionProyecto -notmatch '(?m)^m_EditorVersion: 6000\.5\.8f1\r?$') { throw 'Version Unity inesperada.' }
    $ajustes = Get-Content -LiteralPath (Join-Path $proyecto 'ProjectSettings\ProjectSettings.asset') -Raw
    $version = [regex]::Match($ajustes, '(?m)^  bundleVersion: (\d+\.\d+\.\d+)\r?$').Groups[1].Value
    if (-not $version) { throw 'Se esperaba bundleVersion numerico en ProjectSettings.' }
    $revisionBeta = 2
    $beta = "$version-beta.$revisionBeta"

    Invoke-Herramienta $unity @('-batchmode', '-nographics', '-quit', '-buildTarget', 'Win64', `
        '-projectPath', $proyecto, '-logFile', (Join-Path $salidaFinal 'unity-player.log'), `
        '-executeMethod', 'MoCapBuildPostProcessor.CompilarDistribucion', '-sincoPlayer', "$player\SINCO.exe") `
        'unity-proceso'
    foreach ($componente in @('SINCO.exe', 'UnityPlayer.dll', 'SINCO_Data\globalgamemanagers', 'MonoBleedingEdge')) {
        if (-not (Test-Path -LiteralPath (Join-Path $player $componente))) { throw "Falta $componente en el Player." }
    }
    Get-ChildItem -LiteralPath $player -Directory | Where-Object {
        $_.Name -like '*_BurstDebugInformation_DoNotShip' -or $_.Name -like '*_BackUpThisFolder_ButDontShipItWithYourGame'
    } | Remove-Item -Recurse -Force

    Invoke-Herramienta $python @('-I', '-m', 'venv', "$trabajo\venv") 'python-venv'
    $venv = "$trabajo\venv\Scripts\python.exe"
    Invoke-Herramienta $venv @('-m', 'pip', 'install', '--disable-pip-version-check', '--no-cache-dir', 'pip==25.3') 'python-pip'
    Invoke-Herramienta $venv @('-m', 'pip', 'install', '--disable-pip-version-check', '--no-cache-dir', `
        '--build-constraint', "$repo\tests\requirements-analizador.txt", '-r', "$receta\requirements-empaquetado.txt") 'python-dependencias'
    $auxiliares = Join-Path $proyecto 'codigos python'
    Invoke-Herramienta $venv @('-B', "$auxiliares\compilar_analizador.py") 'pyinstaller'
    $analizador = "$auxiliares\analizador_mocap_dtw.exe"
    Invoke-Herramienta $venv @('-B', "$repo\tests\verificar_analizador.py", '--ejecutable', $analizador) 'analizador-exe'
    $destinoAuxiliar = New-Item -ItemType Directory -Path "$player\codigos python"
    Copy-Item -LiteralPath $analizador -Destination $destinoAuxiliar.FullName

    Copy-Item -LiteralPath "$receta\AVISOS.txt", "$receta\LEEME.txt" -Destination $player
    $licencias = Join-Path $player 'Licencias'
    $null = New-Item -ItemType Directory -Path "$licencias\Analizador", "$licencias\Tipografia", "$licencias\Unity"
    Copy-Item -LiteralPath "$repo\LICENSE" -Destination "$licencias\SINCO-MIT.txt"
    Copy-Item -LiteralPath "$basePython\LICENSE.txt" -Destination "$licencias\Analizador\CPython-LICENSE.txt"
    $site = "$trabajo\venv\Lib\site-packages"
    foreach ($dist in (Get-ChildItem -LiteralPath $site -Directory -Filter '*.dist-info')) {
        if ($dist.Name -match '^(pip|fastdtw)-') { continue }
        $textos = @(Get-ChildItem -LiteralPath $dist.FullName -File -Recurse |
            Where-Object Name -Match '^(license|copying|notice|authors)')
        if (-not $textos) { throw "Falta el aviso de $($dist.Name)." }
        foreach ($texto in $textos) {
            $ruta = "$licencias\Analizador\$($dist.Name)\" + $texto.FullName.Substring($dist.FullName.Length + 1)
            $null = [IO.Directory]::CreateDirectory((Split-Path -Parent $ruta))
            Copy-Item -LiteralPath $texto.FullName -Destination $ruta
        }
    }
    $tiposMpl = Get-ChildItem -LiteralPath "$site\matplotlib\mpl-data\fonts" -File -Recurse -Filter 'LICENSE*'
    Copy-Item -LiteralPath $tiposMpl.FullName -Destination "$licencias\Analizador"
    Get-Aviso 'https://raw.githubusercontent.com/slaypni/fastdtw/v0.3.4/LICENSE' `
        "$licencias\Analizador\fastdtw-LICENSE.txt" 'BA3D08F7BA773DA683382B7A4C98E022904208C5AD7AA2979798904C88D58B9F'
    Get-Aviso 'https://raw.githubusercontent.com/openssl/openssl/openssl-3.0.16/LICENSE.txt' `
        "$licencias\Analizador\OpenSSL-LICENSE.txt" '7D5450CB2D142651B8AFA315B5F238EFC805DAD827D91BA367D8516BC9D49E7A'
    Get-Aviso ('https://storage.googleapis.com/live-platform-resources-prd/templates/assets/' +
        'Player_Windows_Mono_6000_5_8f1_b1a1618d0b/Player_Windows_Mono_6000_5_8f1_b1a1618d0b.pdf') `
        "$licencias\Unity\Player-Windows-Mono-6000.5.8f1.pdf" 'A858B48AAE163E6A4E45AC4D30376A42837DE9CA0500F2739F46CADE9B65E737'
    $tiposSinco = Get-ChildItem -LiteralPath "$proyecto\Assets" -File -Recurse -Filter '*OFL.txt'
    Copy-Item -LiteralPath $tiposSinco.FullName -Destination "$licencias\Tipografia"
    foreach ($paquete in (Get-ChildItem -LiteralPath "$proyecto\Library\PackageCache" -Directory -Filter 'com.unity.*')) {
        $textos = @(Get-ChildItem -LiteralPath $paquete.FullName -File |
            Where-Object { $_.Extension -in '.txt', '.md' -and $_.Name -match 'license|notice' })
        if ($textos) {
            $nombre = $paquete.Name.Split('@')[0]
            $destino = [IO.Directory]::CreateDirectory("$licencias\Unity\$nombre")
            Copy-Item -LiteralPath $textos.FullName -Destination $destino.FullName
        }
    }
    Copy-Item -LiteralPath (Join-Path $iscc.DirectoryName 'license.txt') -Destination "$licencias\InnoSetup-LICENSE.txt"

    Invoke-Herramienta $iscc.FullName @("/DPlayer=$player", "/DVersionBeta=$beta", "/DVersionWindows=$version.$revisionBeta", `
        "/O$salidaFinal", "$receta\SINCO.iss") 'inno'
    $nombreExe = "SINCO-$beta-windows-x64.exe"
    $hash = (Get-FileHash -LiteralPath (Join-Path $salidaFinal $nombreExe) -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash *$nombreExe" | Set-Content -LiteralPath (Join-Path $salidaFinal 'SHA256SUMS.txt') -Encoding ASCII
    Write-Host "[OK] $salidaFinal\$nombreExe"
} finally {
    foreach ($nombre in $variables.Keys) {
        [Environment]::SetEnvironmentVariable($nombre, $variables[$nombre], 'Process')
    }
    Remove-Item -LiteralPath $trabajo -Recurse -Force
}
