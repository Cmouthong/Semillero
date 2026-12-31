# Comparación angular

**Comparar esta sesión** entrega el CSV exacto de la toma y conserva el perfil aplicado. En Comparación se pueden sustituir los dos archivos. También se puede entrar desde Inicio y escogerlos manualmente. **Probar sin sensores** carga dos CSV sintéticos identificados como demo. [Recorrido y procedencia](../app_flow.md).

| Dato | Cómo leerlo |
|---|---|
| Similitud angular | Describe el parecido entre las series angulares alineadas con DTW. |
| Cobertura | Indica cuántas series de la referencia se compararon. **100 % en 1 de 4** dice que la única serie comparada coincide después del alineamiento; las otras tres quedan fuera del puntaje. |
| Duraciones | Indican cuánto dura cada archivo. Una similitud alta puede coexistir con duraciones distintas; el resultado no evalúa el ritmo. |
| Procedencia | Indica qué archivos se usaron y permite distinguir una demo, una toma grabada y un archivo elegido manualmente. |

El resultado no mide precisión angular física ni evalúa técnica o seguridad. El [protocolo con encoder](../protocolo-precision-angular.md) documenta cómo ensayar la precisión de `Codo_Izq(deg)` con referencia independiente; el protocolo por sí solo no aporta mediciones.

En Windows, el analizador autónomo ejecuta DTW y el script Python es el respaldo admitido en entornos que lo incluyen. El analizador consume los CSV; el diagnóstico de Captura es auxiliar. [Manual de cálculo y análisis](../../Tesis%20Unity/Documentacion/manual_calculo_angulos_y_ia.md) · [Publicación de la toma](captura-y-diagnostico.md).

Captura puede guardar solo telemetría. DTW necesita al menos una serie angular comparable en el par, con muestras numéricas y finitas. Las celdas vacías de una toma `ContinuidadV1` se excluyen de la similitud y quedan en blanco en las gráficas. Los CSV legados pueden omitir el tiempo o incluir campos de telemetría que el lector ignora. El promedio bilateral de cadera se puede derivar si están ambos lados en el mismo archivo; un lateral aislado solo se compara con ese mismo lado. [Requisitos del par y casos legados](../contrato-sesion.md#requisitos-del-par-para-dtw-y-csv-legados).

La [prueba de H-061](../../tests/verificar_contrato.py) usa CSV sintéticos emitidos en C#: verifica las cuatro claves de `__JSON_DATA__` al comparar dos tomas compatibles y comprueba que no hay resultado JSON para pares con solo telemetría en una toma o con ángulos disjuntos.

El [informe exportable](../../Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md#exportar-un-informe-de-sesión) conserva el contexto del análisis para leerlo fuera de SINCO. Un porcentaje alto con cobertura parcial sigue describiendo solo las series comparadas. Los CSV legados pueden tener un resultado DTW válido sin duración, repeticiones o ROM disponibles.

**Relacionado:** [qué pruebas respaldan la lectura de Resultados](validacion-y-distribucion.md).
