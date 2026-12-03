using UnityEngine;
using TMPro;
using System;

/// <summary>
/// Script de Unity para calcular la ergonomía biomecánica de una bicicleta y validación de talla de marco.
/// Vinculado directamente con la interfaz UI en el Canvas de Unity (Estatura, Talla de Marco en pulgadas y Text Area de salida).
/// Guía matemática y biomecánica: Tesis, Biciclub y el archivo SVG "ajuste_sillin_manillar_bicicleta.svg".
/// </summary>
public class CalculadorTallaBicicleta : MonoBehaviour
{
    [Header("Referencias de UI (Unity Canvas)")]
    [Tooltip("Campo de entrada para la estatura en centímetros (Estatura del actor)")]
    public TMP_InputField inputEstatura;

    [Tooltip("Campo de entrada para el tamaño del marco en pulgadas (MTB)")]
    public TMP_InputField inputTallaMarco;

    [Tooltip("Text Area / TextMeshPro donde se imprimirán los resultados en la interfaz")]
    public TMP_Text textResultadoArea;

    /// <summary>
    /// Método principal a invocar desde el evento OnClick del botón "Calcular" en Unity.
    /// Lee la interfaz, evalúa la correspondencia ergonómica y vuelca la respuesta en el Text Area.
    /// </summary>
    public void CalcularErgonomiaUI()
    {
        if (inputEstatura == null || inputTallaMarco == null || textResultadoArea == null)
        {
            Debug.LogError("[BIOMECÁNICA] Faltan referencias de UI en el componente CalculadorTallaBicicleta.");
            return;
        }

        // 1. Limpieza y parseo de entradas
        string txtEstatura = inputEstatura.text.Trim();
        string txtTallaMarco = inputTallaMarco.text.Trim();

        if (string.IsNullOrEmpty(txtEstatura) || string.IsNullOrEmpty(txtTallaMarco))
        {
            textResultadoArea.text = "<color=red><b>Error:</b> Ingresa ambos valores antes de calcular.</color>";
            return;
        }

        float estatura = 0f;
        float tallaMarcoIngresada = 0f;

        try
        {
            estatura = float.Parse(txtEstatura, System.Globalization.CultureInfo.InvariantCulture);
            tallaMarcoIngresada = float.Parse(txtTallaMarco, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            // Intentar con la cultura local en caso de que use coma en vez de punto en su sistema de entrada
            try
            {
                estatura = float.Parse(txtEstatura);
                tallaMarcoIngresada = float.Parse(txtTallaMarco);
            }
            catch (Exception)
            {
                textResultadoArea.text = "<color=red><b>Error:</b> Caracteres inválidos detectados. Ingresa solo números válidos.</color>";
                return;
            }
        }

        // Validación de Estatura Superior al límite estándar comercial (230 cm)
        if (estatura > 230f)
        {
            textResultadoArea.text = "<color=red><b>ADVERTENCIA: ALTURA FUERA DE RANGO ESTÁNDAR</b></color>\n\n" +
                                     $"Ingresaste una estatura de <b>{estatura} cm</b>.\n\n" +
                                     "No existe un tamaño de marco estándar comercial diseñado para personas que superan los 230 cm de altura. " +
                                     "Para garantizar tu salud postural, ergonomía y seguridad en el pedaleo, deberás buscar o mandar a fabricar un marco a la medida con un constructor de cuadros especializado.";
            return;
        }

        // 2. Determinar rango de talla óptimo según la tabla clásica (Estatura vs Pulgadas de cuadro MTB)
        float minOptimo = 0f;
        float maxOptimo = 0f;
        string categoriaTalla = "";

        if (estatura < 148f)
        {
            minOptimo = 11f;
            maxOptimo = 12f;
            categoriaTalla = "XXS / Infantil";
        }
        else if (estatura >= 148f && estatura < 158f)
        {
            minOptimo = 13f;
            maxOptimo = 14f;
            categoriaTalla = "XS";
        }
        else if (estatura >= 158f && estatura < 168f)
        {
            minOptimo = 15f;
            maxOptimo = 16f;
            categoriaTalla = "S";
        }
        else if (estatura >= 168f && estatura < 178f)
        {
            minOptimo = 17f;
            maxOptimo = 18f;
            categoriaTalla = "M";
        }
        else if (estatura >= 178f && estatura < 185f)
        {
            minOptimo = 19f;
            maxOptimo = 20f;
            categoriaTalla = "L";
        }
        else if (estatura >= 185f && estatura < 193f)
        {
            minOptimo = 21f;
            maxOptimo = 22f;
            categoriaTalla = "XL";
        }
        else // Estatura >= 193 cm
        {
            minOptimo = 23f;
            maxOptimo = 24f;
            categoriaTalla = "XXL";
        }

        // 3. Estimar la entrepierna basándose en la constante antropométrica clásica del 47% de la estatura
        float entrepiernaEstimada = estatura * 0.47f;
        // Altura teórica sugerida para el sillín usando el factor de 0.885 del SVG (ajuste_sillin_manillar_bicicleta.svg)
        float alturaSillinIdeal = entrepiernaEstimada * 0.885f;

        // 4. Evaluar si la talla ingresada es óptima, pequeña o grande
        string respuestaFormateada = "";

        if (tallaMarcoIngresada >= minOptimo && tallaMarcoIngresada <= maxOptimo)
        {
            // --- TALLA ÓPTIMA ---
            respuestaFormateada = $"<color=green><b>TALLA ÓPTIMA DETECTADA ({categoriaTalla})</b></color>\n\n" +
                                  $"El cuadro de <b>{tallaMarcoIngresada:F1}\"</b> pulgadas es perfectamente adecuado para tu estatura de <b>{estatura} cm</b>.\n" +
                                  $"* El rango óptimo para tu estatura se sitúa entre <b>{minOptimo}\"</b> y <b>{maxOptimo}\"</b> pulgadas.\n" +
                                  $"* <b>Ajuste de Sillín (Fórmula SVG):</b> Tu altura de sillín sugerida es de <b>{alturaSillinIdeal:F1} cm</b> (medida desde el centro del pedalier hasta la superficie del sillín).\n" +
                                  $"* <b>Ajuste de Manillar:</b> Se aconseja colocar el manillar entre <b>2 y 4 cm por debajo</b> de la altura del sillín (ajuste óptimo para MTB de control y descenso deportivo).";
        }
        else if (tallaMarcoIngresada < minOptimo)
        {
            // --- TALLA MUY PEQUEÑA ---
            float diferencia = minOptimo - tallaMarcoIngresada;
            respuestaFormateada = $"<color=red><b>ADVERTENCIA: CUADRO DEMASIADO PEQUEÑO</b></color>\n\n" +
                                  $"Ingresaste un marco de <b>{tallaMarcoIngresada:F1}\"</b>, pero para tu estatura de <b>{estatura} cm</b> el ideal es de <b>{minOptimo}\" a {maxOptimo}\"</b> pulgadas (Talla {categoriaTalla}). Tu cuadro actual es <b>{diferencia:F1}\"</b> pulgadas inferior al límite recomendable.\n\n" +
                                  $"<b>Consecuencias Biomecánicas del Cuadro Pequeño:</b>\n" +
                                  $"* <b>Sobreelevación del sillín:</b> Para lograr tus <b>{alturaSillinIdeal:F1} cm</b> de extensión del sillín, la tija (caño) de asiento sobresaldrá en exceso, elevando peligrosamente tu centro de gravedad.\n" +
                                  $"* <b>Reducción del Alcance (Reach):</b> El manillar quedará demasiado cerca de tu torso y bajo. Esto forzará una postura sumamente encorvada que sobrecargará los músculos lumbares y generará tensiones y dolores en la zona cervical y hombros.";
        }
        else // tallaMarcoIngresada > maxOptimo
        {
            // --- TALLA MUY GRANDE ---
            float diferencia = tallaMarcoIngresada - maxOptimo;
            respuestaFormateada = $"<color=yellow><b>ADVERTENCIA: CUADRO DEMASIADO GRANDE</b></color>\n\n" +
                                  $"Ingresaste un marco de <b>{tallaMarcoIngresada:F1}\"</b>, pero para tu estatura de <b>{estatura} cm</b> el ideal es de <b>{minOptimo}\" a {maxOptimo}\"</b> pulgadas (Talla {categoriaTalla}). Tu cuadro actual es <b>{diferencia:F1}\"</b> pulgadas superior al límite recomendable.\n\n" +
                                  $"<b>Consecuencias Biomecánicas del Cuadro Grande:</b>\n" +
                                  $"* <b>Imposibilidad de ajuste de sillín:</b> El tubo vertical del cuadro es muy largo, impidiendo que puedas descender el sillín a la altura ideal de <b>{alturaSillinIdeal:F1} cm</b>. Esto te obligará a estirar demasiado las piernas en el punto muerto inferior del pedaleo, lo que causará balanceo de cadera y riesgo de tendinitis en las rodillas.\n" +
                                  $"* <b>Alcance excesivo (Estiramiento de brazos):</b> El manillar quedará muy alejado de tu torso. Esto anulará la flexión natural de amortiguación de tus codos, cargará excesivamente el peso sobre tus muñecas y hombros, y reducirá significativamente tu maniobrabilidad en descensos.";
        }

        // 5. Mostrar en el Text Area de Unity
        textResultadoArea.text = respuestaFormateada;
    }
}
