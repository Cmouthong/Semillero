# Tesis MoCap — workspace

Sistema de captura de movimiento con ESP-01S + ICM-20948, receptor ESP32 y la app Unity **Tesis MoCap 5.1.2**.

## Arranque rápido

```powershell
cd C:\Semillero
.\init.ps1
```

Si `init.ps1` está verde, abre [AGENTS.md](AGENTS.md) y sigue el mapa.

## Componentes

| Ruta | Qué es |
|---|---|
| `sketch_oct23a\sketch_oct23a.ino` | Receptor ESP32, salida serial a 1 Mbps |
| `sketch_oct23b\sketch_oct23b.ino` | Emisor ESP-01S, 60 Hz, 22 bytes |
| `Tesis Unity\` | Proyecto Unity parcialmente recuperado: código C#, escenas, prefabs y configuración |
| `presets\presets_ejes.json` | Presets de ejes por slot y ejercicio |
| `scripts\` | Gestor de presets |
| `macs_esp01.ps1` / `.bat` | MACs y auditoría de módulos ESP-01S |
| `tests\` | Pruebas ejecutables |
| `docs\` | Arquitectura, convenciones, verificación |
| `progress\` | Estado de sesiones |
| `docs\manuales\` | Manuales de usuario y sistema |
| `references\firmware-legacy\` | Firmware anterior y visor HTML de referencia |
| `backups\MANIFEST.md` | Ubicación y verificación del respaldo local |

## Arnés

- `init.ps1` valida el entorno base. Para Unity, usa `.\init.ps1 -RequireUnity`.
- `feature_list.json` define el backlog.
- `progress/current.md` y `progress/history.md` conservan el estado.
- `.agents/` define líder, implementador y revisor.
- `CHECKPOINTS.md` define el estado final correcto.
- El workspace es un repo git (rama `main`) desde 2026-12-02. Sin remoto: configura uno con `git remote add origin <url>` si quieres respaldo fuera del disco.

## Unity

Edita los scripts en `Tesis Unity\Assets\Scripts\`. El proyecto todavía necesita archivos originales antes de poder compilarse; consulta [el inventario y la política de Git](docs/unity-roadmap.md) y [la verificación desde una copia limpia](docs/verification.md#unity).

La app instalada se abre desde `C:\Program Files (x86)\TesisMoCap\Tesis.exe`. La copia del build, `Scripts_Unity` y el ZIP quedaron fuera de Git en `C:\Semillero-local\`.

## Presets de ejes

```powershell
.\presets_ejes.bat
```

Calibra una vez cada grupo en la app, captura con la opción C y luego aplica el ejercicio. Ver [docs/presets.md](docs/presets.md).

## Hardware

- Receptor: ESP32 DevKit V1, COM3, MAC `68:09:47:9E:79:6C`.
- Nodos: ESP-01S, flasher FTDI, COM6.
- Monitor serial: **1.000.000**.
- Solo un programa puede abrir COM3 a la vez.

## Documentación

- [AGENTS.md](AGENTS.md) — contexto y mapa.
- [docs/harness.md](docs/harness.md) — cómo trabaja el arnés.
- [docs/verification.md](docs/verification.md) — cómo verificar.
- [docs/unity-roadmap.md](docs/unity-roadmap.md) — trabajo futuro en Unity.
