# init.ps1
# Verificacion e inicializacion del arnes de Tesis MoCap.
# Ejecutar al comenzar una sesion y antes de declarar una feature como done.

[CmdletBinding()]
param(
    [switch]$RequireUnity,
    [string]$UnityEditorPath
)

$ErrorActionPreference = 'Continue'
$root = $PSScriptRoot
$script:ExitCode = 0

function Write-Section {
    param([string]$Title)
    Write-Host ""
    Write-Host "-- $Title ----------------------------------------------" -ForegroundColor Cyan
}

function Write-Ok {
    param([string]$Message)
    Write-Host "[OK]   $Message" -ForegroundColor Green
}

function Write-Warn {
    param([string]$Message)
    Write-Host "[WARN] $Message" -ForegroundColor Yellow
}

function Write-Fail {
    param([string]$Message)
    Write-Host "[FAIL] $Message" -ForegroundColor Red
    $script:ExitCode = 1
}

Write-Section "1. Entorno"

if ($PSVersionTable.PSVersion.Major -lt 5) {
    Write-Fail "Se requiere PowerShell 5.1 o superior."
}
else {
    Write-Ok "PowerShell $($PSVersionTable.PSVersion)"
}

$required = @(
    'AGENTS.md',
    'README.md',
    'CLAUDE.md',
    'CHECKPOINTS.md',
    'feature_list.json',
    'progress\current.md',
    'progress\history.md',
    'docs\architecture.md',
    'docs\conventions.md',
    'docs\verification.md',
    'docs\harness.md',
    'docs\presets.md',
    'docs\unity-roadmap.md',
    'presets\presets_ejes.json',
    'scripts\presets_lib.ps1',
    'scripts\aplicar_preset_ejes.ps1',
    'scripts\capturar_preset_ejes.ps1',
    'scripts\presets_ejes.ps1',
    'scripts\unity_preflight.ps1',
    'tests\test_presets.ps1',
    'tests\test_unity_preflight.ps1',
    'tests\run_all.ps1',
    '.agents\leader.md',
    '.agents\implementer.md',
    '.agents\reviewer.md'
)

foreach ($rel in $required) {
    $path = Join-Path $root $rel
    if (Test-Path $path) {
        Write-Ok "Existe $rel"
    }
    else {
        Write-Fail "Falta $rel"
    }
}

Write-Section "2. feature_list.json"

$featurePath = Join-Path $root 'feature_list.json'
if (Test-Path $featurePath) {
    try {
        $fl = Get-Content $featurePath -Raw -Encoding UTF8 | ConvertFrom-Json
        $features = @($fl.features)
        if ($features.Count -eq 0) {
            Write-Fail "feature_list.json no tiene features."
        }
        else {
            $valid = @('pending', 'in_progress', 'done', 'blocked')
            $ids = @{}
            $inProgress = 0
            foreach ($f in $features) {
                if ([string]::IsNullOrWhiteSpace($f.id)) { Write-Fail "Feature sin id."; continue }
                if ($ids.ContainsKey($f.id)) { Write-Fail "ID duplicado: $($f.id)" }
                $ids[$f.id] = $true
                if ($valid -notcontains $f.status) {
                    Write-Fail "Estado invalido en $($f.id): $($f.status)"
                }
                if ($f.status -eq 'in_progress') { $inProgress++ }
                if ($f.status -eq 'blocked' -and [string]::IsNullOrWhiteSpace($f.blocked_by)) {
                    Write-Warn "$($f.id) esta blocked sin blocked_by."
                }
                $acceptance = $f.acceptance
                if ($acceptance -isnot [array] -or $acceptance.Count -eq 0) {
                    Write-Fail "$($f.id): acceptance debe ser un array no vacio."
                    continue
                }
                foreach ($criterion in $acceptance) {
                    if ($criterion -isnot [string] -or [string]::IsNullOrWhiteSpace($criterion)) {
                        Write-Fail "$($f.id): acceptance solo admite cadenas no blancas."
                        break
                    }
                }
            }
            if ($inProgress -gt 1) {
                Write-Fail "Hay $inProgress features in_progress; maximo 1."
            }
            else {
                Write-Ok "$($features.Count) features; in_progress=$inProgress"
            }
        }
    }
    catch {
        Write-Fail "feature_list.json invalido: $($_.Exception.Message)"
    }
}

