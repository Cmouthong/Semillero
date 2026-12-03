using UnityEngine;

/// <summary>
/// Implementación avanzada del filtro de fusión inercial Madgwick (6-DoF: Acelerómetro + Giroscopio).
/// Incorpora:
/// 1. Calibración automática del bias en reposo (Auto-Bias learning).
/// 2. Factor de Confianza Dinámico (Dynamic Trust) para suprimir distorsiones inerciales durante el movimiento.
/// 3. Ganancia Beta Adaptativa para rápido anclaje a gravedad en reposo y respuesta inercial pura en movimiento.
/// 4. Autodetección de unidades de aceleración (g o m/s²).
/// </summary>
public class MadgwickAHRS
{
    // Parámetros de tuneo
    public float BetaBase = 0.013f;
    public float BiasLearningRate = 0.002f;
    public float StationaryThreshold = 30.0f; // deg/s (todo micromovimiento < 30 se considera reposo/deriva)
    public float GyroDeadzone = 30.0f; // deg/s (umbral mínimo estricto: < 30 ignorado para todos los sensores)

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
    private float _gravityRefLearned = 0f;

    // Campos de compatibilidad con telemetría de temperatura y calibración externa
    public float TemperaturaActual = 25f;
    public float TemperaturaReferencia = 25f;
    private bool _temperaturaInicializada = false;
    public bool IsCalibratingGyro = false; // Calibrado de manera automática continua

