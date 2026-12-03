using System.Linq;
using UnityEngine;
using UltimaCinta.CameraSystem;
using UltimaCinta.Data;
using UltimaCinta.Interaction;
using UltimaCinta.Player;

namespace UltimaCinta.Ghost
{
    [DisallowMultipleComponent]
    public sealed class EvidenceTerminal : MonoBehaviour, IInteractable
    {
        [SerializeField] private GhostEvidence evidence;
        [SerializeField] private InventoryItem instrument;
        public GhostEvidence Evidence => evidence;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal InventoryItem RequiredInstrument => instrument;
#endif
        public void Configure(GhostEvidence test, InventoryItem tool) { evidence = test; instrument = tool; }
        public static string Guide(GhostEvidence test) => test switch
        {
            GhostEvidence.Apparition => "Espejo del recibidor · visión nocturna",
            GhostEvidence.EmfLevelFive => "Cuna del dormitorio infantil (arriba) · medidor EMF",
            GhostEvidence.FreezingTemperature => "Fotografía del comedor · termómetro",
            GhostEvidence.Writing => "Máquina de escribir del estudio · libro de escritura",
            _ => "Estantería de la biblioteca · visión nocturna"
        };
        public static (string note, string clip) Trace(GhostSoundProfile profile, GhostEvidence test) => (profile, test) switch
        {
            (GhostSoundProfile.Ghoul, GhostEvidence.Writing) => ("El libro se abre. Entre dos huellas de barro se lee «Taparon el pozo».", "Paso2"),
            (GhostSoundProfile.Vampire, GhostEvidence.FreezingTemperature) => ("−4 °C sobre el retrato. En el cristal empañado alguien escribe «Falta un cubierto».", "Susurro"),
            (GhostSoundProfile.Poltergeist, GhostEvidence.Orbs) => ("Tres luces saltan de estante en estante. Algo cae al otro lado del anaquel.", "Caida"),
            (GhostSoundProfile.Wraith, GhostEvidence.EmfLevelFive) => ("EMF 5 en la cuna. Desde las sábanas llega un sollozo.", "Sollozo"),
            _ => (null, null)
        };
        private GhostWorldController world;
        private GameObject hiddenPiece;
        public string Prompt => world && world.TapeStage == 2 && world.CurrentType && world.TraceDestination == evidence
            ? "E — examinar el escondite" : "E / Q — " + Guide(evidence);

        private void Start() => world = FindAnyObjectByType<GhostWorldController>();

        private void Update()
        {
            if (!world || !world.CurrentType) return;
            bool reveal = world.TapeStage == 2 && world.TraceDestination == evidence;
            if (reveal && !hiddenPiece)
            {
                var model = Resources.Load<GameObject>("Rebobinado/" + TapeTrace.Model(world.CurrentType.SoundProfile));
                if (model)
                {
                    hiddenPiece = Instantiate(model, transform);
                    hiddenPiece.transform.localPosition = Vector3.up * .035f;
                    hiddenPiece.transform.localRotation = Quaternion.Euler(12, -24, 4);
                }
            }
            if (hiddenPiece && hiddenPiece.activeSelf != reveal) hiddenPiece.SetActive(reveal);
        }
        public bool Interact(GameObject interactor)
        {
            if (!interactor || !interactor.TryGetComponent<PlayerInventory>(out var inventory)) return false;
            if (!world) world = FindAnyObjectByType<GhostWorldController>();
            if (!world || !world.CurrentType || world.LocalHunter ||
                (interactor.TryGetComponent<SanityController>(out var sanity) && sanity.IsDead)) return false;
            if (!world.JournalUnlocked)
            {
                inventory.ShowMessage("Primero sigue la misión de exploración del diario.");
                return false;
            }
            if (world.UsesTapeInvestigation && world.TapeStage == 2 && world.TraceDestination == evidence)
            {
                world.RequestTapeAction(3, interactor);
                inventory.ShowMessage("Recuperaste: " + TapeTrace.Residue(world.CurrentType.SoundProfile) + ".");
                return true;
            }
            var camera = interactor.GetComponent<CameraResourceController>();
            bool optical = evidence == GhostEvidence.Orbs || evidence == GhostEvidence.Apparition;
            bool ready = optical ? camera && camera.IsPowered && camera.NightVisionEnabled :
                instrument && inventory.GetItem(inventory.SelectedSlot) == instrument;
            if (!ready)
            {
                inventory.ShowMessage(optical ? "Enciende la visión nocturna con N y vuelve a examinar." :
                    "Selecciona " + instrument?.DisplayName + " con 1, 2 o 3 y vuelve a medir.");
                return false;
            }

            bool positive = world.CurrentType.Evidences.Contains(evidence);
            bool first = ((world.MarkedEvidenceMask | world.ExcludedMask) & (1 << (int)evidence)) == 0;
            world.RecordReading(evidence);
            string reading = evidence switch
            {
                GhostEvidence.EmfLevelFive => positive ? "Las cinco luces del EMF se encienden." : "EMF estable. No llega al nivel 5.",
                GhostEvidence.FreezingTemperature => positive ? "La sonda marca −4 °C." : "La sonda se estabiliza a 12 °C.",
                GhostEvidence.Writing => positive ? "Una mano invisible escribe en el libro." : "Las páginas siguen en blanco.",
                GhostEvidence.Orbs => positive ? "Un orbe cruza el visor." : "El encuadre queda limpio.",
                _ => positive ? "Una silueta cruza el reflejo." : "El reflejo permanece vacío."
            };
            var trace = Trace(world.CurrentType.SoundProfile, evidence);
            if (positive && trace.note != null)
            {
                reading = trace.note;
                if (world.UsesTapeInvestigation && world.TapeStage == 0 && camera && !camera.IsRecording)
                    reading += " Pulsa R y vuelve a medir para grabar el rastro.";
                if (first)
                {
                    var clip = Resources.Load<AudioClip>("ArchiveAudio/" + trace.clip);
                    if (clip) AudioSource.PlayClipAtPoint(clip, transform.position);
                }
            }
            if (positive && trace.note != null && camera && camera.IsRecording &&
                camera.TryGetViewPosition(out var eye))
            {
                if (world.TapeStage == 0 && interactor.TryGetComponent<CamcorderRecording>(out var recording))
                    recording.CaptureTraceFrame();
                world.CaptureTrace(this, eye);
            }

            if (positive && first && evidence == GhostEvidence.Apparition &&
                (world.CurrentType.Behavior & GhostBehavior.DoesNotAppearInMirrors) == 0)
                interactor.GetComponent<ArchiveCinematic>()?.PlayAt(transform, false);
            inventory.ShowMessage(reading + (positive ? " Evidencia confirmada." : " Evidencia descartada."));
            return true;
        }
    }
}
