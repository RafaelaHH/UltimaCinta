#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UltimaCinta.CameraSystem;
using UltimaCinta.Ghost;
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
    internal static class FieldRepairsCheck
    {
        private const string Key = "UC.FieldRepair";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static float stageTime;
        private static int stage;
        private static Camera view;
        private static SanityController sanity;
        private static CameraResourceController resource;
        private static GhostWorldController world;

        static FieldRepairsCheck()
        {
            if (SessionState.GetBool(Key,false)) EditorApplication.update += Tick;
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Mansion_Generated.unity");
            SessionState.SetBool(Key,true);
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            try
            {
                if (stage == 0)
                {
                    sanity = Object.FindAnyObjectByType<SanityController>();
                    world = Object.FindAnyObjectByType<GhostWorldController>();
                    if (!sanity || !world || !world.CurrentType) return;
                    resource = sanity.GetComponent<CameraResourceController>();
                    view = sanity.GetComponentsInChildren<Camera>().FirstOrDefault(c => c.enabled && !c.targetTexture);
                    if (!view) return;
                    VerifyProps();
                    var desk = Object.FindObjectsByType<UltimaCinta.Interaction.PickupInteractable>()
                        .Where(p => p.transform.parent && p.transform.parent.parent && p.transform.parent.parent.name=="G-EST").ToArray();
                    var key = desk.Single(p => p.Item && p.Item.DisplayName=="KEY_UPPER");
                    Check(key.Interact(sanity.gameObject) && key.RemainingStock==0, "La llave sigue en la cajonera");
                    var remaining=desk.Where(p=>p.RemainingStock>0).Select(p=>p.Item.MapLabel).ToArray();
                    Check(remaining.Contains("batería") && remaining.Contains("pastillas de cordura") &&
                        !remaining.Contains(key.Item.MapLabel), "Marcadores incorrectos tras recoger la llave");
                    Debug.Log("[QA Minimap] Llave recogida; permanecen batería y pastillas de cordura.");
                    var start = world.FindTapeSite(GhostEvidence.Apparition);
                    sanity.transform.position = start.transform.position + start.transform.forward;
                    var delta = typeof(SanityController).GetMethod("FieldSanityDrain", Private);
                    float Drain(bool lit) => (float)delta.Invoke(sanity,new object[]{lit});
                    Check(Drain(true) == 0f, "La luz alteró la cordura con batería normal");
                    float darkness = Drain(false);
                    resource.DebugSetBatteryNormalized(0);
                    Check(!resource.IsPowered && resource.BatteryDepleted && view.enabled, "Pila agotada sin cámara principal activa");
                    Check(Drain(true) > 0 && Drain(false) > darkness, "No subió el desgaste de cordura");
                    Debug.Log($"[QA Campo] batería 0: desgaste {Drain(true):F2}/s con luz, {Drain(false):F2}/s a oscuras.");
                    stageTime = Time.unscaledTime;
                    stage = 1;
                }
                else if (stage == 1 && Time.unscaledTime - stageTime >= .5f)
                {
                    var before = sanity.Value;
                    var item = AssetDatabase.LoadAssetAtPath<UltimaCinta.Data.InventoryItem>("Assets/Generated/KeyItems/pastillas.asset");
                    var inventory = sanity.GetComponent<PlayerInventory>();
                    sanity.GetComponent<UltimaCinta.Interaction.PlayerInteractionController>().enabled = false;
                    inventory.Equip(item,0);
                    inventory.Select(0);
                    Check(inventory.UseSelected() && sanity.Value > before && inventory.GetItem(0) == null, "La pastilla no recuperó cordura");
                    sanity.Die();
                    stageTime = Time.unscaledTime;
                    stage = 2;
                }
                else if (stage == 2 && Time.unscaledTime - stageTime >= 1.6f)
                {
                    var stack = view.GetUniversalAdditionalCameraData().cameraStack;
                    var hands = stack.Single(c => c.name == "Cámara de manos");
                    var planes = GeometryUtility.CalculateFrustumPlanes(hands);
                    foreach (Transform arm in hands.transform)
                    {
                        var renderers = arm.GetComponentsInChildren<Renderer>();
                        Check(renderers.Any(r => r.enabled && GeometryUtility.TestPlanesAABB(planes,r.bounds)), "Mano recortada fuera de la cámara");
                        var group = renderers[0].bounds;
                        foreach (var renderer in renderers) group.Encapsulate(renderer.bounds);
                        Check(group.size.magnitude >= .16f, "Mano demasiado pequeña para verse.");
                    }
                    Check(hands.transform.childCount == 2 && PlayerDeathSequence.IsPlaying, "Faltan manos de ataque");
                    Capture(view, "Logs/campo-manos.png");
                    Debug.Log("[QA Campo] Dos manos dentro del visor en capa de superposición, con la pila agotada.");
                    stage = 3;
                }
                else if (stage == 3 && !PlayerDeathSequence.IsPlaying)
                {
                    Check(sanity.GetComponent<GhostSpectatorController>() && view.GetUniversalAdditionalCameraData().cameraStack.All(c=>!c || c.name!="Cámara de manos"), "Fallo al pasar a espíritu");
                    Debug.Log("[QA Campo] PASS evidencias visibles, desgaste, pastilla, manos y transición a espíritu.");
                    Finish(0);
                }
            }
            catch(Exception error) { Debug.LogException(error); Finish(1); }
        }

        private static void VerifyProps()
        {
            foreach (var evidence in new[]{GhostEvidence.Apparition,GhostEvidence.FreezingTemperature})
            {
                var terminal = world.FindTapeSite(evidence);
                var direction = terminal.transform.forward;
                var origin = terminal.transform.position + direction * .85f;
                Physics.SyncTransforms();
                var first = Physics.RaycastAll(origin, -direction, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
                    .OrderBy(hit=>hit.distance).FirstOrDefault();
                Check(first.collider && first.collider.GetComponent<EvidenceTerminal>() == terminal, "Interacción tapada en " + evidence);
                var camera = new GameObject("Vista de comprobación").AddComponent<Camera>();
                camera.enabled = false;
                camera.transform.SetPositionAndRotation(origin + direction * 1.05f,
                    Quaternion.LookRotation(-direction));
                var light = camera.gameObject.AddComponent<Light>();
                light.type = LightType.Spot;
                light.intensity = 3f;
                light.range = 6f;
                light.spotAngle = 68f;
                Capture(camera, "Logs/campo-" + evidence + ".png");
                Object.Destroy(camera.gameObject);
                Debug.Log("[QA Campo] Estación al frente de la pared, con interacción accesible: " + evidence);
            }
        }

        private static void Capture(Camera camera, string path)
        {
            var target = new RenderTexture(760, 430, 24);
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                image.Apply();
                System.IO.File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                target.Release();
                Object.Destroy(target);
                Object.Destroy(image);
            }
        }

        private static void Check(bool pass,string reason)
        {
            if (!pass) throw new InvalidOperationException(reason);
        }

        private static void Finish(int code)
        {
            SessionState.EraseBool(Key);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(code);
        }
    }
}
#endif
