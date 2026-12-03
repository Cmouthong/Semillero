$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $root 'scripts/unity_preflight.ps1')

function Write-Fixture {
    param([string]$Relative, [string]$Content)
    $path = Join-Path $project $Relative
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $path) | Out-Null
    Set-Content -LiteralPath $path -Value $Content -Encoding ASCII
}

function Assert-Issue {
    param([object[]]$Issues, [string]$Pattern)
    if (-not ($Issues -match $Pattern)) {
        throw "Expected issue matching '$Pattern'. Got: $($Issues -join '; ')"
    }
}

$project = Join-Path ([IO.Path]::GetTempPath()) "mocap unity $([guid]::NewGuid())"
New-Item -ItemType Directory -Path $project | Out-Null
try {
    $issues = @(Get-UnityProjectIssues -Project $project)
    Assert-Issue $issues 'falta Packages/manifest\.json'
    Assert-Issue $issues 'falta Assets/Scripts'

    $scenes = 'MenuPrincipal', 'EscenaCapturaMoCap', 'EscenaComparacion'
    $guid = '72000000000000000000000000000001'
    foreach ($scene in $scenes) {
        Write-Fixture "Assets/Scenes/$scene.unity" "%YAML 1.1`nm_Script: {fileID: 11500000, guid: $guid, type: 3}"
        Write-Fixture "Assets/Scenes/$scene.unity.meta" 'fileFormatVersion: 2'
    }
    Write-Fixture 'ProjectSettings/EditorBuildSettings.asset' @'
EditorBuildSettings:
  m_Scenes:
  - enabled: 1
    path: Assets/Scenes/MenuPrincipal.unity
  - enabled: 0
    path: Assets/Scenes/EscenaCapturaMoCap.unity
  - enabled: 1
    path: Assets/Scenes/EscenaComparacion.unity
'@
    Write-Fixture 'Packages/manifest.json' '{"dependencies": {}}'
    Write-Fixture 'Assets/Scripts/Conexion.cs.meta' "guid: $guid"
    $issues = @(Get-UnityProjectIssues -Project $project)
    Assert-Issue $issues 'EscenaCapturaMoCap\.unity no esta habilitada'
    Assert-Issue $issues 'GUID .*solo existe el \.meta.*Conexion'
    if ($issues -match 'MenuPrincipal\.unity no esta habilitada|manifest\.json') {
        throw "False positive: $($issues -join '; ')"
    }

    Write-Fixture 'Assets/Scripts/Conexion.cs' 'class Conexion {}'
    $issues = @(Get-UnityProjectIssues -Project $project)
    if ($issues -match $guid) { throw "Existing GUID was flagged: $($issues -join '; ')" }

    Write-Fixture 'Packages/com.test/Duplicate.cs' 'class Duplicate {}'
    Write-Fixture 'Packages/com.test/Duplicate.cs.meta' "guid: $guid"
    Write-Fixture 'Packages/manifest.json' '{"wrong":true}'
    Write-Fixture 'ProjectSettings/ProjectVersion.txt' 'm_EditorVersion: 6000.5.8f1'
    $issues = @(Get-UnityProjectIssues -Project $project -EditorPath (Join-Path $project 'Unity.exe'))
    Assert-Issue $issues 'GUID duplicado'
    Assert-Issue $issues 'no declara un objeto dependencies'
    Assert-Issue $issues 'falta el editor 6000\.5\.8f1'
    Write-Host '[OK] Unity preflight: missing files, build scene list, GUID resolution and editor version.'
}
finally {
    Remove-Item -LiteralPath $project -Recurse -Force
}
