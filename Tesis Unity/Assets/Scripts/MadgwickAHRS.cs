using UnityEngine;

/// <summary>
/// Implementación avanzada del filtro de fusión inercial Madgwick (6-DoF: Acelerómetro + Giroscopio).
/// Incorpora:
/// 1. Calibración automática del bias en reposo (Auto-Bias learning).
/// 2. Factor de Confianza Dinámico (Dynamic Trust) para suprimir distorsiones inerciales durante el movimiento.
/// 3. Ganancia Beta Adaptativa con re-anclaje rápido a gravedad para evitar desfase o inversión tras ráfagas rápidas o pérdidas de paquetes ESP-NOW.
/// 4. Autodetección de unidades de aceleración (g, m/s² o mg).
/// </summary>
public class MadgwickAHRS
{
    // Parámetros de tuneo (Configuración estable anti-temblor de 1% acelerómetro / 99% giroscopio)
    public float BetaBase = 0.013f;
    public float BiasLearningRate = 0.002f;
    public float StationaryThreshold = 3.0f; // deg/s
    public float GyroDeadzone = 2.0f; // deg/s (zona muerta para inclinación Pitch/Roll)
    public float YawDeadzone = 4.0f;  // deg/s (zona muerta fina sobre el eje vertical de gravedad)

    // Redirección para compatibilidad con el controlador de UI y sliders externos
    public float Beta
    {
        get { return BetaBase; }
        set { BetaBase = value; }
    }

    // Estado del filtro
    public float QuaternionW = 1f;
    public float QuaternionX = 0f;
    public float QuaternionY = 0f;
    public float QuaternionZ = 0f;

    // Offset automático del giroscopio (en rad/s)
    public Vector3 GyroOffset = Vector3.zero;

    // Variables internas de trabajo
    private Vector3 _biasAccumulator = Vector3.zero;
    private int _biasSampleCount = 0;
    private float _currentTrust = 1f;
    private int _initialConvergenceSamples = 0;
    private bool _initializedFromAccel = false;
    private readonly bool preservarYawRelativo;

    // Campos de compatibilidad con telemetría de temperatura y calibración externa
    public float TemperaturaActual = 25f;
    public float TemperaturaReferencia = 25f;
    private bool _temperaturaInicializada = false;
    public bool IsCalibratingGyro = false;

    public MadgwickAHRS(float beta = 0.013f, bool preservarYawRelativo = false)
    {
        this.BetaBase = beta;
        this.preservarYawRelativo = preservarYawRelativo;
    }

    internal bool TieneReferenciaGravedad => _initializedFromAccel;

    /// <summary>
    /// Restablece el cuaternión a identidad y limpia acumuladores de calibración.
    /// </summary>
    public void Reset()
    {
        QuaternionW = 1f;
        QuaternionX = 0f;
        QuaternionY = 0f;
        QuaternionZ = 0f;
        GyroOffset = Vector3.zero;
        _biasAccumulator = Vector3.zero;
        _biasSampleCount = 0;
        _currentTrust = 1f;
        _initialConvergenceSamples = 0;
        _initializedFromAccel = false;
    }

    // Método de compatibilidad para recalibración
    public void ResetOrientation()
    {
        QuaternionW = 1f;
        QuaternionX = 0f;
        QuaternionY = 0f;
        QuaternionZ = 0f;
        _initialConvergenceSamples = 0;
        _initializedFromAccel = false;
    }

    // Método de compatibilidad para disparar la recalibración con el botón Reiniciar / tecla [C]
    // IMPORTANTE: No reiniciar _initialConvergenceSamples aquí para no alterar bruscamente el cuaternión
    // después de que CalibrarTPose() ya capturó sensorRotCalibracion.
    public void StartCalibration()
    {
        GyroOffset = Vector3.zero;
        _biasAccumulator = Vector3.zero;
        _biasSampleCount = 0;
    }

