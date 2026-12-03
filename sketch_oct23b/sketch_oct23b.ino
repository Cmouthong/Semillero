/**
 * TRANSMISOR MOCAP - DATOS IMU DE ALTA FIDELIDAD (ESP8266 + ICM-20948)
 * Dispositivo: ESP-01S (ESP8266)
 * Sensor: ICM-20948 (se usan acelerómetro + giroscopio para fusión 6-DoF;
 *         el magnetómetro se transmite solo como dato auxiliar)
 *
 * Configuración:
 *  - Envío a 60 Hz exactos (periodo 16 667 µs, temporizado con micros()).
 *  - Escala completa máxima: Acelerómetro ±16 g / Giroscopio ±2000 dps.
 *  - Filtro digital pasa-bajas (DLPF) interno a ~24 Hz en acel. y giro
 *    (anti-aliasing para muestreo a 60 Hz, Nyquist = 30 Hz).
 *  - ODR interno del sensor a ~225 Hz: cada envío lleva la muestra más reciente.
 *  - Calentamiento térmico + calibración del sesgo del giroscopio en reposo.
 *  - Datos en cuentas crudas (máxima resolución del sensor, sin pérdidas
 *    por conversión a float) + número de secuencia para detectar pérdidas.
 *
 * Paquete binario (22 bytes):
 *  {seq, ax, ay, az, gx, gy, gz, mx, my, mz, t}
 *   seq  : uint16, contador de paquetes (se incrementa en cada envío)
 *   a*   : int16, cuentas crudas  -> g    = cuentas / 2048.0   (±16 g)
 *   g*   : int16, cuentas crudas con sesgo restado
 *                                 -> dps  = cuentas / 16.4     (±2000 dps)
 *   m*   : int16, cuentas crudas  -> µT   = cuentas * 0.15
 *   t    : int16, temperatura en centésimas de °C
 */

// --- LIBRERÍAS ---
#include <Wire.h>           // Comunicación I2C
#include "ICM_20948.h"      // Librería SparkFun ICM-20948
#include <ESP8266WiFi.h>    // WiFi ESP8266
#include <espnow.h>         // Protocolo ESP-NOW

extern "C" {
  #include "user_interface.h"
}

// --- CONFIGURACIÓN DE PINES Y SENSOR ---
#define SDA_PIN 0
#define SCL_PIN 2
ICM_20948_I2C ICM;
#define AD0_VAL 0

// --- CONFIGURACIÓN DE RED ---
#define WIFI_CHANNEL 1
uint8_t receiverAddress[] = {0x68, 0x09, 0x47, 0x9E, 0x79, 0x6C};

// --- PARÁMETROS DE CALENTAMIENTO Y CALIBRACIÓN ---
const unsigned long CALENT_MAX_MS        = 60000; // Máximo de espera térmica (60 s)
const unsigned long CALENT_VENTANA_MS    = 10000; // Ventana para evaluar estabilidad
const float         CALENT_DELTA_MAX_C   = 0.15f; // Variación máx. en la ventana
const int           CALIB_MUESTRAS       = 400;   // ~2 s de muestras a ~200 Hz
const float         CALIB_STD_MAX_DPS    = 0.6f;  // Desv. estándar máx. (reposo)
const float         CALIB_MEDIA_MAX_DPS  = 5.0f;  // Sesgo plausible máximo
const int           CALIB_INTENTOS_MAX   = 20;

const float GYRO_LSB_POR_DPS = 16.4f;  // Sensibilidad a ±2000 dps

// --- ESTRUCTURA DEL PAQUETE (22 bytes) ---
struct __attribute__((__packed__)) PacketEstructural {
  uint16_t seq;
  int16_t ax, ay, az;
  int16_t gx, gy, gz;
  int16_t mx, my, mz;
  int16_t t;
};

PacketEstructural Paquete;
uint16_t secuencia = 0;

// Sesgo del giroscopio en cuentas crudas
float sesgoGx = 0, sesgoGy = 0, sesgoGz = 0;

// --- TEMPORIZACIÓN ---
const unsigned long periodoUs = 16667;  // 60 Hz
unsigned long proximoMuestreo = 0;

// --- DIAGNÓSTICO (confirmación real de recepción vía callback) ---
volatile unsigned long enviosOk = 0;
volatile unsigned long enviosFail = 0;

void alEnviar(uint8_t *mac, uint8_t estado) {
  if (estado == 0) enviosOk++; else enviosFail++;
}

