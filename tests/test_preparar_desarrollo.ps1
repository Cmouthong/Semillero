[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$base = Join-Path ([IO.Path]::GetTempPath()) 'opencode'
if (-not (Test-Path -LiteralPath $base)) { $base = [IO.Path]::GetTempPath() }
$prueba = Join-Path $base ("SINCO-H030-" + [Guid]::NewGuid().ToString('N'))
$copia = Join-Path $prueba 'copia limpia'
$origen = Join-Path $prueba 'copia autorizada simulada'
$inventarioRelativo = 'docs\recursos-desarrollo.json'
$inventario = Get-Content -LiteralPath (Join-Path $raiz $inventarioRelativo) -Raw -Encoding UTF8 | ConvertFrom-Json
$avatar = $inventario.avatar
$proyecto = Join-Path $copia $avatar.proyecto
$destino = Join-Path $proyecto $avatar.rutaAsset
$fbx = Join-Path $origen $avatar.nombre
$script = Join-Path $copia 'preparar_desarrollo.ps1'

function Assert-True([bool]$Condicion, [string]$Mensaje) {
    if (-not $Condicion) { throw $Mensaje }
}

function Assert-Falla([scriptblock]$Accion, [string]$Esperado) {
    try {
        & $Accion
    } catch {
        if ($_.Exception.Message -like "*$Esperado*") { return }
        throw
    }
    throw "Se esperaba un error: $Esperado"
}

try {
    $rutaSettings = Join-Path $proyecto 'ProjectSettings'
    $null = New-Item -ItemType Directory $rutaSettings, $origen, (Join-Path $copia 'docs') -Force
    Set-Content -LiteralPath (Join-Path $rutaSettings 'ProjectVersion.txt') -Value 'm_EditorVersion: 6000.5.8f1'
    Copy-Item -LiteralPath (Join-Path $raiz 'preparar_desarrollo.ps1') -Destination $script
    [IO.File]::WriteAllBytes($fbx, [byte[]](0, 255, 80, 13, 10, 26))
    # Use a binary fixture and its real digest; never include third-party FBX or metadata in Git.
    $avatar.sha256Fbx = (Get-FileHash -LiteralPath $fbx).Hash
    $inventario | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $copia $inventarioRelativo) -Encoding UTF8
    $original = @"
fileFormatVersion: 2
guid: $($avatar.guid)
ModelImporter:
  meshes:
    fileIdsGeneration: 2
  animationType: 3
  avatarSetup: 1
"@

    Assert-Falla { & $script } $avatar.fuenteAutorizada
    Assert-Falla { & $script -OrigenAvatar $fbx } 'Se necesita el par original'
    Set-Content -LiteralPath "$fbx.meta" -Value ($original -replace $avatar.guid, ('0' * 32))
    Assert-Falla { & $script -OrigenAvatar $fbx } 'GUID incompatible'
    Set-Content -LiteralPath "$fbx.meta" -Value ($original -replace 'animationType: 3', 'animationType: 2')
    Assert-Falla { & $script -OrigenAvatar $origen } 'Importador incompatible'
    Set-Content -LiteralPath "$fbx.meta" -Value $original
    Add-Content -LiteralPath $fbx -Value 'distinto'
    Assert-Falla { & $script -OrigenAvatar $fbx } 'FBX incompatible'
    [IO.File]::WriteAllBytes($fbx, [byte[]](0, 255, 80, 13, 10, 26))
    & $script -OrigenAvatar $origen -DryRun
    Assert-True (-not (Test-Path (Split-Path -Parent $destino))) 'DryRun creo el destino'

    # An incompatible half and a directory at the other path must leave the destination untouched.
    $null = New-Item -ItemType Directory (Split-Path -Parent $destino) -Force
    Set-Content -LiteralPath "$destino.meta" -Value 'meta local'
    Assert-Falla { & $script -OrigenAvatar $fbx } 'Conflicto en el destino'
    Assert-True ((Get-Content -LiteralPath "$destino.meta") -ceq 'meta local') 'Se cambio el .meta local'
    Assert-True (-not (Test-Path -LiteralPath $destino)) 'Se dejo un FBX tras el conflicto'
    Remove-Item -LiteralPath "$destino.meta"
    $null = New-Item -ItemType Directory "$destino.meta"
    Assert-Falla { & $script -OrigenAvatar $fbx } 'Conflicto en el destino'
    Assert-True (-not (Test-Path -LiteralPath $destino)) 'Se dejo un FBX tras la colision'
    Remove-Item -LiteralPath "$destino.meta"

    Copy-Item -LiteralPath $fbx -Destination $destino
    $fechaFija = [datetime]'2025-01-01T12:00:00Z'
    (Get-Item -LiteralPath $destino).LastWriteTimeUtc = $fechaFija.ToUniversalTime()
    & $script -OrigenAvatar $fbx
    Assert-True (Test-Path -LiteralPath "$destino.meta" -PathType Leaf) 'No se reparo el par parcial'
    Assert-True ((Get-Item -LiteralPath $destino).LastWriteTimeUtc -eq $fechaFija.ToUniversalTime()) 'Se sobrescribio el FBX existente'
    $metaHash = (Get-FileHash -LiteralPath "$destino.meta").Hash
    & $script -OrigenAvatar $origen
    & $script
    Assert-True ((Get-FileHash -LiteralPath "$destino.meta").Hash -eq $metaHash) 'Cambio el .meta al repetir'
    Set-Content -LiteralPath $destino -Value 'colision'
    Assert-Falla { & $script -OrigenAvatar $fbx } 'Conflicto en el destino'
    Assert-True ((Get-Content -LiteralPath $destino) -ceq 'colision') 'Se sobrescribio un FBX ajeno'
    Remove-Item -LiteralPath $destino, "$destino.meta"

    $archivosTar = Join-Path $prueba 'contenido paquete'
    $entrada = Join-Path $archivosTar $avatar.guid
    $null = New-Item -ItemType Directory $entrada -Force
    Copy-Item -LiteralPath $fbx -Destination (Join-Path $entrada 'asset')
    Copy-Item -LiteralPath "$fbx.meta" -Destination (Join-Path $entrada 'asset.meta')
    $pathname = Join-Path $entrada 'pathname'
    Set-Content -LiteralPath (Join-Path $archivosTar 'otro-asset.txt') -Value 'fuera del inventario'
    $paquete = Join-Path $prueba 'paquete con espacios.unitypackage'
    $tar = (Get-Command tar.exe -CommandType Application | Select-Object -First 1).Source
    Set-Content -LiteralPath $pathname -Value $avatar.rutaAsset -Encoding ASCII -NoNewline
    & $tar -czf $paquete -C $archivosTar $avatar.guid "$($avatar.guid)/asset"
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo preparar el archivo con entradas duplicadas.' }
    Assert-Falla { & $script -OrigenAvatar $paquete } "una sola entrada '$($avatar.guid)/asset'"

    foreach ($rutaInterna in @('../Modelo.fbx', $avatar.rutaAsset)) {
        Set-Content -LiteralPath $pathname -Value $rutaInterna -Encoding ASCII -NoNewline
        & $tar -czf $paquete -C $archivosTar .
        if ($LASTEXITCODE -ne 0) { throw 'No se pudo preparar el archivo de prueba.' }
        if ($rutaInterna -ne $avatar.rutaAsset) {
            Assert-Falla { & $script -OrigenAvatar $paquete } 'Ruta interna incompatible'
            Assert-True (-not (Test-Path -LiteralPath $destino)) 'Se instalo un paquete con ruta interna incorrecta'
        } else {
            & $script -OrigenAvatar $paquete
        }
    }
    Assert-True ((Get-FileHash -LiteralPath $destino).Hash -eq $avatar.sha256Fbx) 'La extraccion altero los bytes binarios'
    Assert-True ((Get-FileHash -LiteralPath "$destino.meta").Hash -eq $metaHash) 'La extraccion altero el .meta'
    Assert-True (@(Get-ChildItem -LiteralPath (Join-Path $proyecto 'Assets') -File -Recurse -Force).Count -eq 2) 'Se copiaron entradas ajenas o quedaron archivos temporales'
    Write-Host '[OK] Preparacion del avatar: faltantes, incompatibilidad, DryRun, idempotencia, colisiones y .unitypackage'
} finally {
    if (Test-Path -LiteralPath $prueba) { Remove-Item -LiteralPath $prueba -Recurse -Force }
}
