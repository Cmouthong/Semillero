using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static CompositorMoCap;

public partial class GestorMenuPrincipal : MonoBehaviour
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
    [SerializeField] private TMP_FontAsset fuenteTitulos;
    [SerializeField] private TMP_FontAsset fuenteTexto;
    [SerializeField] private Button prepararCaptura;
    [SerializeField] private Button compararArchivos;
    [SerializeField] private Button salir;

    private readonly List<PerfilEjercicio> perfiles = new List<PerfilEjercicio> { null };
    private GameObject focoAnterior;
    private Selectable[] ordenTab;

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
        var opciones = new List<string> { "Configuración manual" };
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

        var (titulo, familia, selectorPerfil, selectorCarga, ayudaCarga, probar, historial, ayudaDemo, modoPantalla) =
            ComponerInicio(contenedorSelectorPerfil, fuenteTitulos, fuenteTexto, opciones, prepararCaptura,
                compararArchivos, salir, AbrirDemostracion, AbrirHistorial);
        ordenTab = new Selectable[] { selectorPerfil, selectorCarga, prepararCaptura, compararArchivos, probar, historial, modoPantalla, salir };

        int indiceGuardado = perfiles.IndexOf(ConfigurarEscenaEjercicio.LeerSeleccion());
        if (indiceGuardado < 0)
        {
            ConfigurarEscenaEjercicio.GuardarSeleccion(null);
            indiceGuardado = 0;
        }

        void MostrarPerfil(PerfilEjercicio perfil)
        {
            titulo.text = perfil?.Nombre ?? "Configuración manual";
            familia.text = perfil == null ? "Usa tu propia configuración de sensores." : $"Familia: {perfil.Familia}";
            bool admiteCarga = perfil != null && perfil.AdmiteSinCargaExterna;
            selectorCarga.gameObject.SetActive(admiteCarga);
            ayudaCarga.gameObject.SetActive(admiteCarga);
            selectorCarga.SetValueWithoutNotify(ConfigurarEscenaEjercicio.SinCargaExterna(perfil) ? 1 : 0);

            DisponerAccionesInicio(admiteCarga, prepararCaptura, compararArchivos, probar, ayudaDemo);
            Selectable ultimoSelector = admiteCarga ? selectorCarga : selectorPerfil;
            Navegacion(selectorPerfil, arriba: salir, abajo: admiteCarga ? selectorCarga : prepararCaptura);
            Navegacion(selectorCarga, arriba: selectorPerfil, abajo: prepararCaptura);
            Navegacion(prepararCaptura, arriba: ultimoSelector, derecha: compararArchivos, abajo: compararArchivos);
            Navegacion(compararArchivos, arriba: ultimoSelector, izquierda: prepararCaptura, derecha: probar, abajo: salir);
            Navegacion(probar, arriba: ultimoSelector, izquierda: compararArchivos, abajo: salir);
            Navegacion(salir, abajo: selectorPerfil, arriba: compararArchivos, izquierda: historial);
            Navegacion(historial, abajo: selectorPerfil, derecha: salir);
        }

        selectorPerfil.SetValueWithoutNotify(indiceGuardado);
        MostrarPerfil(perfiles[indiceGuardado]);
        selectorPerfil.onValueChanged.AddListener(indice =>
        {
            ConfigurarEscenaEjercicio.GuardarSeleccion(perfiles[indice]);
            MostrarPerfil(perfiles[indice]);
        });
        selectorCarga.onValueChanged.AddListener(indice => ConfigurarEscenaEjercicio.CambiarCarga(indice == 1));
        selectorPerfil.Select();
    }

    private void LateUpdate()
    {
        if (contenedorSelectorPerfil == null || EventSystem.current == null) return;
        if (ordenTab != null && FocoCapturaMoCap.TabPulsado(out bool retroceder))
            FocoCapturaMoCap.RecorrerTab(retroceder, ordenTab);
        var seleccionado = EventSystem.current.currentSelectedGameObject;
        if (seleccionado == focoAnterior) return;
        focoAnterior = seleccionado;
        FocoCapturaMoCap.DesplazarOpcion(seleccionado, AreaActiva);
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

    private void AbrirDemostracion()
    {
        var perfil = Resources.Load<PerfilEjercicio>("PerfilesEjercicio/Press banca plano");
        var evaluado = Resources.Load<TextAsset>("Demostracion/Demo evaluada - Press banca");
        if (perfil == null || !perfil.TryValidarReferencia(out _) || evaluado == null)
        {
            Debug.LogError("[COMPARADOR] Faltan los CSV de la demostración de banca plana.");
            return;
        }
        ConfigurarEscenaEjercicio.PrepararDemostracion(perfil, evaluado);
        CargarEscenaComparacion();
    }

    internal void AbrirComparacion(string rutaSesion, PerfilEjercicio perfil)
    {
        ConfigurarEscenaEjercicio.PrepararComparacion(rutaSesion, perfil);
        CargarEscenaComparacion();
    }

    private void CargarEscenaComparacion()
    {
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