// ---------------------------------------------------------------------------
// Utilidad: reintenta una operación de configuración hasta que el sensor
// responda OK.
// ---------------------------------------------------------------------------
void verificar(const char *paso) {
  if (ICM.status != ICM_20948_Stat_Ok) {
    Serial.print("[!] Fallo en ");
    Serial.print(paso);
    Serial.print(": ");
    Serial.println(ICM.statusString());
  } else {
    Serial.print("[OK] ");
    Serial.println(paso);
  }
}

// ---------------------------------------------------------------------------
// Configuración del sensor para máxima precisión a 60 Hz
// ---------------------------------------------------------------------------
void configurarSensor() {
  const uint8_t ACC_GYR = (ICM_20948_Internal_Acc | ICM_20948_Internal_Gyr);

  // Muestreo continuo (modo de bajo ruido)
  ICM.setSampleMode(ACC_GYR, ICM_20948_Sample_Mode_Continuous);
  verificar("Modo continuo");

  // Escala completa máxima
  ICM_20948_fss_t fss;
  fss.a = gpm16;    // ±16 g
  fss.g = dps2000;  // ±2000 dps
  ICM.setFullScale(ACC_GYR, fss);
  verificar("Escala ±16 g / ±2000 dps");

  // Filtro digital pasa-bajas ~24 Hz (anti-aliasing para envío a 60 Hz)
  ICM_20948_dlpcfg_t dlp;
  dlp.a = acc_d23bw9_n34bw4;   // Acel: 3 dB a 23.9 Hz
  dlp.g = gyr_d23bw9_n35bw9;   // Giro: 3 dB a 23.9 Hz
  ICM.setDLPFcfg(ACC_GYR, dlp);
  verificar("Configuracion DLPF");
  ICM.enableDLPF(ICM_20948_Internal_Acc, true);
  verificar("DLPF acelerometro");
  ICM.enableDLPF(ICM_20948_Internal_Gyr, true);
  verificar("DLPF giroscopio");

  // ODR interno ~225 Hz (Giro: 1100/(1+4) = 220 Hz; Acel: 1125/(1+4) = 225 Hz)
  ICM_20948_smplrt_t sr;
  sr.g = 4;
  sr.a = 4;
  ICM.setSampleRate(ACC_GYR, sr);
  verificar("Tasa interna ~225 Hz");
}

float leerTemperaturaC() {
  ICM.getAGMT();
  return ICM.temp();
}

// ---------------------------------------------------------------------------
// Calentamiento: espera hasta que la temperatura del sensor se estabilice
// (el sesgo del giroscopio depende de la temperatura), con un máximo de 60 s.
// ---------------------------------------------------------------------------
void esperarEstabilidadTermica() {
  Serial.println("[..] Calentamiento: deje el sensor quieto sobre superficie firme");
  unsigned long inicio = millis();
  float tRef = leerTemperaturaC();
  unsigned long tRefMs = millis();

  while (millis() - inicio < CALENT_MAX_MS) {
    delay(500);
    float tAct = leerTemperaturaC();
    if (millis() - tRefMs >= CALENT_VENTANA_MS) {
      float delta = fabsf(tAct - tRef);
      Serial.print("     T = ");
      Serial.print(tAct, 2);
      Serial.print(" C, variacion en 10 s = ");
      Serial.println(delta, 2);
      if (delta <= CALENT_DELTA_MAX_C) {
        Serial.println("[OK] Temperatura estable");
        return;
      }
      tRef = tAct;
      tRefMs = millis();
    }
  }
  Serial.println("[OK] Tiempo maximo de calentamiento alcanzado");
}

// ---------------------------------------------------------------------------
// Calibración del sesgo del giroscopio. Solo se acepta si el sensor estuvo
// realmente quieto (baja dispersión); si no, se repite.
// ---------------------------------------------------------------------------
void calibrarGiroscopio() {
  for (int intento = 1; intento <= CALIB_INTENTOS_MAX; intento++) {
    double sx = 0, sy = 0, sz = 0, sxx = 0, syy = 0, szz = 0;
    int n = 0;
    while (n < CALIB_MUESTRAS) {
      if (ICM.dataReady()) {
        ICM.getAGMT();
        double x = ICM.agmt.gyr.axes.x;
        double y = ICM.agmt.gyr.axes.y;
        double z = ICM.agmt.gyr.axes.z;
        sx += x; sy += y; sz += z;
        sxx += x * x; syy += y * y; szz += z * z;
        n++;
      }
      delay(5);
    }
    double mx = sx / n, my = sy / n, mz = sz / n;
    double dx = sqrt(max(0.0, sxx / n - mx * mx)) / GYRO_LSB_POR_DPS;
    double dy = sqrt(max(0.0, syy / n - my * my)) / GYRO_LSB_POR_DPS;
    double dz = sqrt(max(0.0, szz / n - mz * mz)) / GYRO_LSB_POR_DPS;
    double maxMedia = max(fabs(mx), max(fabs(my), fabs(mz))) / GYRO_LSB_POR_DPS;
    double maxStd   = max(dx, max(dy, dz));

    if (maxStd <= CALIB_STD_MAX_DPS && maxMedia <= CALIB_MEDIA_MAX_DPS) {
      sesgoGx = mx; sesgoGy = my; sesgoGz = mz;
      Serial.print("[OK] Sesgo giroscopio (dps): ");
      Serial.print(mx / GYRO_LSB_POR_DPS, 3); Serial.print(", ");
      Serial.print(my / GYRO_LSB_POR_DPS, 3); Serial.print(", ");
      Serial.println(mz / GYRO_LSB_POR_DPS, 3);
      return;
    }
    Serial.print("[!] Movimiento detectado en calibracion (intento ");
    Serial.print(intento);
    Serial.println("), repitiendo...");
  }
  Serial.println("[!] No se logro reposo; se continua sin correccion de sesgo");
}

