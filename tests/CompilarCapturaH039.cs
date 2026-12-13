using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

// Editor de la copia aislada. Usa las escenas y la calidad de la revisión medida.
public static class CompilarCapturaH039
{
    public static void Ejecutar()
    {
        string[] args = Environment.GetCommandLineArgs();
        var informe = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(escena => escena.enabled).Select(escena => escena.path).ToArray(),
            locationPathName = args[Array.IndexOf(args, "-salidaH039") + 1],
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.StrictMode,
            extraScriptingDefines = new[] { "SINCO_DISTRIBUCION", "SINCO_PRUEBA_SERIE" }
        });
        if (informe.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Build H-039: {informe.summary.result}");
    }
}
