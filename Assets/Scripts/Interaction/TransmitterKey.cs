using UnityEngine;

namespace UltimaCinta.Interaction
{
    public sealed class TransmitterKey : MonoBehaviour, IInteractable
    {
        public ArchiveInscription note;
        public string Prompt => note.Prompt;
        public bool Interact(GameObject player) => note.Interact(player);
    }
}
