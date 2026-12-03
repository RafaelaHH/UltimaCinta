using UltimaCinta.Ghost;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.Interaction
{
    internal sealed class VanDeparture : MonoBehaviour, IInteractable
    {
        private GhostWorldController world;
        private VanSupplyInteractable van;
        public string Prompt => world && world.ReadyToLeave ?
            world.DepartureReviewed ? "E — partir con el equipo" : "Revisa la cinta final antes de partir" : "";

        internal static void Create(Transform cabin, Vector3 position, VanSupplyInteractable supply)
        {
            var lever = VanCabinBuilder.CreatePart(cabin, "Mando de salida", position,
                new Vector3(.12f,.19f,.19f), VanCabinBuilder.CabinColor(.46f,.22f,.07f), false);
            var trigger = lever.AddComponent<BoxCollider>();
            trigger.size *= 1.7f;
            trigger.isTrigger = true;
            var departure = lever.AddComponent<VanDeparture>();
            departure.van = supply;
            departure.world = FindAnyObjectByType<GhostWorldController>();
        }

        public bool CanInteract(GameObject player) =>
            world && world.ReadyToLeave && player && van.ContainsInvestigator(player.transform.position);
        public bool Interact(GameObject player)
        {
            if (!CanInteract(player)) return false;
            if (!world.DepartureReviewed)
            {
                player.GetComponent<PlayerInventory>()?.ShowMessage("Revisa el monitor antes de partir.");
                return false;
            }
            world.RequestTapeAction(4, player);
            if (player) player.GetComponent<PlayerInventory>()?.ShowMessage("Todos los supervivientes deben estar en la camioneta.");
            return true;
        }
    }
}
