# Sugerencias de Optimización del Firmware (Arduino) para Tesis MoCap

> **Borrador histórico.** Los ajustes propuestos aquí no son la configuración ni calibraciones validadas del catálogo. Consulta [Entrenamiento en Tesis MoCap](../../Tesis%20Unity/Documentacion/Perfiles%20de%20ejercicio.md) para el montaje actual.

Este documento contiene el diagnóstico y las sugerencias técnicas para mejorar la estabilidad de las rotaciones y eliminar el drift (desviación) en el traje MoCap.

---

## 1. Análisis de Ejes en Arduino y Unity

### Receptor (`Receptor_2.ino`)
*   **Estado:** **No requiere cambios de ejes.**
*   **Razón:** El receptor actúa exclusivamente como un puente (Bridge) transparente de comunicación. Recibe el paquete de 16 bytes de ESP-NOW y lo reenvía como texto a Unity. Gestionar los ejes en el receptor obligaría a quemar (hardcodear) las direcciones MAC de cada articulación en el firmware del ESP32, reduciendo la flexibilidad del traje.

### Transmisor (Sensor)
*   **Estado:** **No requiere cambiar el orden de ejes ni de signos en el firmware.**
*   **Razón:** El filtro Madgwick del sensor calcula la orientación inercial absoluta en el espacio nativo (Z-Up de mano derecha). La conversión geométrica y anatómica se resuelve en software (Unity) mediante el ScriptableObject `SensorConfig` (mapeo dinámico individual) y su aplicación a la propiedad `.localRotation` de cada hueso.

---

## 2. Mejoras Críticas Recomendadas para el Transmisor

Para maximizar la fidelidad física y evitar que el avatar se retuerza o gire solo con el tiempo (drift), se recomiendan tres optimizaciones en el código del transmisor:

### A. Autocalibración de offsets del Giroscopio (setup)
*   **Problema:** Las IMUs físicas reportan pequeñas lecturas de giro residuales (ruido/offset) incluso cuando están quietas sobre la mesa. Madgwick integra este offset constantemente, produciendo un giro fantasma acumulativo del modelo 3D en Unity (drift en reposo).
*   **Solución:** Al encender el sensor, registrar 200 muestras consecutivas del giroscopio (con el sensor quieto), promediar la desviación de los ejes y restarla dinámicamente en el `loop()`.

### B. Cálculo Dinámico del paso de tiempo ($dt$)
*   **Problema:** Actualmente se utiliza un valor fijo de `0.016666f` (60 Hz). Sin embargo, el tiempo de ciclo real fluctúa debido a la latencia de la lectura I2C del chip ICM-20948 y del envío de paquetes por ESP-NOW. Esto provoca acumulaciones de error en la integración del cuaternión.
*   **Solución:** Calcular el $dt$ real entre cada ciclo utilizando la función `micros()` del microcontrolador.

### C. Ajuste del factor de ganancia $\beta$ para Pedaleo (Piernas)
*   **Problema:** El acelerómetro se utiliza en el filtro Madgwick para corregir el drift del giroscopio comparando la lectura con la gravedad. En las piernas, el movimiento circular rápido del pedaleo genera fuerzas centrífugas y de aceleración lineal dinámica. Una ganancia $\beta$ estándar (`0.1`) confunde estas fuerzas con la gravedad, provocando deformaciones de rotación.
*   **Solución:** Reducir $\beta$ a `0.04f` para los sensores del muslo y pierna. Esto fuerza al algoritmo a confiar más en la velocidad angular limpia del giroscopio para movimientos rápidos de pedaleo.

---

## 3. Código Optimizado y Listo para Transmisores (ESP-01S)

