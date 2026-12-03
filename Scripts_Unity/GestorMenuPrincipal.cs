using UnityEngine;
using UnityEngine.SceneManagement;

public class GestorMenuPrincipal : MonoBehaviour
{
    [Header("Nombres de las Escenas")]
    [Tooltip("El nombre de la escena del Menú Principal")]
    public string escenaMenuPrincipal = "MenuPrincipal";

    [Tooltip("El nombre exacto de la escena donde está el MoCap actualmente")]
    public string escenaTomarDatos = "EscenaCapturaMoCap"; 
    
    [Tooltip("El nombre de la escena para comparación")]
    public string escenaComparacion = "EscenaComparacion";
    
    [Tooltip("El nombre de la escena para cálculos/reportes")]
    public string escenaCalcular = "EscenaCalcular";

    void Awake()
    {
        // Limitar la tasa de cuadros a 60 FPS y desactivar VSync para optimizar el rendimiento y evitar sobrecalentamiento
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }

    // Función para el Botón "Menú Principal" (Útil para volver desde otras escenas)
    public void IrAlMenuPrincipal()
    {
        Debug.Log("<color=green>[MENÚ]</color> Volviendo al Menú Principal...");
        Time.timeScale = 1f; // Prevenir bugs de pausa
        SceneManager.LoadScene(escenaMenuPrincipal);
    }

    // Función para el Botón "Tomar Datos"
    public void IrATomarDatos()
    {
        Debug.Log("<color=green>[MENÚ]</color> Cargando escena de Tomar Datos...");
        SceneManager.LoadScene(escenaTomarDatos);
    }

    // Función para el Botón "Comparación"
    public void IrAComparacion()
    {
        Debug.Log("<color=green>[MENÚ]</color> Cargando escena de Comparación...");
        SceneManager.LoadScene(escenaComparacion);
    }

    // Función para el Botón "Calcular"
    public void IrACalcular()
    {
        Debug.Log("<color=green>[MENÚ]</color> Cargando escena de Calcular...");
        SceneManager.LoadScene(escenaCalcular);
    }

    // Función para el Botón de Modo Ventana / Pantalla Completa
    public void AlternarModoVentana()
    {
        ControladorModoVentana.Alternar();
    }

    // Función para el Botón "Salir"
    public void SalirDeLaAplicacion()
    {
        Debug.Log("<color=red>[MENÚ]</color> Cerrando la aplicación...");
        Application.Quit();

#if UNITY_EDITOR
        // Si estamos en el editor de Unity, detenemos el Play Mode para ver que el botón funciona
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
