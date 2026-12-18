using System;
using UnityEngine;

public static class VerificarPreferenciasMoCap
{
    private const string Perfil = "Perfil legado";
    private const string OtroPerfil = "Otro perfil";
    private const string Mac = "AA:BB:CC:DD:EE:FF";
    private const string Montaje = "{\"sensor\":{\"w\":1},\"hueso\":{\"w\":1}}";
    private const string ClaveMontaje = "MoCap_MontajeV1_Brazo Derecho_RightUpperArm_AA:BB:CC:DD:EE:FF";
    private const string ClavePerfilMapa = "MoCap_Perfil_Perfil legado_MapX_Brazo Derecho";
    private const string ClavePerfilMac = "MoCap_Perfil_Perfil legado_MAC_Brazo Derecho";

    public static void Ejecutar()
    {
        // La identidad solo existe en la copia del runner. No hay borrado global de preferencias.
        if (Application.companyName != "MoCapHarness" ||
            !Application.productName.StartsWith("MoCapHarnessH009_", StringComparison.Ordinal))
            throw new InvalidOperationException("Se requiere una identidad de prueba aislada.");

        var defecto = new SensorSlot { Nombre = "Brazo Derecho", MacAddress = Mac, mapX = "z" };
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-mocapPreferenciasReabrir") >= 0)
        {
            ComprobarGuardado(defecto);
            Debug.Log("[H-067] PASS reinicio");
            return;
        }

        string claveMontaje = PreferenciasMoCap.ClaveMontaje(defecto.Nombre, HumanBodyBones.RightUpperArm, Mac);
        var sinEjes = new SensorSlot { Nombre = defecto.Nombre, mapX = "", mapY = null, mapZ = "" };
        PreferenciasMoCap.AplicarAsignacion(null, sinEjes);
        Exigir(claveMontaje == ClaveMontaje && PreferenciasMoCap.LeerMontaje(claveMontaje) == "" &&
            PreferenciasMoCap.LeerPerfil() == "" && PreferenciasMoCap.LeerPuerto() == "" &&
            !PreferenciasMoCap.LeerModoVentana() && PreferenciasMoCap.LeerAngulos(true) &&
            !PreferenciasMoCap.LeerAngulos(false) && sinEjes.mapX == "x" && sinEjes.mapY == "z" && sinEjes.mapZ == "-y",
            "valores por defecto");

        PlayerPrefs.SetString("MoCap_COM", " com37 ");
        PlayerPrefs.SetString("MoCap_PerfilEjercicio", Perfil);
        PlayerPrefs.SetInt("MoCap_ModoVentana", 1);
        PlayerPrefs.SetInt("MoCap_AngulosOverlay", 2);
        PlayerPrefs.SetString("MoCap_MAC_Brazo Derecho", "");
        PlayerPrefs.SetString("MoCap_MapX_Brazo Derecho", "legado");
        PlayerPrefs.SetString(ClavePerfilMapa, "inválido");
        PlayerPrefs.SetString(ClaveMontaje, Montaje);
        var manual = defecto.Copiar();
        var perfil = defecto.Copiar();
        PreferenciasMoCap.AplicarAsignacion(null, manual);
        PreferenciasMoCap.AplicarAsignacion(Perfil, perfil);
        Exigir(PreferenciasMoCap.LeerPuerto() == "COM37" && PreferenciasMoCap.LeerPerfil() == Perfil &&
            PreferenciasMoCap.LeerModoVentana() && !PreferenciasMoCap.LeerAngulos(true) &&
            PreferenciasMoCap.LeerMontaje(claveMontaje) == Montaje &&
            manual.MacAddress == "" && manual.mapX == "legado" &&
            perfil.MacAddress == Mac && perfil.mapX == "z", "lectura del legado");

        manual.mapX = defecto.mapX;
        manual.mapY = "";
        PreferenciasMoCap.GuardarMac(null, manual, null);
        PreferenciasMoCap.GuardarEjes(null, manual, null);
        PreferenciasMoCap.GuardarEjes(Perfil, perfil, defecto);
        perfil.MacAddress = "";
        PreferenciasMoCap.GuardarMac(Perfil, perfil, defecto);
        Exigir(PlayerPrefs.HasKey(ClavePerfilMac) && PlayerPrefs.GetString(ClavePerfilMac) == "", "MAC vacía explícita");
        perfil.MacAddress = Mac;
        PreferenciasMoCap.GuardarMac(Perfil, perfil, defecto);
        perfil.mapX = "-x";
        PreferenciasMoCap.GuardarEjes(OtroPerfil, perfil, defecto);
        PreferenciasMoCap.GuardarPerfil(OtroPerfil);
        Exigir(PreferenciasMoCap.LeerPerfil() == OtroPerfil && PlayerPrefs.GetString("MoCap_PerfilEjercicio") == OtroPerfil,
            "selección de perfil escrita como nombre de asset");
        PreferenciasMoCap.GuardarPerfil(null);
        PreferenciasMoCap.GuardarPuerto("COM41");
        PreferenciasMoCap.GuardarModoVentana(false);
        PreferenciasMoCap.GuardarAngulos(true);
        PreferenciasMoCap.GuardarMontaje(claveMontaje, Montaje + " ");
        PreferenciasMoCap.ConfirmarCambios();

        ComprobarGuardado(defecto);
        Debug.Log("[H-067] PASS preferencias");
    }

    private static void ComprobarGuardado(SensorSlot defecto)
    {
        var perfil = defecto.Copiar();
        var otro = defecto.Copiar();
        var manual = defecto.Copiar();
        PreferenciasMoCap.AplicarAsignacion(Perfil, perfil);
        PreferenciasMoCap.AplicarAsignacion(OtroPerfil, otro);
        PreferenciasMoCap.AplicarAsignacion(null, manual);
        Exigir(PreferenciasMoCap.LeerPerfil() == "" && !PlayerPrefs.HasKey("MoCap_PerfilEjercicio") &&
            PreferenciasMoCap.LeerPuerto() == "COM41" && PlayerPrefs.GetString("MoCap_COM") == "COM41" &&
            !PreferenciasMoCap.LeerModoVentana() && PlayerPrefs.GetInt("MoCap_ModoVentana", -1) == 0 &&
            PreferenciasMoCap.LeerAngulos(false) && PlayerPrefs.GetInt("MoCap_AngulosOverlay", -1) == 1 &&
            PreferenciasMoCap.LeerMontaje(ClaveMontaje) == Montaje + " " &&
            perfil.MacAddress == Mac && perfil.mapX == "z" && otro.mapX == "-x" &&
            !PlayerPrefs.HasKey(ClavePerfilMac) && !PlayerPrefs.HasKey(ClavePerfilMapa) &&
            PlayerPrefs.HasKey("MoCap_MAC_Brazo Derecho") && manual.MacAddress == "" &&
            PlayerPrefs.GetString("MoCap_MapX_Brazo Derecho") == "z" &&
            !PlayerPrefs.HasKey("MoCap_MapY_Brazo Derecho"), "guardado independiente y borrado de overrides");
    }

    private static void Exigir(bool cumple, string caso)
    {
        if (!cumple) throw new InvalidOperationException("[H-067] " + caso);
    }
}
