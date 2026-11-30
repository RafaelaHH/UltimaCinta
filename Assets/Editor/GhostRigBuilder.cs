#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace UltimaCinta.Editor
{
    internal static class GhostRigBuilder
    {
        private const string OutputRoot = "Assets/Generated/Fantasmas/Animacion";
        private const string PlayerOutput = "Assets/Generated/Jugadores/Animacion";
        private static readonly string[] Types = { "Ghoul", "Vampiro", "Poltergeist", "Espectro" };

        [MenuItem("Tools/UltimaCinta/V2/Generar animaciones de fantasmas")]
        public static void BuildAll()
        {
            foreach (var type in Types)
            {
                var path = $"Assets/Prefabs/Generated/Fantasmas/{type}.prefab";
                var prefab = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Build(prefab, type);
                    if (PrefabUtility.SaveAsPrefabAsset(prefab, path) == null)
                        throw new IOException("No se pudo guardar " + path);
                }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }
            const string playerPath = "Assets/Prefabs/Player/Player.prefab";
            var player = PrefabUtility.LoadPrefabContents(playerPath);
            try
            {
                BuildRemotePlayers(player);
                if (PrefabUtility.SaveAsPrefabAsset(player, playerPath) == null)
                    throw new IOException("No se pudo guardar " + playerPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
            AssetDatabase.SaveAssets();
        }

        internal static void BuildRemotePlayers(GameObject player)
        {
            var remote = player.transform.Find("RemotePlayerBody");
            if (remote == null) return;
            remote.localPosition = Vector3.zero;
            remote.localScale = Vector3.one;
            foreach (Transform variant in remote)
            {
                variant.localPosition = Vector3.zero;
                variant.localScale = Vector3.one;
                Build(variant.gameObject, variant.name, true);
            }
        }

        internal static void Build(GameObject prefab, string type, bool player = false)
        {
            if (!player && Array.IndexOf(Types, type) < 0) return;
            if (!player && AssetDatabase.LoadAssetAtPath<GameObject>(TallerSetup.Models+type+".fbx"))
            {
                TallerSetup.BindGhost(prefab,type);
                return;
            }
            prefab.transform.localScale = Vector3.one;
            var rigName = player ? "PlayerRig" : "GhostRig";
            var existing = prefab.transform.Find(rigName);
            if (existing == null) existing = Child(prefab.transform, rigName);
            var meshObjects = prefab.GetComponentsInChildren<MeshFilter>(true);
            if (meshObjects.Length != 1) throw new InvalidOperationException($"Se esperaba una malla para {type}.");
            var source = meshObjects[0];
            var sourceRenderer = source.GetComponent<MeshRenderer>();
            var root = player ? PlayerOutput : OutputRoot;
            if (!AssetDatabase.IsValidFolder(root))
                AssetDatabase.CreateFolder(player ? "Assets/Generated/Jugadores" : "Assets/Generated/Fantasmas", "Animacion");
            var folder = root + "/" + type;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(root, type);

            var ghoul = type == "Ghoul";
            var spectral = type == "Espectro";
            var height = player ? 1.72f : spectral ? 1.94f : ghoul ? 1.76f : 1.83f;
            var model = UnityEngine.Object.Instantiate(source.sharedMesh);
            model.name = "Malla";
            var v = model.vertices;
            if (v.Length == 0) throw new InvalidOperationException("Malla sin vértices: " + type);
            var normal = model.normals;
            var tangent = model.tangents;
            var modelToRig = existing.worldToLocalMatrix * source.transform.localToWorldMatrix;
            var bounds = new Bounds(modelToRig.MultiplyPoint3x4(v[0]), Vector3.zero);
            foreach (var point in v) bounds.Encapsulate(modelToRig.MultiplyPoint3x4(point));
            var normalize = height / bounds.size.y;
            var width = bounds.extents.x * normalize;
            var depth = bounds.extents.z * normalize;
            var basePoint = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            var bones = BuildSkeleton(existing, height, width, depth, ghoul, spectral);
            var weights = new BoneWeight[v.Length];
            var normalsToRig = modelToRig.inverse.transpose;
            for (var i = 0; i < v.Length; i++)
            {
                v[i] = (modelToRig.MultiplyPoint3x4(v[i]) - basePoint) * normalize;
                weights[i] = Weight(v[i], height, width, ghoul, spectral);
                if (i < normal.Length) normal[i] = normalsToRig.MultiplyVector(normal[i]).normalized;
                if (i < tangent.Length)
                {
                    var direction = modelToRig.MultiplyVector(tangent[i]).normalized;
                    tangent[i] = new Vector4(direction.x, direction.y, direction.z, tangent[i].w);
                }
            }
            model.vertices = v;
            if (normal.Length == v.Length) model.normals = normal;
            if (tangent.Length == v.Length) model.tangents = tangent;
            model.bindposes = bones.Select(bone => bone.worldToLocalMatrix * existing.localToWorldMatrix).ToArray();
            model.boneWeights = weights;
            model.RecalculateBounds();
            var skinned = existing.GetComponent<SkinnedMeshRenderer>();
            if (skinned == null) skinned = existing.gameObject.AddComponent<SkinnedMeshRenderer>();
            skinned.sharedMesh = Save(model, folder + "/Malla.asset");
            skinned.bones = bones;
            skinned.rootBone = bones[0];
            skinned.sharedMaterials = sourceRenderer.sharedMaterials;
            var visibleBounds = skinned.sharedMesh.bounds;
            visibleBounds.Expand(0.65f);
            skinned.localBounds = visibleBounds;
            sourceRenderer.enabled = false;

            var animator = existing.GetComponent<Animator>();
            if (animator == null) animator = existing.gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.runtimeAnimatorController = GhostRigClips.Build(folder, existing, bones, skinned, type, player);
            var agent = prefab.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.baseOffset = 0f;
                agent.height = height;
                agent.radius = 0.28f;
            }
            foreach (var collider in prefab.GetComponents<CapsuleCollider>())
            {
                collider.height = height;
                collider.radius = 0.28f;
                collider.center = new Vector3(0f, height * 0.5f, 0f);
                collider.isTrigger = true;
            }
            Debug.Log($"V204 RIG {type}: {bones.Length} huesos, {v.Length} vértices, {animator.runtimeAnimatorController.animationClips.Length} clips.");
        }

        private static Transform[] BuildSkeleton(Transform rig, float height, float width, float depth, bool ghoul, bool spectral)
        {
            var hip = Bone(rig, rig, "Cadera", new Vector3(0, 0.47f * height, 0));
            var chest = Bone(rig, hip, "Pecho", new Vector3(0, 0.69f * height, 0));
            var head = Bone(rig, chest, "Cabeza", new Vector3(0, 0.84f * height, ghoul ? depth * 0.24f : 0));
            var result = new Transform[11];
            result[0] = hip;
            result[1] = chest;
            result[2] = head;
            for (var side = 0; side < 2; side++)
            {
                var sign = side == 0 ? -1 : 1;
                var suffix = side == 0 ? "_I" : "_D";
                var start = 3 + 4 * side;
                result[start] = Bone(rig, chest, "Hombro" + suffix, new Vector3(sign * width * 0.43f, height * 0.72f, 0));
                result[start + 1] = Bone(rig, result[start], "Codo" + suffix, new Vector3(sign * width * 0.64f, height * 0.57f, ghoul ? depth * 0.15f : 0f));
                result[start + 2] = Bone(rig, hip, "Muslo" + suffix, new Vector3(sign * width * 0.29f, height * 0.43f, 0));
                result[start + 3] = Bone(rig, result[start + 2], "Pierna" + suffix, new Vector3(sign * width * 0.32f, height * 0.22f, spectral ? 0 : depth * 0.06f));
            }
            return result;
        }

        private static Transform Bone(Transform rig, Transform parent, string name, Vector3 position)
        {
            var bone = parent.Find(name);
            if (bone == null) bone = Child(parent, name);
            bone.position = rig.TransformPoint(position);
            bone.localRotation = Quaternion.identity;
            return bone;
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.gameObject.layer = parent.gameObject.layer;
            child.SetParent(parent, false);
            return child;
        }

        private static BoneWeight Weight(Vector3 point, float height, float width, bool ghoul, bool spectral)
        {
            var y = point.y / height;
            var x = Mathf.Abs(point.x) / Mathf.Max(0.01f, width);
            var arm = point.x < 0f ? 3 : 7;
            if (y > 0.79f)
                return Mix(1, 2, Mathf.InverseLerp(0.79f, 0.89f, y));
            if (y > 0.47f && x > 0.43f && !spectral)
            {
                if (y < 0.61f) return Mix(arm + 1, arm, Mathf.InverseLerp(0.53f, 0.62f, y));
                return Mix(1, arm, Mathf.InverseLerp(0.43f, ghoul ? 0.67f : 0.75f, x));
            }
            if (y >= 0.42f)
                return Mix(0, 1, Mathf.InverseLerp(0.44f, 0.67f, y));
            if (y > 0.30f)
                return Mix(0, arm + 2, 1f - Mathf.InverseLerp(0.30f, 0.43f, y));
            return Mix(arm + 2, arm + 3, 1f - Mathf.InverseLerp(0.15f, 0.30f, y));
        }

        private static BoneWeight Mix(int first, int second, float blend) => new BoneWeight
        {
            boneIndex0 = blend <= 0.5f ? first : second,
            boneIndex1 = blend <= 0.5f ? second : first,
            weight0 = Mathf.Max(blend, 1f - blend),
            weight1 = Mathf.Min(blend, 1f - blend)
        };

        internal static T Save<T>(T data, string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                AssetDatabase.CreateAsset(data, path);
                return data;
            }
            EditorUtility.CopySerialized(data, asset);
            EditorUtility.SetDirty(asset);
            UnityEngine.Object.DestroyImmediate(data);
            return asset;
        }
    }
}
#endif

