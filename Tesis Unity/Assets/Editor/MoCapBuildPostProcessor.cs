using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

public static class MoCapBuildPostProcessor
{
    [PostProcessBuild(1)]
    public static void OnPostprocessBuild(BuildTarget target, string pathToBuiltProject)
    {
        if (target != BuildTarget.StandaloneWindows && target != BuildTarget.StandaloneWindows64) return;

        string buildDirectory = Path.GetDirectoryName(pathToBuiltProject);
        string source = Path.GetFullPath(Path.Combine(Application.dataPath, "../codigos python"));
        string destination = Path.Combine(buildDirectory, "codigos python");
        Directory.CreateDirectory(destination);

        foreach (string fileName in new[]
        {
            ComparadorSesionesMoCap.NombreEjecutable,
            ComparadorSesionesMoCap.NombreScript,
            "compilar_video.exe",
            "compilar_video.py",
            "generar_datos_prueba.py"
        })
        {
            string sourceFile = Path.Combine(source, fileName);
            string destinationFile = Path.Combine(destination, fileName);
            if (File.Exists(sourceFile)) File.Copy(sourceFile, destinationFile, true);
            else if (File.Exists(destinationFile)) File.Delete(destinationFile);
        }

        // No distribuir auxiliares reemplazados en una carpeta de salida reutilizada.
        File.Delete(Path.Combine(destination, "comparar_sesiones.exe"));

        // Las grabaciones de trabajo no son parte de la entrega. Las referencias del catálogo son assets.
        string registros = Directory.CreateDirectory(Path.Combine(buildDirectory, "Registros_MoCap")).FullName;
        File.Delete(Path.Combine(registros, "comparar_sesiones.exe"));
        Directory.CreateDirectory(Path.Combine(buildDirectory, "Videos"));

        if (!File.Exists(Path.Combine(destination, ComparadorSesionesMoCap.NombreEjecutable)))
            Debug.LogWarning("[MoCap Build] Comparación requerirá Python. Genera el auxiliar con compilar_analizador.py para una entrega autónoma.");
    }
}
