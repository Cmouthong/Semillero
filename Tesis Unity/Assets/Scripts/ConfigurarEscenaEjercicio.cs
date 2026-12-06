using UnityEngine;

// Conecta el catálogo y las preferencias de Unity con los consumidores de cada escena.
[DefaultExecutionOrder(-200)]
public class ConfigurarEscenaEjercicio : MonoBehaviour
{
    private const string Carpeta = "PerfilesEjercicio";
    private const string ClaveSeleccion = "MoCap_PerfilEjercicio";
    private static bool sinCargaExterna;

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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarSesion() => sinCargaExterna = false;

    private void Awake()
    {
        var perfil = LeerSeleccion();
        if (captura != null) captura.ConfigurarEjercicio(perfil, SinCargaExterna(perfil));
        if (comparacion != null) comparacion.ConfigurarEjercicio(perfil);
    }
}
