using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class MoCapBuildPostProcessor
{
    private static bool distribucion;

    public static void CompilarDistribucion()
    {
        string[] args = Environment.GetCommandLineArgs();
        int opcion = Array.IndexOf(args, "-sincoPlayer");
        if (opcion < 0 || opcion + 1 >= args.Length)
            throw new ArgumentException("Falta -sincoPlayer <ruta a SINCO.exe>.");

        var escenas = EditorBuildSettings.scenes.Where(escena => escena.enabled).Select(escena => escena.path).ToArray();
        if (!escenas.SequenceEqual(new[]
            {
                "Assets/Scenes/MenuPrincipal.unity", "Assets/Scenes/EscenaComparacion.unity",
                "Assets/Scenes/EscenaCapturaMoCap.unity"
            }))
            throw new InvalidOperationException("Comprueba las tres escenas habilitadas y su orden.");

        distribucion = true;
        try
        {
            var informe = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = escenas,
                locationPathName = args[opcion + 1],
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.StrictMode,
                extraScriptingDefines = new[] { "SINCO_DISTRIBUCION" }
            });
            if (informe.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Falló el build de SINCO: {informe.summary.result}.");
        }
        finally { distribucion = false; }
    }

    [PostProcessBuild(1)]
    public static void OnPostprocessBuild(BuildTarget target, string pathToBuiltProject)
    {
        // El empaquetador beta incorpora únicamente el analizador verificado y sus avisos.
        if (distribucion) return;
        if (target != BuildTarget.StandaloneWindows && target != BuildTarget.StandaloneWindows64) return;

        string buildDirectory = Path.GetDirectoryName(pathToBuiltProject);
        string source = Path.GetFullPath(Path.Combine(Application.dataPath, "../codigos python"));
        string destination = Path.Combine(buildDirectory, "codigos python");
        Directory.CreateDirectory(destination);

        foreach (string fileName in new[]
        {
            ComparadorSesionesMoCap.NombreEjecutable,
            ComparadorSesionesMoCap.NombreScript,
            "calcular_dtw.py",
            "analizar_repeticiones.py",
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
