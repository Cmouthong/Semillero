$ErrorActionPreference = 'Stop'
$escenas = Join-Path (Split-Path -Parent $PSScriptRoot) 'Tesis Unity/Assets/Scenes'

function Leer-Referencia([string]$yaml, [string]$campo) {
    $ref = [regex]::Match($yaml, "(?m)^  ${campo}: \{fileID: ([1-9]\d*)\}\r?$")
    if (-not $ref.Success) { throw "Falta la referencia $campo." }
    return $ref.Groups[1].Value
}

function Leer-Bloque([string]$yaml, [int]$tipo, [string]$id) {
    $bloque = [regex]::Match($yaml, "(?ms)^--- !u!$tipo &$id\r?\n(.*?)(?=^--- |\z)")
    if (-not $bloque.Success) { throw "Falta el objeto $id de tipo $tipo." }
    return $bloque.Groups[1].Value
}

$comparacion = [IO.File]::ReadAllText((Join-Path $escenas 'EscenaComparacion.unity'))
foreach ($campo in @('inputArchivoBase', 'inputArchivoComparar', 'elegirBase', 'elegirEvaluado',
        'iniciar', 'volver', 'cambiarArchivos')) {
    $control = Leer-Bloque $comparacion 114 (Leer-Referencia $comparacion $campo)
    if ($control -notmatch '(?m)^  m_Transition: 0\r?$' -or $control -match '(?m)^  m_Colors:') {
        throw "Comparacion: $campo debe dejar los estados de color al compositor."
    }
}

$captura = [IO.File]::ReadAllText((Join-Path $escenas 'EscenaCapturaMoCap.unity'))
$lista = Leer-Bloque $captura 114 (Leer-Referencia $captura 'listaCaptura')
$visor = Leer-Bloque $captura 224 (Leer-Referencia $lista 'm_Viewport')
# Con anclajes estirados y pivot superior izquierdo, estos valores dan
# offsetMin (4, 4) y offsetMax (-13, -4).
$geometria = @(
    'm_AnchorMin: {x: 0, y: 0}',
    'm_AnchorMax: {x: 1, y: 1}',
    'm_Pivot: {x: 0, y: 1}',
    'm_AnchoredPosition: {x: 4, y: -4}',
    'm_SizeDelta: {x: -17, y: -8}'
)
foreach ($propiedad in $geometria) {
    if ($visor -notmatch "(?m)^  $([regex]::Escape($propiedad))\r?$") {
        throw "Captura: se esperaba $propiedad en el visor de tarjetas."
    }
}

Write-Host '[OK] H-067: estados de color delegados y margenes del visor de Captura.'
