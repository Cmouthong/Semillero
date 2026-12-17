using UnityEngine;

// Conecta el catálogo y las preferencias de Unity con los consumidores de cada escena.
[DefaultExecutionOrder(-200)]
public class ConfigurarEscenaEjercicio : MonoBehaviour
{
    private const string Carpeta = "PerfilesEjercicio";
    private const string ClaveSeleccion = "MoCap_PerfilEjercicio";
    private static bool sinCargaExterna;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void PrepararCierreHistorial()
    {
        Application.quitting -= CompletarHistorial;
        Application.quitting += CompletarHistorial;
    }

    private static void CompletarHistorial() => HistorialSesiones.Pendiente.GetAwaiter().GetResult();
    private static (string ruta, PerfilEjercicio perfil, TextAsset evaluadoDemo) sesionParaComparar;

    [SerializeField] private GestorConfiguracionInicial captura;
    [SerializeField] private ComparadorSesionesMoCap comparacion;

    public static PerfilEjercicio[] CargarCatalogo() => Resources.LoadAll<PerfilEjercicio>(Carpeta);

    public static PerfilEjercicio LeerSeleccion()
    {
        string id = PlayerPrefs.GetString(ClaveSeleccion);
        return string.IsNullOrEmpty(id) ? null : Resources.Load<PerfilEjercicio>($"{Carpeta}/{id}");
    }

    public static void GuardarSeleccion(PerfilEjercicio perfil)
    {
        if (LeerSeleccion() != perfil) sinCargaExterna = false;
        if (perfil == null) PlayerPrefs.DeleteKey(ClaveSeleccion);
        else PlayerPrefs.SetString(ClaveSeleccion, perfil.name);
        PlayerPrefs.Save();
    }

    public static bool SinCargaExterna(PerfilEjercicio perfil) =>
        perfil != null && perfil.AdmiteSinCargaExterna && sinCargaExterna;

    public static void CambiarCarga(bool sinCarga) => sinCargaExterna = sinCarga;

    internal static void PrepararComparacion(string ruta, PerfilEjercicio perfil) =>
        sesionParaComparar = (ruta, perfil, null);

    internal static void PrepararDemostracion(PerfilEjercicio perfil, TextAsset evaluadoDemo) =>
        sesionParaComparar = (null, perfil, evaluadoDemo);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarSesion()
    {
        sinCargaExterna = false;
        sesionParaComparar = default;
    }

    private void Awake()
    {
        if (captura != null)
        {
            var perfil = LeerSeleccion();
            captura.ConfigurarEjercicio(perfil, SinCargaExterna(perfil));
        }
        if (comparacion != null)
        {
            var (ruta, perfil, evaluadoDemo) = sesionParaComparar;
            sesionParaComparar = default;
            if (evaluadoDemo != null) comparacion.ConfigurarDemostracion(perfil, evaluadoDemo);
            else comparacion.ConfigurarEjercicio(ruta == null ? LeerSeleccion() : perfil, ruta);
        }
    }
}
