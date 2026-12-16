[CmdletBinding()]
param(
    [ValidateSet('Verificar','Preparar')]
    [string]$Modo = 'Verificar',
    [string]$Raiz
)

$ErrorActionPreference = 'Stop'
if (!$PSBoundParameters.ContainsKey('Raiz')) {
    $Raiz = Split-Path $PSScriptRoot -Parent
} elseif ([string]::IsNullOrWhiteSpace($Raiz)) {
    throw 'Raiz vacia: indica un directorio existente u omite -Raiz'
}
$catalogo = Get-Content "$PSScriptRoot\..\docs\agents\skills.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$esperados = @{}
foreach ($fuente in $catalogo) {
    if ($fuente.repo -notmatch '^[\w-]+/[\w-]+$' -or $fuente.commit -notmatch '^[0-9a-f]{40}$') {
        throw "Fuente o revision invalida: $($fuente.repo)"
    }
    foreach ($item in $fuente.files) {
        foreach ($ruta in $item.from, $item.to) {
            if ($ruta -cnotmatch '^[a-zA-Z0-9_][a-zA-Z0-9_.-]*(/[a-zA-Z0-9_][a-zA-Z0-9_.-]*)*$') {
                throw "Ruta invalida: $ruta"
            }
        }
        if ($item.sha256 -notmatch '^[0-9a-f]{64}$') { throw "Hash invalido: $($item.to)" }
        $esperados.Add($item.to, $item.sha256)
    }
}
if (!$esperados.Count) { throw 'Inventario vacio' }

function Assert-Directorio($Ruta) {
    $dir = Get-Item -LiteralPath $Ruta -Force
    if (!$dir.PSIsContainer -or ($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Directorio en conflicto: $Ruta"
    }
}

function Test-Contenido($Base, $Prefijo = '') {
    foreach ($archivo in Get-ChildItem -LiteralPath $Base -Force) {
        $nombre = $Prefijo + $archivo.Name
        if ($archivo.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Enlace: $nombre" }
        if ($archivo.PSIsContainer) {
            if (!($esperados.Keys -clike "$nombre/*")) { throw "Carpeta ajena: $nombre" }
            Test-Contenido $archivo.FullName "$nombre/"
        } else {
            if ($esperados.Keys -cnotcontains $nombre) { throw "Archivo ajeno: $nombre" }
            if ((Get-FileHash -LiteralPath $archivo.FullName).Hash -ne $esperados[$nombre]) {
                throw "Archivo alterado: $nombre"
            }
            $nombre
        }
    }
}

function Assert-Catalogo($Base) {
    $presentes = @(Test-Contenido $Base)
    foreach ($nombre in $esperados.Keys) {
        if ($presentes -cnotcontains $nombre) { throw "Falta: $nombre" }
    }
    Write-Host "[OK] $($presentes.Count) archivos verificados"
}

function Export-Fuente($Fuente, $Temporal, $Salida) {
    $repo = Join-Path $Temporal $Fuente.commit
    git init -q --bare $repo
    if ($LASTEXITCODE) { throw "Fallo git init: $repo" }
    git -C $repo fetch -q --no-tags --depth=1 "https://github.com/$($Fuente.repo).git" $Fuente.commit
    if ($LASTEXITCODE) { throw "Fallo descarga: $($Fuente.repo)" }
    $zip = "$repo.zip"
    git -C $repo -c core.autocrlf=false archive --format=zip "--output=$zip" $Fuente.commit -- $Fuente.files.from
    if ($LASTEXITCODE) { throw "Fallo extraccion: $($Fuente.repo)" }
    $paquete = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        foreach ($item in $Fuente.files) {
            $ruta = Join-Path $Salida $item.to
            [void][IO.Directory]::CreateDirectory((Split-Path $ruta -Parent))
            [IO.Compression.ZipFileExtensions]::ExtractToFile($paquete.GetEntry($item.from), $ruta)
        }
    } finally { $paquete.Dispose() }
}

$base = (Get-Item -LiteralPath $Raiz -Force).FullName
Assert-Directorio $base
foreach ($segmento in '.opencode','skills','sinco') {
    $base = Join-Path $base $segmento
    if (Test-Path -LiteralPath $base) { Assert-Directorio $base }
}
if (Test-Path -LiteralPath $base) {
    Assert-Catalogo $base
    return
}
if ($Modo -eq 'Verificar') { throw "Catalogo ausente: $base" }

Add-Type -AssemblyName System.IO.Compression.FileSystem
$id = '.sinco-' + [guid]::NewGuid().ToString('N')
$temporal = Join-Path "$env:TEMP\opencode" $id
$salida = Join-Path (Split-Path $base -Parent) $id
try {
    [void][IO.Directory]::CreateDirectory($temporal)
    foreach ($fuente in $catalogo) { Export-Fuente $fuente $temporal $salida }
    Assert-Catalogo $salida
    [IO.Directory]::Move($salida, $base)
    Write-Host "[OK] Catalogo preparado: $base"
} finally {
    foreach ($dir in $temporal,$salida) {
        if (Test-Path -LiteralPath $dir) { Remove-Item -LiteralPath $dir -Recurse -Force }
    }
}
