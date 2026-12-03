using System.Collections.Generic;
using UnityEngine;

namespace UltimaCinta.Ghost
{
    // The masonry stays on its original collider. Only the cracked plaster skin moves.
    internal sealed class MansionFractures : MonoBehaviour
    {
        private sealed class Panel
        {
            public Transform surface;
            public GameObject wallFace;
            public Vector3 rest, normal;
            public GameObject[] fissures;
            public int stage;
        }

        private readonly List<Panel> panels = new();
        private GhostWorldController world;
        private Material shadow;
        private bool shaking;
        private readonly Mesh[] stages = new Mesh[3];
        private void Start() { if (world) Prepare(); }
        private float previousAnger = -1f;

        internal void Initialize(GhostWorldController owner) => world = owner;

        private void Update()
        {
            if (!world || !world.Awakened || !world.Config) return;
            float anger = world.ReadyToLeave || world.RitualWavesComplete ? 1f : world.Anger;
            bool tremor = world.RitualFury && !UltimaCinta.UI.GameSettingsStore.ReducedScares;
            if (Mathf.Approximately(anger, previousAnger) && !tremor && !shaking) return;
            previousAnger = anger;
            bool shakingLastFrame = shaking;
            shaking = tremor;
            for (int i = 0; i < panels.Count; i++)
            {
                var p = panels[i];
                int count = Mathf.Clamp(1 + Mathf.FloorToInt(anger * 3f + (i % 5) * .1f), 1, 3);
                while (p.stage < count) p.fissures[p.stage++].SetActive(true);
                float oscillation = tremor ? Mathf.Sin(Time.time * world.Config.wallTremorFrequency + i) : 0f;
                if (tremor != shakingLastFrame) p.wallFace.SetActive(tremor);
                p.surface.position = p.rest + p.normal * (Mathf.Abs(oscillation) * world.Config.wallTremorMeters);
            }
        }

        private void Prepare()
        {
            for (int i = 0; i < stages.Length; i++) stages[i] = BuildFracture(i);
            shadow = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.055f,.041f,.035f) };
            var longest = new Dictionary<Transform, Renderer>();
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var wall in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (wall.name != "Wall" || !wall.enabled || !wall.sharedMaterial) continue;
                var size = wall.bounds.size;
                if (size.y < 1.9f || Mathf.Max(size.x, size.z) < 2f) continue;
                var room = wall.transform.parent;
                if (!longest.TryGetValue(room, out var other) || size.sqrMagnitude > other.bounds.size.sqrMagnitude)
                    longest[room] = wall;
            }
            foreach (var wall in longest.Values)
            {
                var b = wall.bounds;
                Vector3 axis = b.size.x < b.size.z ? Vector3.right : Vector3.forward;
                AddSurface(wall, axis);
                AddSurface(wall, -axis);
            }
        }

        private void AddSurface(Renderer wall, Vector3 normal)
        {
            var b = wall.bounds;
            var panel = new GameObject("Revoque fracturado").transform;
            panel.SetParent(transform, false);
            panel.position = b.center + Vector3.Scale(normal, b.extents) + normal * .012f;
            panel.rotation = Quaternion.LookRotation(normal);
            var p = new Panel { surface = panel, rest = panel.position, normal = normal, fissures = new GameObject[3] };
            // A full-size face follows the tremor while the structural wall keeps its collision.
            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var collider = face.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            face.name = "Paramento de yeso";
            face.transform.SetParent(panel, false);
            face.transform.localPosition = Vector3.back * .004f;
            face.transform.localRotation = Quaternion.Euler(0, 180, 0);
            face.transform.localScale = new Vector3(Mathf.Max(b.size.x, b.size.z), b.size.y, 1);
            face.GetComponent<MeshRenderer>().sharedMaterial = wall.sharedMaterial;
            face.SetActive(false);
            p.wallFace = face;
            panels.Add(p);
            for (int stage = 0; stage < 3; stage++)
            {
                var group = new GameObject("Fisura " + (stage + 1));
                group.transform.SetParent(panel, false);
                group.AddComponent<MeshFilter>().sharedMesh = stages[stage];
                group.AddComponent<MeshRenderer>().sharedMaterials = new[] { shadow, wall.sharedMaterial };
                p.fissures[stage] = group;
                group.SetActive(false);
            }
        }

        private static Mesh BuildFracture(int stage)
        {
            var vertices = new List<Vector3>();
            var dark = new List<int>();
            var plaster = new List<int>();
            var tip = new Vector3((stage - 1) * .49f, .73f - stage * .29f, 0f);
            for (int j = 0; j < 4; j++)
            {
                var end = tip + new Vector3(j % 2 == 0 ? .14f : -.08f, -.19f, 0f);
                Band(tip, end, .027f);
                if (j == 2) Band(tip, tip + new Vector3(-.24f, -.12f, 0), .014f);
                tip = end;
            }
            // A triangular lip of loose plaster exposes a recessed dark patch.
            var left = tip + new Vector3(-.04f, -.12f, .006f);
            var right = tip + new Vector3(.42f, .14f, .006f);
            var top = tip + new Vector3(.27f, .43f, .006f);
            Triangle(left, right, top, dark);
            Triangle(left + Vector3.down * .05f, right + Vector3.forward * .09f, top, plaster);
            var mesh = new Mesh { name = "Grieta y yeso desprendido", subMeshCount = 2 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(dark, 0);
            mesh.SetTriangles(plaster, 1);
            var uv = new List<Vector2>(vertices.Count);
            foreach (var v in vertices) uv.Add(new Vector2(v.x, v.y));
            mesh.SetUVs(0, uv);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;

            void Band(Vector3 a, Vector3 b, float width)
            {
                var side = Vector3.Cross(b - a, Vector3.forward).normalized * (width * .5f);
                Triangle(a - side, b - side, b + side, dark);
                Triangle(a - side, b + side, a + side, dark);
            }

            void Triangle(Vector3 a, Vector3 b, Vector3 c, List<int> indices)
            {
                int start = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                bool front = Vector3.Cross(b - a, c - a).z > 0;
                indices.Add(start);
                indices.Add(start + (front ? 1 : 2));
                indices.Add(start + (front ? 2 : 1));
            }
        }

        private void OnDestroy()
        {
            if (shadow) Destroy(shadow);
            foreach (var mesh in stages) if (mesh) Destroy(mesh);
        }
    }
}
