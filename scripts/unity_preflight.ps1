# Comprobaciones de solo lectura; no inicia Unity ni modifica Assets.

function Get-UnityProjectIssues {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$Project,
        [string]$EditorPath
    )

    $requiredFiles = @(
        'Packages/manifest.json'
        'Packages/packages-lock.json'
        'ProjectSettings/ProjectVersion.txt'
        'ProjectSettings/ProjectSettings.asset'
        'ProjectSettings/EditorBuildSettings.asset'
    )
    $mainScenes = @(
        'Assets/Scenes/MenuPrincipal.unity'
        'Assets/Scenes/EscenaCapturaMoCap.unity'
        'Assets/Scenes/EscenaComparacion.unity'
    )
    foreach ($relative in $requiredFiles + $mainScenes) {
        if (-not (Test-Path -LiteralPath (Join-Path $Project $relative) -PathType Leaf)) {
            "Unity: falta $relative"
        }
    }

    $manifest = Join-Path $Project 'Packages/manifest.json'
    if (Test-Path -LiteralPath $manifest -PathType Leaf) {
        try {
            $packages = Get-Content -LiteralPath $manifest -Raw -Encoding UTF8 | ConvertFrom-Json -ErrorAction Stop
            if ($packages.dependencies -isnot [PSCustomObject]) {
                'Unity: Packages/manifest.json no declara un objeto dependencies.'
            }
        }
        catch {
            'Unity: Packages/manifest.json no es JSON valido.'
        }
    }

    $versionFile = Join-Path $Project 'ProjectSettings/ProjectVersion.txt'
    if (Test-Path -LiteralPath $versionFile -PathType Leaf) {
        $versionEntry = Select-String -LiteralPath $versionFile -Pattern '^m_EditorVersion:\s*(\d+\.\d+\.\d+[abfp]\d+)\s*$' | Select-Object -First 1
        if (-not $versionEntry) {
            'Unity: ProjectVersion.txt no declara una version de editor valida.'
        }
        else {
            $version = $versionEntry.Matches[0].Groups[1].Value
            if (-not $EditorPath) {
                $EditorPath = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$version\Editor\Unity.exe"
            }
            if (-not (Test-Path -LiteralPath $EditorPath -PathType Leaf)) {
                "Unity: falta el editor $version en '$EditorPath'. Usa -UnityEditorPath si esta instalado en otra ruta."
            }
            else {
                $installedVersion = (Get-Item -LiteralPath $EditorPath).VersionInfo.ProductVersion -replace '_.*$', ''
                if ($installedVersion -ne $version) {
                    "Unity: se requiere el editor $version; '$EditorPath' informa '$installedVersion'."
                }
            }
        }
    }

    $buildSettings = Join-Path $Project 'ProjectSettings/EditorBuildSettings.asset'
    if (Test-Path -LiteralPath $buildSettings -PathType Leaf) {
        $settings = Get-Content -LiteralPath $buildSettings -Raw -Encoding UTF8
        # Unity guarda cada escena en un bloque con enabled, path y guid.
        $enabledScenes = @([regex]::Matches($settings, '(?m)^\s*-\s*enabled:\s*1[ \t]*\r?\n[ \t]*path:[ \t]*(.+?)\s*$') |
            ForEach-Object { $_.Groups[1].Value })
        foreach ($scene in $mainScenes) {
            if ($scene -notin $enabledScenes) {
                "Unity: $scene no esta habilitada en EditorBuildSettings.asset."
            }
        }
        foreach ($scene in $enabledScenes) {
            if (-not (Test-Path -LiteralPath (Join-Path $Project $scene) -PathType Leaf)) {
                "Unity: la lista de escenas habilitadas apunta a un archivo ausente: $scene"
            }
        }
    }

    $assets = Join-Path $Project 'Assets'
    $scripts = Join-Path $assets 'Scripts'
    if (-not (Test-Path -LiteralPath $scripts -PathType Container)) {
        'Unity: falta Assets/Scripts.'
    }
    else {
        foreach ($scriptName in 'Conexion.cs', 'ControladorHuesosMoCap.cs', 'MadgwickAHRS.cs', 'GestorConfiguracionInicial.cs') {
            if (-not (Test-Path -LiteralPath (Join-Path $scripts $scriptName) -PathType Leaf)) {
                "Unity: falta Assets/Scripts/$scriptName"
            }
        }
    }

    $sources = foreach ($dir in 'Scripts', 'Editor', 'Scenes', 'Prefabs') {
        $path = Join-Path $assets $dir
        if (Test-Path -LiteralPath $path -PathType Container) {
            Get-ChildItem -LiteralPath $path -File -Recurse |
                Where-Object Extension -In '.cs', '.unity', '.prefab'
        }
    }
    foreach ($file in $sources) {
        if (-not (Test-Path -LiteralPath ($file.FullName + '.meta') -PathType Leaf)) {
            "Unity: falta el .meta original de $($file.FullName)."
        }
    }

    $assetByGuid = @{}
    foreach ($relative in 'Assets', 'Packages', 'Library/PackageCache') {
        $path = Join-Path $Project $relative
        if (-not (Test-Path -LiteralPath $path -PathType Container)) { continue }
        Get-ChildItem -LiteralPath $path -Filter '*.meta' -File -Recurse |
            Select-String -Pattern '^guid:\s*([0-9a-fA-F]{32})\s*$' |
            ForEach-Object {
                $guid = $_.Matches[0].Groups[1].Value
                $assetPath = $_.Path -replace '\.meta$', ''
                $assetByGuid[$guid] = @($assetByGuid[$guid] | Where-Object { $_ }) + $assetPath
            }
    }

    $serialized = $sources | Where-Object Extension -In '.unity', '.prefab'
    foreach ($file in $serialized) {
        $text = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8
        if ($text -notmatch '^%YAML') {
            "Unity: $($file.FullName) no usa YAML; no se pudieron verificar sus referencias."
            continue
        }
        $guids = [regex]::Matches($text, '\bfileID:\s*-?\d+,\s*guid:\s*([0-9a-fA-F]{32})\b') |
            ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
        foreach ($guid in $guids) {
            # Identificadores internos de Unity (recursos integrados y referencias nulas).
            if ($guid -match '^0{16}[0-9a-fA-F]0{15}$') { continue }
            $targets = @($assetByGuid[$guid] | Where-Object { $_ -and (Test-Path -LiteralPath $_) })
            if ($targets.Count -eq 0) {
                $detail = if ($assetByGuid.ContainsKey($guid)) {
                    "solo existe el .meta de $($assetByGuid[$guid] -join ', ')"
                }
                else {
                    'sin .meta en Assets ni en los paquetes locales'
                }
                "Unity: $($file.Name) referencia el GUID $guid ($detail)."
            }
            elseif ($targets.Count -gt 1) {
                "Unity: $($file.Name) referencia el GUID duplicado $guid ($($targets -join ', '))."
            }
        }
    }
}
