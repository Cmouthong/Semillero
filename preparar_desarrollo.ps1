[CmdletBinding()]
param(
    [string]$OrigenAvatar,
    [switch]$DryRun
)

$ErrorActionPreference = 'Stop'
$avatar = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'docs\recursos-desarrollo.json') -Raw -Encoding UTF8 |
    ConvertFrom-Json).avatar
$proyecto = Join-Path $PSScriptRoot $avatar.proyecto
$rutaRelativa = $avatar.rutaAsset.Replace('/', '\')
$destino = Join-Path $proyecto $rutaRelativa
$ayuda = "Consigue '$($avatar.paquete)' desde $($avatar.fuenteAutorizada). " +
    'Usa -OrigenAvatar con el .unitypackage local, una carpeta con la copia autorizada o el FBX con su .meta al lado. ' +
    'Consulta docs/architecture.md#arranque-desde-una-copia-limpia.'

function Get-AvatarHash([string]$Ruta) {
    (Get-FileHash -LiteralPath $Ruta -Algorithm SHA256).Hash
}

function Assert-Avatar([string]$Fbx) {
    foreach ($ruta in @($Fbx, "$Fbx.meta")) {
        if (-not (Test-Path -LiteralPath $ruta -PathType Leaf)) {
            throw "Falta el archivo '$ruta'. Se necesita el par original FBX + .meta."
        }
    }
    if ((Get-AvatarHash $Fbx) -ne $avatar.sha256Fbx) {
        throw "FBX incompatible: '$Fbx' no coincide con el modelo comprobado ($($avatar.versionComprobada))."
    }
    $meta = Get-Content -LiteralPath "$Fbx.meta" -Raw
    $guids = [regex]::Matches($meta, '(?m)^guid:[ \t]*(\S+)[ \t]*\r?$')
    if ($guids.Count -ne 1 -or $guids[0].Groups[1].Value -cne $avatar.guid) {
        throw "GUID incompatible en '$Fbx.meta'; se espera $($avatar.guid)."
    }
    if ($meta -notmatch '(?m)^ModelImporter:[ \t]*\r?$' -or
        $meta -notmatch '(?m)^    fileIdsGeneration: 2[ \t]*\r?$' -or
        $meta -notmatch '(?m)^  animationType: 3[ \t]*\r?$' -or
        $meta -notmatch '(?m)^  avatarSetup: 1[ \t]*\r?$') {
        throw "Importador incompatible en '$Fbx.meta'; se espera ModelImporter con IDs de archivo v2 y avatar Humanoid propio."
    }
}

function Exportar-EntradaTar([string]$Tar, [string]$Paquete, [string]$Entrada, [string]$Salida) {
    # PowerShell 5.1 would recode binary stdout. Read the stream directly; tar never writes paths.
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = $tar
    $info.Arguments = "-xOf `"$paquete`" --no-recursion -- `"$Entrada`""
    $info.UseShellExecute = $false
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $archivo = [IO.File]::Open($Salida, [IO.FileMode]::CreateNew)
    try {
        $proceso = [Diagnostics.Process]::Start($info)
        try {
            $errores = $proceso.StandardError.ReadToEndAsync()
            $proceso.StandardOutput.BaseStream.CopyTo($archivo)
            $proceso.WaitForExit()
            if ($proceso.ExitCode -ne 0) { throw "No se pudo leer '$Entrada': $($errores.Result)" }
        } finally {
            if (-not $proceso.HasExited) { $proceso.Kill(); $proceso.WaitForExit() }
            $proceso.Dispose()
        }
    } finally {
        $archivo.Dispose()
    }
}

function Importar-PaqueteLocal([string]$Paquete, [string]$FbxTemporal) {
    $comando = Get-Command tar.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $comando) { throw 'Para leer .unitypackage usa tar.exe de Windows o indica una carpeta con el FBX y su .meta.' }
    $tar = $comando.Source
    $entradas = @(& $tar -tf $Paquete)
    if ($LASTEXITCODE -ne 0) { throw "No se pudo listar '$Paquete' como .unitypackage." }
    foreach ($nombre in @('pathname', 'asset.meta', 'asset')) {
        $esperada = "$($avatar.guid)/$nombre"
        $coincidencias = @($entradas | Where-Object { $_ -ceq $esperada -or $_ -ceq "./$esperada" })
        if ($coincidencias.Count -ne 1) { throw "El paquete debe contener una sola entrada '$esperada'." }
        $entrada = $coincidencias[0]
        $detalle = @(& $tar -tvf $Paquete --no-recursion -- $entrada)
        if ($LASTEXITCODE -ne 0 -or $detalle.Count -ne 1 -or $detalle[0] -notmatch '^-') {
            throw "La entrada '$entrada' debe ser un archivo regular."
        }
        switch ($nombre) {
            'pathname' {
                $rutaInterna = "$FbxTemporal.pathname"
                Exportar-EntradaTar $tar $Paquete $entrada $rutaInterna
                if ([IO.File]::ReadAllText($rutaInterna).TrimEnd("`r", "`n") -cne $avatar.rutaAsset) {
                    throw "Ruta interna incompatible en '$entrada'; se espera '$($avatar.rutaAsset)'."
                }
            }
            'asset.meta' { Exportar-EntradaTar $tar $Paquete $entrada "$FbxTemporal.meta" }
            'asset' { Exportar-EntradaTar $tar $Paquete $entrada $FbxTemporal }
        }
    }
}

