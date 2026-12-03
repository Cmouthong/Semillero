# capturar_preset_ejes.ps1
# Lee los mapas de ejes actuales de Unity PlayerPrefs y los guarda en el JSON.
# Uso: calibrar en la app -> Guardar e Iniciar -> ejecutar este script.

[CmdletBinding()]
param(
    [string]$PresetPath,

    [string]$RegistryPath = 'HKCU:\Software\DefaultCompany\Tesis',

    [string[]]$Slots,

    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'presets_lib.ps1')

$preset = Import-PresetFile -Path $PresetPath
$todos = Get-BodyPartNames -Preset $preset

$solicitados = @()
if ($null -ne $Slots) {
    foreach ($entrada in $Slots) {
        foreach ($parte in ($entrada -split ',')) {
            $limpio = $parte.Trim()
            if (-not [string]::IsNullOrWhiteSpace($limpio)) {
                $solicitados += $limpio
            }
        }
    }
}

if ($solicitados.Count -eq 0) {
    $objetivo = $todos
}
else {
    $objetivo = @()
    foreach ($slot in $solicitados) {
        $match = $todos | Where-Object { $_ -ieq $slot } | Select-Object -First 1
        if (-not $match) {
            throw "Slot no encontrado: '$slot'."
        }
        $objetivo += $match
    }
}

if (-not (Test-Path $RegistryPath)) {
    throw "No existe la clave de PlayerPrefs: $RegistryPath. Abre Tesis al menos una vez."
}

$filas = @()
$capturados = 0

foreach ($slot in $objetivo) {
    $part = $preset.body_parts.$slot
    if ($null -eq $part) { continue }

    $mapas = Get-RegistryMaps -RegistryPath $RegistryPath -Slot $slot
    if ($null -eq $mapas) {
        Write-Host "[WARN] $slot no tiene mapX/mapY/mapZ guardados; se omite." -ForegroundColor Yellow
        continue
    }

    $slotValido = $true
    foreach ($par in @(@('X', $mapas.mapX), @('Y', $mapas.mapY), @('Z', $mapas.mapZ))) {
        if (-not (Test-AxisMapValue -Value ([string]$par[1]))) {
            Write-Host "[WARN] $slot eje $($par[0]) tiene valor invalido '$($par[1])'; se omite el slot." -ForegroundColor Yellow
            $slotValido = $false
            break
        }
    }
    if (-not $slotValido) { continue }

    $part.mapX = [string]$mapas.mapX
    $part.mapY = [string]$mapas.mapY
    $part.mapZ = [string]$mapas.mapZ
    $part.calibrated = $true
    $capturados++

    $filas += [pscustomobject]@{
        Slot = $slot
        mapX = $part.mapX
        mapY = $part.mapY
        mapZ = $part.mapZ
    }
}

if ($filas.Count -gt 0) {
    Write-Host ""
    $filas | Format-Table -AutoSize
}

if ($capturados -eq 0) {
    Write-Host "[FAIL] No se capturo ningun slot." -ForegroundColor Red
    Write-Host "       Abre Tesis, configura los ejes, pulsa 'Guardar e Iniciar' y repite." -ForegroundColor Yellow
    exit 1
}

if ($DryRun) {
    Write-Host "[DRY-RUN] Se capturarian $capturados slots; no se guardo el JSON." -ForegroundColor Yellow
    exit 0
}

$preset.updated = (Get-Date -Format 'yyyy-MM-dd HH:mm')
$destino = Resolve-PresetPath -Path $PresetPath
Save-PresetFile -Preset $preset -Path $destino

Write-Host "[OK] $capturados slots capturados en $destino" -ForegroundColor Green
Write-Host "     Ya puedes aplicar presets por ejercicio." -ForegroundColor Green
