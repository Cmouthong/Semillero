<#
.SYNOPSIS
    Obtiene la direccion MAC de modulos ESP-01S (ESP8266) sin abrir Arduino IDE.

.DESCRIPTION
    Muestra el numero fijo por MAC del inventario de sensores de Unity.

    Modo Flasher:
        Lee la MAC directamente del ESP-01S colocado en el flasher FTDI (COM6).
        Usa esptool. No requiere receptor ni Arduino IDE.

    Modo Receptor:
        Escucha el puerto serial del receptor ESP32 (COM3, 1.000.000 baudios)
        y muestra las MAC de todos los nodos que esten transmitiendo.
        Cierra Tesis MoCap y el Monitor Serie de Arduino antes de usarlo.

.PARAMETER Modo
    Flasher o Receptor.

.PARAMETER PuertoFlasher
    Puerto del flasher FTDI. Por defecto COM6.

.PARAMETER PuertoReceptor
    Puerto del receptor ESP32. Por defecto COM3.

.PARAMETER Segundos
    Duracion de la escucha en modo Receptor. Por defecto 20 segundos.

.EXAMPLE
    .\macs_esp01.ps1 -Modo Flasher
    .\macs_esp01.ps1 -Modo Receptor -Segundos 30
#>

[CmdletBinding()]
param(
    [ValidateSet('Flasher', 'Receptor', 'Auditoria')]
    [string]$Modo = 'Flasher',

    [string]$PuertoFlasher = 'COM6',
    [string]$PuertoReceptor = 'COM3',
    [int]$Segundos = 20
)

$ErrorActionPreference = 'Stop'

function Normalizar-Mac {
    param([string]$Texto)

    if ([string]::IsNullOrWhiteSpace($Texto)) { return '' }

    $hex = ($Texto -replace '[^0-9A-Fa-f]', '').ToUpper()
    if ($hex.Length -ne 12) { return $Texto.Trim().ToUpper() }

    $partes = @()
    for ($i = 0; $i -lt 12; $i += 2) {
        $partes += $hex.Substring($i, 2)
    }
    return ($partes -join ':')
}

function Leer-InventarioSensores {
    $ruta = Join-Path $PSScriptRoot 'Tesis Unity\Assets\Configuracion de sensores\ConfiguracionSensores.asset'
    $inventario = @{}
    if (Test-Path -LiteralPath $ruta -PathType Leaf) {
        $texto = Get-Content -LiteralPath $ruta -Raw
        # Unity serializa el inventario como una lista entre campos de nivel superior.
        $lista = [regex]::Match($texto, '(?ms)^  inventario:[ \t]*\r?\n(.*?)(?=^  \w+:|\z)')
        $patron = '(?m)^  - numero: ([1-9][0-9]*)[ \t]*\r?\n    mac: ([0-9A-Fa-f]{2}(?::[0-9A-Fa-f]{2}){5})[ \t]*\r?$'
        foreach ($sensor in [regex]::Matches($lista.Groups[1].Value, $patron)) {
            $inventario[(Normalizar-Mac $sensor.Groups[2].Value)] = $sensor.Groups[1].Value
        }
    }
    if ($inventario.Count -eq 0) {
        Write-Warning 'No se encontro el inventario de numeros de Unity. La lectura de MAC sigue disponible.'
    }
    return $inventario
}

function Obtener-NumeroSensor {
    param([string]$Mac)

    if ($numerosPorMac.ContainsKey($Mac)) { return $numerosPorMac[$Mac] }
    return 'Sin asignar'
}

function Buscar-Esptool {
    $candidatos = @()

    $base32 = Join-Path $env:LOCALAPPDATA 'Arduino15\packages\esp32\tools\esptool_py'
    if (Test-Path $base32) {
        $candidatos += Get-ChildItem $base32 -Recurse -Filter 'esptool.exe' -ErrorAction SilentlyContinue
    }

    $base8266 = Join-Path $env:LOCALAPPDATA 'Arduino15\packages\esp8266\tools'
    if (Test-Path $base8266) {
        $candidatos += Get-ChildItem $base8266 -Recurse -Filter 'esptool.exe' -ErrorAction SilentlyContinue
    }

    if ($candidatos.Count -eq 0) { return $null }
    return ($candidatos | Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName)
}

