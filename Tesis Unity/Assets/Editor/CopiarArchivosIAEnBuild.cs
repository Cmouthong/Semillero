using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Callbacks;
using System.IO;

public class CopiarArchivosIAEnBuild
{
    [PostProcessBuild(1)]
    public static void OnPostprocessBuild(BuildTarget target, string pathToBuiltExecutable)
    {
        if (target != BuildTarget.StandaloneWindows && target != BuildTarget.StandaloneWindows64) return;

        string buildFolderPath = Path.GetDirectoryName(pathToBuiltExecutable);
        string origenRegistros = Path.Combine(Application.dataPath, "..", "Registros_MoCap");
        string destinoRegistros = Path.Combine(buildFolderPath, "Registros_MoCap");

        if (!Directory.Exists(origenRegistros)) return;

        if (!Directory.Exists(destinoRegistros))
        {
            Directory.CreateDirectory(destinoRegistros);
        }

        string destinoVideos = Path.Combine(buildFolderPath, "Videos");
        if (!Directory.Exists(destinoVideos))
        {
            Directory.CreateDirectory(destinoVideos);
            Debug.Log($"[PostProcessBuild] Carpeta Videos creada en la Build: {destinoVideos}");
        }

        string[] archivos = Directory.GetFiles(origenRegistros);
        foreach (string archivo in archivos)
        {
            string nombreArchivo = Path.GetFileName(archivo);
            string destino = Path.Combine(destinoRegistros, nombreArchivo);
            
            // Copiar el ejecutable comparar_sesiones.exe y los scripts de python
            if (nombreArchivo.EndsWith(".exe") || nombreArchivo.EndsWith(".py") || nombreArchivo.EndsWith(".joblib") || nombreArchivo.EndsWith(".csv"))
            {
                try
                {
                    File.Copy(archivo, destino, true);
                    Debug.Log($"[PostProcessBuild] Copiado correctamente a la Build: {nombreArchivo}");
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[PostProcessBuild] No se pudo copiar {nombreArchivo}: {e.Message}");
                }
            }
        }
    }
}
#endif
