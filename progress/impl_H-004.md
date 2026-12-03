# Implementación H-004 — MACs y auditoría ESP-01S

- **Feature:** H-004
- **Estado:** implementado
- **Fecha:** 2026-12-02

## Archivos

- `macs_esp01.ps1`
- `macs_esp01.bat`
- `AGENTS.md` sección 8.4

## Funcionalidad

- Modo Flasher: lee la MAC del ESP-01S en COM6 con esptool, sin Arduino.
- Modo Receptor: escucha COM3 a 1 Mbps y lista MACs activas; guarda `macs_detectadas.csv`.
- Modo Auditoría: compara la última captura con cada módulo leído en el flasher; marca `OK` o `NO_TRANSMITE`; guarda `macs_auditoria.csv`.
- Menú de opciones 1-3.

## Verificación

- Sintaxis PowerShell validada.
- Prueba de COM6 ausente: mensaje de error controlado.
- Modo Receptor probado por el usuario: 5 MACs detectadas de 6 nodos.

## Limitación

- La auditoría requiere sacar cada ESP-01S y ponerlo en el flasher; si esptool no lo lee, el módulo puede estar dañado.