function Obtener-MacDesdeFlasher {
    param(
        [string]$Puerto,
        [switch]$Silencioso
    )

    $esptool = Buscar-Esptool
    if (-not $esptool) {
        if (-not $Silencioso) {
            Write-Host 'No se encontro esptool.exe en Arduino15.' -ForegroundColor Red
            Write-Host 'Instala el core ESP32 o ESP8266 en Arduino IDE, o ejecuta el modo Receptor.' -ForegroundColor Yellow
        }
        return $null
    }

    if (-not $Silencioso) {
        Write-Host "Leyendo MAC desde $Puerto con esptool..." -ForegroundColor Cyan
        Write-Host 'El ESP-01S debe estar en modo PROG y el flasher conectado por USB.' -ForegroundColor DarkGray
        Write-Host ''
    }

    $errorPrevio = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $salida = & $esptool --port $Puerto --baud 115200 read_mac 2>&1
        $codigo = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $errorPrevio
    }

    if (-not $Silencioso) {
        $salida | ForEach-Object {
            $texto = $_.ToString()
            if ($texto -notmatch '^System\.Management\.Automation\.RemoteException$') {
                Write-Host $texto
            }
        }
    }

    $linea = $salida | Select-String -Pattern 'MAC:\s*([0-9A-Fa-f:]{17})' | Select-Object -First 1
    if ($linea) {
        return (Normalizar-Mac $linea.Matches[0].Groups[1].Value)
    }

    if (-not $Silencioso) {
        Write-Host ''
        Write-Host 'No se pudo leer la MAC. Revisa:' -ForegroundColor Yellow
        Write-Host " - Que el flasher FTDI este en $Puerto"
        Write-Host ' - Que el ESP-01S este en modo PROG'
        Write-Host " - Que ningun otro programa use $Puerto"
        Write-Host " - Codigo de esptool: $codigo"
    }
    return $null
}

function Leer-DesdeFlasher {
    param([string]$Puerto)

    $mac = Obtener-MacDesdeFlasher -Puerto $Puerto
    if ($mac) {
        Write-Host ''
        Write-Host "MAC del ESP-01S: $mac" -ForegroundColor Green
        Write-Host "Numero asignado: $(Obtener-NumeroSensor $mac)" -ForegroundColor Green
    }
}

function Leer-DesdeReceptor {
    param([string]$Puerto, [int]$Segundos)

    $puertos = [System.IO.Ports.SerialPort]::GetPortNames()
    if ($puertos -notcontains $Puerto) {
        Write-Host "El puerto $Puerto no existe o no esta conectado." -ForegroundColor Red
        Write-Host "Puertos disponibles: $($puertos -join ', ')" -ForegroundColor Yellow
        return
    }

    $sp = New-Object System.IO.Ports.SerialPort($Puerto, 1000000, 'None', 8, 'One')
    $sp.ReadTimeout = 1000
    $sp.DtrEnable = $false
    $sp.RtsEnable = $false

    $macs = @{}
    $buffer = ''
    $fin = (Get-Date).AddSeconds($Segundos)

    try {
        $sp.Open()
        Write-Host "Escuchando $Puerto a 1.000.000 baudios durante $Segundos segundos..." -ForegroundColor Cyan
        Write-Host 'Cierra Tesis MoCap y el Monitor Serie de Arduino antes de ejecutar esto.' -ForegroundColor DarkGray
        Write-Host ''

        while ((Get-Date) -lt $fin) {
            $chunk = $sp.ReadExisting()
            if (-not [string]::IsNullOrEmpty($chunk)) {
                $buffer += $chunk

                while ($buffer.Contains("`n")) {
                    $idx = $buffer.IndexOf("`n")
                    $linea = $buffer.Substring(0, $idx).Trim()
                    $buffer = $buffer.Substring($idx + 1)

                    if ([string]::IsNullOrWhiteSpace($linea)) { continue }

                    $m = [regex]::Match($linea, '\{([0-9A-Fa-f]{2}(?::[0-9A-Fa-f]{2}){5}),')
                    if ($m.Success) {
                        $mac = Normalizar-Mac $m.Groups[1].Value

                        if (-not $macs.ContainsKey($mac)) {
                            $macs[$mac] = [pscustomobject]@{
                                Numero    = Obtener-NumeroSensor $mac
                                MAC       = $mac
                                Paquetes  = 0
                                UltimaVez = (Get-Date)
                            }
                            Write-Host "Nuevo sensor: $mac | Numero: $($macs[$mac].Numero)" -ForegroundColor Green
                        }

                        $macs[$mac].Paquetes++
                        $macs[$mac].UltimaVez = Get-Date
                    }
                }
            }

            Start-Sleep -Milliseconds 20
        }
    }
    catch {
        Write-Host "Error abriendo/leyendo $Puerto : $($_.Exception.Message)" -ForegroundColor Red
    }
    finally {
        if ($sp.IsOpen) { $sp.Close() }
        $sp.Dispose()
    }

    if ($macs.Count -eq 0) {
        Write-Host ''
        Write-Host 'No se detectaron MACs. Revisa:' -ForegroundColor Yellow
        Write-Host ' - Que al menos un ESP-01S este encendido y con la MAC del receptor correcta'
        Write-Host -NoNewline ' - Que el receptor este en '
        Write-Host -NoNewline 'sketch_oct23a' -ForegroundColor Cyan
        Write-Host ' y conectado a COM3'
        Write-Host ' - Que Tesis MoCap y Arduino esten cerrados (solo un programa por puerto)'
        return
    }

    Write-Host ''
    Write-Host "MACs detectadas ($($macs.Count)):" -ForegroundColor Green
    $macs.Values | Sort-Object MAC | Format-Table -AutoSize

    $csv = Join-Path $PSScriptRoot 'macs_detectadas.csv'
    $macs.Values |
        Sort-Object MAC |
        Select-Object MAC, Paquetes, UltimaVez, Numero |
        Export-Csv -Path $csv -NoTypeInformation -Encoding UTF8

    Write-Host "Resultado guardado en: $csv" -ForegroundColor Cyan
}

