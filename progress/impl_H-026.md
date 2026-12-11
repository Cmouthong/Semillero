# H-026 — Lectura serie del CP210x

`Conexion.AbrirPuertoSerie` reemplaza `ReadExisting` por lecturas ASCII de hasta 2.048 bytes en un búfer reutilizable. Solo llama a `Read` cuando hay bytes disponibles; un `TimeoutException` se trata como una lectura vacía. Los demás errores llegan al manejo del hilo existente, que cierra el puerto y permite reintentar. Se conservan el COM explícito, 1.000.000 baudios y el ensamblado de líneas fragmentadas por `\n`.

## Verificación

- `.\init.ps1 -RequireUnity`: pasó antes y después del cambio, incluidas las dos suites del arnés. El preflight es estático.
- Prueba focal en PowerShell: se compiló el cuerpo de `AbrirPuertoSerie` con un puerto doble y se verificó que evita `Read` con cero bytes, limita el pedido a 2.048, decodifica solo los bytes leídos, ignora el timeout, propaga `IOException` y libera el puerto.
- **Banco de Captura aprobado:** `.\tests\run_perfil_ejercicio.ps1 -PythonPath <módulos> -VerificarOverlayCaptura` pasó perfiles, reinicio y las comprobaciones H-022/H-023/H-025 a 640 × 480, 1536 × 864 y 3840 × 1080. Incluye reconstrucción de tramas fragmentadas, estados de señal y reintento con E/S simulada. Logs: `%LOCALAPPDATA%\Temp\opencode\H009-5a7d311f`.
- **Prueba física aprobada:** Unity 6000.5.8f1 abrió COM5 a 1.000.000 baudios, recibió tramas recientes del sensor #4 (`CC:50:E3:3B:C4:81`), guardó un CSV con 119 filas de datos y volvió a recibir tramas del #4 tras reabrir el puerto. No se registraron errores `[SERIAL]`. Evidencia: `%LOCALAPPDATA%\Temp\opencode\H026-COM5\Editor.log`, líneas 9843–9984, y `P\Registros_MoCap\SesionMoCap_2026-12-10_22-47-11-527.csv` en esa copia. `Conexion.cs` coincide por SHA-256 con el del repositorio; los PlayerPrefs son aislados y el vídeo se desactivó para la prueba batch. El alcance fue enlace, grabación de CSV y reapertura, sin evaluar la calidad de los ángulos.
