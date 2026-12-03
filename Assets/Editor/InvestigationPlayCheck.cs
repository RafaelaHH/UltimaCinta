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
    internal static class InvestigationPlayCheck
    {
        private const string Key = "UC.TestInvestigation";
        private static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private static double start;
        static InvestigationPlayCheck()
        {
            if (SessionState.GetBool(Key,false)) EditorApplication.update += Tick;
        }

        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Mansion_Generated.unity");
            SessionState.SetBool(Key,true);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            try
            {
                if (start == 0) start = EditorApplication.timeSinceStartup;
                Check(EditorApplication.timeSinceStartup-start < 60, "No apareció el investigador.");
                var world = Object.FindAnyObjectByType<GhostWorldController>();
                var player = Object.FindAnyObjectByType<PlayerInventory>();
                if (!world || !world.CurrentType || !player || !player.HasJournal) return;
                if (!MissionPlayCheck.Advance(world, player)) return;
                var journal = player.GetComponent<GhostJournal>();
                var camera = player.GetComponent<CameraResourceController>();
                var stations = Object.FindObjectsByType<EvidenceTerminal>();
                Check(stations.Length == 5, "Número de estaciones activas");
                var crib = stations.Single(t => t.Evidence == GhostEvidence.EmfLevelFive);
                Check(!crib.Interact(player.gameObject) && world.ExcludedMask == 0 && world.MarkedEvidenceMask == 0,"Cuna sin medidor");
                var mirror = stations.Single(t => t.Evidence == GhostEvidence.Apparition);
                if (camera.NightVisionEnabled) camera.ToggleNightVision();
                Check(!mirror.Interact(player.gameObject),"Espejo sin visión nocturna");
                camera.ToggleNightVision();
                var types = (GhostType[])typeof(GhostJournal).GetField("catalog",Private).GetValue(journal);
                Check(types.Length == 4,"Catálogo");
                foreach (var type in types)
                {
                    typeof(GhostWorldController).GetField("_localType",Private).SetValue(world,type);
                    typeof(GhostWorldController).GetField("_localEvidenceMask",Private).SetValue(world,0);
                    typeof(GhostWorldController).GetField("_localExcludedMask",Private).SetValue(world,0);
                    Check(world.InvestigationTarget == GhostEvidence.Apparition && world.FindTapeSite(GhostEvidence.Apparition)==mirror,
                        "La tarea inicial debe marcar el espejo real");
                    int traces = 0;
                    foreach (var s in stations.OrderBy(station => (int)station.Evidence))
                    {
                        if (world.ConfirmedEvidence < world.RequiredEvidence)
                            Check(world.InvestigationTarget == s.Evidence && world.FindTapeSite(s.Evidence)==s,
                                "El marcador no coincide con la estación " + s.Evidence);
                        var tool = (InventoryItem)typeof(EvidenceTerminal).GetField("instrument",Private).GetValue(s);
                        if (tool) { player.Equip(tool,0); player.Select(0); }
                        Check(s.Interact(player.gameObject),s.Prompt);
                        var trace = EvidenceTerminal.Trace(type.SoundProfile,s.Evidence);
                        if (trace.note != null)
                        {
                            Check(type.Evidences.Contains(s.Evidence) && Resources.Load<AudioClip>("ArchiveAudio/"+trace.clip), "Pista propia sin evidencia o sin sonido");
                            traces++;
                        }
                        int bit = 1 << (int)s.Evidence;
                        Check(((world.MarkedEvidenceMask & bit) != 0) == type.Evidences.Contains(s.Evidence),type.name+" positiva");
                        Check(((world.ExcludedMask & bit) != 0) != type.Evidences.Contains(s.Evidence),type.name+" negativa");
                    }
                    Check(traces == 1,"Cada ente requiere un lugar con una pista propia");
                    Debug.Log("[QA Investigación] Rastro personal y sonido presentes para " + type.DisplayName);
                    typeof(GhostJournal).GetMethod("SyncSharedJournal",Private).Invoke(journal,null);
                    var candidates = (System.Collections.Generic.List<GhostType>)typeof(GhostJournal).GetMethod("GetCandidates",Private).Invoke(journal,null);
                    Check(candidates.Count == 1 && candidates[0] == type, "Deducción: " + type.name);
                    Debug.Log("[QA Investigación] Cinco lecturas identifican únicamente a " + type.DisplayName);
                }
                var pickups = Object.FindObjectsByType<PickupInteractable>();
                foreach (var kind in new[]{InventoryItemKind.CameraBattery, InventoryItemKind.SanityPills})
                {
                    var stock = pickups.Where(p => p.Item && p.Item.Kind == kind).ToArray();
                    var house = stock.Where(p => !p.GetComponentInParent<VanSupplyInteractable>()).ToArray();
                    Check(house.Length == 2 && house.Sum(p=>p.RemainingStock) == stock.Sum(p=>p.RemainingStock)/2,"Reparto de " + kind);
                }
                for(int i=0;i<3;i++) Check(Resources.Load<Texture2D>("Prologo/"+i),"Falta fotograma "+i);
                Debug.Log("[QA Investigación] PASS controles, veinte lecturas, cuatro deducciones, reparto y fotogramas.");
                Finish(0);
            }
            catch(Exception ex) { Debug.LogException(ex); Finish(1); }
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
