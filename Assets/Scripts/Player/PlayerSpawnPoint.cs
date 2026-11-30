using Fusion;
using UltimaCinta.Interaction;
using UnityEngine;

namespace UltimaCinta.Player
{
    [RequireComponent(typeof(NetworkObject))]
    [DisallowMultipleComponent]
    public sealed class PlayerSpawnPoint : NetworkBehaviour
    {
        public const int SlotCount = 4;

        [SerializeField] private VanSupplyInteractable van;

        [Networked, Capacity(SlotCount)]
        private NetworkArray<PlayerRef> Reservations => default;

        public bool TryGetPose(PlayerRef player, out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = default;
            if (Object == null || !Object.IsValid || player == PlayerRef.None || van == null) return false;

            for (var index = 0; index < Reservations.Length; index++)
            {
                if (Reservations[index] != player) continue;
                return van.TryGetInvestigatorPose(index, out position, out rotation);
            }
            return false;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority) return;

            for (var index = 0; index < Reservations.Length; index++)
            {
                var occupant = Reservations[index];
                if (occupant == PlayerRef.None) continue;
                var connected = false;
                foreach (var player in Runner.ActivePlayers)
                    if (player == occupant) { connected = true; break; }
                if (!connected) Reservations.Set(index, PlayerRef.None);
            }

            foreach (var player in Runner.ActivePlayers)
            {
                var freeSlot = -1;
                var reserved = false;
                for (var index = 0; index < Reservations.Length; index++)
                {
                    if (Reservations[index] == player) { reserved = true; break; }
                    if (freeSlot < 0 && Reservations[index] == PlayerRef.None) freeSlot = index;
                }
                if (!reserved && freeSlot >= 0) Reservations.Set(freeSlot, player);
            }
        }
    }
}
