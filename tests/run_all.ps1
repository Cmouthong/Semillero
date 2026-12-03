# run_all.ps1
# Ejecuta todos los tests test_*.ps1 de la carpeta tests.
# Cada test debe salir con 0 si pasa y 1 si falla.

$ErrorActionPreference = 'Continue'
$root = $PSScriptRoot
$tests = Get-ChildItem $root -Filter 'test_*.ps1' -File | Sort-Object Name
$fallos = 0

if ($tests.Count -eq 0) {
    Write-Host "[FAIL] No hay tests test_*.ps1" -ForegroundColor Red
    exit 1
}

foreach ($test in $tests) {
    Write-Host ""
    Write-Host "=== $($test.Name) ===" -ForegroundColor Cyan
    & powershell -NoProfile -ExecutionPolicy Bypass -File $test.FullName
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[FAIL] $($test.Name) (codigo $LASTEXITCODE)" -ForegroundColor Red
        $fallos++
    }
    else {
        Write-Host "[OK]   $($test.Name)" -ForegroundColor Green
    }
}

Write-Host ""
if ($fallos -eq 0) {
    Write-Host "[OK] Todos los tests pasaron ($($tests.Count))" -ForegroundColor Green
    exit 0
}
Write-Host "[FAIL] $fallos de $($tests.Count) tests fallaron" -ForegroundColor Red
exit 1