```cpp
/**
 * TRANSMISOR MOCAP OPTIMIZADO (CUATERNIONES DINÁMICOS Y AUTOCALIBRACIÓN)
 * Dispositivo: ESP-01S (ESP8266)
 * Frecuencia: ~60 Hz
 */

#include <Wire.h>
#include "ICM_20948.h"   
#include <ESP8266WiFi.h> 
#include <espnow.h>      

#define SDA_PIN 0
#define SCL_PIN 2
ICM_20948_I2C ICM;
#define AD0_VAL 0

// MAC del ESP32 Receptor
uint8_t receiverAddress[] = {0xC8, 0x2E, 0x18, 0x24, 0x82, 0x64};

struct __attribute__((__packed__)) PacketEstructural {
  float qw;
  float qx;
  float qy;
  float qz;
};

PacketEstructural Paquete;
unsigned long tiempoAnterior = 0;
unsigned long ultimoMicros = 0; // Para el cálculo de dt dinámico
const unsigned long intervalo = 16; // ~60Hz

// Variables de calibración (Offset de Giroscopio)
float gyroOffsetX = 0.0f;
float gyroOffsetY = 0.0f;
float gyroOffsetZ = 0.0f;

// Ganancia Beta optimizada: 
// - Usa 0.08f para la cabeza (movimientos suaves).
// - Usa 0.04f para los muslos/piernas (pedaleo rápido para evitar interferencia de aceleración lineal).
float beta = 0.04f; 
float q0 = 1.0f, q1 = 0.0f, q2 = 0.0f, q3 = 0.0f;

void MadgwickIMU(float gx, float gy, float gz, float ax, float ay, float az, float dt) {
  float recipNorm;
  float s0, s1, s2, s3;
  float qDot1, qDot2, qDot3, qDot4;
  float _2q0, _2q1, _2q2, _2q3, _4q0, _4q1, _4q2, _8q1, _8q2, q0q0, q1q1, q2q2, q3q3;

  // Convertir a radianes por segundo
  gx *= 0.0174532925f;
  gy *= 0.0174532925f;
  gz *= 0.0174532925f;

  qDot1 = 0.5f * (-q1 * gx - q2 * gy - q3 * gz);
  qDot2 = 0.5f * (q0 * gx + q2 * gz - q3 * gy);
  qDot3 = 0.5f * (q0 * gy - q1 * gz + q3 * gx);
  qDot4 = 0.5f * (q0 * gz + q1 * gy - q2 * gx);

  if (!((ax == 0.0f) && (ay == 0.0f) && (az == 0.0f))) {
    recipNorm = 1.0f / sqrt(ax * ax + ay * ay + az * az);
    ax *= recipNorm; ay *= recipNorm; az *= recipNorm;

    _2q0 = 2.0f * q0; _2q1 = 2.0f * q1; _2q2 = 2.0f * q2; _2q3 = 2.0f * q3;
    _4q0 = 4.0f * q0; _4q1 = 4.0f * q1; _4q2 = 4.0f * q2;
    _8q1 = 8.0f * q1; _8q2 = 8.0f * q2;
    q0q0 = q0 * q0; q1q1 = q1 * q1; q2q2 = q2 * q2; q3q3 = q3 * q3;

    s0 = _4q0 * q2q2 + _2q2 * ax + _4q0 * q1q1 - _2q1 * ay;
    s1 = _4q1 * q3q3 - _2q3 * ax + 4.0f * q0q0 * q1 - _2q0 * ay - _4q1 + _8q1 * q1q1 + _8q1 * q2q2 + _4q1 * az;
    s2 = 4.0f * q0q0 * q2 + _2q0 * ax + _4q2 * q3q3 - _2q3 * ay - _4q2 + _8q2 * q1q1 + _8q2 * q2q2 + _4q2 * az;
    s3 = 4.0f * q1q1 * q3 - _2q1 * ax + 4.0f * q2q2 * q3 - _2q2 * ay;

    recipNorm = 1.0f / sqrt(s0 * s0 + s1 * s1 + s2 * s2 + s3 * s3);
    s0 *= recipNorm; s1 *= recipNorm; s2 *= recipNorm; s3 *= recipNorm;

    qDot1 -= beta * s0; qDot2 -= beta * s1; qDot3 -= beta * s2; qDot4 -= beta * s3;
  }

  q0 += qDot1 * dt; q1 += qDot2 * dt; q2 += qDot3 * dt; q3 += qDot4 * dt;

  recipNorm = 1.0f / sqrt(q0 * q0 + q1 * q1 + q2 * q2 + q3 * q3);
  q0 *= recipNorm; q1 *= recipNorm; q2 *= recipNorm; q3 *= recipNorm;
}

void setup() {
  Wire.begin(SDA_PIN, SCL_PIN);
  Wire.setClock(400000);

  bool initialized = false;
  while (!initialized) {
    ICM.begin(Wire, AD0_VAL);
    if (ICM.status == ICM_20948_Stat_Ok) initialized = true;
    else delay(500);
  }

  // --- CALIBRACIÓN DE INICIO (El sensor debe estar completamente inmóvil) ---
  float sumaX = 0, sumaY = 0, sumaZ = 0;
  int muestras = 200;
  for (int i = 0; i < muestras; i++) {
    if (ICM.dataReady()) {
      ICM.getAGMT();
      sumaX += ICM.gyrX();
      sumaY += ICM.gyrY();
      sumaZ += ICM.gyrZ();
    }
    delay(10);
  }
  gyroOffsetX = sumaX / muestras;
  gyroOffsetY = sumaY / muestras;
  gyroOffsetZ = sumaZ / muestras;

  WiFi.mode(WIFI_STA);
  delay(100);

  if (esp_now_init() != 0) return;
  esp_now_set_self_role(ESP_NOW_ROLE_CONTROLLER);
  esp_now_add_peer(receiverAddress, ESP_NOW_ROLE_SLAVE, 1, NULL, 0);

  ultimoMicros = micros();
}

void loop() {
  unsigned long tiempoActual = millis();

  if (tiempoActual - tiempoAnterior >= intervalo) {
    tiempoAnterior = tiempoActual;

    if (ICM.dataReady()) {
      ICM.getAGMT();

      // Calcular paso del tiempo (dt) dinámico real
      unsigned long microSegundos = micros();
      float dt = (float)(microSegundos - ultimoMicros) / 1000000.0f;
      ultimoMicros = microSegundos;

      // Restar el offset de calibración del giroscopio
      float gx = ICM.gyrX() - gyroOffsetX;
      float gy = ICM.gyrY() - gyroOffsetY;
      float gz = ICM.gyrZ() - gyroOffsetZ;

      MadgwickIMU(gx, gy, gz, ICM.accX(), ICM.accY(), ICM.accZ(), dt);

      Paquete.qw = q0;
      Paquete.qx = q1;
      Paquete.qy = q2;
      Paquete.qz = q3;

      esp_now_send(receiverAddress, (uint8_t *)&Paquete, sizeof(Paquete));
    }
  }
}
```
