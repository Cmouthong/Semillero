# H-068 · Implementación documental (R2)

Entrega local: [plan CAFA](../docs/plan-calibracion-funcional.md) y este informe. El líder gestiona el [backlog](../feature_list.json) y Git. Al arrancar aún no figuraba H-068; se informó y luego se confirmó como única `in_progress`.

## Evidencia por criterio

1. **Alineación.** Lectura de `Conexion.cs`, `ControladorHuesosMoCap.cs` y [montaje actual](../docs/architecture.md#calibración). El plan separa orientación fija, montaje, giro relativo conjugado al avatar y restricción. Define entradas, salida, rechazo y validación con gestos reservados.
2. **Reproducción física.** Contraste con `sketch_oct23b.ino` y recorrido de escritorio: caras opuestas sin cargar componentes, tres giros, comparación por etapas, registro y controles negativos. El criterio doméstico es sentido y plano; la exactitud requiere [H-050](../docs/protocolo-precision-angular.md).
3. **Secuencia.** Contrastada con H-069–H-076: iniciar sin sensores; H-071 solo requiere H-069. Convergen H-070 y H-071 en el piloto de un brazo, previo al codo. La investigación sobre deriva puede partir del piloto.

## Verificación y límites

- Corrección de revisión: los giros de ida y vuelta son de amplitud libre. Se evalúan el canal predominante y el cambio de signo, sin usar los cantos del libro para estimar un ángulo.

- `.\init.ps1` al inicio y cierre: seis pruebas aprobadas. Sin comprobación de Unity; avisos de entorno de hardware y ejecutable instalado.
- `python -B` con `ENLACE`, `lineas` y `anclas` de `tests/verificar_wiki.py` sobre ambos archivos: destinos relativos y anclas comprobados.
- Ayudas: instrucciones del rol, lectura de fuentes y comprobaciones locales. Riesgo: un gesto erróneo repetible puede producir una alineación coherente pero falsa; por eso se reserva otra trayectoria. Pendientes la implementación, el banco sintético, las trazas físicas y la revisión independiente. No se ejecutaron Unity ni ensayos con dispositivos.
