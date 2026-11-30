#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UltimaCinta.Ghost;
using UltimaCinta.Player;
using UltimaCinta.Interaction;
using UnityEngine;
using Fusion;

namespace UltimaCinta.UI
{
    internal sealed class MansionGraphicsProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Environment.GetCommandLineArgs().Contains("-ucGraphicsProbe")) return;
            var go = new GameObject("QA gráfica");
            DontDestroyOnLoad(go);
            go.AddComponent<MansionGraphicsProbe>();
            Application.runInBackground = true;
        }
        private NetworkPlayerAvatar local, victim;
        private GhostWorldController world;
        private CharacterController capsule;
        private HideoutInteractable hide;
        private PlayerInventory inventory;
        private NetworkPlayerAvatar[] team;
        private int role, stage;
        private float next, started, nextTrace;
        private PlayerInputReader input;
        private Vector3 start;
        private bool screenshot, recovered;
        private Camera view;
        private RenderTexture target;
        private double previousRender;
        private void LateUpdate()
        {
            if (!view || stage == 9) return;
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(view,
                new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination = target });
            var now = Time.realtimeSinceStartupAsDouble;
            if (previousRender > 0) frames.Add((float)(now - previousRender));
            previousRender = now;
        }
        private void Capture()
        {
            var old = RenderTexture.active;
            RenderTexture.active = target;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            pixels.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.ChangeExtension(Application.consoleLogPath,"png"), pixels.EncodeToPNG());
            Destroy(pixels);
            RenderTexture.active = old;
        }
        private readonly List<float> frames = new();
        private void Update()
        {
            if (stage == 9) return;
            if (stage > 0)
            {

                if (Time.unscaledTime > nextTrace)
                {
                    nextTrace = Time.unscaledTime + 10;
                    Debug.Log($"[QA-GFX] fase={stage}, pos={local.transform.position}, cc={capsule.enabled}, FPS={frames.Count/frames.Sum():F1}");
                }
            }
            if (stage == 1)
            {
                var walking = local.transform.InverseTransformDirection(Vector3.right);
                input.ProbeMove = new Vector2(walking.x, walking.z);
                if (local.transform.position.x < start.x + 7) return;
                Debug.Log($"[QA-GFX] recorrido={local.transform.position.x-start.x:F1}m rol={role}");
                input.ProbeMove = Vector2.zero;
                stage++;
            }
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .25f;
            if (stage == 0)
            {
                local = NetworkPlayerAvatar.ActivePlayers.Find(p => p && p.IsLocalPlayer);
                if (!local) return;
                team = NetworkPlayerAvatar.ActivePlayers.Where(p=>p && p.IsNetworkStarted && !p.Object.NetworkTypeId.IsSceneObject)
                    .OrderBy(p=>p.Object.StateAuthority.PlayerId).ToArray();
                if (team.Length != 4) return;
                world = FindAnyObjectByType<GhostWorldController>();
                if (!world || !world.CurrentType) return;
                role=Array.IndexOf(team,local);victim=team[3];
                inventory=local.GetComponent<PlayerInventory>();
                if (role < 3 && !inventory.ContainsItem("linterna"))
                {
                    var lightStock = FindObjectsByType<PickupInteractable>().FirstOrDefault(p => p.Item &&
                        p.Item.DisplayName.IndexOf("linterna", StringComparison.OrdinalIgnoreCase) >= 0 && p.Available);
                    if (lightStock) lightStock.Interact(local.gameObject);
                    return;
                }
                if (role == 3 && !inventory.ContainsItem(world.CurrentType.RitualItems[0].DisplayName))
                {
                    var supply=FindObjectsByType<PickupInteractable>().FirstOrDefault(p=>p.Item==world.CurrentType.RitualItems[0] && p.Available);
                    if (supply) supply.Interact(local.gameObject);
                    return;
                }
                capsule=local.GetComponent<CharacterController>();
                input=local.GetComponent<PlayerInputReader>();
                start=new Vector3(26,.1f,-2+role*1.25f);
                view = local.GetComponentsInChildren<Camera>().FirstOrDefault(c => c.enabled && !c.targetTexture);
                if (!view) return;
                target = new RenderTexture(Screen.width, Screen.height, 24);
                target.Create();
                Warp(start);
                started=Time.realtimeSinceStartup;
                stage=1;
                Debug.Log($"[QA-GFX] inicio rol={role} GPU={SystemInfo.graphicsDeviceName} API={SystemInfo.graphicsDeviceType} resolución={Screen.width}x{Screen.height}");
                return;
            }
            if(stage==2)
            {
                if(world.HasStateAuthority && !world.Agent) world.ActivateForRitual();
                if(!world.Agent || !world.Agent.IsInitialized) return;
                if(world.HasStateAuthority && world.Agent.State!=GhostState.Hunting) world.Agent.TriggerRitualHunt(2,1);
                if(world.Agent.State!=GhostState.Hunting) return;
                if(role!=3)
                {
                    var options=FindObjectsByType<HideoutInteractable>().OrderBy(h=>h.transform.position.x).ThenBy(h=>h.transform.position.z).ToArray();
                    foreach(var candidate in options.Skip(role).Concat(options.Take(role)))
                    {
                        var entry = candidate.transform.position + Vector3.right*1.15f;
                        if (!UnityEngine.AI.NavMesh.SamplePosition(entry,out var hit,3f,UnityEngine.AI.NavMesh.AllAreas)) continue;
                        entry = hit.position;
                        Warp(entry+Vector3.up*.1f);
                        if (!candidate.Interact(local.gameObject)) continue;
                        hide=candidate;break;
                    }
                    if(!hide) return;
                    Debug.Log($"[QA-GFX] oculto en cacería rol={role} escondite={hide.name}");
                }
                stage++;
            }
            if(stage==3)
            {
                if(role==3 && !local.IsDead)
                {
                    if(team.Count(p=>p.IsHidden)<3) return;
                    local.RequestDeath();
                    return;
                }
                if(!victim.IsDead) return;
                if(role!=3)
                {
                    // Release through the same collision-checked exit used by the E key.
                    typeof(HideoutInteractable).GetMethod("Exit",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(hide,null);
                    if(hide.IsOccupant(local.gameObject)) return;
                    Warp(victim.transform.position + new Vector3((role-1)*.7f,.15f,-2f));
                }
                stage++;
            }
            if(stage==4 && role!=3)
            {
                var body=victim.transform.Find("RemotePlayerBody");

                if(!body || !body.gameObject.activeInHierarchy || !view) return;
                var renderer=body.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r=>r.enabled);
                if(!renderer) return;
                local.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(renderer.bounds.center-local.transform.position,Vector3.up));
                view.transform.LookAt(renderer.bounds.center);
                if(!GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(view),renderer.bounds)) return;
                if(!screenshot)
                {
                    var flashlight = local.GetComponent<UltimaCinta.CameraSystem.FlashlightController>();
                    if (flashlight && !flashlight.IsOn) flashlight.Toggle();
                    UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(view,
                        new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination = target });
                    screenshot=true;
                    Capture();
                    Debug.Log($"[QA-GFX] cadáver en cámara rol={role}, distancia={Vector3.Distance(view.transform.position,renderer.bounds.center):F1}");
                }
                if(role==0 && !inventory.ContainsItem(world.CurrentType.RitualItems[0].DisplayName))
                {
                    var dropped=FindAnyObjectByType<NetworkDroppedItem>();
                    if(dropped) dropped.Interact(local.gameObject);
                    return;
                }
                if(role==0 && !recovered) { recovered=true; Debug.Log("[QA-GFX] equipo del cadáver recuperado"); }
            }
            if(stage==4 && role==3 && !local.GetComponent<GhostSpectatorController>()) return;
            if(stage==4 && frames.Count>2 && Time.realtimeSinceStartup-started>=20)
            {
                float fps=frames.Count/Mathf.Max(.01f,frames.Sum());
                frames.Sort();
                Debug.Log($"[QA-GFX] PASS rol={role} muestras={frames.Count} FPS={fps:F1} frameP95ms={1000*frames[(int)(frames.Count*.95f)]:F1}");
                stage=9;
            }
        }
        private void Warp(Vector3 position)
        {
            capsule.enabled=false;
            local.transform.SetPositionAndRotation(position,Quaternion.identity);
            local.GetComponent<NetworkTransform>().Teleport(position,Quaternion.identity);
            Physics.SyncTransforms();
            capsule.enabled=true;
        }
    }
}
#endif
