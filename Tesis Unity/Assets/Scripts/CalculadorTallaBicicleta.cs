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

        // 1. Limpieza y lectura de entradas
        string txtEstatura = inputEstatura.text.Trim();
        string txtTallaMarco = inputTallaMarco.text.Trim();

        bool tieneEstatura = !string.IsNullOrEmpty(txtEstatura);
        bool tieneMarco = !string.IsNullOrEmpty(txtTallaMarco);

        if (!tieneEstatura && !tieneMarco)
        {
            textResultadoArea.text = "<color=red><b>Error:</b> Ingresa la estatura o la talla del marco para calcular o recibir sugerencias.</color>";
            return;
        }

        float estatura = 0f;
        float tallaMarcoIngresada = 0f;

        // CASO A: Solo se ingresó la Estatura -> Sugerir tamaño de marco ideal
        if (tieneEstatura && !tieneMarco)
        {
            try
            {
                estatura = float.Parse(txtEstatura, System.Globalization.CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                try { estatura = float.Parse(txtEstatura); }
                catch (Exception)
                {
                    textResultadoArea.text = "<color=red><b>Error:</b> Estatura inválida. Ingresa un número válido.</color>";
                    return;
                }
            }

            if (estatura > 230f)
            {
                textResultadoArea.text = "<color=red><b>ADVERTENCIA: ALTURA FUERA DE RANGO</b></color>\n\n" +
                                         $"Ingresaste <b>{estatura} cm</b>. No existe un tamaño de marco estándar comercial diseñado para personas que superan los 230 cm. " +
                                         "Se recomienda mandar a fabricar un marco a la medida.";
                return;
            }

            float minOpt = 0f;
            float maxOpt = 0f;
            string catTalla = "";
            ObtenerRangoOptimoPorEstatura(estatura, out minOpt, out maxOpt, out catTalla);

            float entrepierna = estatura * 0.47f;
            float sillin = entrepierna * 0.885f;

            textResultadoArea.text = $"<color=cyan><b>SUGERENCIA DE TALLA DE MARCO</b></color>\n\n" +
                                     $"Para tu estatura de <b>{estatura} cm</b> (Talla <b>{catTalla}</b>):\n\n" +
                                     $"* <b>Talla de Marco Recomendada:</b> De <b>{minOpt}\"</b> a <b>{maxOpt}\"</b> pulgadas (MTB).\n" +
                                     $"* <b>Altura de Sillín Sugerida:</b> <b>{sillin:F1} cm</b> (desde el centro del pedalier hasta la superficie superior del sillín).\n" +
                                     $"* <b>Ajuste de Manillar:</b> Se aconseja colocar el manillar de <b>2 a 4 cm por debajo</b> del sillín.";
            return;
        }

        // CASO B: Solo se ingresó la Talla del Marco -> Sugerir rango de estatura ideal
        if (!tieneEstatura && tieneMarco)
        {
            try
            {
                tallaMarcoIngresada = float.Parse(txtTallaMarco, System.Globalization.CultureInfo.InvariantCulture);
            }
            catch (Exception)
            {
                try { tallaMarcoIngresada = float.Parse(txtTallaMarco); }
                catch (Exception)
                {
                    textResultadoArea.text = "<color=red><b>Error:</b> Talla del marco inválida. Ingresa un número válido.</color>";
                    return;
                }
            }

            string catTalla = "";
            string rangoEstatura = "";
            float estMin = 0f;
            float estMax = 0f;
            
            ObtenerSugerenciaEstaturaPorMarco(tallaMarcoIngresada, out catTalla, out rangoEstatura, out estMin, out estMax);

            float sillinMin = estMin * 0.47f * 0.885f;
            float sillinMax = estMax * 0.47f * 0.885f;
            string sillinText = estMax > 0f ? $"de <b>{sillinMin:F1} cm a {sillinMax:F1} cm</b>" : $"mayor a <b>{sillinMin:F1} cm</b>";

            textResultadoArea.text = $"<color=cyan><b>SUGERENCIA DE ESTATURA RECOMENDADA</b></color>\n\n" +
                                     $"Para un cuadro de <b>{tallaMarcoIngresada:F1}\"</b> pulgadas (Talla <b>{catTalla}</b>):\n\n" +
                                     $"* <b>Estatura recomendada del ciclista:</b> {rangoEstatura}\n" +
                                     $"* <b>Rango estimado de Altura de Sillín:</b> {sillinText} (según la estatura exacta del usuario).\n" +
                                     $"* <b>Nota Ergonómica:</b> Si tu estatura real es menor a este rango, la bici te quedará grande; si es mayor, te quedará pequeña.";
            return;
        }

        // CASO C: Se ingresaron ambos valores -> Realizar análisis ergonómico completo de coincidencia
        try
        {
            estatura = float.Parse(txtEstatura, System.Globalization.CultureInfo.InvariantCulture);
            tallaMarcoIngresada = float.Parse(txtTallaMarco, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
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

        if (estatura > 230f)
        {
            textResultadoArea.text = "<color=red><b>ADVERTENCIA: ALTURA FUERA DE RANGO</b></color>\n\n" +
                                     $"Ingresaste una estatura de <b>{estatura} cm</b>.\n\n" +
                                     "No existe un tamaño de marco estándar comercial. Se recomienda mandar a fabricar a medida.";
            return;
        }

        float minOptimo = 0f;
        float maxOptimo = 0f;
        string categoriaTalla = "";
        ObtenerRangoOptimoPorEstatura(estatura, out minOptimo, out maxOptimo, out categoriaTalla);

        float entrepiernaEstimada = estatura * 0.47f;
        float alturaSillinIdeal = entrepiernaEstimada * 0.885f;

        string respuestaFormateada = "";

        if (tallaMarcoIngresada >= minOptimo && tallaMarcoIngresada <= maxOptimo)
        {
            respuestaFormateada = $"<color=green><b>TALLA ÓPTIMA DETECTADA ({categoriaTalla})</b></color>\n\n" +
                                  $"El cuadro de <b>{tallaMarcoIngresada:F1}\"</b> pulgadas es perfectamente adecuado para tu estatura de <b>{estatura} cm</b>.\n" +
                                  $"* El rango óptimo para tu estatura se sitúa entre <b>{minOptimo}\"</b> y <b>{maxOptimo}\"</b> pulgadas.\n" +
                                  $"* <b>Ajuste de Sillín (Fórmula SVG):</b> Tu altura de sillín sugerida es de <b>{alturaSillinIdeal:F1} cm</b>.\n" +
                                  $"* <b>Ajuste de Manillar:</b> Se aconseja colocar el manillar entre <b>2 y 4 cm por debajo</b> de la altura del sillín.";
        }
        else if (tallaMarcoIngresada < minOptimo)
        {
            float diferencia = minOptimo - tallaMarcoIngresada;
            respuestaFormateada = $"<color=red><b>ADVERTENCIA: CUADRO DEMASIADO PEQUEÑO</b></color>\n\n" +
                                  $"Ingresaste un marco de <b>{tallaMarcoIngresada:F1}\"</b>, pero para tu estatura de <b>{estatura} cm</b> el ideal es de <b>{minOptimo}\" a {maxOptimo}\"</b> (Talla {categoriaTalla}). Tu cuadro es <b>{diferencia:F1}\"</b> inferior al recomendable.\n\n" +
                                  $"<b>Consecuencias Biomecánicas:</b>\n" +
                                  $"* <b>Sobreelevación del sillín:</b> Para lograr tus <b>{alturaSillinIdeal:F1} cm</b> de extensión, la tija sobresaldrá en exceso.\n" +
                                  $"* <b>Reach reducido:</b> El manillar quedará muy cerca de tu torso, forzando una postura encorvada que sobrecargará los lumbares y cervicales.";
        }
        else
        {
            float diferencia = tallaMarcoIngresada - maxOptimo;
            respuestaFormateada = $"<color=yellow><b>ADVERTENCIA: CUADRO DEMASIADO GRANDE</b></color>\n\n" +
                                  $"Ingresaste un marco de <b>{tallaMarcoIngresada:F1}\"</b>, pero para tu estatura de <b>{estatura} cm</b> el ideal es de <b>{minOptimo}\" a {maxOptimo}\"</b> (Talla {categoriaTalla}). Tu cuadro es <b>{diferencia:F1}\"</b> superior al recomendable.\n\n" +
                                  $"<b>Consecuencias Biomecánicas:</b>\n" +
                                  $"* <b>Imposibilidad de bajar el sillín:</b> El tubo vertical impedirá bajar el sillín a la altura ideal de <b>{alturaSillinIdeal:F1} cm</b>, causando balanceo de cadera.\n" +
                                  $"* <b>Alcance excesivo:</b> Tendrás que estirar demasiado los brazos, lo que anula la amortiguación natural del codo y sobrecarga muñecas y hombros.";
        }

        textResultadoArea.text = respuestaFormateada;
    }

    private void ObtenerRangoOptimoPorEstatura(float estatura, out float minOptimo, out float maxOptimo, out string categoriaTalla)
    {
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
        else
        {
            minOptimo = 23f;
            maxOptimo = 24f;
            categoriaTalla = "XXL";
        }
    }

    private void ObtenerSugerenciaEstaturaPorMarco(float tallaMarco, out string categoriaTalla, out string rangoEstatura, out float estMin, out float estMax)
    {
        if (tallaMarco < 13f)
        {
            categoriaTalla = "XXS / Infantil";
            rangoEstatura = "<b>menor a 148 cm</b>";
            estMin = 135f;
            estMax = 148f;
        }
        else if (tallaMarco >= 13f && tallaMarco < 15f)
        {
            categoriaTalla = "XS";
            rangoEstatura = "entre <b>148 cm y 158 cm</b>";
            estMin = 148f;
            estMax = 158f;
        }
        else if (tallaMarco >= 15f && tallaMarco < 17f)
        {
            categoriaTalla = "S";
            rangoEstatura = "entre <b>158 cm y 168 cm</b>";
            estMin = 158f;
            estMax = 168f;
        }
        else if (tallaMarco >= 17f && tallaMarco < 19f)
        {
            categoriaTalla = "M";
            rangoEstatura = "entre <b>168 cm y 178 cm</b>";
            estMin = 168f;
            estMax = 178f;
        }
        else if (tallaMarco >= 19f && tallaMarco < 21f)
        {
            categoriaTalla = "L";
            rangoEstatura = "entre <b>178 cm y 185 cm</b>";
            estMin = 178f;
            estMax = 185f;
        }
        else if (tallaMarco >= 21f && tallaMarco < 23f)
        {
            categoriaTalla = "XL";
            rangoEstatura = "entre <b>185 cm y 193 cm</b>";
            estMin = 185f;
            estMax = 193f;
        }
        else
        {
            categoriaTalla = "XXL";
            rangoEstatura = "<b>mayor a 193 cm</b>";
            estMin = 193f;
            estMax = 205f;
        }
    }
}
