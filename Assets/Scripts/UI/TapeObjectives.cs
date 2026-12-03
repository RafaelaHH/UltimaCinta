using UltimaCinta.CameraSystem;
using UltimaCinta.Data;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.UI
{
    internal sealed class TapeObjectives : MonoBehaviour
    {
        private GhostWorldController world;
        private CameraResourceController cameraResource;
        private SanityController sanity;
        private PlayerInventory inventory;
        private NetworkPlayerAvatar avatar;
        private NightClock clock;
        private GUIStyle objectiveStyle;
        private VanSupplyInteractable van;
        private Transform room;
        private readonly System.Collections.Generic.HashSet<Transform> visited = new();
        private string guide = "Explora la casa.";
        internal Transform SignalRoom
        {
            get
            {
                if (!world || !world.Briefed || !world.FavoriteRoom || world.LocalHunter) return null;
                bool revealed = world.Encounter == EncounterPhase.Investigate ||
                    (world.Encounter == EncounterPhase.Explore && visited.Count >= world.Config.roomsBeforeSignal);
                return revealed ? world.FavoriteRoom.transform.parent : null;
            }
        }
        private bool showingFace;
        private float faceStart;
        private AudioSource encounterAudio;
        internal string IntroObjective => world && !world.Briefed ? "Revisa el informe en el monitor de la camioneta [E]." : world ? world.Encounter switch
        {
            EncounterPhase.Investigate => world.InFavoriteRoom(transform.position) ? "Estás en la sala de la señal. Activa la visión nocturna [N]." :
                "Investiga la señal en la sala morada con la visión nocturna [N].",
            EncounterPhase.Face or EncounterPhase.Flee => "¡CORRE! Escóndete en un armario o debajo de una cama [E].",
            _ when room && room.name == "G-EST" && inventory && inventory.ContainsItem("KEY_UPPER") =>
                "Ya tienes la llave del primer piso. Ve a su puerta de acceso y pulsa E.",
            _ when room && room.name == "U-D1" && inventory && inventory.ContainsItem("KEY_BASEMENT") =>
                "Ya tienes la llave del sótano. Ve a su puerta de acceso y pulsa E.",
            _ when SignalRoom => guide + " La señal viene de " + FieldRoomGuide.Name(SignalRoom.name) + " (sala morada).",
            _ => guide
        } : "Explora la casa.";

        private void Awake()
        {
            world = FindAnyObjectByType<GhostWorldController>();
            if (!GetComponent<FieldMinimap>()) gameObject.AddComponent<FieldMinimap>();
            clock = FindAnyObjectByType<NightClock>();
            van = FindAnyObjectByType<VanSupplyInteractable>();
            cameraResource = GetComponent<CameraResourceController>();
            sanity = GetComponent<SanityController>();
            inventory = GetComponent<PlayerInventory>();
            avatar = GetComponent<NetworkPlayerAvatar>();
        }

        private void Update()
        {
            if (!world || !world.CurrentType || !sanity || sanity.IsDead || world.LocalHunter ||
                (avatar && avatar.IsNetworkStarted && !avatar.IsLocalPlayer)) return;
            if (world.JournalUnlocked) { showingFace = false; return; }
            var current = world.IndoorMap.RoomAt(transform.position);
            if (room != current)
            {
                room = current;
                if (room) visited.Add(room);
                guide = room ? FieldRoomGuide.Describe(room) : "Explora la casa.";
            }
            bool face = world.Encounter == EncounterPhase.Face && cameraResource && cameraResource.NightVisionEnabled &&
                world.InFavoriteRoom(transform.position);
            if (face && !showingFace)
            {
                faceStart = Time.time;
                if (!encounterAudio) encounterAudio = gameObject.AddComponent<AudioSource>();
                encounterAudio.playOnAwake = false;
                var cry = Resources.Load<AudioClip>("ArchiveAudio/Grito");
                if (cry) encounterAudio.PlayOneShot(cry, world.Config.Audio.GhostVolume * (GameSettingsStore.ReducedScares ? .25f : 1f));
            }
            showingFace = face;
        }

        internal string CurrentObjective
        {
            get
            {
                string objective;
                if (!world.JournalUnlocked) objective = IntroObjective;
                else if (world.ReadyToLeave)
                    objective = world.DepartureReviewed ? "Reúne a los supervivientes y pulsa E en el puesto de salida." :
                        "Vuelve a la camioneta. Revisa la cinta final en el monitor.";
                else if (world.PairsPending) objective = world.PairHint;
                else if (world.Possessed)
                    objective = world.Seals < 3 ? "Resuelve los tres sellos de la galería." : "Regresa a la camioneta.";
                else if (world.TapeStage == 1)
                    objective = "Fragmento capturado. Vuelve al monitor de la camioneta y rebobina.";
                else if (world.TapeStage == 2)
                    objective = "Recupera la pieza " + TapeTrace.Place(world.TraceDestination) + ".";
                else if (world.InvestigationTarget is GhostEvidence target)
                {
                    string recording = cameraResource && cameraResource.IsRecording ? "REC activo." : "Pulsa R para grabar.";
                    bool optical = target == GhostEvidence.Apparition || target == GhostEvidence.Orbs;
                    string measure = optical ? "Activa visión nocturna [N] y examina con E." : "Selecciona el instrumento y mide con E.";
                    objective = EvidenceTerminal.Guide(target) + ". " + recording + " " + measure;
                }
                else if (world.SelectedGhost != world.CurrentType)
                    objective = "Señala al sospechoso en J → Fantasmas.";
                else if (world.ReadPages != 7)
                    objective = "Lee las tres cartas físicas. Consulta sus ubicaciones en el diario.";
                else if (world.Seals < 3)
                    objective = "Sintoniza la frecuencia del archivo y resuelve los tres sellos de la galería.";
                else if (!world.RitualFury)
                    objective = "Lleva las tres ofrendas al sótano y enciende las velas.";
                else objective = "Sobrevive a las tres oleadas del ritual.";

                return objective;
            }
        }

        private void OnGUI()
        {
            if (!world || !world.UsesTapeInvestigation || !world.CurrentType || !clock || clock.HasEnded ||
                !sanity || sanity.IsDead || world.LocalHunter ||
                (avatar && avatar.IsNetworkStarted && !avatar.IsLocalPlayer)) return;

            if (showingFace && !GameSettingsStore.ReducedScares)
            {
                GhostFaceSequence.Draw(world.CurrentType, (Time.time - faceStart) / world.Config.encounterFaceSeconds, true);
                return;
            }
            if (world.Encounter == EncounterPhase.Flee && Cursor.lockState == CursorLockMode.Locked)
            {
                FieldMessage.Draw(IntroObjective, .34f);
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked) return;
            string objective = CurrentObjective;
            float width = Mathf.Min(320, Screen.width * .31f);
            var panel = new Rect(20, Screen.height * .4f, width, 132);
            GameMenuStyles.DrawPanel(panel);
            GameMenuStyles.DrawSubtitle(new Rect(panel.x + 12, panel.y + 5, width - 24, 22), "OBJETIVO ACTUAL");
            objectiveStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 15 };
            GUI.Label(new Rect(panel.x + 12, panel.y + 29, width - 24, 98), objective, objectiveStyle);
        }
    }
}
