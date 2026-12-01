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
        public string Prompt => "E / Q — " + Guide(evidence);
        public bool Interact(GameObject interactor)
        {
            if (!interactor || !interactor.TryGetComponent<PlayerInventory>(out var inventory)) return false;
            var world = FindAnyObjectByType<GhostWorldController>();
            if (!world || !world.CurrentType || world.LocalHunter) return false;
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
                if (first)
                {
                    var clip = Resources.Load<AudioClip>("ArchiveAudio/" + trace.clip);
                    if (clip) AudioSource.PlayClipAtPoint(clip, transform.position);
                }
            }
            inventory.ShowMessage(reading + (positive ? " Evidencia confirmada." : " Evidencia descartada."));
            return true;
        }
    }
}