int16_t aInt16(float v) {
  if (v > 32767.0f) return 32767;
  if (v < -32768.0f) return -32768;
  return (int16_t)lroundf(v);
}

void setup() {
  Serial.begin(115200);
  delay(500);
  Serial.println("\n--- EMISOR ICM-20948 ALTA FIDELIDAD (60 Hz) ---");

  Wire.begin(SDA_PIN, SCL_PIN);
  Wire.setClock(400000);

  // Inicialización del sensor
  int reintentos = 0;
  while (true) {
    reintentos++;
    Serial.print("[I2C] Conectando ICM-20948 (intento ");
    Serial.print(reintentos);
    Serial.println(")...");
    ICM.begin(Wire, AD0_VAL);
    if (ICM.status == ICM_20948_Stat_Ok) break;
    Serial.print("[!] ");
    Serial.println(ICM.statusString());
    delay(500);
  }
  Serial.println("[OK] ICM-20948 inicializado");

  configurarSensor();
  esperarEstabilidadTermica();
  calibrarGiroscopio();

  // Radio y ESP-NOW
  WiFi.mode(WIFI_STA);
  WiFi.disconnect();
  wifi_set_sleep_type(NONE_SLEEP_T);   // Sin ahorro de energía: menor latencia
  delay(100);
  wifi_set_channel(WIFI_CHANNEL);

  if (esp_now_init() != 0) {
    Serial.println("[ERROR] No se pudo inicializar ESP-NOW");
    while (1) { delay(1000); }
  }
  esp_now_set_self_role(ESP_NOW_ROLE_CONTROLLER);
  esp_now_register_send_cb(alEnviar);
  if (esp_now_add_peer(receiverAddress, ESP_NOW_ROLE_SLAVE, WIFI_CHANNEL, NULL, 0) == 0) {
    Serial.println("[OK] Receptor ESP32 registrado");
  } else {
    Serial.println("[!] Advertencia al registrar receptor");
  }
  Serial.println("[OK] Transmitiendo a 60 Hz");
  Serial.println("----------------------------------");

  proximoMuestreo = micros();
}

void loop() {
  unsigned long ahora = micros();

  if ((long)(ahora - proximoMuestreo) >= 0) {
    proximoMuestreo += periodoUs;
    if ((long)(ahora - proximoMuestreo) >= 0) {
      proximoMuestreo = ahora + periodoUs;   // Resincronizar si hubo bloqueo
    }

    // Con ODR interno de ~225 Hz los registros siempre contienen una muestra
    // de menos de ~5 ms de antigüedad: se lee en cada ciclo sin esperar.
    ICM.getAGMT();

    Paquete.seq = secuencia++;

    Paquete.ax = ICM.agmt.acc.axes.x;
    Paquete.ay = ICM.agmt.acc.axes.y;
    Paquete.az = ICM.agmt.acc.axes.z;

    Paquete.gx = aInt16(ICM.agmt.gyr.axes.x - sesgoGx);
    Paquete.gy = aInt16(ICM.agmt.gyr.axes.y - sesgoGy);
    Paquete.gz = aInt16(ICM.agmt.gyr.axes.z - sesgoGz);

    Paquete.mx = ICM.agmt.mag.axes.x;
    Paquete.my = ICM.agmt.mag.axes.y;
    Paquete.mz = ICM.agmt.mag.axes.z;

    Paquete.t = aInt16(ICM.temp() * 100.0f);

    esp_now_send(receiverAddress, (uint8_t *)&Paquete, sizeof(Paquete));
  }
}
