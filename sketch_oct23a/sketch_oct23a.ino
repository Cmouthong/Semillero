/**
 * RECEPTOR ESP-NOW (BINARIO A TEXTO) - ALTA FIDELIDAD
 * Dispositivo: ESP32-S3
 * Propósito: Recibir paquetes binarios de los nodos ICM-20948 (60 Hz) y
 *            reenviarlos por Serial a 1 000 000 baudios en formato texto.
 *
 * Formato de salida (sin cambios para Unity):
 *   {MAC,timestamp,ax,ay,az,gx,gy,gz,mx,my,mz,t}
 *   timestamp : ms desde el primer paquete (reloj común a todos los nodos)
 *   ax,ay,az  : g
 *   gx,gy,gz  : deg/s (sesgo ya corregido en el emisor)
 *   mx,my,mz  : µT
 *   t         : °C
 *
 * Mejoras de fiabilidad:
 *  - El callback de ESP-NOW valida el tamaño, encola sin esperar y cuenta
 *    los descartes. La impresión serial se hace en loop().
 *  - Contador de secuencia por nodo: reporta paquetes perdidos.
 */

#include <esp_now.h>
#include <WiFi.h>
#include <esp_wifi.h>

#define WIFI_CHANNEL 1
#define BAUDIOS 1000000

// 1 = imprime cada 10 s estadísticas por nodo y descartes globales.
// Unity debe ignorar las líneas que no empiecen por '{'.
#define IMPRIMIR_ESTADISTICAS 1
const unsigned long PERIODO_STATS_MS = 10000;

// Factores de conversión (deben coincidir con la configuración del emisor)
const float ACC_LSB_POR_G    = 2048.0f;  // ±16 g
const float GYRO_LSB_POR_DPS = 16.4f;    // ±2000 dps
const float MAG_UT_POR_LSB   = 0.15f;    // AK09916

// --- PAQUETE DEL EMISOR (22 bytes) ---
struct __attribute__((__packed__)) PacketEstruct {
  uint16_t seq;
  int16_t ax, ay, az;
  int16_t gx, gy, gz;
  int16_t mx, my, mz;
  int16_t t;
};

// --- ELEMENTO DE LA COLA ---
struct ItemCola {
  uint8_t mac[6];
  uint32_t timestamp;
  PacketEstruct datos;
};

QueueHandle_t cola;
const int TAM_COLA = 128;   // ~0.5 s de holgura con 4 nodos a 60 Hz

unsigned long tiempoInicio = 0;
portMUX_TYPE mutexDescartes = portMUX_INITIALIZER_UNLOCKED;
unsigned long descartadosTamano = 0;
unsigned long descartadosCola = 0;

// --- ESTADÍSTICAS POR NODO ---
const int MAX_NODOS = 16;
struct EstadoNodo {
  bool usado;
  uint8_t mac[6];
  uint16_t ultimaSeq;
  unsigned long recibidos;
  unsigned long perdidos;
};
EstadoNodo nodos[MAX_NODOS];

void actualizarEstadisticas(const uint8_t *mac, uint16_t seq) {
  for (int i = 0; i < MAX_NODOS; i++) {
    if (nodos[i].usado && memcmp(nodos[i].mac, mac, 6) == 0) {
      uint16_t salto = (uint16_t)(seq - nodos[i].ultimaSeq);
      if (salto > 1 && salto < 1000) {
        nodos[i].perdidos += salto - 1;   // Paquetes que faltaron
      }
      nodos[i].ultimaSeq = seq;
      nodos[i].recibidos++;
      return;
    }
  }
  for (int i = 0; i < MAX_NODOS; i++) {
    if (!nodos[i].usado) {
      nodos[i].usado = true;
      memcpy(nodos[i].mac, mac, 6);
      nodos[i].ultimaSeq = seq;
      nodos[i].recibidos = 1;
      nodos[i].perdidos = 0;
      return;
    }
  }
}

