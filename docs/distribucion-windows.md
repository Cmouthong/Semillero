# Distribución beta de Windows

SINCO **0.1.0-beta.2** se instala por usuario en Windows 10 21H2 o posterior / Windows 11 x64. El instalador incluye el Player de Unity y el analizador DTW: Unity, Python e Inno Setup solo se necesitan en el equipo de compilación. El receptor físico puede requerir el controlador Silicon Labs CP210x.

## Operación y datos

- El destino predeterminado es `%LOCALAPPDATA%\Programs\SINCO`. Inicio → **SINCO** abre la aplicación.
- Captura guarda en `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Tesis\Registros_MoCap` y Comparación guarda sus PNG en `Graficos` dentro de esa carpeta. La instalación, las actualizaciones y la desinstalación no administran esos archivos ni las preferencias de Unity.
- El selector de Comparación admite CSV de la instalación anterior, discos USB y otras carpetas accesibles. El instalador no mueve las sesiones anteriores. El Editor y los builds habituales conservan sus rutas junto a `Assets` o al ejecutable; los auxiliares de desarrollo también permanecen allí.
- La beta no incluye exportación MP4 ni guarda fotogramas intermedios. El codificador opcional conserva su [flujo de desarrollo](../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md#preparar-el-codificador-de-v%C3%ADdeo). Los vídeos anteriores permanecen en su ubicación original.
- El texto de la [licencia MIT de SINCO](../LICENSE) se instala en `Licencias/SINCO-MIT.txt`. Los componentes de terceros mantienen los términos indicados en `AVISOS.txt`.

## Compilar

1. Prepara un clon limpio con el [avatar original autorizado](architecture.md#restaurar-el-avatar-original) y **Unity 6000.5.8f1** con soporte Windows Mono y licencia activa. El avatar se incorpora al Player; nunca se entrega su FBX, `.meta` o `.unitypackage` suelto. La ficha de [Human Basic Motions FREE](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271) indica **Extension Asset** y **Standard Unity Asset Store EULA**. Quien publique debe contar con el recurso autorizado y revisar el [Apéndice 1 §2.2.1](https://unity.com/legal/as-terms).
2. Prepara CPython oficial **3.13.5 x64** y **Inno Setup 6.7.0**. Puedes obtener Inno Setup en [la entrega oficial](https://github.com/jrsoftware/issrc/releases/tag/is-6_7_0), verificar su firma Authenticode y ejecutarlo con `/PORTABLE=1 /CURRENTUSER /VERYSILENT /NORESTART /DIR="C:\Ruta\InnoPortable"` para usar `ISCC.exe` desde esa carpeta.
3. Desde la raíz, con el Editor cerrado, ejecuta:

   ```powershell
   .\init.ps1 -RequireUnity
   .\scripts\compilar_beta_windows.ps1 -IsccPath "C:\Ruta\InnoPortable\ISCC.exe" `
      -Salida "C:\Entregas\SINCO-beta-2"
   ```

El script toma los archivos de proyecto rastreados en la copia actual y restaura el avatar en una segunda copia sin `Library` ni grabaciones. Construye las tres escenas habilitadas, empaqueta y prueba el analizador en un entorno virtual con versiones fijadas, incorpora los avisos y compila el instalador. La salida debe ser nueva y estar fuera del repositorio. Conserva el instalador, `SHA256SUMS.txt`, el inventario de huellas de las fuentes y los logs. La receta reproduce los pasos y las versiones; no promete instaladores idénticos byte por byte.

Antes de publicar, comprueba la instalación en una máquina Windows x64 limpia con una cuenta estándar, verifica Captura con los nodos y revisa firma del instalador y autorización del avatar. No publiques los binarios de prueba.
