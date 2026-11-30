#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace UltimaCinta.Editor
{
    internal static class MansionAmbientPass
    {
        internal const string RoomDetails = "Detalles_V203";
        private const string ScenePath = "Assets/Scenes/Mansion_Generated.unity";
        private const string MaterialRoot = "Assets/Generated/MansionMaterials/V203";
        private const float InteriorSearch = 0.24f;

        [MenuItem("Tools/UltimaCinta/V2/Aplicar ambientación de la mansión")]
        public static void ApplyToProductionScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Detén Play Mode antes de aplicar la ambientación.");

            var errors = new List<string>();
            var spaces = MansionLayoutPlanReader.ReadSpaces(File.ReadAllLines("Docs/PlanoMansion.md"), errors);
            if (errors.Count != 0) throw new InvalidOperationException(string.Join("\n", errors));

            var scene = SceneManager.GetSceneByPath(ScenePath);
            var openedForPass = !scene.isLoaded;
            if (openedForPass) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                if (scene.isDirty) throw new InvalidOperationException("Guarda los cambios de Mansion_Generated antes de ambientarla.");
                Apply(scene, spaces);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("No se pudo guardar " + ScenePath);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (openedForPass) EditorSceneManager.CloseScene(scene, true);
            }
        }

        internal static void Apply(Scene scene, List<MansionLayoutSpace> spaces)
        {
            if (!AssetDatabase.IsValidFolder(MaterialRoot))
                AssetDatabase.CreateFolder("Assets/Generated/MansionMaterials", "V203");

            var objects = new Dictionary<string, Transform>(StringComparer.Ordinal);
            var walls = new List<Bounds>();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                objects.TryAdd(child.name, child);
                if (child.name == "Wall" && child.TryGetComponent<BoxCollider>(out var collider))
                    walls.Add(collider.bounds);
            }

            var wood = Material("Madera ahumada", new Color32(94, 78, 63, 255), "Mansion_Floor");
            var oak = Material("Roble desgastado", new Color32(116, 98, 82, 255), "Mansion_Floor");
            var stone = Material("Cemento húmedo", new Color32(88, 93, 94, 255), "Mansion_Ceiling");
            var tile = Material("Baldosa agrietada", Color.white, texture: TileTexture());
            var soffit = AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/MansionMaterials/Mansion_Ceiling.mat");
            var floorMesh = FloorMesh();
            var rail = Material("Molduras de nogal", new Color32(61, 49, 40, 255), "Mansion_Floor");
            var iron = Material("Hierro oxidado", new Color32(74, 64, 54, 255));
            var plaster = Material("Pintura verdigrís", new Color32(103, 116, 109, 255), "Mansion_Wall");
            var slate = Material("Pintura azul gastada", new Color32(91, 109, 124, 255), "Mansion_Wall");
            var ochre = Material("Pintura ocre desteñida", new Color32(139, 111, 81, 255), "Mansion_Wall");
            var glass = Material("Vidrio opaco", new Color32(43, 60, 70, 255));

            foreach (var space in spaces)
            {
                if (!objects.TryGetValue(space.Id, out var room))
                    throw new InvalidOperationException("Falta el recinto " + space.Id + " en la escena.");

                var details = ResetDetails(room, RoomDetails);
                var service = space.Id.StartsWith("B-", StringComparison.Ordinal) || space.Id is "G-GAR" or "G-SER";
                var wet = space.Id is "G-BAN" or "G-COC" or "G-DES" or "U-B1" or "U-B2";
                var floor = service ? stone : wet ? tile : space.Id is "G-REC" or "G-COM" or "U-D5" ? oak : wood;
                foreach (Transform piece in room)
                {
                    if (piece.name != "Floor" || !piece.TryGetComponent<MeshRenderer>(out var renderer)) continue;
                    piece.GetComponent<MeshFilter>().sharedMesh = floorMesh;
                    renderer.sharedMaterials = new[] { floor, soffit };
                }

                var panel = space.Id switch
                {
                    "G-REC" or "G-COM" or "G-BIB" or "U-COS" or "U-D5" => ochre,
                    "G-SAL" or "G-TV" or "G-AMP" or "U-D2" or "U-D4" or "U-GAL-E" => slate,
                    _ => plaster
                };
                var floorY = MansionGenerator.FloorY(space.Level);
                DressWall(details, walls, space.Bounds.xMin, space.Bounds.yMin, space.Bounds.yMax, floorY, true, 1, service, rail, panel, iron);
                DressWall(details, walls, space.Bounds.xMax, space.Bounds.yMin, space.Bounds.yMax, floorY, true, -1, service, rail, panel, iron);
                DressWall(details, walls, space.Bounds.yMin, space.Bounds.xMin, space.Bounds.xMax, floorY, false, 1, service, rail, panel, iron);
                DressWall(details, walls, space.Bounds.yMax, space.Bounds.xMin, space.Bounds.xMax, floorY, false, -1, service, rail, panel, iron);

                var light = room.Find("LuzHabitacion");
                if (light != null && light.TryGetComponent<Light>(out var fixture))
                {
                    fixture.color = service || wet ? new Color32(164, 194, 207, 255) : new Color32(202, 210, 220, 255);
                    fixture.range = Mathf.Clamp(Mathf.Min(space.Bounds.width, space.Bounds.height) + 1.5f, 3.2f, 6f);
                    fixture.intensity = service ? 0.50f : 0.58f;
                }
            }

            if (objects.TryGetValue("Exterior_Porche", out var exterior))
            {
                var details = ResetDetails(exterior, "Fachada_V203");
                var facing = Material("Cornisa gastada", new Color32(86, 83, 77, 255), "Mansion_Wall");
                foreach (var wall in walls)
                {
                    if (wall.min.z > -3.99f || wall.size.z > 0.25f ||
                        wall.size.x < 2.2f || wall.min.y < -0.05f || wall.min.y > 3.1f) continue;
                    var roomBehindFace = spaces.Exists(space =>
                        space.Bounds.Contains(new Vector2(wall.center.x, wall.min.z - 0.08f)) &&
                        Mathf.Abs(MansionGenerator.FloorY(space.Level) - wall.min.y) < 0.1f);
                    if (roomBehindFace) continue;

                    var bandHeight = MansionGeneratorConstants.FloorBuildUp + 0.02f;
                    Box(details, "Cornisa exterior",
                        new Vector3(wall.center.x, wall.max.y + bandHeight * 0.5f, wall.min.z - 0.015f),
                        new Vector3(wall.size.x, bandHeight, 0.06f), facing);
                    var center = new Vector3(wall.center.x, wall.min.y + 1.46f, wall.min.z - 0.03f);
                    Box(details, "Marco ventana tapiada", center, new Vector3(1.30f, 1.20f, 0.06f), rail);
                    Box(details, "Vidrio opaco", center + Vector3.back * 0.04f, new Vector3(1.12f, 1.02f, 0.04f), glass);
                    for (var i = -1; i <= 1; i++)
                    {
                        var board = Box(details, "Tabla exterior", center + new Vector3(0, i * 0.32f, -0.08f),
                            new Vector3(1.42f, 0.15f, 0.04f), wood);
                        board.localRotation = Quaternion.Euler(0, 0, i % 2 == 0 ? 4f : -6f);
                    }
                }
                // Apliques sobre las macetas, fuera del paso de la puerta y la rampa.
                foreach (float x in new[] { .83f, 5.98f })
                {
                    var foot = new Vector3(x, MansionGeneratorConstants.ExteriorGroundY, -4.62f);
                    Box(details, "Poste de farol", foot + Vector3.up * .92f, new Vector3(.06f, 1.84f, .06f), iron);
                    Box(details, "Farol de vidrio", foot + Vector3.up * 1.94f, new Vector3(.17f, .24f, .17f), glass);
                    Box(details, "Sombrerete del farol", foot + Vector3.up * 2.09f, new Vector3(.24f, .06f, .24f), iron);
                }
                PlacePorchPlanter(details, new Vector3(0.83f, MansionGeneratorConstants.ExteriorGroundY, -4.62f));
                PlacePorchPlanter(details, new Vector3(5.98f, MansionGeneratorConstants.ExteriorGroundY, -4.62f));
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"V2-03: ambientación aplicada a {spaces.Count} recintos y fachada.");
        }

        private static Transform ResetDetails(Transform parent, string name)
        {
            var previous = parent.Find(name);
            if (previous != null) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static void PlacePorchPlanter(Transform details, Vector3 position)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Generated/Ambientacion/maceta.fbx");
            if (asset == null) return;
            var planter = (GameObject)PrefabUtility.InstantiatePrefab(asset, details);
            planter.name = "Maceta del porche";
            var renderers = planter.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                UnityEngine.Object.DestroyImmediate(planter);
                return;
            }

            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            var scale = 0.48f / Mathf.Max(bounds.size.x, bounds.size.z, bounds.size.y);
            planter.transform.localScale *= scale;
            planter.transform.position += position - (planter.transform.position +
                (new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) - planter.transform.position) * scale);
            foreach (var collider in planter.GetComponentsInChildren<Collider>())
                collider.enabled = false;
        }

        private static void DressWall(Transform root, List<Bounds> walls, float edge, float min, float max,
            float floor, bool xAxis, float inward, bool service, Material rail, Material panel, Material iron)
        {
            foreach (var wall in walls)
            {
                var face = xAxis ? (inward > 0 ? wall.max.x : wall.min.x) : (inward > 0 ? wall.max.z : wall.min.z);
                var thickness = xAxis ? wall.size.x : wall.size.z;
                if (Mathf.Abs(face - edge) > InteriorSearch || thickness > 0.2f ||
                    Mathf.Abs(wall.min.y - floor) > 0.12f) continue;

                var start = Mathf.Max(min + 0.12f, (xAxis ? wall.min.z : wall.min.x) + 0.08f);
                var end = Mathf.Min(max - 0.12f, (xAxis ? wall.max.z : wall.max.x) - 0.08f);
                var length = end - start;
                if (length < 0.42f) continue;
                var along = (start + end) * 0.5f;

                if (service)
                {
                    if (length < 1.2f) continue;
                    WallBand(root, "Conducto metálico", face, inward, along, floor + 2.13f, length, 0.065f, 0.07f, xAxis, iron);
                    var brackets = Mathf.CeilToInt(length / 2.1f);
                    for (var i = 0; i < brackets; i++)
                        WallBand(root, "Abrazadera", face, inward, start + (i + 0.5f) * length / brackets,
                            floor + 2.13f, 0.09f, 0.11f, 0.085f, xAxis, rail);
                }
                else
                {
                    WallBand(root, "Zócalo", face, inward, along, floor + 0.063f, length, 0.12f, 0.037f, xAxis, rail);
                    if (length < 0.85f) continue;
                    WallBand(root, "Friso pintado", face, inward, along, floor + 0.49f, length, 0.76f, 0.012f, xAxis, panel);
                    WallBand(root, "Remate del friso", face, inward, along, floor + 0.90f, length, 0.045f, 0.028f, xAxis, rail);
                }
            }
        }

        private static void WallBand(Transform root, string name, float face, float inward, float along, float y,
            float length, float height, float depth, bool xAxis, Material material)
        {
            var normal = face + inward * (depth * 0.5f + 0.001f);
            Box(root, name, xAxis ? new Vector3(normal, y, along) : new Vector3(along, y, normal),
                xAxis ? new Vector3(depth, height, length) : new Vector3(length, height, depth), material);
        }

        private static Transform Box(Transform parent, string name, Vector3 center, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.position = center;
            box.transform.localScale = size;
            UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
            var renderer = box.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(box, StaticEditorFlags.BatchingStatic);
            return box.transform;
        }

        private static Material Material(string name, Color tint, string source = null, Texture texture = null)
        {
            var path = MaterialRoot + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var original = source == null ? null : AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/MansionMaterials/" + source + ".mat");
            if (material == null)
            {
                material = original == null ? new Material(Shader.Find("Universal Render Pipeline/Lit")) : new Material(original);
                AssetDatabase.CreateAsset(material, path);
            }
            if (original != null) material.CopyPropertiesFromMaterial(original);
            material.color = tint;
            material.SetFloat("_Smoothness", 0.12f);
            if (texture != null) material.SetTexture("_BaseMap", texture);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D TileTexture()
        {
            const int size = 128;
            const string path = MaterialRoot + "/Baldosas.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null) return texture;
            texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var pixels = new Color32[size * size];
            var random = new System.Random(203);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var border = x % 16;
                var grout = border == 0 || y % 16 == 0;
                var crack = x / 16 == 3 && y / 16 == 5 && border == (y % 16) / 2 + 3;
                var value = grout || crack ? 46 : (x / 16 + y / 16) % 2 == 0 ? 112 : 84;
                value += random.Next(-8, 9);
                pixels[y * size + x] = new Color32((byte)value, (byte)(value + 6), (byte)(value + 7), 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        private static Mesh FloorMesh()
        {
            const string path = MaterialRoot + "/Losa con acabado superior.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved != null) return saved;

            var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mesh = UnityEngine.Object.Instantiate(primitive.GetComponent<MeshFilter>().sharedMesh);
            UnityEngine.Object.DestroyImmediate(primitive);
            mesh.name = "Losa con acabado superior";
            var top = new List<int>();
            var sides = new List<int>();
            var normals = mesh.normals;
            var triangles = mesh.triangles;
            for (var i = 0; i < triangles.Length; i += 3)
            {
                var indices = normals[triangles[i]].y > 0.9f ? top : sides;
                indices.Add(triangles[i]);
                indices.Add(triangles[i + 1]);
                indices.Add(triangles[i + 2]);
            }
            mesh.subMeshCount = 2;
            mesh.SetTriangles(top, 0);
            mesh.SetTriangles(sides, 1);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
#endif
