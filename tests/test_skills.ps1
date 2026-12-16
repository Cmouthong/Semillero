[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$inventario = Get-Content "$raiz\docs\agents\skills.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$ids = @{}
foreach ($entrada in $inventario.files) {
    if ($entrada.to -clike '*/SKILL.md') {
        if ($entrada.to -cnotmatch '^(sinco-[a-z0-9-]+)/SKILL\.md$') { throw $entrada.to }
        $ids.Add($Matches[1], $entrada.from)
    }
}
if ($ids.Count -ne 111) { throw 'Seleccion incompleta' }
foreach ($nombre in 'tdd','teach') {
    if ($ids["sinco-pstack-$nombre"] -cne "pstack/skills/$nombre/SKILL.md" -or
        $ids["sinco-matt-$nombre"] -cnotlike "skills/*/$nombre/SKILL.md") { throw $nombre }
}

function Esperar-Error($Patron, $Accion) {
    try { & $Accion }
    catch {
        if ($_.Exception.Message -notlike $Patron) { throw }
        return
    }
    throw "Se esperaba: $Patron"
}

# Sustituir el transporte, nunca acceder a GitHub desde la suite.
function git {
    if ($args -contains 'archive') {
        $zip = ($args -like '--output=*') -replace '^--output=', ''
        [IO.Compression.ZipFile]::CreateFromDirectory($origen, $zip[0])
    }
    $global:LASTEXITCODE = 0
}

$tmp = Join-Path "$env:TEMP\opencode" ("test skills " + [guid]::NewGuid())
try {
    $origen = New-Item -ItemType Directory "$tmp\origen" -Force
    $scripts = New-Item -ItemType Directory "$tmp\scripts"
    $docs = New-Item -ItemType Directory "$tmp\docs\agents" -Force
    $script = "$scripts\skills.ps1"
    Copy-Item "$raiz\scripts\skills.ps1" $script
    Set-Content "$origen\SKILL.md" 'ejemplo' -Encoding ASCII
    $hash = (Get-FileHash "$origen\SKILL.md").Hash
    $fuente = @{ repo='prueba/local'; commit=('a' * 40); files=@(
        @{ from='SKILL.md'; to='sinco-demo/SKILL.md'; sha256=$hash }
    ) }
    ConvertTo-Json -InputObject @($fuente) -Depth 5 | Set-Content "$docs\skills.json"
    $destino = "$tmp\.opencode\skills\sinco"
    $fichero = "$destino\sinco-demo\SKILL.md"
    Esperar-Error 'Catalogo ausente:*' { & $script }
    & $script Preparar
    & $script Verificar
    $fecha = (Get-Item $fichero).LastWriteTimeUtc
    # -File en PS 5.1 evalua los valores por defecto antes de tener PSScriptRoot.
    # Repetir sobre el destino existente desde otra carpeta, sin Git en PATH.
    $rutaAnterior = $env:PATH
    Push-Location $origen.FullName
    try {
        $env:PATH = $PSHOME
        & "$PSHOME\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File $script -Modo Preparar
        if ($LASTEXITCODE -ne 0) { throw 'Fallo -File sin -Raiz' }
    } finally {
        $env:PATH = $rutaAnterior
        Pop-Location
    }
    Esperar-Error 'Raiz vacia*' { & $script -Raiz '' }
    if ((Get-Item $fichero).LastWriteTimeUtc -ne $fecha) { throw 'Reescritura' }
    Set-Content "$destino\ajeno" 'conservar'
    Esperar-Error 'Archivo ajeno:*' { & $script Preparar }
    if ((Get-Content "$destino\ajeno") -ne 'conservar') { throw 'Conflicto' }
    Remove-Item "$destino\ajeno"
    Set-Content $fichero 'local'
    Esperar-Error 'Archivo alterado:*' { & $script Preparar }
    if ((Get-Content $fichero) -ne 'local') { throw 'Sobrescritura' }
    Remove-Item $fichero
    Esperar-Error 'Falta:*' { & $script }
    Remove-Item $destino -Recurse
    Set-Content "$origen\SKILL.md" 'invalido'
    Esperar-Error 'Archivo alterado:*' { & $script Preparar }
    if (Get-ChildItem "$tmp\.opencode\skills" -Force) { throw 'Instalacion parcial' }
} finally {
    if (Test-Path $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force }
}
