# CAFA: plan de calibración anatómica funcional automática

**Investigación en pausa desde el 21 de diciembre de 2026.** Para las próximas pruebas del equipo, seguir el [plan de captura simple con montaje estándar](plan-captura-simple.md). Los criterios que siguen se conservan para quien retome CAFA.

**Propuesta, no función disponible.** La pregunta del piloto es si un nodo montado de distintas maneras mueve el brazo en el plano y sentido pedidos. La [calibración actual](architecture.md#calibración) con **C** fija una referencia quieta; la gravedad no determina el rumbo. CAFA añadiría un movimiento dirigido por nodo, sin cambiar firmware, protocolo ni CSV. El [backlog](../feature_list.json) rige estados, dependencias y aceptación.

## Banco de un nodo

Usar una mesa, un libro o cuaderno cerrado como referencia visual, una correa y una pared. Basta lo que haya en casa. Identificar el COM del receptor y la MAC del emisor por movimiento, con un único lector. Dejar el nodo quieto durante el arranque y la corrección de sesgo. Registrar la señal recibida antes de filtrar; el emisor ya resta sesgo al giro.

1. **Nombrar las caras.** Dibujar el nodo visto por la cara del sensor, con un extremo reconocible arriba. Llamar A a esa cara, B al reverso, C al extremo superior, D al inferior, E al borde derecho y F al izquierdo. Anotar el rasgo elegido. Son nombres físicos, no ejes del chip.
2. **Seis caras.** Sujetar por bordes rígidos libres, en el aire sobre la mesa, sin apoyar ni comprimir pines, cables o batería. Si no hay agarre seguro, parar. Orientar hacia el techo A, B, C, D, E y F por turno. Usar la tapa del libro como horizontal y la pared como vertical. Mantener 5 s por cara; tomar la media de los 3 s centrales. Repetir en orden inverso. En reposo esperar norma cercana a 1 g, giro cercano a cero y un componente dominante de aceleración que invierta signo en cada par opuesto. Los tres pares deben cubrir tres ejes distintos. Anotar el mapa observado; si es ambiguo, repetir antes de asignar ejes.
3. **Giros.** Con A arriba y C lejos del cuerpo, inclinar C hacia abajo y volver; repetir bajando E. Luego, sin inclinar A, girar C hacia la derecha visto desde arriba y volver. Elegir una amplitud cómoda y libre en cada gesto, sin medir ni intentar alcanzar un ángulo. Hacer tres ciclos por gesto, 2 s por trayecto y 2 s quieto en los extremos. Predecir el eje y signo de giro con el mapa y la regla de la mano derecha del sensor. Verificar predominio del eje previsto e inversión al volver. En el último giro la gravedad apenas cambia: comprobar el giroscopio, no inferir rumbo del acelerómetro.

Si falla la señal, revisar identificación, unidades, pérdidas, arranque y sujeción antes de probar el avatar. No corregir a ojo con los mapas manuales.

## Estimador propuesto

Empezar sin hardware por H-069: simular una trayectoria conocida y observar con la calibración estática qué cambia al variar el rumbo inicial. H-071 depende solo de ese banco y puede avanzar en paralelo al diagnóstico físico H-070. Separar el adaptador de Captura de un cálculo puro, sin escena, reloj global, puerto ni preferencias. Entradas por nodo: ventanas fechadas de aceleración, giro, orientación fija 6-DoF, referencia del hueso en T y lado. Salida: referencia y alineación normalizada o rechazo con motivo; conservar métricas en ambos casos. Aplicar una sola vez la conversión fija de `Conexion` y distinguir vectores polares de ejes de rotación al cambiar de mano.

1. Con el torso quieto, brazo extendido lateralmente en T y pulgar hacia delante, tomar 3 s estables. Obtener la vertical del reposo y `Q0`, orientación sensor → marco del filtro. Para `Q(t)` en la misma convención, calcular `D(t) = Q(t) · inv(Q0)`.
2. Bajar el brazo recto por el costado hacia el muslo en 3 s, sin adelantarlo ni girarlo sobre sí mismo. Parar 2 s y volver a T. Repetir tres veces. Usar **solo las bajadas**: estimar en el marco del filtro el eje firmado de los incrementos `Q(i) · inv(Q(i−1))` por arco corto, proyectarlo sobre la horizontal y comprobar que las repeticiones coinciden. No mezclar la subida ni promediar ejes sin signo.
3. Con verticales alineadas, resolver el giro de rumbo `H` que lleva ese eje horizontal al eje del avatar que rota el brazo de T hacia abajo, específico de cada lado. Derivar el signo del giro esperado del avatar, no de la cámara. En marco avatar: `D_A = H · D · inv(H)` y `B = D_A · B_T`, con `B_T` la orientación del hueso en T. Pasar a mundo por la raíz una sola vez antes de restringir. En el banco variar rumbo inicial, montaje, lado y rotación de raíz; comparar contra trayectorias previstas independientemente del estimador.
4. Fijar umbrales de quietud, vigencia, movimiento mínimo, predominio y dispersión antes del piloto. Rechazar huecos, muestras inválidas, T inestable, giro insuficiente, eje casi vertical o bajadas discordantes. Un gesto sistemáticamente equivocado puede parecer coherente: exigir validación aparte antes de activar. Ante rechazo, indicar causa, conservar la referencia anterior y repetir la toma.

## Piloto y decisión

**H-072: un solo `UpperArm`** tras H-070 y H-071. Fijar con la correa entre hombro y codo, por ejemplo en el brazo izquierdo (`LeftUpperArm`). Comprobar la asignación por MAC y ubicación, no por la etiqueta. El montaje es la relación rígida nodo–segmento: si la correa desliza, repetir el ajuste. De pie, espalda paralela a la pared, dejar espacio para moverse. Tras ajustar, bloquear los parámetros. Desde el brazo al costado, hacer tres ciclos separados de cada gesto, sin mover el tronco:

| Gesto reservado | Resultado esperado desde la perspectiva de la persona |
|---|---|
| Elevar lateralmente y volver | Codo hacia fuera y arriba, paralelo a la pared; vuelve al costado. |
| Elevar al frente y volver | Codo hacia delante y arriba, perpendicular a la pared; no sale lateralmente. |
| Con codo doblado y pegado al cuerpo, abrir el antebrazo y volver | Rotación del brazo sobre su eje, en sentido de apertura y cierre; codo estable. Observar el eje transversal del hueso. |

Comparar en los mismos instantes **señal cruda → orientación fija → candidata pre → post restricción anatómica → pose visible**. Instrumentar esas etapas en el futuro banco; el CSV de ángulos por sí solo no basta. En `UpperArm` se espera pre ≈ post. Si falla ya la candidata, revisar marcos y gesto; si solo falla post, revisar la restricción y el padre; si solo falla la pose, revisar estabilización y suavizado.

Exigir en los tres ciclos el sentido previsto de ida y vuelta, predominio del plano o eje pedido sobre el ortogonal y retorno reconocible, tanto pre como post. Registrar como fallo cualquier inversión, intercambio de planos o corrección que oculte un error pre. Probar montaje habitual, invertido y oblicuo, recalibrando sin editar mapas. Como controles negativos, probar T agitada, bajada mínima y bajadas en planos alternos: deben rechazarse. Una bajada siempre frontal debe fallar como tarde en los gestos reservados. No ajustar con las repeticiones de validación. Reproducir cada traza por separado en modo manual, estático y funcional.

Solo entonces añadir `LowerArm` (H-073): calibrar ambos nodos por separado en un marco común, comprobar flexión y extensión con brazo quieto y luego mover el brazo manteniendo fijo el codo. Comparar `inv(B_brazo) · B_antebrazo` antes y después de restringir. Para H-074 distinguir montaje persistible de rumbo de sesión: invalidar al reiniciar el filtro, cambiar nodo o recolocar. H-075 requerirá gestos propios por segmento. En H-076 repetir reposo y retornos al inicio y al final de una toma cronometrada para separar deriva de error inicial antes de decidir sobre firmware.

## Registro por intento

```text
Sesión / versión / hora / MAC / slot / lado / montaje y arranque:
Fase (banco, ajuste, validación, rechazo) / cara o gesto / repetición / intervalo:
Esperado (eje, signo, plano) / observado / retorno:
Muestras / huecos / aceleración XYZ (g) / giro XYZ (°/s) / ruta de traza:
Orientación fija / pre / post / visible / marco y padre:
Umbrales previos / métricas / decisión / causa / siguiente acción:
```

Marcar «no observado» donde falte evidencia. El banco doméstico detecta errores de sentido y plano. No determina norte, no elimina deriva ni mide exactitud angular. Para cuantificar el error del codo sigue pendiente el [ensayo independiente H-050](protocolo-precision-angular.md).