function Invoke-Auditoria {
    param([string]$Puerto)

    $csv = Join-Path $PSScriptRoot 'macs_detectadas.csv'
    if (-not (Test-Path $csv)) {
        Write-Host 'No existe macs_detectadas.csv.' -ForegroundColor Red
        Write-Host 'Ejecuta primero la opcion 2 (Modo Receptor) con todos los modulos encendidos.' -ForegroundColor Yellow
        return
    }

    $detectadas = @{}
    Import-Csv -Path $csv | ForEach-Object {
        $mac = Normalizar-Mac $_.MAC
        if ($mac) { $detectadas[$mac] = $_ }
    }

    if ($detectadas.Count -eq 0) {
        Write-Host 'La ultima captura no tiene MACs. Ejecuta de nuevo la opcion 2.' -ForegroundColor Red
        return
    }

    $fechaCsv = (Get-Item $csv).LastWriteTime
    Write-Host "Ultima captura: $fechaCsv ($($detectadas.Count) MACs detectadas)" -ForegroundColor Cyan
    Write-Host ''
    Write-Host 'PASO 1: con todos los modulos encendidos, ejecuta la opcion 2.' -ForegroundColor DarkGray
    Write-Host 'PASO 2: ahora lee cada modulo en el flasher, uno por uno.' -ForegroundColor DarkGray
    Write-Host ''

    $auditoria = @{}

    while ($true) {
        $resp = Read-Host "Coloca un ESP-01S en el flasher y pulsa Enter (o escribe 'fin')"
        if ($resp -match '^(fin|salir|q)$') { break }

        $mac = Obtener-MacDesdeFlasher -Puerto $Puerto -Silencioso
        if (-not $mac) {
            Write-Host 'No se pudo leer la MAC. Revisa el flasher, el modo PROG y la conexion USB.' -ForegroundColor Red
            Write-Host 'Si esptool no lee el modulo, el ESP-01S podria estar danado.' -ForegroundColor Yellow
            continue
        }

        $numero = Obtener-NumeroSensor $mac
        if ($detectadas.ContainsKey($mac)) {
            Write-Host "OK: $mac (numero: $numero) SI transmitio en la ultima captura." -ForegroundColor Green
            $estado = 'OK'
        }
        else {
            Write-Host "ALERTA: $mac (numero: $numero) NO aparece en la ultima captura." -ForegroundColor Red
            Write-Host '        Ese modulo no transmitio: revisa ESP-01S, alimentacion, antena o MAC destino.' -ForegroundColor Yellow
            $estado = 'NO_TRANSMITE'
        }

        $auditoria[$mac] = [pscustomobject]@{
            Numero = $numero
            MAC    = $mac
            Estado = $estado
            Fecha  = (Get-Date)
        }
    }

    if ($auditoria.Count -eq 0) {
        Write-Host 'No se audito ningun modulo.' -ForegroundColor Yellow
        return
    }

    Write-Host ''
    Write-Host 'Resumen de auditoria:' -ForegroundColor Cyan
    $auditoria.Values | Sort-Object MAC | Format-Table -AutoSize

    $ok = @($auditoria.Values | Where-Object { $_.Estado -eq 'OK' }).Count
    $fallos = @($auditoria.Values | Where-Object { $_.Estado -eq 'NO_TRANSMITE' }).Count
    Write-Host "Modulos auditados: $($auditoria.Count) | OK: $ok | No transmiten: $fallos" -ForegroundColor Green

    $noAuditadas = @($detectadas.Keys | Where-Object { -not $auditoria.ContainsKey($_) })
    if ($noAuditadas.Count -gt 0) {
        Write-Host ''
        Write-Host 'MACs detectadas que no pasaste por el flasher:' -ForegroundColor Yellow
        $noAuditadas | Sort-Object | ForEach-Object { Write-Host " - $_ (numero: $(Obtener-NumeroSensor $_))" }
    }

    $outCsv = Join-Path $PSScriptRoot 'macs_auditoria.csv'
    $auditoria.Values |
        Sort-Object MAC |
        Select-Object MAC, Estado, Fecha, Numero |
        Export-Csv -Path $outCsv -NoTypeInformation -Encoding UTF8

    Write-Host "Resultado guardado en: $outCsv" -ForegroundColor Cyan
}

$numerosPorMac = Leer-InventarioSensores
switch ($Modo) {
    'Flasher'   { Leer-DesdeFlasher -Puerto $PuertoFlasher }
    'Receptor'  { Leer-DesdeReceptor -Puerto $PuertoReceptor -Segundos $Segundos }
    'Auditoria' { Invoke-Auditoria -Puerto $PuertoFlasher }
}
