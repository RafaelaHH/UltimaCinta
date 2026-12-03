#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Linq;
using Fusion;
using UltimaCinta.CameraSystem;
using UltimaCinta.Data;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.UI
{
    internal sealed class TapeCoopProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Environment.GetCommandLineArgs().Contains("-ucTapeProbe")) return;
            var probe = new GameObject("QA de la cinta cooperativa");
            DontDestroyOnLoad(probe);
            probe.AddComponent<TapeCoopProbe>();
        }

        private float next, fpsSeconds;
        private int reportedStage, fpsFrames, role = -1;
        private bool reviewing;
        private bool captureLogged;
        private EncounterPhase? lastEncounter;
        private HideoutInteractable refuge;
        private bool returnWarped;
        private GhostWorldController world;

        private void Update()
        {
            if (!world) world = FindAnyObjectByType<GhostWorldController>();
            if (!world || !world.IsNetworkSession || !world.CurrentType) return;
            fpsFrames++;
            fpsSeconds += Time.unscaledDeltaTime;
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .6f;
            var team = NetworkPlayerAvatar.ActivePlayers.Where(p => p && p.IsNetworkStarted &&
                !p.Object.NetworkTypeId.IsSceneObject).OrderBy(p => p.Object.StateAuthority.PlayerId).ToArray();
            if (team.Length != 4) return;
            var local = Array.Find(team, p => p.IsLocalPlayer);
            if (!local) return;
            if (role < 0)
            {
                role = Array.IndexOf(team, local);
                Debug.Log("[QA Cinta online] cuatro clientes, rol=" + role);
            }
            if (lastEncounter != world.Encounter)
            {
                lastEncounter = world.Encounter;
                Debug.Log($"[QA Misiones online] rol={role} fase={world.Encounter}");
            }
            if (!world.Briefed)
            {
                if (role == 0) FindAnyObjectByType<VanMonitor>()?.Interact(local.gameObject);
                return;
            }
            if (!world.JournalUnlocked)
            {
                if (role == 2 && world.Encounter <= EncounterPhase.Investigate)
                {
                    Warp(local, world.FavoriteRoom.transform.position);
                    var lens = local.GetComponent<CameraResourceController>();
                    if (world.Encounter == EncounterPhase.Investigate && !lens.NightVisionEnabled) lens.ToggleNightVision();
                }
                if (role == 3 && world.Encounter == EncounterPhase.Flee && !refuge)
                {
                    refuge = FindObjectsByType<HideoutInteractable>().First(h => !h.IsUnderBed);
                    Warp(local, refuge.transform.position + Vector3.back);
                    refuge.Interact(local.gameObject);
                }
                return;
            }
            if (world.TapeStage > reportedStage)
            {
                reportedStage = world.TapeStage;
                Debug.Log($"[QA Cinta online] etapa={reportedStage} cliente={role} FPS medio={fpsFrames/Mathf.Max(.01f,fpsSeconds):F1}");
            }
            if (role == 0 && world.TapeStage == 0)
            {
                var camera = local.GetComponent<CameraResourceController>();
                var inventory = local.GetComponent<PlayerInventory>();
                var site = world.FindTapeSite(TapeTrace.Source(world.CurrentType.SoundProfile));
                Warp(local, site.transform.position + Vector3.back);
                if (!camera.IsRecording) camera.ToggleRecording();
                if (!camera.NightVisionEnabled) camera.ToggleNightVision();
                if (site.RequiredInstrument)
                {
                    inventory.Equip(site.RequiredInstrument, 0);
                    inventory.Select(0);
                }
                bool measured = site.Interact(local.gameObject);
                if (!captureLogged)
                {
                    captureLogged = true;
                    Debug.Log($"[QA Cinta online] medición={measured} REC={camera.IsRecording} " +
                        $"autoridad={world.HasStateAuthority} estación={site.Evidence} estado={world.TapeStage}");
                }
            }
            else if (role == 1 && world.TapeStage == 1)
            {
                var van = FindAnyObjectByType<VanSupplyInteractable>();
                if (van.TryGetInvestigatorPose(1, out var position, out _)) Warp(local, position);
                var monitor = FindAnyObjectByType<VanMonitor>();
                if (!reviewing) reviewing = monitor && monitor.Interact(local.gameObject);
                if (reviewing) monitor.GetComponent<TapeReview>().Rewind();
            }
            else if (role == 2 && world.TapeStage == 2)
            {
                var site = world.FindTapeSite(world.TraceDestination);
                if (!returnWarped)
                {
                    Warp(local, site.transform.position + Vector3.back);
                    returnWarped = true;
                }
                else site.Interact(local.gameObject);
            }
        }

        private static void Warp(NetworkPlayerAvatar avatar, Vector3 position)
        {
            var controller = avatar.GetComponent<CharacterController>();
            if (controller) controller.enabled = false;
            avatar.GetComponent<NetworkTransform>().Teleport(position, avatar.transform.rotation);
            if (controller) controller.enabled = true;
        }
    }
}
#endif
