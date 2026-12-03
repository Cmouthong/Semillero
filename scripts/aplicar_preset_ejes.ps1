# aplicar_preset_ejes.ps1
# Aplica los mapas de ejes de un ejercicio a Unity PlayerPrefs.
# No recompila la app: escribe HKCU y Tesis los carga al iniciar.

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Ejercicio,

    [string]$PresetPath,

    [string]$RegistryPath = 'HKCU:\Software\DefaultCompany\Tesis',

    [switch]$LanzarApp,
    [switch]$DryRun,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'presets_lib.ps1')

$preset = Import-PresetFile -Path $PresetPath
$nombre = Resolve-ExerciseName -Preset $preset -Name $Ejercicio
$slots = @($preset.exercises.$nombre.slots)

if ($slots.Count -ne 6) {
    throw "El ejercicio '$nombre' debe tener exactamente 6 slots; tiene $($slots.Count)."
}

if (-not $DryRun -and (Test-TesisRunning) -and -not $Force) {
    throw "Tesis esta abierto. Cierralo antes de aplicar el preset (o usa -Force bajo tu responsabilidad)."
}

$filas = @()

foreach ($slot in $slots) {
    $part = $preset.body_parts.$slot
    if ($null -eq $part) {
        throw "El slot '$slot' no existe en body_parts."
    }

    $mapX = [string]$part.mapX
    $mapY = [string]$part.mapY
    $mapZ = [string]$part.mapZ

    foreach ($par in @(@('X', $mapX), @('Y', $mapY), @('Z', $mapZ))) {
        if (-not (Test-AxisMapValue -Value $par[1])) {
            throw "Mapa invalido en '$slot' eje $($par[0]): '$($par[1])'. Use x, -x, y, -y, z o -z."
        }
    }

    if (-not $DryRun) {
        Set-RegistryMaps -RegistryPath $RegistryPath -Slot $slot -MapX $mapX -MapY $mapY -MapZ $mapZ
    }

    $filas += [pscustomobject]@{
        Slot       = $slot
        mapX       = $mapX
        mapY       = $mapY
        mapZ       = $mapZ
        Calibrado  = [bool]$part.calibrated
    }
}

Write-Host ""
Write-Host "Ejercicio: $nombre" -ForegroundColor Cyan
Write-Host "Preset:    $((Resolve-PresetPath -Path $PresetPath))" -ForegroundColor DarkGray
Write-Host ""
$filas | Format-Table -AutoSize

$sinCalibrar = @($filas | Where-Object { -not $_.Calibrado })
if ($sinCalibrar.Count -gt 0) {
    Write-Host "[WARN] Hay slots sin calibrar; se aplico el mapa por defecto." -ForegroundColor Yellow
    Write-Host "       Valida los ejes en la app y ejecuta capturar_preset_ejes.ps1." -ForegroundColor Yellow
}

if ($DryRun) {
    Write-Host "[DRY-RUN] No se escribio nada en el registro." -ForegroundColor Yellow
}
else {
    Write-Host "[OK] Preset aplicado en $RegistryPath" -ForegroundColor Green
    Write-Host "     Abre Tesis y pulsa 'Guardar e Iniciar'." -ForegroundColor Green
}

if ($LanzarApp -and -not $DryRun) {
    $app = Get-AppExecutable
    if (-not (Test-Path $app)) {
        throw "No existe la app: $app"
    }
    Start-Process -FilePath $app | Out-Null
    Write-Host "[OK] Tesis iniciado." -ForegroundColor Green
}
