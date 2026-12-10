using UnityEngine;
using Fusion;
using UltimaCinta.Audio;
using UltimaCinta.Data;
using UltimaCinta.Player;
namespace UltimaCinta.Interaction
{
    public sealed class PickupInteractable : NetworkBehaviour, IInteractable
    {
        [SerializeField] private UltimaCinta.Data.InventoryItem item;
        [SerializeField, Min(1)] private int startingStock = 1;
        [SerializeField] private NightAct availableFrom;
        [Networked] private int NetworkTaken { get; set; }
        private int _localTaken;
        private NightClock _clock;
        internal bool MapVisible => !_hidden && isActiveAndEnabled && Available && RemainingStock > 0;
        public int RemainingStock => Mathf.Max(0, startingStock - (_networkStarted && StateBufferIsValid ? NetworkTaken : _localTaken));
        public bool Available => availableFrom == NightAct.Arrival || (_clock != null && (int)_clock.Act >= (int)availableFrom);
        [Networked] private PlayerRef Claimant { get; set; }
        [Networked] private int ClaimVersion { get; set; }
        private int _processedClaimVersion;
        private PlayerRef _lastAcknowledgedAuthority;
        private bool _claimReceived;
        private bool _networkStarted;
        private bool _hidden;
        private bool _ritualPickupPending;
        private UltimaCinta.Ghost.GhostWorldController _ritualWorld;
        private int _ritualItemIndex = -1;
        public UltimaCinta.Data.InventoryItem Item => item;
        public string Prompt => !Available
            ? $"{item?.DisplayName} disponible en {AvailabilityLabel}"
            : item != null ? $"E — recoger {item.Label} · {RemainingStock} disponibles" : "";

        private string AvailabilityLabel => availableFrom switch
        {
            NightAct.UpperFloor => "Primer piso",
            NightAct.Identification => "Identificación",
            _ => "Ritual"
        };

        private void Awake()
        {
            if (availableFrom != NightAct.Arrival) _clock = FindAnyObjectByType<NightClock>(FindObjectsInactive.Include);
            gameObject.layer = LayerMask.NameToLayer("LooseItems");
            EnsureVisual();
        }

        public void ConfigureStock(InventoryItem definition, int stock, NightAct act)
        {
            startingStock = Mathf.Max(1, stock);
            availableFrom = act;
            SetItem(definition);
        }
        private void Update()
        {
            if (_ritualWorld != null && _ritualWorld.IsRitualItemPicked(_ritualItemIndex)) HideTakenItem();
        }

        public void ConfigureNetworkRitualItem(UltimaCinta.Ghost.GhostWorldController world, int index)
        {
            _ritualWorld = world;
            _ritualItemIndex = index;
        }
        public override void Spawned()
        {
            _networkStarted = true;
            ApplyNetworkState();
        }

        public override void Despawned(NetworkRunner runner, bool hasState) => _networkStarted = false;

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || Claimant == PlayerRef.None || RemainingStock == 0) return;

