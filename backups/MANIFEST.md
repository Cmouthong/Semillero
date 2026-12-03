# Respaldos

Inventario de los binarios archivados fuera de Git en `C:\Semillero-local\backups\`.

## Assembly-CSharp.dll — app Tesis MoCap 5.1.2

| Campo | Valor |
|---|---|
| Archivo | `Assembly-CSharp_v5.1.2_original.dll` |
| Origen | `C:\Semillero-local\TesisMoCap\Tesis_Data\Managed\Assembly-CSharp.dll` (copia archivada) |
| Version de Unity | 6000.5.8.6076383 |
| Tamano | 134.656 bytes |
| SHA256 | `6485E21C4D904CE021F002B1865BC03F686EA6BBDB12EE4CC21BE50B44038308` |
| Fecha del respaldo | 2026-12-02 |
| Estado | Original sin modificar |

### Por que existe

La app instalada ejecuta `Tesis_Data\Managed\Assembly-CSharp.dll`, no los `.cs` de
`Tesis_Data`. Si en algun momento se parchea el DLL con dnSpy/ILSpy para corregir
`Conexion.ConnectToPort()` o `GestorConfiguracionInicial.InicializarPuertoCOM()`,
esta copia es la unica forma de volver al comportamiento original.

### Como verificar que sigue intacto

```powershell
(Get-FileHash 'C:\Semillero-local\backups\Assembly-CSharp_v5.1.2_original.dll' -Algorithm SHA256).Hash
# Debe devolver 6485E21C4D904CE021F002B1865BC03F686EA6BBDB12EE4CC21BE50B44038308
```

### Como restaurar

La app existe **dos veces** en este PC y el respaldo solo sobrescribe una copia cada vez:

| Instalacion | Ruta del DLL |
|---|---|
| Instalacion real | `C:\Program Files (x86)\TesisMoCap\Tesis_Data\Managed\Assembly-CSharp.dll` |
| Copia archivada | `C:\Semillero-local\TesisMoCap\Tesis_Data\Managed\Assembly-CSharp.dll` |

```powershell
$respaldo = 'C:\Semillero-local\backups\Assembly-CSharp_v5.1.2_original.dll'

# Copia archivada
Copy-Item $respaldo 'C:\Semillero-local\TesisMoCap\Tesis_Data\Managed\Assembly-CSharp.dll' -Force

# Instalacion real (requiere permisos de administrador)
Copy-Item $respaldo `
  'C:\Program Files (x86)\TesisMoCap\Tesis_Data\Managed\Assembly-CSharp.dll' -Force
```

Cierra `Tesis.exe` antes de restaurar. Para saber cual se ejecuto, mira la primera
linea de `%LOCALAPPDATA%Low\DefaultCompany\Tesis\Player.log` (`Mono path[0] = ...`),
porque el log es compartido por ambas copias.
