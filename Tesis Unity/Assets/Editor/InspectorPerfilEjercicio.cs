using UnityEditor;

[CustomEditor(typeof(PerfilEjercicio))]
public sealed class InspectorPerfilEjercicio : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var perfil = (PerfilEjercicio)target;
        if (!perfil.TryObtenerGuiaAngular(out _, out string error))
            EditorGUILayout.HelpBox(error, MessageType.Error);
    }
}