Write-Section "3. Presets de ejes"

$lib = Join-Path $root 'scripts\presets_lib.ps1'
if (Test-Path $lib) {
    try {
        . $lib
        $preset = Import-PresetFile -Path (Join-Path $root 'presets\presets_ejes.json')
        $slots = @(Get-BodyPartNames -Preset $preset)
        $ejercicios = @(Get-ExerciseNames -Preset $preset)
        Write-Ok "body_parts=$($slots.Count) exercises=$($ejercicios.Count)"
        foreach ($e in $ejercicios) {
            $s = @($preset.exercises.$e.slots)
            if ($s.Count -ne 6) { Write-Fail "$e tiene $($s.Count) slots (esperado 6)." }
        }
    }
    catch {
        Write-Fail "No se pudo cargar el preset: $($_.Exception.Message)"
    }
}
else {
    Write-Fail "No existe scripts\presets_lib.ps1"
}

Write-Section "4. Tests"

$test = Join-Path $root 'tests\run_all.ps1'
if (Test-Path $test) {
    $out = & powershell -NoProfile -ExecutionPolicy Bypass -File $test *>&1
    $code = $LASTEXITCODE
    if ($code -eq 0) {
        Write-Ok "tests/run_all.ps1 paso"
        $out | Select-Object -Last 2 | ForEach-Object { Write-Host "       $_" -ForegroundColor DarkGray }
    }
    else {
        Write-Fail "tests/run_all.ps1 fallo (codigo $code)"
        $out | ForEach-Object { Write-Host "       $_" -ForegroundColor DarkGray }
    }
}
else {
    Write-Fail "No existe tests/run_all.ps1"
}

Write-Section "5. Unity"

if ($RequireUnity) {
    try {
        . (Join-Path $root 'scripts\unity_preflight.ps1')
        $project = Join-Path $root 'Tesis Unity'
        $issues = @(Get-UnityProjectIssues -Project $project -EditorPath $UnityEditorPath)
        if ($issues.Count -eq 0) {
            Write-Ok "Preflight de Unity paso (sin compilar ni ejecutar el editor)."
        }
        else {
            $issues | ForEach-Object { Write-Fail $_ }
        }
    }
    catch {
        Write-Fail "No se pudo verificar Unity: $($_.Exception.Message)"
    }
}
else {
    Write-Host "       Sin verificar. Para trabajo en Unity: .\init.ps1 -RequireUnity"
}

Write-Section "6. Hardware (solo advertencias)"

$app = Join-Path ${env:ProgramFiles(x86)} 'TesisMoCap\Tesis.exe'
if (Test-Path -LiteralPath $app -PathType Leaf) {
    Write-Ok "Tesis.exe instalado: $app"
}
else {
    Write-Warn "No se encontro Tesis.exe en Program Files (x86)."
}

$cli = "$env:LOCALAPPDATA\Programs\Arduino IDE\resources\app\lib\backend\resources\arduino-cli.exe"
if (Test-Path $cli) { Write-Ok "arduino-cli encontrado" } else { Write-Warn "No se encontro arduino-cli" }

try {
    $ports = @([System.IO.Ports.SerialPort]::GetPortNames())
    Write-Host "       Puertos: $($ports -join ', ')" -ForegroundColor DarkGray
    if ($ports -contains 'COM3') { Write-Ok "COM3 (receptor) presente" } else { Write-Warn "COM3 no presente" }
    if ($ports -contains 'COM6') { Write-Ok "COM6 (flasher) presente" } else { Write-Warn "COM6 no presente" }
}
catch {
    Write-Warn "No se pudieron enumerar puertos COM."
}

if (Get-Process -Name 'Tesis' -ErrorAction SilentlyContinue) {
    Write-Warn "Tesis esta abierto; cierralo antes de aplicar presets."
}

Write-Section "7. Resumen"

if ($script:ExitCode -eq 0) {
    Write-Ok "Entorno listo. Siguiente paso: leer feature_list.json y progress/current.md."
}
else {
    Write-Fail "Entorno NO listo. Resuelve los errores antes de avanzar."
}

exit $script:ExitCode
