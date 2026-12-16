function Assert-Backlog {
    param($Backlog)

    if ($Backlog.features -isnot [array] -or !$Backlog.features.Count) {
        throw 'features debe ser un array no vacio.'
    }
    $ids = @{}
    $active = 0
    foreach ($f in $Backlog.features) {
        if ($f.id -isnot [string] -or $f.id -cnotmatch '\AH-[0-9]{3}\z') {
            throw "ID invalido '$($f.id)': se espera H-###."
        }
        if ($ids.ContainsKey($f.id)) { throw "ID duplicado: $($f.id)" }
        $ids[$f.id] = $true
        if ($f.status -isnot [string] -or $f.status -cnotin 'pending','in_progress','done','blocked') {
            throw "Estado invalido en $($f.id): $($f.status)"
        }
        if ($f.status -eq 'in_progress') { $active++ }
        if ($f.status -eq 'blocked' -and
            ($f.blocked_by -isnot [string] -or [string]::IsNullOrWhiteSpace($f.blocked_by))) {
            throw "$($f.id): blocked requiere una causa en blocked_by."
        }
        if ($f.acceptance -isnot [array] -or !$f.acceptance.Count) {
            throw "$($f.id): acceptance debe ser un array no vacio."
        }
        foreach ($criterion in $f.acceptance) {
            if ($criterion -isnot [string] -or [string]::IsNullOrWhiteSpace($criterion)) {
                throw "$($f.id): acceptance solo admite cadenas no blancas."
            }
        }
    }
    if ($active -gt 1) { throw "Hay $active features in_progress; maximo 1." }
}
