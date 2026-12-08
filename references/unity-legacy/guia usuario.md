# MANUAL DE USUARIO - SISTEMA DE CAPTURA DE MOVIMIENTO (MOCAP)

> **Guía histórica.** Las instrucciones de montaje siguientes son de una entrega anterior. Para el selector, los seis slots por perfil, la configuración actual y la grabación, consulta [Entrenamiento en Tesis MoCap](../../Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md).

Este manual contiene las instrucciones detalladas para la colocación de sensores, configuración del software, proceso de calibración y solución de problemas para el sistema de captura de movimiento inercial 3D de 13 ejes.

---

## 1. Guía de Ubicación y Orientación de los Sensores (Hardware)

Para que la fusión inercial matemática funcione de manera perfecta y sin distorsiones, **la colocación física de los sensores en el cuerpo es crítica**. 

### ⚠️ Regla de Oro del Montaje Horizontal (Plano)
Todos los sensores del cuerpo (incluyendo la cabeza y las extremidades) están programados bajo el supuesto de que **en reposo (postura inicial de pie) el chip está en posición horizontal (paralelo al suelo)**. Esto permite que el vector de gravedad de la Tierra apunte directamente a lo largo del eje vertical del chip.

### Ubicación Específica de los 13 Sensores:

1. **Cabeza (¡Muy Importante!)**:
   * **Ubicación:** Debe ir plano/horizontal **en la parte superior de la cabeza** (sujeto en un gorro, gorra o la parte alta de una banda elástica).
   * **Error Común:** Colocar el sensor verticalmente plano sobre la frente. Esto gira el sensor 90 grados respecto a la gravedad y produce "cross-talk" (que al mirar hacia arriba/abajo el modelo incline o gire la cabeza hacia la derecha/izquierda).
   * **Orientación:** La placa del chip debe mirar al techo (horizontal) con la parte frontal apuntando hacia la dirección de tu mirada.
2. **Pecho:** Ubicado horizontalmente en el centro del esternón (sujeto con arnés).
3. **Cadera/Pelvis:** Ubicado horizontalmente en el coxis o la base de la columna (sujeto al cinturón).
4. **Brazos (Izquierdo y Derecho):** Ubicados en la cara exterior del bíceps (brazo superior), paralelos al hueso.
5. **Antebrazos (Izquierdo y Derecho):** Ubicados en la cara exterior del antebrazo, cerca de la muñeca.
6. **Muslos (Izquierdo y Derecho):** Ubicados en la cara exterior del muslo (lateral), a mitad de altura.
7. **Piernas (Izquierda y Derecha):** Ubicados en la cara lateral exterior de la espinilla (tibia).
8. **Pies (Izquierdo y Derecho):** Ubicados horizontalmente sobre el empeine del calzado (sujetos a los cordones).

---

## 2. Protocolo de Calibración de un Solo Clic (Tecla [C])

El sistema cuenta con un algoritmo de calibración que resuelve los problemas de descalibración física de fábrica y el drift acumulado.

### Cómo Calibrar Correctamente en 3 Pasos:

1. **Párate en Postura T-Pose Perfecta:**
   * Cuerpo completamente erguido.
   * Brazos estirados horizontalmente hacia los lados (alineados con los hombros).
   * **Cabeza mirando al frente de forma completamente nivelada** (sin mirar hacia arriba, abajo ni a los lados).
2. **Quédate Completamente Inmóvil:**
   * Evita temblores o movimientos durante el segundo de calibración.
3. **Presiona la Tecla [C] en tu teclado (o el botón "Calibrar" en la UI):**
   * Al hacerlo **una sola vez**, el software realiza automáticamente dos tareas:
     * **Alineación de Huesos:** Calcula la diferencia exacta entre la orientación del sensor y los huesos del avatar, corrigiendo cualquier rotación incorrecta del cuello, la cabeza o los brazos.
     * **Eliminación del Drift (Sesgo Cero):** Mide el desvío residual del giroscopio físico en reposo y lo resta de todas las muestras futuras. Al mismo tiempo, **restablece el filtro Madgwick a su estado inicial de identidad (cero)**, limpiando cualquier deriva previa.

> [!TIP]
> **¿Por qué a veces requería presionar C dos veces?**
> Anteriormente, al presionar C se calculaban los offsets pero no se limpiaba el desvío acumulado en el filtro. Hemos corregido esto: ahora, al presionar **[C] una sola vez**, el filtro se resetea a cero instantáneamente y el drift desaparece por completo.

---

## 3. Solución de Problemas Frecuentes

### A. La cabeza gira a los lados cuando miro hacia arriba/abajo (Ejes Cruzados)
* **Causa:** El sensor de la cabeza está montado verticalmente en la frente, o se presionó la tecla **[C]** de calibración mientras la cabeza estaba inclinada.
* **Solución:** 
  1. Asegúrate de colocar el sensor **horizontalmente (plano)** en la parte superior de la cabeza.
  2. Mira al frente de forma nivelada y presiona **[C]** para restablecer los cuaterniones.

### B. El modelo mira hacia abajo cuando miro hacia arriba (Inversión del Eje Y)
* **Causa:** El giroscopio del sensor de la cabeza está registrando valores invertidos debido a que la placa está físicamente rotada 180 grados en la cabeza.
* **Solución:**
  1. En el Inspector de Unity, despliega la configuración del sensor de la **Cabeza** en tu archivo `ConfiguracionSensores.asset`.
  2. Cambia el campo **Map Y** de `y` a `-y` (o viceversa) para invertir la dirección del movimiento en el software de forma instantánea.

### C. El modelo empieza a moverse o rotar lentamente por sí solo (Drift)
* **Causa:** Los sensores IMU sufrieron vibraciones o cambios de temperatura que alteraron el cero de los giroscopios.
* **Solución:** Deja el cuerpo rígido y quieto por un instante, y presiona **[C]**. Esto reseteará los filtros a cero y recalibrará la tolerancia estática eliminando el drift.

---

## 4. Guía de Ejecución y Flujo del Software

1. **Encendido:** Conecta el receptor ESP32 a la PC por cable USB y enciende tus sensores emisores.
2. **Pantalla de Configuración Inicial (Unity):**
   * Selecciona el puerto **COM** correcto detectado en el Administrador de Dispositivos de Windows.
   * Verifica que las direcciones **MAC** de cada sensor coincidan con su extremidad correspondiente.
3. **Inicio de Captura:** Presiona **Guardar e Iniciar**. La pantalla de captura se abrirá.
4. **Calibración inicial:** Adopta la postura T-Pose mirando al frente y presiona **[C]** para iniciar la captura de movimiento con estabilidad absoluta.
5. **Reinicio Limpio:** Si necesitas cambiar un sensor o reconfigurar una MAC, presiona **Reiniciar**. El puerto se cerrará de forma segura y volverás a la pantalla de bienvenida.
