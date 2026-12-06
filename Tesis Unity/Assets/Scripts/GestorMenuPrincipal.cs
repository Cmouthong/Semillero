using System;
using System.Collections.Generic;
using TMPro;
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
    
    [Header("Perfil de ejercicio")]
    [SerializeField] private RectTransform contenedorSelectorPerfil;
    [SerializeField] private SensorConfig configuracionSensores;
    [SerializeField] private Sprite flechaSelector;
    [SerializeField] private Sprite marcaSelector;
    private readonly List<PerfilEjercicio> perfiles = new List<PerfilEjercicio> { null };

    void Awake()
    {
        // Limitar la tasa de cuadros a 60 FPS y desactivar VSync para optimizar el rendimiento y evitar sobrecalentamiento
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }

    private void Start()
    {
        if (contenedorSelectorPerfil == null) return;

        var disponibles = ConfigurarEscenaEjercicio.CargarCatalogo();
        Array.Sort(disponibles, (a, b) =>
        {
            int familia = string.Compare(a.Familia, b.Familia, StringComparison.CurrentCulture);
            return familia != 0 ? familia : string.Compare(a.Nombre, b.Nombre, StringComparison.CurrentCulture);
        });
        var opciones = new List<string> { "Ejercicio: configuración manual" };
        foreach (var perfil in disponibles)
        {
            if (!perfil.TryValidarReferencia(out string error) ||
                !perfil.TryResolverSlots(configuracionSensores, out _, out error))
            {
                Debug.LogWarning($"[MoCap Perfil] {error}");
                continue;
            }
            perfiles.Add(perfil);
            opciones.Add($"{perfil.Familia} · {perfil.Nombre}");
        }

        var selectorPerfil = CrearSelector("Selector de perfil de ejercicio", opciones, 68f);
        var selectorCarga = CrearSelector("Carga externa de sesión",
            new List<string> { "Carga externa: sin indicar", "Sin carga externa" }, 132f);
        int indiceGuardado = perfiles.IndexOf(ConfigurarEscenaEjercicio.LeerSeleccion());
        if (indiceGuardado < 0)
        {
            ConfigurarEscenaEjercicio.GuardarSeleccion(null);
            indiceGuardado = 0;
        }

        void MostrarCarga(PerfilEjercicio perfil)
        {
            selectorCarga.gameObject.SetActive(perfil != null && perfil.AdmiteSinCargaExterna);
            selectorCarga.SetValueWithoutNotify(ConfigurarEscenaEjercicio.SinCargaExterna(perfil) ? 1 : 0);
        }

        selectorPerfil.SetValueWithoutNotify(indiceGuardado);
        MostrarCarga(perfiles[indiceGuardado]);
        selectorPerfil.onValueChanged.AddListener(indice =>
        {
            ConfigurarEscenaEjercicio.GuardarSeleccion(perfiles[indice]);
            MostrarCarga(perfiles[indice]);
        });
        selectorCarga.onValueChanged.AddListener(indice => ConfigurarEscenaEjercicio.CambiarCarga(indice == 1));
    }

    private TMP_Dropdown CrearSelector(string nombre, List<string> opciones, float y)
    {
        var control = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources
        {
            dropdown = flechaSelector,
            checkmark = marcaSelector
        });
        control.name = nombre;
        var rect = (RectTransform)control.transform;
        rect.SetParent(contenedorSelectorPerfil, false);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(550f, 56f);

        var selectorPerfil = control.GetComponent<TMP_Dropdown>();
        selectorPerfil.captionText.fontSize = 28f;
        selectorPerfil.captionText.overflowMode = TextOverflowModes.Ellipsis;
        selectorPerfil.captionText.textWrappingMode = TextWrappingModes.NoWrap;
        selectorPerfil.itemText.fontSize = 24f;
        selectorPerfil.itemText.overflowMode = TextOverflowModes.Ellipsis;
        selectorPerfil.itemText.textWrappingMode = TextWrappingModes.NoWrap;
        var item = (RectTransform)selectorPerfil.itemText.transform.parent;
        item.sizeDelta = new Vector2(0f, 36f);
        selectorPerfil.ClearOptions();
        selectorPerfil.AddOptions(opciones);
        return selectorPerfil;
    }

    // Función para el Botón "Menú Principal" (Útil para volver desde otras escenas)
    public void IrAlMenuPrincipal()
    {
        ConfigurarEscenaEjercicio.PrepararComparacion(null, null);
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
        AbrirComparacion(null, null);
    }

    internal void AbrirComparacion(string rutaSesion, PerfilEjercicio perfil)
    {
        ConfigurarEscenaEjercicio.PrepararComparacion(rutaSesion, perfil);
        Debug.Log("<color=green>[MENÚ]</color> Cargando escena de Comparación...");
        SceneManager.LoadScene(escenaComparacion);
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
