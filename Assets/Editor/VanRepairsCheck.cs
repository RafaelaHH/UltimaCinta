#if UNITY_EDITOR
using System;
using System.Linq;
using UltimaCinta.Data;
using UltimaCinta.Interaction;
using UltimaCinta.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace UltimaCinta.Editor
{
    [InitializeOnLoad]
    internal static class VanRepairsCheck
    {
        private const string Key = "UC.VanRepairs";

        static VanRepairsCheck()
        {
            if (SessionState.GetBool(Key,false)) EditorApplication.update += CheckPlay;
        }

        internal static void PrepareScene()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Mansion_Generated.unity");
            foreach (var pickup in Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include))
            {
                if (!pickup.Item || pickup.Item.Kind != InventoryItemKind.SanityPills) continue;
                if (!pickup.Item.VisualPrefab) throw new InvalidOperationException("No se importó el modelo de las pastillas.");
                var model = pickup.transform.Find("Modelo_" + pickup.Item.DisplayName);
                if (model && model.Find("Frasco")) Object.DestroyImmediate(model.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se guardó la mansión.");
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Mansion_Generated.unity");
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }

        private static void CheckPlay()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            try
            {
                var inventory = Object.FindAnyObjectByType<PlayerInventory>();
                var van = Object.FindAnyObjectByType<VanSupplyInteractable>();
                var cabin = GameObject.Find("Interior físico de camioneta");
                if (!inventory || !van || !cabin) return;
                Physics.SyncTransforms();
                var shelves = cabin.GetComponentsInChildren<BoxCollider>().Where(c => c.name == "Bandeja · equipo").ToArray();
                var supplies = van.GetComponentsInChildren<PickupInteractable>();
                Require(shelves.Length == 6 && supplies.Length > 10,"Faltan estantes o suministros.");
                foreach (var pickup in supplies)
                {
                    var bounds = ItemVisualFactory.GetVisualBounds(pickup.gameObject);
                    Require(shelves.Any(b => bounds.center.x >= b.bounds.min.x && bounds.center.x <= b.bounds.max.x &&
                        bounds.center.z >= b.bounds.min.z && bounds.center.z <= b.bounds.max.z &&
                        Mathf.Abs(bounds.min.y - b.bounds.max.y - .01f) < .015f),pickup.name + " fuera del estante.");
                    if (pickup.Item.DisplayName.StartsWith("Vela ",StringComparison.Ordinal) || pickup.Item.DisplayName == "Incienso")
                        Require(bounds.size.y >= Mathf.Max(bounds.size.x,bounds.size.z) * .92f,pickup.name + " tumbada.");
                }
                CaptureShelf(cabin.transform, shelves, 1);
                CaptureShelf(cabin.transform, shelves, -1);
                foreach (var pickup in Object.FindObjectsByType<PickupInteractable>().Where(p => p.Item &&
                    p.Item.Kind == InventoryItemKind.SanityPills))
                {
                    var model = pickup.transform.Find("Modelo_" + pickup.Item.DisplayName);
                    Require(model && !model.Find("Frasco") && model.GetComponentInChildren<MeshRenderer>(), "Pastillas con el modelo provisional.");
                }
                foreach (var pickup in Object.FindObjectsByType<PickupInteractable>().Where(p => p.Item && p.Item.IsProgressionKey))
                {
                    var key = pickup.Item;
                    Require(pickup.Interact(inventory.gameObject) && inventory.ContainsItem(key.DisplayName) &&
                        !key.Label.StartsWith("KEY_",StringComparison.Ordinal), "No se registró la llave.");
                    int slot = Enumerable.Range(0,inventory.Capacity).First(i => inventory.GetItem(i) == key);
                    inventory.Select(slot);
                    Require(!inventory.GetComponentsInChildren<Transform>(true).Any(t => t.name == "ObjetoEnMano_" + key.DisplayName),
                        "La llave aparece delante de la cámara.");
                    Require(pickup.RemainingStock == 0 && pickup.GetComponentsInChildren<Renderer>(true).All(r => !r.enabled),
                        "El modelo de la llave quedó visible tras recogerlo.");
                }
                Debug.Log("[QA Camioneta] PASS suministros apoyados, velas verticales, botiquín y llaves sin modelo en mano.");
                Finish(0);
            }
            catch (Exception ex) { Debug.LogException(ex); Finish(1); }
        }

        private static void CaptureShelf(Transform cabin, BoxCollider[] shelves, int side)
        {
            var shelf = shelves.First(s => Mathf.Sign(s.transform.localPosition.z) == side).transform;
            var look = shelf.localPosition + new Vector3(0,.6f,0);
            var eye = new Vector3(2.7f,look.y+.1f,-side*.49f);
            var camera = new GameObject("Vista de los estantes").AddComponent<Camera>();
            camera.enabled = false;
            camera.fieldOfView = 64;
            camera.transform.SetPositionAndRotation(cabin.TransformPoint(eye),
                Quaternion.LookRotation(cabin.TransformVector(look-eye)));
            using (var scope = new ShelfImage(camera))
                scope.Save($"Logs/cabina-estante-{side}.png");
            Object.Destroy(camera.gameObject);
        }

        private sealed class ShelfImage : IDisposable
        {
            private readonly RenderTexture previous = RenderTexture.active;
            private readonly RenderTexture target = new RenderTexture(840,480,24);
            private readonly Texture2D image = new Texture2D(840,480,TextureFormat.RGB24,false);

            public ShelfImage(Camera camera)
            {
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination=target });
            }

            public void Save(string path)
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                image.Apply();
                System.IO.File.WriteAllBytes(path,image.EncodeToPNG());
            }

            public void Dispose()
            {
                RenderTexture.active = previous;
                target.Release();
                Object.Destroy(target);
                Object.Destroy(image);
            }
        }

        private static void Require(bool value,string reason)
        {
            if (!value) throw new InvalidOperationException(reason);
        }

        private static void Finish(int code)
        {
            SessionState.EraseBool(Key);
            EditorApplication.update -= CheckPlay;
            EditorApplication.Exit(code);
        }
    }
}
#endif
