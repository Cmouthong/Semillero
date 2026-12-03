# presets_ejes.ps1
# Menu interactivo del gestor de presets de ejes.

[CmdletBinding()]
param(
    [switch]$Capturar,
    [string]$Ejercicio,
    [switch]$LanzarApp,
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'presets_lib.ps1')

$aplicarScript = Join-Path $PSScriptRoot 'aplicar_preset_ejes.ps1'
$capturarScript = Join-Path $PSScriptRoot 'capturar_preset_ejes.ps1'

if ($Capturar) {
    & $capturarScript -DryRun:$DryRun
    exit $LASTEXITCODE
}

if (-not [string]::IsNullOrWhiteSpace($Ejercicio)) {
    & $aplicarScript -Ejercicio $Ejercicio -LanzarApp:$LanzarApp -DryRun:$DryRun
    exit $LASTEXITCODE
}

$preset = Import-PresetFile
$ejercicios = @(Get-ExerciseNames -Preset $preset | Sort-Object)

while ($true) {
    Clear-Host
    Write-Host "============================================================" -ForegroundColor Cyan
    Write-Host "  Presets de ejes - Tesis MoCap" -ForegroundColor Cyan
    Write-Host "============================================================" -ForegroundColor Cyan
    Write-Host ""
    for ($i = 0; $i -lt $ejercicios.Count; $i++) {
        Write-Host ("  {0,2}. {1}" -f ($i + 1), $ejercicios[$i])
    }
    Write-Host ""
    Write-Host "   C. Capturar la calibracion actual de la app"
    Write-Host "   S. Salir"
    Write-Host ""
    $opcion = Read-Host "Opcion"

    if ([string]::IsNullOrWhiteSpace($opcion)) { continue }
    if ($opcion -ieq 's') { break }

    if ($opcion -ieq 'c') {
        try {
            & $capturarScript
        }
        catch {
            Write-Host "[ERROR] $($_.Exception.Message)" -ForegroundColor Red
        }
        Write-Host ""
        Read-Host "Pulsa Enter para continuar" | Out-Null
        continue
    }

    $indice = 0
    if (-not [int]::TryParse($opcion, [ref]$indice)) { continue }
    if ($indice -lt 1 -or $indice -gt $ejercicios.Count) { continue }

    $nombre = $ejercicios[$indice - 1]
    try {
        & $aplicarScript -Ejercicio $nombre -LanzarApp:$LanzarApp -DryRun:$DryRun
    }
    catch {
        Write-Host "[ERROR] $($_.Exception.Message)" -ForegroundColor Red
    }
    Write-Host ""
    Read-Host "Pulsa Enter para continuar" | Out-Null
}
