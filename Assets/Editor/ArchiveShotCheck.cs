using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;

public static class ArchiveShotCheck
{
    public static void Run()
    {
        CoopDifficultyCheck.Run();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Mansion_Generated.unity");
        var objects = scene.GetRootGameObjects();
        var notes = objects.SelectMany(o => o.GetComponentsInChildren<ArchiveInscription>(true)).ToArray();
        var mirrors = objects.SelectMany(o => o.GetComponentsInChildren<Transform>(true))
            .Count(t => t.name == "espejoderecibidor" || t.name == "Espejo de recibidor");
        var world = objects.SelectMany(o => o.GetComponentsInChildren<GhostWorldController>(true)).Single();
        var types = new SerializedObject(world).FindProperty("ghostTypes");
        if (types.arraySize != 4 || mirrors == 0 || notes.Length != 6 || notes.Any(n => !n.GetComponent<Collider>()) ||
            notes.GroupBy(n => (n.seal,n.symbol)).Count() != 6) throw new System.Exception("Revisar estaciones de archivo");
        for (int i = 0; i < types.arraySize; i++)
        {
            var type = (GhostType)types.GetArrayElementAtIndex(i).objectReferenceValue;
            if (!type || !type.GhostPrefab || !Resources.Load<Texture2D>("Retratos/" + type.SoundProfile + "-susto"))
                throw new System.Exception("Falta modelo o secuencia " + i);
        }
        Debug.Log($"ARCHIVE_CHECK cartas y sellos={notes.Length}, espejos={mirrors}, fantasmas={types.arraySize}");
    }
}