    // Método de compatibilidad para telemetría de temperatura
    public void UpdateTemperature(float tempC)
    {
        // Rango térmico físico válido del silicio ICM-20948 en operación (evita tramas truncadas al inicio como 17°C o 44°C)
        if (tempC < 18f || tempC > 55f || float.IsNaN(tempC)) return;

        if (!_temperaturaInicializada)
        {
            TemperaturaActual = tempC;
            TemperaturaReferencia = tempC;
            _temperaturaInicializada = true;
        }
        else
        {
            TemperaturaActual = (TemperaturaActual * 0.9f) + (tempC * 0.1f);
        }
    }

    /// <summary>
    /// Actualización del algoritmo 6-DoF con fusión inercial estable y libre de temblor.
    /// </summary>
    public void Update6DoF(float gx, float gy, float gz, float ax, float ay, float az, float dt)
    {
        if (dt <= 0f) return;
        dt = Mathf.Clamp(dt, 0.001f, 0.05f); // Protección contra caídas de frames (Lag Spikes)

        // 1. Convertir giroscopio de deg/s a rad/s (lectura cruda)
        float gxRad = gx * Mathf.Deg2Rad;
        float gyRad = gy * Mathf.Deg2Rad;
        float gzRad = gz * Mathf.Deg2Rad;

        // 2. Magnitud de aceleración y autodetección de escala de gravedad (1g, 9.81 m/s² o 1000 mg)
        float accelMagnitude = Mathf.Sqrt(ax * ax + ay * ay + az * az);
        float gravityRef = (accelMagnitude > 100.0f) ? 1000.0f : ((accelMagnitude > 4.0f) ? 9.81f : 1.0f);

        // 2.B. Inicialización analítica exacta del cuaternión a partir del vector de gravedad en la primera muestra:
        // Evita que el filtro nazca en (1,0,0,0) y tarde 25-30 segundos arrastrándose desde QW=0.866 hasta QW=0.68.
        if (!_initializedFromAccel && accelMagnitude > 0.0001f)
        {
            float invA = 1f / accelMagnitude;
            float ax0 = ax * invA;
            float ay0 = ay * invA;
            float az0 = az * invA;

            if (az0 > -0.999f)
            {
                float qwInit = Mathf.Sqrt(0.5f * (1f + az0));
                float inv2qw = 0.5f / qwInit;
                QuaternionW = qwInit;
                QuaternionX = ay0 * inv2qw;
                QuaternionY = -ax0 * inv2qw;
                QuaternionZ = 0f;
            }
            else
            {
                QuaternionW = 0f;
                QuaternionX = 1f;
                QuaternionY = 0f;
                QuaternionZ = 0f;
            }
            _initializedFromAccel = true;
            _initialConvergenceSamples = 60; // Ya nace 100% convergido a la gravedad real en 0 ms
        }

        // Evaluar desviación respecto al offset térmico actual
        float gxCorr = gxRad - GyroOffset.x;
        float gyCorr = gyRad - GyroOffset.y;
        float gzCorr = gzRad - GyroOffset.z;
        float gyroMagCorrectedDeg = Mathf.Sqrt(gxCorr * gxCorr + gyCorr * gyCorr + gzCorr * gzCorr) * Mathf.Rad2Deg;

        // 3. Calibración automática continua del Bias en reposo
        // Con 6-DoF el giro lento alrededor de gravedad no se distingue del sesgo.
        // Montaje conserva el giro y usa el bias ya corregido en el emisor.
        bool isStationary = !preservarYawRelativo && (gyroMagCorrectedDeg < StationaryThreshold) &&
                            (Mathf.Abs(accelMagnitude - gravityRef) < (gravityRef * 0.10f));

        if (isStationary)
        {
            _biasAccumulator.x += gxRad;
            _biasAccumulator.y += gyRad;
            _biasAccumulator.z += gzRad;
            _biasSampleCount++;

            if (_biasSampleCount >= 50)
            {
                Vector3 newBias = _biasAccumulator / _biasSampleCount;
                if (GyroOffset == Vector3.zero)
                {
                    GyroOffset = newBias;
                }
                else
                {
                    GyroOffset = Vector3.Lerp(GyroOffset, newBias, BiasLearningRate * 25f);
                }
                _biasAccumulator = Vector3.zero;
                _biasSampleCount = 0;
            }
        }
        else
        {
            _biasAccumulator = Vector3.zero;
            _biasSampleCount = 0;
        }

        // 4. Aplicar Bias corregido
        gxRad -= GyroOffset.x;
        gyRad -= GyroOffset.y;
        gzRad -= GyroOffset.z;

        // 5. Cuaternión actual y dirección unitaria de la gravedad estimada en el marco del sensor
        float q1 = QuaternionW, q2 = QuaternionX, q3 = QuaternionY, q4 = QuaternionZ;
        float s1 = 0f, s2 = 0f, s3 = 0f, s4 = 0f;

        float q2q2 = q2 * q2, q3q3 = q3 * q3;
        float _2q1 = 2f * q1, _2q2 = 2f * q2, _2q3 = 2f * q3, _2q4 = 2f * q4;
        float _4q2 = 4f * q2, _4q3 = 4f * q3;

        float gxGrav = 2f * (q2 * q4 - q1 * q3);
        float gyGrav = 2f * (q1 * q2 + q3 * q4);
        float gzGrav = 1f - 2f * (q2q2 + q3q3);

        // 6. Supresión de deriva y acoplamiento cruzado sobre el eje vertical de gravedad (Yaw):
        // Durante movimientos de flexión/extensión o abducción, la inclinación de montaje del sensor proyecta
        // velocidad angular falsa sobre el eje de gravedad (omegaYawRad). La suprimimos cuando es menor a 6 deg/s
        // o cuando el movimiento dominante es inclinación Pitch/Roll (omegaYaw < 65% de gyroTilt).
        float omegaYawRad = gxRad * gxGrav + gyRad * gyGrav + gzRad * gzGrav;
        float gxTilt = gxRad - omegaYawRad * gxGrav;
        float gyTilt = gyRad - omegaYawRad * gyGrav;
        float gzTilt = gzRad - omegaYawRad * gzGrav;
        float gyroTiltDeg = Mathf.Sqrt(gxTilt * gxTilt + gyTilt * gyTilt + gzTilt * gzTilt) * Mathf.Rad2Deg;
        float omegaYawDeg = Mathf.Abs(omegaYawRad) * Mathf.Rad2Deg;

        if (!preservarYawRelativo && (omegaYawDeg < 6.0f || omegaYawDeg < 0.65f * gyroTiltDeg))
        {
            gxRad = gxTilt;
            gyRad = gyTilt;
            gzRad = gzTilt;
        }

        // Zona muerta general para inclinación (Pitch/Roll)
        float gyroMagnitude = Mathf.Sqrt(gxRad * gxRad + gyRad * gyRad + gzRad * gzRad) * Mathf.Rad2Deg;
        if (!preservarYawRelativo && gyroMagnitude < GyroDeadzone)
        {
            gxRad = 0f;
            gyRad = 0f;
            gzRad = 0f;
        }

        // 7. Factor de Confianza Dinámico en el Acelerómetro
        float trustAccel = 1f - Mathf.Abs(accelMagnitude - gravityRef) / gravityRef;
        trustAccel = Mathf.Clamp01(trustAccel);
        _currentTrust = trustAccel * trustAccel;

        // 8. Descenso de Gradiente (Corrección por Gravedad siempre activa con amortiguamiento suave cerca del equilibrio)
        if (_currentTrust > 0.01f && accelMagnitude > 0.0001f)
        {
            float normA = 1f / accelMagnitude;
            float axN = ax * normA;
            float ayN = ay * normA;
            float azN = az * normA;

            float f1 = gxGrav - axN;
            float f2 = gyGrav - ayN;
            float f3 = gzGrav - azN;

            // Error angular respecto a la gravedad: amortiguar suavemente cuando el error es < 0.05 rad (~2.8°)
            // para eliminar el efecto Bang-Bang (chattering) de la normalización unitaria s / ||s|| alrededor de cero.
            float errorGrav = Mathf.Sqrt(f1 * f1 + f2 * f2 + f3 * f3);
            float amortiguamientoEquilibrio = Mathf.Clamp01(errorGrav / 0.05f);

            s1 = -_2q3 * f1 + _2q2 * f2;
            s2 = _2q4 * f1 + _2q1 * f2 - _4q2 * f3;
            s3 = -_2q1 * f1 + _2q4 * f2 - _4q3 * f3;
            s4 = _2q2 * f1 + _2q3 * f2;

            float normS = Mathf.Sqrt(s1 * s1 + s2 * s2 + s3 * s3 + s4 * s4);
            if (normS > 0f)
            {
                float scaleS = amortiguamientoEquilibrio / normS;
                s1 *= scaleS;
                s2 *= scaleS;
                s3 *= scaleS;
                s4 *= scaleS;
            }
        }

        // 9. Beta Adaptativo (Convergencia inicial única al encender y luego BetaBase = 0.013f libre de ruido)
        float adaptiveBeta;
        if (_initialConvergenceSamples < 60)
        {
            adaptiveBeta = 2.5f;
            _initialConvergenceSamples++;
        }
        else
        {
            adaptiveBeta = BetaBase * (0.3f + 0.7f * _currentTrust);
        }

        // 10. Ecuación diferencial del Cuaternión
        float qDot1 = 0.5f * (-q2 * gxRad - q3 * gyRad - q4 * gzRad) - adaptiveBeta * (s1 * _currentTrust);
        float qDot2 = 0.5f * (q1 * gxRad + q3 * gzRad - q4 * gyRad) - adaptiveBeta * (s2 * _currentTrust);
        float qDot3 = 0.5f * (q1 * gyRad - q2 * gzRad + q4 * gxRad) - adaptiveBeta * (s3 * _currentTrust);
        float qDot4 = 0.5f * (q1 * gzRad + q2 * gyRad - q3 * gxRad) - adaptiveBeta * (s4 * _currentTrust);

        // 11. Integración de Euler, Normalización y Anclaje Azimutal Invariante de Gravedad (Earth-Z Gauge)
        q1 += qDot1 * dt;
        q2 += qDot2 * dt;
        q3 += qDot3 * dt;
        q4 += qDot4 * dt;

        // 12. Corrección exacta de deriva azimutal alrededor del eje vertical de gravedad (Earth Z):
        // En Madgwick 6-DoF (sin magnetómetro), el giro acumulado alrededor del eje Z de la Tierra rota simultáneamente
        // los pares (q1, q4) y (q2, q3) un ángulo psi/2 = atan2(q4, q1), causando que tras varios movimientos
        // QZ y QY crezcan (ej. QW=0.30, QZ=0.59) y desfasen la articulación.
        // Aplicamos una rotación inversa de gauge sobre el eje Z de la Tierra que preserva de forma 100% exacta
        // el vector de gravedad (gxGrav, gyGrav, gzGrav) mientras devuelve psi suavemente a 0° (QZ -> 0).
        float r14 = Mathf.Sqrt(q1 * q1 + q4 * q4);
        if (!preservarYawRelativo && r14 > 0.05f)
        {
            float halfPsi = Mathf.Atan2(q4, q1);
            float maxHalfPsi = 10.0f * Mathf.Deg2Rad; // Permite hasta ±20° de giro axial instantáneo
            float targetHalfPsi = Mathf.Clamp(halfPsi, -maxHalfPsi, maxHalfPsi) * Mathf.Clamp01(1f - 3.5f * dt);
            float deltaHalfPsi = halfPsi - targetHalfPsi;

            float c = Mathf.Cos(deltaHalfPsi);
            float s = Mathf.Sin(deltaHalfPsi);

            float nq1 = c * q1 + s * q4;
            float nq2 = c * q2 + s * q3;
            float nq3 = c * q3 - s * q2;
            float nq4 = c * q4 - s * q1;

            q1 = nq1;
            q2 = nq2;
            q3 = nq3;
            q4 = nq4;
        }

        float norm = Mathf.Sqrt(q1 * q1 + q2 * q2 + q3 * q3 + q4 * q4);
        if (norm > 0f)
        {
            // Como q y -q representan la misma orientación 3D (doble recubrimiento SU(2) -> SO(3)),
            // imponemos QW >= 0 siempre para evitar inversión súbita de signos en QX, QY, QZ.
            float signW = (q1 < 0f) ? -1f : 1f;
            norm = signW / norm;
            QuaternionW = q1 * norm;
            QuaternionX = q2 * norm;
            QuaternionY = q3 * norm;
            QuaternionZ = q4 * norm;
        }
    }
}
