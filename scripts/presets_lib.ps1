# presets_lib.ps1
# Utilidades compartidas por el gestor de presets de ejes.
# Compatible con Windows PowerShell 5.1.

$script:AxisValues = @('x', '-x', 'y', '-y', 'z', '-z')

function Get-DefaultPresetPath {
    return (Join-Path (Split-Path $PSScriptRoot -Parent) 'presets\presets_ejes.json')
}

function Resolve-PresetPath {
    param([string]$Path)

    if ([string]::IsNullOrWhiteSpace($Path)) {
        $Path = Get-DefaultPresetPath
    }
    if (-not (Test-Path $Path)) {
        throw "No existe el archivo de presets: $Path"
    }
    return (Resolve-Path $Path).Path
}

function Import-PresetFile {
    param([string]$Path)

    $resolved = Resolve-PresetPath -Path $Path
    $raw = Get-Content -Path $resolved -Raw -Encoding UTF8
    $preset = $raw | ConvertFrom-Json

    if ($null -eq $preset.body_parts) {
        throw "El preset no tiene 'body_parts'."
    }
    if ($null -eq $preset.exercises) {
        throw "El preset no tiene 'exercises'."
    }
    return $preset
}

function Save-PresetFile {
    param(
        [Parameter(Mandatory = $true)]$Preset,
        [Parameter(Mandatory = $true)][string]$Path
    )

    $json = $Preset | ConvertTo-Json -Depth 12
    $parent = Split-Path $Path -Parent
    if ($parent -and -not (Test-Path $parent)) {
        New-Item -ItemType Directory -Force -Path $parent | Out-Null
    }
    Set-Content -Path $Path -Value $json -Encoding UTF8
}

function Get-BodyPartNames {
    param([Parameter(Mandatory = $true)]$Preset)
    return @($Preset.body_parts.PSObject.Properties.Name)
}

function Get-ExerciseNames {
    param([Parameter(Mandatory = $true)]$Preset)
    return @($Preset.exercises.PSObject.Properties.Name)
}

function Resolve-ExerciseName {
    param(
        [Parameter(Mandatory = $true)]$Preset,
        [Parameter(Mandatory = $true)][string]$Name
    )

    $names = Get-ExerciseNames -Preset $Preset
    $match = $names | Where-Object { $_ -ieq $Name } | Select-Object -First 1
    if (-not $match) {
        $lista = ($names | Sort-Object) -join '; '
        throw "Ejercicio no encontrado: '$Name'. Disponibles: $lista"
    }
    return $match
}

function Test-AxisMapValue {
    param([string]$Value)
    return ($script:AxisValues -contains $Value)
}

function Get-RegistryMaps {
    param(
        [Parameter(Mandatory = $true)][string]$RegistryPath,
        [Parameter(Mandatory = $true)][string]$Slot
    )

    $values = @{}
    foreach ($axis in @('X', 'Y', 'Z')) {
        $name = "MoCap_Map${axis}_$Slot"
        try {
            $values["map$axis"] = Get-ItemPropertyValue -Path $RegistryPath -Name $name -ErrorAction Stop
        }
        catch {
            return $null
        }
    }

    return [pscustomobject]@{
        mapX = $values['mapX']
        mapY = $values['mapY']
        mapZ = $values['mapZ']
    }
}

function Set-RegistryMaps {
    param(
        [Parameter(Mandatory = $true)][string]$RegistryPath,
        [Parameter(Mandatory = $true)][string]$Slot,
        [Parameter(Mandatory = $true)][string]$MapX,
        [Parameter(Mandatory = $true)][string]$MapY,
        [Parameter(Mandatory = $true)][string]$MapZ
    )

    if (-not (Test-Path $RegistryPath)) {
        New-Item -Path $RegistryPath -Force | Out-Null
    }

    Set-ItemProperty -Path $RegistryPath -Name "MoCap_MapX_$Slot" -Value $MapX -Type String
    Set-ItemProperty -Path $RegistryPath -Name "MoCap_MapY_$Slot" -Value $MapY -Type String
    Set-ItemProperty -Path $RegistryPath -Name "MoCap_MapZ_$Slot" -Value $MapZ -Type String
}

function Test-TesisRunning {
    $proc = Get-Process -Name 'Tesis' -ErrorAction SilentlyContinue
    return [bool]$proc
}

function Get-AppExecutable {
    return 'C:\Semillero\TesisMoCap\Tesis.exe'
}
