# Comparación angular

**Comparar esta sesión** entrega el CSV exacto de la toma y conserva el perfil aplicado. En Comparación se pueden sustituir los dos archivos. También se puede entrar desde Inicio y escogerlos manualmente. **Probar sin sensores** carga dos CSV sintéticos identificados como demo. [Recorrido y procedencia](../app_flow.md).

| Dato | Cómo leerlo |
|---|---|
| Similitud angular | Describe el parecido entre las series angulares alineadas con DTW. |
| Cobertura | Indica cuántas series de la referencia se compararon. **100 % en 1 de 4** dice que la única serie comparada coincide después del alineamiento; las otras tres quedan fuera del puntaje. |
| Duraciones | Indican cuánto dura cada archivo. Una similitud alta puede coexistir con duraciones distintas; el resultado no evalúa el ritmo. |
| Procedencia | Indica qué archivos se usaron y permite distinguir una demo, una toma grabada y un archivo elegido manualmente. |

El resultado no mide precisión angular física ni evalúa técnica o seguridad. El [protocolo con encoder](../protocolo-precision-angular.md) documenta cómo ensayar la precisión de `Codo_Izq(deg)` con referencia independiente; el protocolo por sí solo no aporta mediciones.

En Windows, el analizador autónomo ejecuta DTW y el script Python es el respaldo admitido en entornos que lo incluyen. El diagnóstico de Captura es auxiliar: el analizador consume los CSV. [Contrato CSV y analizador](../../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md) · [Publicación de la toma](captura-y-diagnostico.md).

**Relacionado:** [qué pruebas respaldan la lectura de Resultados](validacion-y-distribucion.md).
