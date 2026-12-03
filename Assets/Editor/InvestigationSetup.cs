#if UNITY_EDITOR
using System;
using System.Linq;
using UltimaCinta.Data;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UltimaCinta.Editor
{
    public static class InvestigationSetup
    {
        public static void Prepare()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Mansion_Generated.unity");
            var terminals = Object.FindObjectsByType<EvidenceTerminal>(FindObjectsInactive.Include);
            foreach (var terminal in terminals) terminal.gameObject.SetActive(false);
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
            InventoryItem Item(string id) => AssetDatabase.LoadAssetAtPath<InventoryItem>("Assets/Generated/KeyItems/" + id + ".asset");
            void Station(string room, GhostEvidence evidence, string tool, string prop)
            {
                var terminal = terminals.Single(t => t.name == "EvidenceTerminal_POI_Evidencia_" + room);
                terminal.gameObject.SetActive(true);
                terminal.Configure(evidence, tool == null ? null : Item(tool));
                if (tool != null && !Item(tool)) throw new InvalidOperationException(tool);
                var roomRoot = all.First(t => t.name == room && t.Find("Floor"));
                var anchor = roomRoot.GetComponentsInChildren<Transform>(true).FirstOrDefault(t =>
                    t.name.IndexOf(prop, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!anchor) throw new InvalidOperationException(room + " necesita " + prop);
                var floor = roomRoot.Find("Floor").GetComponent<Collider>().bounds;
                if (evidence == GhostEvidence.Apparition || evidence == GhostEvidence.FreezingTemperature)
                {
                    PlaceVisibleWallProp(terminal, anchor, floor, evidence == GhostEvidence.Apparition);
                    return;
                }
                var bounds = VisibleBounds(anchor);
                var toward = roomRoot.Find("Floor").GetComponent<Collider>().bounds.center - bounds.center;
                toward.y = 0;
                var point = bounds.ClosestPoint(bounds.center + toward.normalized * bounds.size.magnitude);
                point.y = Mathf.Min(bounds.max.y, roomRoot.Find("Floor").GetComponent<Collider>().bounds.max.y + 1.25f);
                terminal.transform.position = point;
                EditorUtility.SetDirty(terminal);
                Debug.Log("[Investigación] " + evidence + " en " + anchor.name + " " + point);
            }
            Station("U-D5", GhostEvidence.EmfLevelFive, "medidoremf", "cunadebebe");
            Station("G-REC", GhostEvidence.Apparition, null, "Espejo");
            Station("G-COM", GhostEvidence.FreezingTemperature, "termometro", "fotografia");
            Station("G-EST", GhostEvidence.Writing, "librodeescritura", "escribir");
            Station("G-BIB", GhostEvidence.Orbs, null, "estant");
            var van = Object.FindAnyObjectByType<VanSupplyInteractable>();
            var cabinets = all.Where(t => t.name == "Cajonera de madera").ToArray();
            if (cabinets.Length != 2) throw new InvalidOperationException("Se necesitan dos cajoneras.");
            foreach (var id in new[]{"pastillas", "bateria"})
            {
                var item = Item(id);
                var stock = van.GetComponentsInChildren<PickupInteractable>(true).Single(p => p.Item == item);
                int total = id == "bateria" ? van.Config.Atmosphere.VanBatteryStock : van.Config.Atmosphere.VanPillsStock;
                int perRoom = (total / 2) / cabinets.Length;
                stock.ConfigureStock(item, total - perRoom * cabinets.Length, NightAct.Arrival);
                EditorUtility.SetDirty(stock);
                if (perRoom == 0) continue;
                foreach (var cabinet in cabinets)
                {
                    var p = UltimaCintaVanStockSetup.Add(cabinet, item, perRoom);
                    p.transform.localPosition = new Vector3(id == "bateria" ? -.24f : -.07f, .88f, id == "bateria" ? -.10f : .17f);
                    p.transform.localScale = Vector3.one * .45f;
                    p.GetComponent<BoxCollider>().size = new Vector3(.45f,.36f,.42f);
                }
            }
            if (terminals.Count(t => t.gameObject.activeInHierarchy) != 5) throw new InvalidOperationException("Faltan estaciones activas.");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Error guardando mansión.");
        }

        private static Bounds VisibleBounds(Transform anchor)
        {
            var renderers = anchor.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) throw new InvalidOperationException(anchor.name + " no tiene malla visible.");
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static void PlaceVisibleWallProp(EvidenceTerminal terminal, Transform anchor, Bounds floor, bool mirror)
        {
            var inward = mirror ? Vector3.left : Vector3.right;
            anchor.rotation = Quaternion.LookRotation(inward);
            var bounds = VisibleBounds(anchor);
            float height = mirror ? 1.20f : .48f;
            if (bounds.size.y > Mathf.Epsilon && bounds.size.y < height)
            {
                anchor.localScale *= height / bounds.size.y;
                bounds = VisibleBounds(anchor);
            }
            float wall = mirror ? floor.max.x : floor.min.x;
            float x = wall + inward.x * (bounds.extents.x + (mirror ? .32f : .22f));
            float y = mirror ? floor.max.y + bounds.extents.y + .02f : floor.max.y + 1.45f;
            var target = new Vector3(x, y, bounds.center.z);
            anchor.position += target - bounds.center;
            bounds = VisibleBounds(anchor);
            var hitCenter = bounds.center + inward * (bounds.extents.x + .05f);
            if (mirror) hitCenter.y = Mathf.Lerp(bounds.min.y, bounds.max.y, .62f);
            terminal.transform.SetPositionAndRotation(hitCenter, Quaternion.LookRotation(inward));
            if (terminal.TryGetComponent<SphereCollider>(out var old)) Object.DestroyImmediate(old);
            if (!terminal.TryGetComponent<BoxCollider>(out var hitbox))
                hitbox = terminal.gameObject.AddComponent<BoxCollider>();
            hitbox.isTrigger = true;
            hitbox.size = new Vector3(Mathf.Max(.38f, bounds.size.z), Mathf.Max(.38f, bounds.size.y * .76f), .27f);
            EditorUtility.SetDirty(anchor);
            EditorUtility.SetDirty(terminal);
            Debug.Log($"[Investigación] {anchor.name} recolocado en {bounds.center}, tamaño {bounds.size}.");
        }
    }
}
#endif
