#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace UltimaCinta.Editor
{
    public static class MansionNavMeshBaker
    {
        private const string MenuPath = "Tools/UltimaCinta/4. Hornear NavMesh de mansión";
        private const string ScenePath = "Assets/Scenes/Mansion_Generated.unity";
        private const string SurfaceName = "Mansion_NavMeshSurface";
        private const string NavMeshFolder = "Assets/Generated/NavMeshData";
        private const string NavMeshAssetPath = NavMeshFolder + "/Mansion_NavMeshData.asset";
        private const string GeometryLayerName = "MansionNavigation";
        private const float DoorNavigationRadius = 0.28f;
        private const float NavigationVoxelSize = 0.075f;

        [MenuItem(MenuPath)]
        public static void BakeMansionNavMesh()
        {
            var projectRoot = Directory.GetParent(Application.dataPath);
            if (projectRoot == null || !File.Exists(Path.Combine(projectRoot.FullName, ScenePath)))
            {
                Debug.LogError($"MansionNavMeshBaker: no existe {ScenePath}; genera la mansión primero.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            SceneManager.SetActiveScene(scene);
            var errors = new List<string>();
            var stairs = MansionLayoutPlanReader.ReadStairs(File.ReadAllLines(Path.Combine(projectRoot.FullName, "Docs/PlanoMansion.md")), errors);
            if (errors.Count > 0) throw new System.InvalidOperationException(string.Join("\n", errors));

            var transforms = new List<Transform>();
            foreach (var sceneRoot in scene.GetRootGameObjects())
                transforms.AddRange(sceneRoot.GetComponentsInChildren<Transform>(true));
            foreach (var stair in stairs)
            {
                var stairRoot = transforms.Find(item => item.name == "Escalera_" + stair.Id);
                var ramp = stairRoot != null ? stairRoot.Find("Rampa_Colisionable") : null;
                if (ramp == null) throw new System.InvalidOperationException("Falta la rampa interior de " + stair.Id);
                MansionGenerator.FitInteriorStairRamp(ramp, stair);
            }
            var geometryLayer = GetOrCreateGeometryLayer();
            var geometryCount = MarkNavigationGeometry(scene, geometryLayer);
            var root = FindSurfaceRoot(scene);
            if (root == null) root = new GameObject(SurfaceName);
            root.name = SurfaceName;
            var surface = root.GetComponent<NavMeshSurface>() ?? root.AddComponent<NavMeshSurface>();
            surface.agentTypeID = 0;
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
            surface.layerMask = 1 << geometryLayer;
            surface.defaultArea = NavMesh.GetAreaFromName("Walkable");
            var bakedData = BuildGeometry(surface);
            if (bakedData == null)
            {
                Debug.LogError("MansionNavMeshBaker: BuildNavMesh no produjo NavMeshData.");
                return;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
            if (!AssetDatabase.IsValidFolder(NavMeshFolder)) AssetDatabase.CreateFolder("Assets/Generated", "NavMeshData");
            surface.RemoveData();
            var persistentData = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshAssetPath);
            if (persistentData == null)
            {
                AssetDatabase.CreateAsset(bakedData, NavMeshAssetPath);
                persistentData = bakedData;
            }
            else
            {
                EditorUtility.CopySerialized(bakedData, persistentData);
                EditorUtility.SetDirty(persistentData);
                Object.DestroyImmediate(bakedData);
            }
            surface.navMeshData = persistentData;
            surface.AddData();
            EditorUtility.SetDirty(surface);
            if (surface.navMeshData == null)
            {
                Debug.LogError($"MansionNavMeshBaker: no se pudo asignar el asset {NavMeshAssetPath} a {SurfaceName}.");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError($"MansionNavMeshBaker: no se pudo guardar {ScenePath}.");
                return;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"NavMesh de mansión horneado: {geometryCount} piezas de geometría, capa {GeometryLayerName}, asset {NavMeshAssetPath}.");
        }

        private static NavMeshData BuildGeometry(NavMeshSurface surface)
        {
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources((Transform)null, surface.layerMask, surface.useGeometry, surface.defaultArea,
                new List<NavMeshBuildMarkup>(), sources);
            if (sources.Count == 0) return null;

            var settings = surface.GetBuildSettings();
            // The default 1 m diameter cannot pass the plan's 0.90 m doorways.
            settings.agentRadius = DoorNavigationRadius;
            settings.overrideVoxelSize = true;
            settings.voxelSize = NavigationVoxelSize;
            var localFromWorld = Matrix4x4.TRS(surface.transform.position, surface.transform.rotation, Vector3.one).inverse;
            var bounds = new Bounds();
            var hasBounds = false;
            foreach (var source in sources)
            {
                if (!(source.sourceObject is Mesh mesh)) continue;
                var toLocal = localFromWorld * source.transform;
                var meshBounds = mesh.bounds;
                for (var x = -1; x <= 1; x += 2)
                for (var y = -1; y <= 1; y += 2)
                for (var z = -1; z <= 1; z += 2)
                {
                    var p = toLocal.MultiplyPoint3x4(meshBounds.center +
                        Vector3.Scale(meshBounds.extents, new Vector3(x, y, z)));
                    if (!hasBounds) bounds.center = p;
                    bounds.Encapsulate(p);
                    hasBounds = true;
                }
            }
            if (!hasBounds) return null;
            bounds.Expand(NavigationVoxelSize * 2f);
            return NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, surface.transform.position, surface.transform.rotation);
        }

        private static int GetOrCreateGeometryLayer()
        {
            var index = LayerMask.NameToLayer(GeometryLayerName);
            if (index >= 0) return index;

            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = settings.FindProperty("layers");
            for (index = 8; index < layers.arraySize; index++)
            {
                var layer = layers.GetArrayElementAtIndex(index);
                if (!string.IsNullOrEmpty(layer.stringValue)) continue;
                layer.stringValue = GeometryLayerName;
                settings.ApplyModifiedPropertiesWithoutUndo();
                return index;
            }
            throw new System.InvalidOperationException("No hay una capa libre para la geometría de navegación.");
        }

        private static int MarkNavigationGeometry(Scene scene, int geometryLayer)
        {
            var count = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                if (!IsNavigationGeometry(transform.name)) continue;
                if (transform.GetComponent<Collider>() == null && transform.GetComponent<Renderer>() == null) continue;
                transform.gameObject.layer = geometryLayer;
                count++;
            }
            return count;
        }

        private static bool IsNavigationGeometry(string name) =>
            name == "Floor" || name == "PorchFloor" || name == "ExteriorGround" ||
            name == "Wall" || name == "DoorJamb" || name == "PozoProtegido_P-B7" ||
            name.StartsWith("Huella_", System.StringComparison.Ordinal) ||
            name.StartsWith("ExteriorStep_", System.StringComparison.Ordinal) ||
            name.StartsWith("Escalon_", System.StringComparison.Ordinal) ||
            name.StartsWith("Escalon_P-B7_", System.StringComparison.Ordinal) ||
            name == "Rampa_Colisionable" || name == "RampaColisionable_P-B7";

        private static GameObject FindSurfaceRoot(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == SurfaceName || root.GetComponentInChildren<NavMeshSurface>(true) != null)
                    return root.name == SurfaceName ? root : root.GetComponentInChildren<NavMeshSurface>(true).gameObject;
            return null;
        }
    }
}
#endif
