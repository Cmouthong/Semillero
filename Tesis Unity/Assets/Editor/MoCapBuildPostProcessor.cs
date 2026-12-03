using UnityEngine;
using UnityEditor;
using UnityEditor.Callbacks;
using System.IO;

public class MoCapBuildPostProcessor
{
    [PostProcessBuild(1)]
    public static void OnPostprocessBuild(BuildTarget target, string pathToBuiltProject)
    {
        if (target != BuildTarget.StandaloneWindows && target != BuildTarget.StandaloneWindows64) return;

        string buildDirectory = Path.GetDirectoryName(pathToBuiltProject);
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        // 1. Copiar automáticamente la carpeta 'codigos python' con sus .exe compilados
        string sourcePythonDir = Path.Combine(projectRoot, "codigos python");
        string targetPythonDir = Path.Combine(buildDirectory, "codigos python");
        CopiarDirectorio(sourcePythonDir, targetPythonDir);

        // 2. Copiar automáticamente la carpeta 'Registros_MoCap' con los datos base de referencia
        string sourceMocapDir = Path.Combine(projectRoot, "Registros_MoCap");
        string targetMocapDir = Path.Combine(buildDirectory, "Registros_MoCap");
        CopiarDirectorio(sourceMocapDir, targetMocapDir);

        Debug.Log($"<color=green>[BUILD STANDALONE]</color> Se copiaron automáticamente 'codigos python' y 'Registros_MoCap' al paquete descargable: {buildDirectory}");
    }

    private static void CopiarDirectorio(string sourceDir, string targetDir)
    {
        if (!Directory.Exists(sourceDir)) return;
        if (!Directory.Exists(targetDir)) Directory.CreateDirectory(targetDir);

        foreach (string file in Directory.GetFiles(sourceDir))
        {
            string fileName = Path.GetFileName(file);
            string destFile = Path.Combine(targetDir, fileName);
            try
            {
                File.Copy(file, destFile, true);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[BUILD STANDALONE] No se pudo copiar {fileName}: {ex.Message}");
            }
        }

        foreach (string subDir in Directory.GetDirectories(sourceDir))
        {
            // Omitir carpetas temporales o de compilación interna
            string dirName = Path.GetFileName(subDir);
            if (dirName == "build" || dirName == "__pycache__" || dirName == "dist") continue;

            string destSubDir = Path.Combine(targetDir, dirName);
            CopiarDirectorio(subDir, destSubDir);
        }
    }
}
