#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UltimaCinta.CameraSystem;
using UltimaCinta.Data;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;
using UltimaCinta.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UltimaCinta.Editor
{
    [InitializeOnLoad]
    internal static class TapePlayCheck
    {
        private const string Key = "RunTapePlayCheck";
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static double start;

        static TapePlayCheck()
        {
            if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick;
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Mansion_Generated.unity");
            SessionState.SetBool(Key, true);
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            try
            {
                if (start == 0) start = EditorApplication.timeSinceStartup;
                Check(EditorApplication.timeSinceStartup - start < 60, "Investigador ausente");
                var world = Object.FindAnyObjectByType<GhostWorldController>();
                var inventory = Object.FindAnyObjectByType<PlayerInventory>();
                if (!world || !world.CurrentType || !inventory || !inventory.HasJournal) return;
                if (!MissionPlayCheck.Advance(world, inventory)) return;
                Verify(world, inventory);
                Finish(0);
            }
            catch (Exception error) { Debug.LogException(error); Finish(1); }
        }

        private static void Verify(GhostWorldController world, PlayerInventory inventory)
        {
            var game = inventory.gameObject;
            var camera = game.GetComponent<CameraResourceController>();
            var catalog = (GhostType[])typeof(GhostWorldController).GetField("ghostTypes", Private).GetValue(world);
            var sites = Object.FindObjectsByType<EvidenceTerminal>();
            var van = Object.FindAnyObjectByType<VanSupplyInteractable>();
            var monitor = Object.FindAnyObjectByType<VanMonitor>();
            var editorType = typeof(GhostWorldController).Assembly.GetType("UltimaCinta.Interaction.TapeReview");
            var review = monitor.GetComponent(editorType);
            var rewind = editorType.GetMethod("Rewind", Private);
            var close = editorType.GetMethod("Close", Private);
            var capture = editorType.GetMethod("RenderFrame", Private);
            Check(van.TryGetInvestigatorPose(0, out var vanPosition, out _), "Lugar de revisión");
            Check(world.RequiredEvidence == 3, "Se puede omitir la investigación en la primera cinta");
            foreach (var type in catalog)
            {
                var rig = type.GhostPrefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
                var animation = type.GhostPrefab.GetComponentInChildren<Animator>(true);
                Check(rig && rig.sharedMesh && animation && animation.runtimeAnimatorController, "Rig sin malla o animación");
                foreach (var pose in new[]{"Vigilar", "Cubrir", "Sobresalto"})
                    Check(Array.Exists(animation.runtimeAnimatorController.animationClips,c => c && c.name == pose), "Falta " + pose);
                Debug.Log($"[QA Cinta] {type.DisplayName}: {rig.sharedMesh.vertexCount} vértices y poses verificadas.");
                Set(world, "_localType", type);
                Set(world, "localTapeStage", (byte)0);
                Set(world, "_localEvidenceMask", 0);
                Check(!string.IsNullOrEmpty(world.RitualBlocker), "Ritual abierto sin lecturas");
                var source = sites.Single(s => EvidenceTerminal.Trace(type.SoundProfile, s.Evidence).note != null);
                var instrument = (InventoryItem)typeof(EvidenceTerminal).GetField("instrument", Private).GetValue(source);
                if (instrument) { inventory.Equip(instrument, 0); inventory.Select(0); }
                if (!camera.NightVisionEnabled) camera.ToggleNightVision();
                game.transform.position = source.transform.position + Vector3.back;
                Check(source.Interact(game) && world.TapeStage == 0, "Capturó sin REC");
                camera.ToggleRecording();
                Check(source.Interact(game) && world.TapeStage == 1, "No capturó con REC");
                camera.ToggleRecording();
                world.RequestTapeAction(2, game);
                Check(world.TapeStage == 1, "Rebobinó fuera de la camioneta");
                game.transform.position = vanPosition;
                Check(monitor.Interact(game), "No abrió el monitor");
                rewind.Invoke(review,null);
                capture.Invoke(review,null);
                if (type.SoundProfile == GhostSoundProfile.Wraith)
                {
                    var frame = (RenderTexture)editorType.GetField("frame",Private).GetValue(review);
                    var oldTarget = RenderTexture.active;
                    RenderTexture.active = frame;
                    var image = new Texture2D(frame.width,frame.height,TextureFormat.RGB24,false);
                    image.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0);
                    image.Apply();
                    System.IO.File.WriteAllBytes("Logs/rebobinado-espectro.png",image.EncodeToPNG());
                    Object.Destroy(image);
                    RenderTexture.active = oldTarget;
                }
                close.Invoke(review,null);
                Check(world.TapeStage == 2, "No abrió el rastro");
                var destination = world.FindTapeSite(world.TraceDestination);
                Check(destination && destination != source, "La cinta no exige volver a un objeto distinto");
                world.RequestTapeAction(3, game);
                Check(world.TapeStage == 2, "Recogió desde la camioneta");
                game.transform.position = destination.transform.position + Vector3.back * .5f;
                Check(destination.Interact(game) && world.TapeStage == 3, "La pieza no aparece en el destino");
                foreach (var evidence in type.Evidences) world.MarkEvidence(evidence);
                Set(world, "localProgress", 3);
                world.SelectGhost(catalog.First(candidate => candidate != type));
                Check(world.RitualBlocker != null, "El círculo aceptó un sospechoso incompatible");
                world.SelectGhost(type);
                Check(world.RitualBlocker == null, "Ritual bloqueado con lecturas, sellos y pieza");
                Debug.Log("[QA Cinta] grabación, rebobinado y regreso: " + type.DisplayName);
            }

            var clock = Object.FindAnyObjectByType<NightClock>();
            world.CompleteInvestigation();
            Check(!clock.HasEnded && world.ReadyToLeave, "El ritual terminó la partida");
            world.RequestTapeAction(4, game);
            Check(!clock.HasEnded, "Se fue desde fuera");
            game.transform.position = vanPosition;
            world.RequestTapeAction(4, game);
            Check(!clock.HasEnded, "Salió sin revisar el final");
            Check(monitor.Interact(game), "No pudo revisar la cinta final");
            rewind.Invoke(review,null);
            close.Invoke(review,null);
            world.RequestTapeAction(4, game);
            Check(clock.HasEnded, "No pudo salir tras revisar");
            Debug.Log("[QA Cinta] PASS cuatro rastros, tres evidencias y salida voluntaria.");
        }

        private static void Set(GhostWorldController world, string name, object value) =>
            typeof(GhostWorldController).GetField(name, Private).SetValue(world, value);

        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        private static void Finish(int result)
        {
            SessionState.EraseBool(Key);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(result);
        }
    }
}
#endif