            foreach (var player in Runner.ActivePlayers)
                if (player == Claimant) return;
            Claimant = PlayerRef.None;
        }

        public override void Render()
        {
            ApplyNetworkState();
            if (RemainingStock == 0 || Claimant == PlayerRef.None || Claimant != Runner.LocalPlayer) return;
            if (_processedClaimVersion != ClaimVersion)
            {
                var player = Runner.GetPlayerObject(Runner.LocalPlayer);
                if (player == null || !player.TryGetComponent<PlayerInventory>(out var inventory)) return;

                _claimReceived = inventory.TryAdd(item);
                if (_claimReceived) player.GetComponent<PlayerAudioController>()?.PlayPickupCue();
                else inventory.ShowMessage("Inventario lleno o herramienta ya equipada");

                _processedClaimVersion = ClaimVersion;
                _lastAcknowledgedAuthority = PlayerRef.None;
            }

            var authority = Object.StateAuthority;
            if (authority == PlayerRef.None || _lastAcknowledgedAuthority == authority) return;
            _lastAcknowledgedAuthority = authority;
            if (HasStateAuthority) CompleteClaim(Claimant, ClaimVersion, _claimReceived);
            else RPC_CompleteClaim(ClaimVersion, _claimReceived);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestClaim(RpcInfo info = default) => TryReserve(info.Source);

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_CompleteClaim(int version, bool received, RpcInfo info = default) =>
            CompleteClaim(info.Source, version, received);

        private void TryReserve(PlayerRef player)
        {
            if (!Available || player == PlayerRef.None || RemainingStock == 0 || Claimant != PlayerRef.None) return;
            var avatarObject = Runner.GetPlayerObject(player);
            if (avatarObject == null || !avatarObject.TryGetComponent<NetworkPlayerAvatar>(out var avatar) || avatar.IsDead)
                return;

            ClaimVersion++;
            Claimant = player;
        }

        private void CompleteClaim(PlayerRef player, int version, bool received)
        {
            if (player != Claimant || version != ClaimVersion || RemainingStock == 0) return;
            if (received) NetworkTaken++;
            Claimant = PlayerRef.None;
        }

        private void ApplyNetworkState()
        {
            if (RemainingStock == 0) HideTakenItem();
        }

        private void HideTakenItem()
        {
            if (_hidden) return;
            _hidden = true;
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>(true)) renderer.enabled = visible;
            foreach (var collider in GetComponentsInChildren<Collider>(true)) collider.enabled = visible;
        }
        public void SetItem(UltimaCinta.Data.InventoryItem definition) { item = definition; EnsureVisual(); }
        internal void EnsureVisual()
        {
            if (item == null || GetComponentInChildren<Renderer>(true) != null) return;
            ItemVisualFactory.CreateVisual(item, transform, item.Kind == InventoryItemKind.SanityPills ? .11f : .4f);
        }
        public bool Interact(GameObject interactor)
        {
            if (!Available || RemainingStock == 0 || (_networkStarted && !StateBufferIsValid)) return false;
            if (_ritualPickupPending || (_ritualWorld != null && _ritualWorld.IsRitualItemPicked(_ritualItemIndex))) return false;
            if (item == null)
            {
                Debug.LogWarning($"Pickup failed: '{name}' has no item definition.", this);
                return false;
            }
            if (interactor == null)
            {
                Debug.LogWarning($"Pickup failed: '{name}' received no player object.", this);
                return false;
            }
            if (!string.Equals(item.DisplayName, "linterna", System.StringComparison.OrdinalIgnoreCase) &&
                interactor.TryGetComponent<PlayerInventory>(out var bag))
            {
                var van = FindAnyObjectByType<VanSupplyInteractable>();
                if (van && van.IsOccupant(interactor) && van.NeedsFlashlight(bag))
                {
                    bag.ShowMessage(VanSupplyInteractable.FlashlightHint);
                    return false;
                }
            }
            if (_networkStarted)
            {
                if (RemainingStock == 0 || Claimant != PlayerRef.None ||
                    !interactor.TryGetComponent<NetworkPlayerAvatar>(out var avatar) || !avatar.IsLocalPlayer)
                    return false;

                if (HasStateAuthority) TryReserve(Runner.LocalPlayer);
                else RPC_RequestClaim();
                return true;
            }

            var inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory == null)
            {
                Debug.LogWarning($"Pickup failed: player '{interactor.name}' has no inventory.", interactor);
                return false;
            }
            if (!inventory.TryAdd(item))
            {
                inventory.ShowMessage("Inventario lleno");
                Debug.LogWarning($"Pickup failed: inventario lleno; no se recogió '{item.DisplayName}'.", interactor);
                return false;
            }
            interactor.GetComponent<UltimaCinta.Audio.PlayerAudioController>()?.PlayPickupCue();
            Debug.Log($"Picked up '{item.DisplayName}'.", interactor);
            if (_ritualWorld != null)
            {
                _ritualPickupPending = true;
                _ritualWorld.RequestRitualItemPickup(_ritualItemIndex);
            }
            else
            {
                _localTaken++;
                if (RemainingStock == 0) HideTakenItem();
            }
            return true;
        }
    }
}