// --- CALLBACK DE RECEPCIÓN: valida, encola y cuenta descartes ---
void OnDataRecv(const esp_now_recv_info_t *info, const uint8_t *data, int len) {
  if (len != sizeof(PacketEstruct)) {
    portENTER_CRITICAL(&mutexDescartes);
    descartadosTamano++;
    portEXIT_CRITICAL(&mutexDescartes);
    return;
  }

  if (tiempoInicio == 0) tiempoInicio = millis();

  ItemCola item;
  memcpy(item.mac, info->src_addr, 6);
  item.timestamp = millis() - tiempoInicio;
  memcpy(&item.datos, data, sizeof(PacketEstruct));

  if (xQueueSend(cola, &item, 0) != pdTRUE) {
    portENTER_CRITICAL(&mutexDescartes);
    descartadosCola++;
    portEXIT_CRITICAL(&mutexDescartes);
  }
}

void setup() {
  Serial.begin(BAUDIOS);
  delay(500);

  cola = xQueueCreate(TAM_COLA, sizeof(ItemCola));

  WiFi.mode(WIFI_STA);
  WiFi.disconnect();
  esp_wifi_set_ps(WIFI_PS_NONE);   // Radio siempre activa: sin pérdidas por ahorro de energía
  delay(100);
  esp_wifi_set_channel(WIFI_CHANNEL, WIFI_SECOND_CHAN_NONE);

  Serial.println("\n--- RECEPTOR ESP-NOW ALTA FIDELIDAD ---");
  Serial.print("MAC del Receptor: ");
  Serial.println(WiFi.macAddress());
  Serial.print("Canal: ");
  Serial.println(WIFI_CHANNEL);
  Serial.println("---------------------------------------");

  if (esp_now_init() != ESP_OK) {
    Serial.println("[ERROR] Fallo al inicializar ESP-NOW");
    return;
  }
  esp_now_register_recv_cb(OnDataRecv);
  Serial.println("[OK] Esperando telemetria...");
}

void loop() {
  ItemCola item;

  // Limitar cada lote permite reportar estadísticas aunque la cola siga recibiendo.
  for (int i = 0; i < TAM_COLA && xQueueReceive(cola, &item, 0) == pdTRUE; i++) {
    const PacketEstruct &d = item.datos;
    const uint8_t *m = item.mac;

    actualizarEstadisticas(m, d.seq);

    Serial.printf("{%02X:%02X:%02X:%02X:%02X:%02X,%lu,%.4f,%.4f,%.4f,%.2f,%.2f,%.2f,%.2f,%.2f,%.2f,%.2f}\n",
                  m[0], m[1], m[2], m[3], m[4], m[5],
                  (unsigned long)item.timestamp,
                  d.ax / ACC_LSB_POR_G,
                  d.ay / ACC_LSB_POR_G,
                  d.az / ACC_LSB_POR_G,
                  d.gx / GYRO_LSB_POR_DPS,
                  d.gy / GYRO_LSB_POR_DPS,
                  d.gz / GYRO_LSB_POR_DPS,
                  d.mx * MAG_UT_POR_LSB,
                  d.my * MAG_UT_POR_LSB,
                  d.mz * MAG_UT_POR_LSB,
                  d.t / 100.0f);
  }

#if IMPRIMIR_ESTADISTICAS
  static unsigned long ultimoStats = 0;
  if (millis() - ultimoStats >= PERIODO_STATS_MS) {
    ultimoStats = millis();
    for (int i = 0; i < MAX_NODOS; i++) {
      if (!nodos[i].usado) continue;
      unsigned long total = nodos[i].recibidos + nodos[i].perdidos;
      float pct = total ? 100.0f * nodos[i].perdidos / total : 0.0f;
      Serial.printf("[STATS] %02X:%02X:%02X:%02X:%02X:%02X rx=%lu perdidos=%lu (%.2f%%)\n",
                    nodos[i].mac[0], nodos[i].mac[1], nodos[i].mac[2],
                    nodos[i].mac[3], nodos[i].mac[4], nodos[i].mac[5],
                    nodos[i].recibidos, nodos[i].perdidos, pct);
    }
    portENTER_CRITICAL(&mutexDescartes);
    const unsigned long totalTamano = descartadosTamano;
    const unsigned long totalCola = descartadosCola;
    portEXIT_CRITICAL(&mutexDescartes);

    Serial.printf("[STATS] descartados por tamano invalido=%lu\n", totalTamano);
    Serial.printf("[STATS] descartados por cola llena=%lu\n", totalCola);
  }
#endif

  delay(1);
}
