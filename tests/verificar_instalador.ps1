[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Instalador,
    [Parameter(Mandatory)][string]$Evidencia,
    [Parameter(Mandatory)][string]$DatosPrueba,
    [string]$InstaladorAnterior
)

$ErrorActionPreference = 'Stop'
$Instalador = (Resolve-Path -LiteralPath $Instalador).Path
if ($InstaladorAnterior) { $InstaladorAnterior = (Resolve-Path -LiteralPath $InstaladorAnterior).Path }
$Evidencia = (Resolve-Path -LiteralPath $Evidencia).Path
$DatosPrueba = (Resolve-Path -LiteralPath $DatosPrueba).Path
$datos = @(Get-ChildItem -LiteralPath $DatosPrueba -Recurse -File)
if (-not $datos) { throw 'Faltan sesiones de prueba.' }
$csv = $datos | Where-Object Extension -EQ '.csv' | Select-Object -First 1
if (-not $csv) { throw 'Falta un CSV sintetico comparable.' }
$hive = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{3A0E9B87-0893-454D-A83A-2C7F3232F74E}_is1'
$registro = "HKCU:\$hive"
if ((Test-Path $registro) -or (Test-Path "HKLM:\$hive")) {
    throw 'Ya existe una instalacion con el AppId de SINCO. Usa una cuenta de prueba.'
}
$destino = Join-Path $Evidencia ('instalado-' + [guid]::NewGuid().ToString('N'))
$huellas = @{}
foreach ($dato in $datos) { $huellas[$dato.FullName] = (Get-FileHash -LiteralPath $dato.FullName).Hash }

function Confirmar-Datos {
    foreach ($ruta in $huellas.Keys) {
        if ((Get-FileHash -LiteralPath $ruta).Hash -ne $huellas[$ruta]) { throw "Cambio un dato: $ruta" }
    }
}

function Ejecutar-Instalador([string]$Exe, [string]$Nombre, [string]$Opciones) {
    $log = Join-Path $Evidencia "$Nombre.log"
    $p = Start-Process $Exe -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=`"$log`" $Opciones" `
        -PassThru -Wait
    if ($p.ExitCode -ne 0) { throw "$Nombre fallo ($($p.ExitCode)): $log" }
}

try {
    $primero = if ($InstaladorAnterior) { $InstaladorAnterior } else { $Instalador }
    Ejecutar-Instalador $primero 'instalacion' "/SP- /NOICONS /DIR=`"$destino`""
    $versionPrevia = (Get-ItemProperty -LiteralPath $registro).DisplayVersion
    Confirmar-Datos

    Ejecutar-Instalador $Instalador 'actualizacion' '/SP- /NOICONS'
    $registroFinal = Get-ItemProperty -LiteralPath $registro
    if ($InstaladorAnterior -and $registroFinal.DisplayVersion -eq $versionPrevia) { throw 'No cambio la version.' }
    if ($registroFinal.InstallLocation.TrimEnd('\') -ne $destino -or (Test-Path "HKLM:\$hive")) {
        throw 'La actualizacion no conservo la instalacion por usuario.'
    }
    foreach ($archivo in @('SINCO.exe', 'UnityPlayer.dll', 'SINCO_Data\globalgamemanagers',
            'codigos python\analizador_mocap_dtw.exe', 'AVISOS.txt',
            'Licencias\SINCO-MIT.txt', 'Licencias\Unity\Player-Windows-Mono-6000.5.8f1.pdf')) {
        if (-not (Test-Path -LiteralPath (Join-Path $destino $archivo))) { throw "Falta $archivo." }
    }
    $licenciaFuente = Join-Path (Split-Path -Parent $PSScriptRoot) 'LICENSE'
    $licenciaInstalada = Join-Path $destino 'Licencias\SINCO-MIT.txt'
    if ((Get-Content -LiteralPath $licenciaInstalada -Raw).Trim() -cne
        (Get-Content -LiteralPath $licenciaFuente -Raw).Trim()) {
        throw 'La licencia MIT instalada no coincide con LICENSE.'
    }
    foreach ($exe in @('SINCO.exe', 'codigos python\analizador_mocap_dtw.exe')) {
        $lector = New-Object IO.BinaryReader([IO.File]::OpenRead((Join-Path $destino $exe)))
        try {
            $lector.BaseStream.Position = 0x3c
            $lector.BaseStream.Position = $lector.ReadInt32()
            if ($lector.ReadUInt32() -ne 0x4550 -or $lector.ReadUInt16() -ne 0x8664) { throw "$exe no es x64." }
        } finally { $lector.Dispose() }
    }
    $sobrantes = @(Get-ChildItem -LiteralPath $destino -Recurse | Where-Object {
        $_.Name -in 'Registros_MoCap', 'Videos' -or $_.Name -like '*DoNotShip*' -or
        $_.Extension -in '.fbx', '.meta', '.unitypackage', '.py', '.csv' -or $_.Name -like 'compilar_video*'
    })
    if ($sobrantes) { throw "Contenido ajeno al Player beta: $sobrantes" }
    Confirmar-Datos

    $variables = @{}
    foreach ($nombre in @('PATH', 'PYTHONPATH', 'PYTHONHOME', 'SINCO_REGISTROS', 'MPLCONFIGDIR')) {
        $variables[$nombre] = [Environment]::GetEnvironmentVariable($nombre, 'Process')
    }
    $cache = Join-Path $Evidencia ('sinco-mpl-' + [guid]::NewGuid().ToString('N'))
    try {
        $env:PATH = "$env:SystemRoot\System32;$env:SystemRoot"
        Remove-Item Env:PYTHONPATH, Env:PYTHONHOME -ErrorAction SilentlyContinue
        $env:SINCO_REGISTROS = Join-Path $Evidencia 'DTW-instalado'
        $env:MPLCONFIGDIR = $cache
        $stdout = Join-Path $Evidencia 'analizador-instalado.log'
        $stderr = Join-Path $Evidencia 'analizador-instalado.stderr.log'
        $par = "`"$($csv.FullName)`" `"$($csv.FullName)`""
        $p = Start-Process "$destino\codigos python\analizador_mocap_dtw.exe" -ArgumentList $par `
            -PassThru -Wait -RedirectStandardOutput $stdout -RedirectStandardError $stderr
        if ($p.ExitCode -ne 0 -or -not (Select-String -LiteralPath $stdout -Pattern '^__JSON_DATA__:' -Quiet)) {
            throw "El analizador del instalador no produjo un informe. Revisa $stdout y $stderr."
        }
    } finally {
        Remove-Item -LiteralPath $cache -Recurse -Force -ErrorAction SilentlyContinue
        foreach ($nombre in $variables.Keys) {
            [Environment]::SetEnvironmentVariable($nombre, $variables[$nombre], 'Process')
        }
    }

    Ejecutar-Instalador (Join-Path $destino 'unins000.exe') 'desinstalacion' ''
    if ((Test-Path $registro) -or (Test-Path -LiteralPath "$destino\SINCO.exe")) {
        throw 'La desinstalacion no retiro la aplicacion.'
    }
    Confirmar-Datos
    Write-Host "[H-031] PASS $versionPrevia -> $($registroFinal.DisplayVersion); $($huellas.Count) archivos conservados."
} finally {
    $desinstalador = Join-Path $destino 'unins000.exe'
    if ((Test-Path $registro) -and (Test-Path -LiteralPath $desinstalador)) {
        Ejecutar-Instalador $desinstalador 'desinstalacion-limpieza' ''
    }
}
