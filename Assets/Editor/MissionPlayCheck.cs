#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UltimaCinta.CameraSystem;
using UltimaCinta.Data;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;
using UltimaCinta.Player;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UltimaCinta.Editor
{
    internal static class MissionPlayCheck
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static bool entered, sawFace, sheltered, finished;
        private static int investigateFrame;

        // The existing investigation and tape probes both enter via the production intro.
        internal static bool Advance(GhostWorldController world, PlayerInventory player)
        {
            if (finished) return true;
            var actor = player.gameObject;
            var camera = player.GetComponent<CameraResourceController>();
            if (!world.Briefed)
            {
                var monitor = Object.FindAnyObjectByType<VanMonitor>();
                var van = Object.FindAnyObjectByType<VanSupplyInteractable>();
                if (!monitor || !van || !van.TryGetInvestigatorPose(0,out var position,out _)) return false;
                actor.transform.position = position;
                Physics.SyncTransforms();
                Require(monitor.Interact(actor) && world.Briefed, "El monitor no desbloqueó el informe");
                Require(Object.FindObjectsByType<ArchiveMechanism>().Length == 3, "Faltan mecanismos de archivo");
                foreach (var type in (GhostType[])typeof(GhostWorldController).GetField("ghostTypes",Private).GetValue(world))
                    Require(type.Silhouette && type.Silhouette != type.Portrait, "Silueta ausente");
                Debug.Log("[QA Campo] Informe abierto, tres estaciones y cuatro siluetas");
                return false;
            }
            switch (world.Encounter)
            {
                case EncounterPhase.Explore:
                    if (entered) return false;
                    var letters = Object.FindObjectsByType<ArchiveInscription>().Where(n => !n.seal).ToArray();
                    Require(letters.Length == 3 && letters.All(n => !n.Interact(actor)), "Cartas disponibles antes del susto");
                    Require(!world.JournalUnlocked && !world.Awakened, "Diario abierto al inicio");
                    var map = typeof(GhostWorldController).GetProperty("IndoorMap", Private).GetValue(world);
                    var locate = map.GetType().GetMethod("RoomAt", Private, null, new[]{typeof(Vector3)}, null);
                    var markers = (GhostRoomMarker[])typeof(GhostWorldController).GetField("favoriteRoomMarkers", Private).GetValue(world);
                    foreach (var marker in markers)
                    {
                        var room = (Transform)locate.Invoke(map,new object[]{marker.transform.position});
                        Require(room == marker.transform.parent, "Sala sin detectar: " + marker.RoomName + " → " + room?.name);
                    }
                    Debug.Log("[QA Misiones] Salas favoritas comprobadas: " + markers.Length);
                    if (camera.NightVisionEnabled) camera.ToggleNightVision();
                    var capsule = player.GetComponent<CharacterController>();
                    capsule.enabled = false;
                    player.transform.position = world.FavoriteRoom.transform.position;
                    Physics.SyncTransforms();
                    capsule.enabled = true;
                    entered = true;
                    break;
                case EncounterPhase.Investigate:
                    if (investigateFrame == 0) investigateFrame = Time.frameCount;
                    if (Time.frameCount > investigateFrame && !camera.NightVisionEnabled) camera.ToggleNightVision();
                    break;
                case EncounterPhase.Face:
                    if (!sawFace)
                    {
                        Require(!world.JournalUnlocked && world.CurrentType.Portrait && camera.NightVisionEnabled, "Falta la aparición");
                        var portraits = Object.FindObjectsByType<ArchiveInscription>().Where(n => !n.seal).ToArray();
                        Require(portraits.All(n => n.transform.childCount > 0), "Falta una carta física");
                        Debug.Log("[QA Misiones] Aparición de " + world.CurrentType.DisplayName + " en " + world.FavoriteRoom.RoomName);
                        ScreenCapture.CaptureScreenshot("Logs/misiones-aparicion.png");
                        sawFace = true;
                    }
                    break;
                case EncounterPhase.Flee:
                    Require(sawFace && !world.JournalUnlocked, "Se omitió la huida");
                    var hideout = Object.FindObjectsByType<HideoutInteractable>().First(h => !h.IsUnderBed);
                    Require(hideout.Interact(actor) && hideout.IsOccupant(actor), "No entró al escondite");
                    hideout.GetType().GetMethod("Exit",Private).Invoke(hideout,null);
                    sheltered = true;
                    break;
                case EncounterPhase.Research:
                    Require(sheltered && world.JournalUnlocked, "Se abrió la investigación sin refugiarse");
                    var notes = Object.FindObjectsByType<ArchiveInscription>().Where(n => !n.seal).ToArray();
                    foreach (var note in notes)
                    {
                        Require(note.transform.Find("Carta familiar · " + ArchiveInscription.Symbols[note.symbol]).gameObject.activeSelf &&
                            note.Interact(actor), "Carta ausente o ilegible");
                    }
                    Require(world.ReadPages == 7, "No se registraron las cartas");
                    float pressure = world.Anger;
                    var mask = typeof(GhostWorldController).GetField("_localEvidenceMask", Private);
                    int previousMask = (int)mask.GetValue(world);
                    foreach (var evidence in world.CurrentType.Evidences) world.MarkEvidence(evidence);
                    Require(world.Anger > pressure, "La investigación no aumenta la presión");
                    mask.SetValue(world, previousMask);
                    Require(GameObject.Find("Fisura 1"), "Sin deterioro en los muros después de la aparición");
                    var sanity = player.GetComponent<SanityController>();
                    var drain = typeof(SanityController).GetMethod("FieldSanityDrain", Private);
                    player.transform.position = world.FavoriteRoom.transform.position;
                    float baseline = (float)drain.Invoke(sanity, new object[]{true});
                    var ritual = Object.FindAnyObjectByType<RitualController>();
                    var active = typeof(RitualController).GetField("_ritualActive", Private);
                    active.SetValue(ritual, true);
                    try
                    {
                        Require(world.RitualFury && world.Anger == 1f &&
                            (float)drain.Invoke(sanity,new object[]{true}) >= baseline + world.Config.ritualSanityDrain,
                            "Sin incremento ritual de furia y cordura");
                    }
                    finally { active.SetValue(ritual, false); }
                    var types = (GhostType[])typeof(GhostWorldController).GetField("ghostTypes", Private).GetValue(world);
                    Require(types.Length == 4 && types.All(t => t.Portrait), "Falta un retrato en los expedientes");
                    Debug.Log("[QA Misiones] PASS exploración, visión nocturna, rostro, huida, refugio, cartas y presión ritual.");
                    finished = true;
                    return true;
            }
            return false;
        }

        private static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
    }
}
#endif
