$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\scripts\backlog.ps1')

function Assert-Rejected {
    param($Backlog, [string]$Diagnostic)
    try { Assert-Backlog $Backlog }
    catch {
        if ($_.Exception.Message -notmatch $Diagnostic) { throw }
        Write-Host "[OK] Rechazo: $($_.Exception.Message)"
        return
    }
    throw "Se esperaba rechazo: $Diagnostic"
}

$feature = @{ id = 'H-001'; status = 'pending'; acceptance = @('criterio') }
$list = @{ features = @($feature) }
Assert-Backlog $list
foreach ($id in 'h-001','H-01','H-0001','H-00x',"H-001`n",123,$null) {
    $feature.id = $id
    Assert-Rejected $list 'H-###'
}
$feature.id = 'H-001'
$feature.status = 'blocked'
Assert-Rejected $list 'H-001.*blocked_by'
foreach ($cause in $null," `t",42,@('texto')) {
    $feature.blocked_by = $cause
    Assert-Rejected $list 'H-001.*blocked_by'
}
$feature.blocked_by = 'Falta acceso'
Assert-Backlog $list
