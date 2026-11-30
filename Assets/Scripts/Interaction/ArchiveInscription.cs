using UltimaCinta.Ghost;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.Interaction
{
    public sealed class ArchiveInscription : MonoBehaviour, IInteractable
    {
        public static readonly string[] Symbols = { "Polilla", "Pozo", "Campana" };
        [Range(0, 2)] public int symbol;
        public bool seal;
        public string location;
        private GhostWorldController world;
        private void Start() => world = FindAnyObjectByType<GhostWorldController>();
        public string Prompt => !seal && world && world.ReadPages == 7 && world.Echo < 4 ? "E · Usar transmisor · " + Symbols[symbol] : (seal ? "E — girar sello · " : "E — leer inscripción · ") + Symbols[symbol];
        public bool Interact(GameObject player)
        {
            if (!world || !player || player.TryGetComponent<SanityController>(out var sanity) && sanity.IsDead) return false;
            var inventory = player.GetComponent<PlayerInventory>();
            if (!seal && world.ReadPages == 7)
            {
                world.SignalEcho(symbol);
                inventory?.ShowMessage(world.EchoHint);
                return true;
            }
            if (seal && world.ReadPages != 7) { inventory?.ShowMessage("Faltan inscripciones. Consulta Tareas en el diario."); return false; }
            if (seal && !world.Tuned) { inventory?.ShowMessage("Sintoniza los tres canales junto a los sellos. Las posiciones están en Tareas."); return false; }
            if (world.Seals == 3) { inventory?.ShowMessage("El archivo ya está abierto."); return true; }
            bool correct = !seal || world.ArchiveSymbol(world.Reversed ? 2 - world.Seals : world.Seals) == symbol;
            world.TouchArchive(symbol, seal);
            inventory?.ShowMessage(!seal ? $"{world.Letter(symbol)} · {world.Testimony(symbol)}" :
                correct ? "El sello encaja." : "Se ha soltado el mecanismo. Empieza de nuevo.");
            return true;
        }
    }
}
