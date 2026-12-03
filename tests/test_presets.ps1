# test_presets.ps1
# Pruebas del gestor de presets sin tocar la configuracion real de Tesis.
# No usa Pester: assertions simples para que init.ps1 lo pueda ejecutar.

$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$lib = Join-Path $root 'scripts\presets_lib.ps1'
$applyScript = Join-Path $root 'scripts\aplicar_preset_ejes.ps1'
$captureScript = Join-Path $root 'scripts\capturar_preset_ejes.ps1'
$presetFile = Join-Path $root 'presets\presets_ejes.json'

. $lib

$script:Fallos = 0
$script:Pruebas = 0

function Assert-True {
    param(
        [bool]$Condition,
        [string]$Message
    )
    $script:Pruebas++
    if ($Condition) {
        Write-Host "[OK]   $Message" -ForegroundColor Green
    }
    else {
        Write-Host "[FAIL] $Message" -ForegroundColor Red
        $script:Fallos++
    }
}

function Assert-Throws {
    param(
        [scriptblock]$Action,
        [string]$Message
    )
    $script:Pruebas++
    try {
        & $Action | Out-Null
        Write-Host "[FAIL] $Message (no lanzo error)" -ForegroundColor Red
        $script:Fallos++
    }
    catch {
        Write-Host "[OK]   $Message" -ForegroundColor Green
    }
}

$tempDir = Join-Path ([IO.Path]::GetTempPath()) "mocap-presets-$([guid]::NewGuid())"
$regTest = "HKCU:\Software\DefaultCompany\TesisHarnessTest_$PID"

try {
    Write-Host ""
    Write-Host "=== 1. Estructura del preset ===" -ForegroundColor Cyan

    Assert-True (Test-Path $presetFile) "Existe presets/presets_ejes.json"
    $preset = Import-PresetFile -Path $presetFile

    Assert-True ($preset.version -eq 1) "version = 1"
    Assert-True ((Get-BodyPartNames -Preset $preset).Count -ge 13) "Hay al menos 13 body_parts"
    Assert-True ((Get-ExerciseNames -Preset $preset).Count -ge 8) "Hay al menos 8 ejercicios"

    $slotsValidos = @(Get-BodyPartNames -Preset $preset)
    foreach ($ejercicio in (Get-ExerciseNames -Preset $preset)) {
        $slots = @($preset.exercises.$ejercicio.slots)
        Assert-True ($slots.Count -eq 6) "$ejercicio tiene 6 slots"
        Assert-True (($slots | Select-Object -Unique).Count -eq 6) "$ejercicio no repite slots"
        foreach ($slot in $slots) {
            Assert-True ($slotsValidos -contains $slot) "$ejercicio -> slot '$slot' existe"
        }
    }

    foreach ($slot in $slotsValidos) {
        $part = $preset.body_parts.$slot
        Assert-True (Test-AxisMapValue -Value ([string]$part.mapX)) "$slot mapX valido"
        Assert-True (Test-AxisMapValue -Value ([string]$part.mapY)) "$slot mapY valido"
        Assert-True (Test-AxisMapValue -Value ([string]$part.mapZ)) "$slot mapZ valido"
    }

    Write-Host ""
    Write-Host "=== 2. Resolucion de ejercicios ===" -ForegroundColor Cyan

    Assert-True ((Resolve-ExerciseName -Preset $preset -Name 'press banca plano') -eq 'Press banca plano') "Resuelve sin distinguir mayusculas"
    Assert-Throws { Resolve-ExerciseName -Preset $preset -Name 'Ejercicio inexistente' } "Rechaza un ejercicio inexistente"

    Write-Host ""
    Write-Host "=== 3. Dry-run de aplicar ===" -ForegroundColor Cyan

    $salidaDry = & $applyScript -Ejercicio 'Press banca plano' -DryRun *>&1 | Out-String
    Assert-True ($salidaDry -match 'Press banca plano') "Dry-run muestra el ejercicio"
    Assert-True ($salidaDry -match 'DRY-RUN') "Dry-run no escribe"

    Write-Host ""
    Write-Host "=== 4. Round-trip de registro temporal ===" -ForegroundColor Cyan

    if (Test-Path $regTest) { Remove-Item $regTest -Recurse -Force }
    Set-RegistryMaps -RegistryPath $regTest -Slot 'Pecho' -MapX '-y' -MapY 'z' -MapZ 'x'
    $leido = Get-RegistryMaps -RegistryPath $regTest -Slot 'Pecho'
    Assert-True ($null -ne $leido) "Get-RegistryMaps lee el slot"
    Assert-True ($leido.mapX -eq '-y' -and $leido.mapY -eq 'z' -and $leido.mapZ -eq 'x') "Los mapas se conservan"

    Write-Host ""
    Write-Host "=== 5. Round-trip de captura ===" -ForegroundColor Cyan

    New-Item -ItemType Directory -Force -Path $tempDir | Out-Null
    $presetTemp = Join-Path $tempDir 'presets.json'
    Copy-Item $presetFile $presetTemp -Force
    $salidaCap = & $captureScript -PresetPath $presetTemp -RegistryPath $regTest -Slots 'Pecho,Cadera' *>&1 | Out-String
    Assert-True ($salidaCap -match 'capturados') "La captura reporta slots"
    $jsonTemp = Get-Content $presetTemp -Raw -Encoding UTF8 | ConvertFrom-Json
    Assert-True ($jsonTemp.body_parts.Pecho.calibrated -eq $true) "Pecho quedo calibrado"
    Assert-True ($jsonTemp.body_parts.Pecho.mapX -eq '-y') "Pecho conserva mapX capturado"

    Write-Host ""
    Write-Host "=== 6. Aplicar a registro temporal ===" -ForegroundColor Cyan

    & $applyScript -Ejercicio 'Sentadilla' -RegistryPath $regTest -Force *>&1 | Out-Null
    $cadera = Get-RegistryMaps -RegistryPath $regTest -Slot 'Cadera'
    Assert-True ($null -ne $cadera) "Aplicar escribio Cadera"
    Assert-True ($cadera.mapX -eq 'x') "Cadera tiene el mapa del preset"
}
finally {
    if (Test-Path $regTest) { Remove-Item $regTest -Recurse -Force }
    if (Test-Path $tempDir) { Remove-Item $tempDir -Recurse -Force }
}

Write-Host ""
if ($script:Fallos -eq 0) {
    Write-Host "[OK] $script:Pruebas pruebas pasaron" -ForegroundColor Green
    exit 0
}
Write-Host "[FAIL] $script:Fallos de $script:Pruebas pruebas fallaron" -ForegroundColor Red
exit 1