$temporal = $null
$preparado = $null
$mutex = New-Object System.Threading.Mutex($false, 'Local\SINCO-preparar-desarrollo')
$bloqueado = $false
try {
    try {
        $bloqueado = $mutex.WaitOne()
    } catch [System.Threading.AbandonedMutexException] {
        $bloqueado = $true
    }
    if (-not (Test-Path -LiteralPath (Join-Path $proyecto 'ProjectSettings\ProjectVersion.txt') -PathType Leaf)) {
        throw "No se encontro el proyecto de Unity: '$proyecto'."
    }

    # Reject directories or reparse points in place of a file, and junctions along the Assets path.
    $carpetaDestino = $proyecto
    foreach ($parte in ((Split-Path -Parent $rutaRelativa) -split '\\')) {
        $carpetaDestino = Join-Path $carpetaDestino $parte
        $item = Get-Item -LiteralPath $carpetaDestino -Force -ErrorAction SilentlyContinue
        if ($item -and (-not $item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint))) {
            throw "Conflicto en el destino: '$carpetaDestino' debe ser una carpeta local."
        }
    }
    $existentes = @{}
    foreach ($sufijo in @('', '.meta')) {
        $item = Get-Item -LiteralPath "$destino$sufijo" -Force -ErrorAction SilentlyContinue
        if ($item -and ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint))) {
            throw "Conflicto en el destino: '$destino$sufijo' debe ser un archivo local."
        }
        $existentes[$sufijo] = ($null -ne $item)
    }
    $completo = $existentes[''] -and $existentes['.meta']
    if ($completo) {
        try { Assert-Avatar $destino } catch { throw "Conflicto en el destino: $($_.Exception.Message)" }
    }

    if (-not $OrigenAvatar) {
        if (-not $completo) {
            throw "Falta el avatar o una parte del par en '$destino'. Especifica -OrigenAvatar."
        }
    } else {
        $origen = Get-Item -LiteralPath $OrigenAvatar -Force
        $temporal = Join-Path ([IO.Path]::GetTempPath()) ("SINCO-avatar-" + [Guid]::NewGuid().ToString('N'))
        $null = [IO.Directory]::CreateDirectory($temporal)
        $fbx = Join-Path $temporal $avatar.nombre
        if (-not $origen.PSIsContainer -and $origen.Extension -eq '.unitypackage') {
            Importar-PaqueteLocal $origen.FullName $fbx
        } else {
            $fuente = $origen.FullName
            if ($origen.PSIsContainer) {
                $candidatos = @(($avatar.nombre, $rutaRelativa, (Join-Path $avatar.proyecto $rutaRelativa)) |
                    ForEach-Object { Join-Path $fuente $_ } |
                    Where-Object { (Test-Path -LiteralPath $_) -or (Test-Path -LiteralPath "$_.meta") })
                if ($candidatos.Count -ne 1) {
                    throw "No se encontro un unico par de avatar en '$fuente'. Indica la ruta al FBX original."
                }
                $fuente = $candidatos[0]
            } elseif ($origen.Name -ine $avatar.nombre) {
                throw "Origen incompatible: se esperaba '$($avatar.nombre)' o un .unitypackage."
            }
            foreach ($sufijo in @('', '.meta')) {
                if (-not (Test-Path -LiteralPath "$fuente$sufijo" -PathType Leaf)) {
                    throw "Falta '$fuente$sufijo' en el origen. Se necesita el par original FBX + .meta."
                }
                [IO.File]::Copy("$fuente$sufijo", "$fbx$sufijo")
            }
        }
        Assert-Avatar $fbx
    }

    if ($completo) {
        Write-Host "[OK] Avatar ya preparado: $destino"
    } else {
        $pendientes = @(foreach ($sufijo in @('', '.meta')) {
            if (-not $existentes[$sufijo]) { $sufijo }
            elseif ((Get-AvatarHash "$destino$sufijo") -ne (Get-AvatarHash "$fbx$sufijo")) {
                throw "Conflicto en el destino: '$destino$sufijo' existe y no coincide con el origen. Revisa el par antes de reintentar."
            }
        })
        if ($DryRun) {
            Write-Host "[DryRun] Se completaria el par en '$destino'."
        } else {
            $null = [IO.Directory]::CreateDirectory($carpetaDestino)
            $preparado = Join-Path $carpetaDestino ('.sinco-avatar-' + [Guid]::NewGuid().ToString('N'))
            $null = [IO.Directory]::CreateDirectory($preparado)
            foreach ($sufijo in $pendientes) {
                [IO.File]::Copy("$fbx$sufijo", (Join-Path $preparado "$($avatar.nombre)$sufijo"))
            }
            $publicados = @()
            try {
                foreach ($sufijo in $pendientes) {
                    $archivo = "$destino$sufijo"
                    [IO.File]::Move((Join-Path $preparado "$($avatar.nombre)$sufijo"), $archivo)
                    $publicados += $archivo
                }
            } catch {
                foreach ($archivo in $publicados) { Remove-Item -LiteralPath $archivo -Force }
                throw
            }
            Write-Host "[OK] Avatar preparado: $destino"
        }
    }
    Write-Host "Siguiente paso: agrega '$proyecto' en Unity Hub y abre con el Editor de ProjectSettings/ProjectVersion.txt."
} catch {
    throw "$($_.Exception.Message)`n$ayuda"
} finally {
    try {
        try {
            if ($preparado -and [IO.Directory]::Exists($preparado)) {
                Remove-Item -LiteralPath $preparado -Recurse -Force
            }
        } finally {
            if ($temporal -and [IO.Directory]::Exists($temporal)) {
                Remove-Item -LiteralPath $temporal -Recurse -Force
            }
        }
    } finally {
        if ($bloqueado) { $mutex.ReleaseMutex() }
        $mutex.Dispose()
    }
}
