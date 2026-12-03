# Sesión actual

- **Estado:** H-007 en curso. La captura de 32 s por COM3 detectó los seis nodos, sin descartes de cola reportados y sin incremento de pérdidas en los tres reportes del receptor. Se comprobó el movimiento de cinco segmentos con el montaje confirmado; falta la cadera. El firmware actual no contabiliza los paquetes rechazados por tamaño.
- **Montaje confirmado y guardado en las preferencias locales del Editor:** #1 antebrazo izquierdo, #2 antebrazo derecho, #3 brazo izquierdo, #4 cadera, #5 brazo derecho y #6 pecho; los demás slots quedan vacíos.
- **Prueba con el montaje confirmado:** Unity cargó los seis vínculos, pero la prueba de grabación agotó su tiempo. Dos lecturas directas de COM3 detectaron cinco nodos; el #4 (`CC:50:E3:3B:C4:81`, cadera) no envió tramas y su contador `rx` no avanzó entre reportes. El usuario confirmó que el #4 funciona bien y que no puede cargarlo ahora; la prueba de cadera sigue pendiente para cuando esté disponible.
- **Repetición sin el #4 (batería descargada):** Unity recibió los otros cinco nodos y verificó sus vínculos con los huesos asignados. El CSV de prueba contiene 239 muestras y 15 columnas Euler con todos los valores numéricos. Se conservó el mapa de seis sensores en el Editor.
- **Prueba de movimiento individual:** #1 antebrazo izquierdo 12,3°; #2 antebrazo derecho 10,8°; #3 brazo izquierdo 15,8°; #5 brazo derecho 8,2°; #6 pecho 6,1°. La comprobación por COM3 terminó para los cinco. Registro: `C:\Semillero-local\unity-build-ugui-final\movimiento-115151.log`.
- **Flujo completo en Unity:** con los mismos cinco sensores se grabaron dos CSV de 300 y 301 muestras. En Comparación, el botón **Iniciar** produjo un reporte y cuatro barras usando el analizador local. Registro: `C:\Semillero-local\unity-build-ugui-final\flujo-completo.log`.
- **Última feature cerrada:** H-004 (herramientas de MAC y auditoría de módulos). H-001 y H-003 también están `done`.
- **Siguiente candidata:** H-008 (manuales).
- **Build de Windows:** detenido por indicación del usuario. Se confirmó que no quedaron procesos de ese build ni se generó un `Tesis.exe` nuevo. No reanudar hasta nueva indicación. Los cambios de Unity están en el commit local `3da8d6e`.
- **Bloqueadas:** H-005 sigue a la espera de validar la importación y compilación desde un clon limpio; H-006 depende también de H-005.
- **Última verificación:** `init.ps1 -RequireUnity` y las dos suites de pruebas pasaron.

## Plantilla para nueva sesión

```
- Fecha:
- Feature:
- Estado: in_progress
- Plan:
  1.
  2.
- Riesgos:
- Archivos previstos:
```
