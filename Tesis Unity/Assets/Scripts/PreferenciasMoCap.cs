using UnityEngine;

// El contrato de almacenamiento también lo usan los presets manuales de Windows.
internal static class PreferenciasMoCap
{
    private const string ClavePerfil = "MoCap_PerfilEjercicio";
    private const string ClavePuerto = "MoCap_COM";
    private const string ClaveVentana = "MoCap_ModoVentana";
    private const string ClaveAngulos = "MoCap_AngulosOverlay";

    internal static string LeerPerfil() => PlayerPrefs.GetString(ClavePerfil, "");

    internal static void GuardarPerfil(string idPerfil)
    {
        if (idPerfil == null) PlayerPrefs.DeleteKey(ClavePerfil);
        else PlayerPrefs.SetString(ClavePerfil, idPerfil);
        ConfirmarCambios();
    }

    internal static string LeerPuerto() => PlayerPrefs.GetString(ClavePuerto, "").Trim().ToUpperInvariant();

    internal static void GuardarPuerto(string puerto)
    {
        PlayerPrefs.SetString(ClavePuerto, puerto);
        ConfirmarCambios();
    }

    internal static bool LeerModoVentana() => PlayerPrefs.GetInt(ClaveVentana, 0) == 1;

    internal static void GuardarModoVentana(bool ventana)
    {
        PlayerPrefs.SetInt(ClaveVentana, ventana ? 1 : 0);
        ConfirmarCambios();
    }

    internal static bool LeerAngulos(bool valorDelInspector) =>
        PlayerPrefs.HasKey(ClaveAngulos) ? PlayerPrefs.GetInt(ClaveAngulos, 1) == 1 : valorDelInspector;

    internal static void GuardarAngulos(bool mostrar)
    {
        PlayerPrefs.SetInt(ClaveAngulos, mostrar ? 1 : 0);
        ConfirmarCambios();
    }

    internal static string ClaveMontaje(string slot, HumanBodyBones hueso, string mac) =>
        $"MoCap_MontajeV1_{slot}_{hueso}_{mac}";

    internal static string LeerMontaje(string claveMontaje) => PlayerPrefs.GetString(claveMontaje, "");

    internal static void GuardarMontaje(string claveMontaje, string json) => PlayerPrefs.SetString(claveMontaje, json);

    internal static void AplicarAsignacion(string idPerfil, SensorSlot slot, bool usaMontajeFijo = false)
    {
        slot.MacAddress = PlayerPrefs.GetString(ClaveSlot(idPerfil, "MAC", slot.Nombre), slot.MacAddress);
        slot.mapX = LeerEje("MapX", slot.mapX, SensorSlot.EjeXPredeterminado);
        slot.mapY = LeerEje("MapY", slot.mapY, SensorSlot.EjeYPredeterminado);
        slot.mapZ = LeerEje("MapZ", slot.mapZ, SensorSlot.EjeZPredeterminado);

        string LeerEje(string campo, string valorDelAsset, string respaldo)
        {
            string defecto = string.IsNullOrEmpty(valorDelAsset) ? respaldo : valorDelAsset;
            string eje = PlayerPrefs.GetString(ClaveSlot(idPerfil, campo, slot.Nombre), defecto);
            return usaMontajeFijo || idPerfil == null || ReglasPerfilEjercicio.EsEjeValido(eje) ? eje : defecto;
        }
    }

    internal static void GuardarMac(string idPerfil, SensorSlot slot, SensorSlot defecto) =>
        GuardarValorSlot(idPerfil, "MAC", slot.Nombre, slot.MacAddress, defecto?.MacAddress);

    internal static void GuardarEjes(string idPerfil, SensorSlot slot, SensorSlot defecto)
    {
        if (!string.IsNullOrEmpty(slot.mapX)) GuardarValorSlot(idPerfil, "MapX", slot.Nombre, slot.mapX, defecto?.mapX);
        if (!string.IsNullOrEmpty(slot.mapY)) GuardarValorSlot(idPerfil, "MapY", slot.Nombre, slot.mapY, defecto?.mapY);
        if (!string.IsNullOrEmpty(slot.mapZ)) GuardarValorSlot(idPerfil, "MapZ", slot.Nombre, slot.mapZ, defecto?.mapZ);
    }

    // Cada flujo confirma su lote de asignaciones, ejes o referencias de montaje.
    internal static void ConfirmarCambios() => PlayerPrefs.Save();

    private static string ClaveSlot(string idPerfil, string campo, string slot) =>
        idPerfil != null ? $"MoCap_Perfil_{idPerfil}_{campo}_{slot}" : $"MoCap_{campo}_{slot}";

    private static void GuardarValorSlot(string idPerfil, string campo, string slot, string valor, string defecto)
    {
        string clave = ClaveSlot(idPerfil, campo, slot);
        if (idPerfil != null && valor == defecto) PlayerPrefs.DeleteKey(clave);
        else PlayerPrefs.SetString(clave, valor);
    }
}