    public MadgwickAHRS(float beta = 0.013f)
    {
        this.BetaBase = beta;
    }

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
        _gravityRefLearned = 0f;
    }

    // Método de compatibilidad para recalibración
    public void ResetOrientation()
    {
        QuaternionW = 1f;
        QuaternionX = 0f;
        QuaternionY = 0f;
        QuaternionZ = 0f;
        _initialConvergenceSamples = 0;
    }

    // Método de compatibilidad para disparar la recalibración con la tecla [C]
    public void StartCalibration()
    {
        GyroOffset = Vector3.zero;
        _biasAccumulator = Vector3.zero;
        _biasSampleCount = 0;
    }

    // Método de compatibilidad para telemetría de temperatura
    public void UpdateTemperature(float tempC)
    {
        if (tempC <= 0f || tempC > 100f || float.IsNaN(tempC)) return;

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
    /// Actualización del algoritmo 6-DoF con fusión inercial avanzada.
    /// </summary>
    public void Update6DoF(float gx, float gy, float gz, float ax, float ay, float az, float dt)
    {
        if (dt <= 0f) return;
        dt = Mathf.Min(dt, 0.1f); // Prevención de saltos por pausas de hilo

        // 1. Convertir giroscopio de deg/s a rad/s (lectura cruda)
        float gxRad = gx * Mathf.Deg2Rad;
        float gyRad = gy * Mathf.Deg2Rad;
        float gzRad = gz * Mathf.Deg2Rad;

        // 2. Magnitudes físicas y referencia dinámica de gravedad en reposo
        float accelMagnitude = Mathf.Sqrt(ax * ax + ay * ay + az * az);
        if (accelMagnitude > 0.0001f)
        {
            if (_gravityRefLearned <= 0.0001f)
            {
                _gravityRefLearned = accelMagnitude;
            }
            else if (Mathf.Sqrt(gx * gx + gy * gy + gz * gz) < 15.0f)
            {
                _gravityRefLearned = Mathf.Lerp(_gravityRefLearned, accelMagnitude, 0.05f);
            }
        }
        float gravityRef = (_gravityRefLearned > 0.0001f)
            ? _gravityRefLearned
            : ((accelMagnitude > 100.0f) ? 1000.0f : ((accelMagnitude > 4.0f) ? 9.81f : 1.0f));

        // Evaluar desviación respecto al offset térmico actual
        float gxCorr = gxRad - GyroOffset.x;
        float gyCorr = gyRad - GyroOffset.y;
        float gzCorr = gzRad - GyroOffset.z;
        float gyroMagCorrectedDeg = Mathf.Sqrt(gxCorr * gxCorr + gyCorr * gyCorr + gzCorr * gzCorr) * Mathf.Rad2Deg;
        float gyroMagRawDeg = Mathf.Sqrt(gx * gx + gy * gy + gz * gz);

        // 3. Calibración automática continua del Bias en Reposo ANTES de cortar por Deadzone
        float umbralEstacionario = Mathf.Max(30.0f, StationaryThreshold);
        bool isStationary = ((gyroMagCorrectedDeg < umbralEstacionario) || (gyroMagRawDeg < umbralEstacionario)) &&
                            (Mathf.Abs(accelMagnitude - gravityRef) < (gravityRef * 0.20f));

        if (isStationary)
        {
            _biasAccumulator.x += gxRad;
            _biasAccumulator.y += gyRad;
            _biasAccumulator.z += gzRad;
            _biasSampleCount++;

            if (_biasSampleCount >= 30)
            {
                Vector3 newBias = _biasAccumulator / _biasSampleCount;
                if (GyroOffset == Vector3.zero)
                {
                    GyroOffset = newBias;
                }
                else
                {
                    GyroOffset = Vector3.Lerp(GyroOffset, newBias, BiasLearningRate * 30f);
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

        // 5. Corte estricto de micromovimientos (< 30 deg/s):
        // Si la magnitud del movimiento es menor a 30 (aunque sea constante o vaya subiendo de 1 en 1),
        // se ignora por completo y NO se integra en el cuaternión para ningún sensor.
        float gyroMagnitude = Mathf.Sqrt(gxRad * gxRad + gyRad * gyRad + gzRad * gzRad) * Mathf.Rad2Deg;
        float umbralCorte = Mathf.Max(30.0f, GyroDeadzone);
        if (gyroMagnitude < umbralCorte || gyroMagRawDeg < umbralCorte)
        {
            gxRad = 0f;
            gyRad = 0f;
            gzRad = 0f;

            if (_initialConvergenceSamples >= 30)
            {
                return;
            }
        }
        _initialConvergenceSamples++;

        // 6. Cuaternión actual
        float q1 = QuaternionW, q2 = QuaternionX, q3 = QuaternionY, q4 = QuaternionZ;
        float s1 = 0f, s2 = 0f, s3 = 0f, s4 = 0f;

        float q1q1 = q1 * q1, q2q2 = q2 * q2, q3q3 = q3 * q3, q4q4 = q4 * q4;
        float _2q1 = 2f * q1, _2q2 = 2f * q2, _2q3 = 2f * q3, _2q4 = 2f * q4;
        float _4q2 = 4f * q2, _4q3 = 4f * q3;

        // 7. Factor de Confianza Dinámico
        float trustAccel = 1f - Mathf.Abs(accelMagnitude - gravityRef) / gravityRef;
        trustAccel = Mathf.Clamp01(trustAccel);
        _currentTrust = trustAccel * trustAccel;

        // 8. Descenso de Gradiente (Corrección por Gravedad)
        if (_currentTrust > 0.01f && accelMagnitude > 0.0001f)
        {
            float normA = 1f / accelMagnitude;
            float axN = ax * normA;
            float ayN = ay * normA;
            float azN = az * normA;

            float f1 = 2f * (q2 * q4 - q1 * q3) - axN;
            float f2 = 2f * (q1 * q2 + q3 * q4) - ayN;
            float f3 = 1f - 2f * (q2q2 + q3q3) - azN;

            s1 = -_2q3 * f1 + _2q2 * f2;
            s2 = _2q4 * f1 + _2q1 * f2 - _4q2 * f3;
            s3 = -_2q1 * f1 + _2q4 * f2 - _4q3 * f3;
            s4 = _2q2 * f1 + _2q3 * f2;

            float normS = Mathf.Sqrt(s1 * s1 + s2 * s2 + s3 * s3 + s4 * s4);
            if (normS > 0f)
            {
                normS = 1f / normS;
                s1 *= normS;
                s2 *= normS;
                s3 *= normS;
                s4 *= normS;
            }
        }

        // 9. Beta Adaptativo
        float adaptiveBeta = BetaBase * (0.3f + 0.7f * _currentTrust);

        // 10. Ecuación diferencial del Cuaternión
        float qDot1 = 0.5f * (-q2 * gxRad - q3 * gyRad - q4 * gzRad) - adaptiveBeta * (s1 * _currentTrust);
        float qDot2 = 0.5f * (q1 * gxRad + q3 * gzRad - q4 * gyRad) - adaptiveBeta * (s2 * _currentTrust);
        float qDot3 = 0.5f * (q1 * gyRad - q2 * gzRad + q4 * gxRad) - adaptiveBeta * (s3 * _currentTrust);
        float qDot4 = 0.5f * (q1 * gzRad + q2 * gyRad - q3 * gxRad) - adaptiveBeta * (s4 * _currentTrust);

        // 10. Integración de Euler y Normalización
        q1 += qDot1 * dt;
        q2 += qDot2 * dt;
        q3 += qDot3 * dt;
        q4 += qDot4 * dt;

        float norm = Mathf.Sqrt(q1 * q1 + q2 * q2 + q3 * q3 + q4 * q4);
        if (norm > 0f)
        {
            norm = 1f / norm;
            QuaternionW = q1 * norm;
            QuaternionX = q2 * norm;
            QuaternionY = q3 * norm;
            QuaternionZ = q4 * norm;
        }
    }
}
