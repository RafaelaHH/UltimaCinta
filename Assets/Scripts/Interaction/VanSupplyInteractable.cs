using System.Collections.Generic;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.Interaction
{
    [DisallowMultipleComponent]
    public sealed class VanSupplyInteractable : MonoBehaviour, IInteractable
    {
        private readonly List<PickupInteractable> _supplies = new List<PickupInteractable>();
        private readonly List<Renderer> _vehicleRenderers = new List<Renderer>();
        private readonly List<bool> _vehicleRendererStates = new List<bool>();
        private readonly List<Collider> _vehicleColliders = new List<Collider>();
        private readonly List<bool> _vehicleColliderStates = new List<bool>();
        [SerializeField] private UltimaCinta.Data.GameConfig gameConfig;
        [SerializeField] private bool useSharedStock;
        [SerializeField] private UltimaCinta.Data.InventoryItem journalModel;
        internal UltimaCinta.Data.InventoryItem JournalModel => journalModel;
        public bool UsesSharedStock => useSharedStock;
        public UltimaCinta.Data.GameConfig Config => gameConfig;
        internal IReadOnlyList<PickupInteractable> Supplies => _supplies;
        internal const string FlashlightHint = "Recoge la linterna con E y enciéndela con F. Sin ella verás muy poco en la casa.";
        private PickupInteractable flashlightStock;

        internal bool NeedsFlashlight(PlayerInventory inventory)
        {
            return inventory && flashlightStock && flashlightStock.Available && flashlightStock.RemainingStock > 0 &&
                !inventory.HasCollected(flashlightStock.Item) && !inventory.ContainsItem("linterna");
        }

        public void ConfigureSharedStock(UltimaCinta.Data.GameConfig config, UltimaCinta.Data.InventoryItem journal)
        {
            gameConfig = config;
            useSharedStock = true;
            journalModel = journal;
        }
        private readonly List<PlayerReturnState> _occupants = new List<PlayerReturnState>(4);
        private BoxCollider _vanTrigger;
        private bool _vanTriggerWasEnabled;
        private GameObject _interiorRoot;

        public string Prompt => _occupants.Count == 0 ? "E — abrir acceso de la camioneta" : "E — entrar / salir de la camioneta";

        public bool TryGetInvestigatorPose(int slot, out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = default;
            if (_interiorRoot == null) return false;
            position = VanCabinBuilder.InteriorPosition(_vanTrigger, slot);
            rotation = VanCabinBuilder.EntryRotation(_vanTrigger) * Quaternion.Euler(0f, 180f, 0f);
            return true;
        }

        public bool ContainsInvestigator(Vector3 position) =>
            _interiorRoot != null && VanCabinBuilder.ContainsInvestigator(this, _vanTrigger, _interiorRoot.transform, position);

        public bool IsOccupant(GameObject player)
        {
            if (player == null) return false;
            if (UsesPhysicalAccess(player))
                return ContainsInvestigator(player.transform.position);
            var playerTransform = player.transform;
            for (var index = 0; index < _occupants.Count; index++)
                if (_occupants[index].Player == playerTransform) return true;
            return false;
        }

        public bool TryGetApproachPose(out Vector3 position, out Quaternion rotation)
        {
            var trigger = _vanTrigger != null ? _vanTrigger : GetComponent<BoxCollider>();
            if (trigger == null)
            {
                position = transform.position;
                rotation = transform.rotation;
                return false;
            }

            position = VanCabinBuilder.EntryPosition(trigger, this);
            rotation = VanCabinBuilder.EntryRotation(trigger);
            return true;
        }

        private void Awake()
        {
            if (gameConfig == null) gameConfig = FindAnyObjectByType<UltimaCinta.Ghost.GhostWorldController>()?.Config;
            _vanTrigger = GetComponent<BoxCollider>();
            if (_vanTrigger == null)
            {
                _vanTrigger = gameObject.AddComponent<BoxCollider>();
                _vanTrigger.isTrigger = true;
            }
            _vanTriggerWasEnabled = _vanTrigger.enabled;
            CacheSupplies();
            flashlightStock = _supplies.Find(p => p.Item && string.Equals(p.Item.DisplayName, "linterna", System.StringComparison.OrdinalIgnoreCase));
            CacheVehicleParts();
            BuildInterior();
            var entryLightObject = new GameObject("Luz de acceso de camioneta");
            entryLightObject.transform.SetParent(transform, true);
            entryLightObject.transform.position = GetEntryPosition() + Vector3.up * 2f;
            var entryLight = entryLightObject.AddComponent<Light>();
            entryLight.type = LightType.Point;
            entryLight.color = new Color(1f, 0.72f, 0.42f);
            entryLight.intensity = gameConfig.Atmosphere.VanEntryLightIntensity;
            entryLight.range = gameConfig.Atmosphere.VanEntryLightRange;
            _interiorRoot.SetActive(true);
            SetSuppliesVisible(true);
            SetVehicleVisible(!useSharedStock);
        }

        public bool UsesPhysicalAccess(GameObject player) =>
            player.TryGetComponent<NetworkPlayerAvatar>(out var avatar) && avatar.IsNetworkStarted;

        public bool Interact(GameObject interactor)
        {
            if (interactor == null) return false;
            if (UsesPhysicalAccess(interactor)) return false;
            var playerTransform = interactor.transform;
            for (var index = 0; index < _occupants.Count; index++)
            {
                if (_occupants[index].Player == playerTransform) return Leave(interactor);
            }
            if (_occupants.Count >= 4)
            {
                interactor.GetComponent<PlayerInventory>()?.ShowMessage("La cabina ya tiene cuatro investigadores.");
                return false;
            }

            if (_interiorRoot == null) BuildInterior();
            _interiorRoot.SetActive(true);
            var slot = _occupants.Count;
            var entryRotation = VanCabinBuilder.EntryRotation(_vanTrigger);
            var offset = (slot % 2 == 0 ? -1f : 1f) * 0.65f;
            var returnPosition = GetEntryPosition() + entryRotation * (Vector3.right * offset);
            _occupants.Add(new PlayerReturnState(playerTransform, returnPosition, entryRotation));
            MovePlayer(playerTransform, VanCabinBuilder.InteriorPosition(_vanTrigger, slot), entryRotation);
            interactor.GetComponent<PlayerInventory>()?.ShowMessage("Cabina abierta · hasta cuatro investigadores pueden equiparse. E para salir.");
            return true;
        }

        public bool Leave(GameObject interactor)
        {
            if (interactor == null) return false;
            var player = interactor.transform;
            var occupantIndex = -1;
            for (var index = 0; index < _occupants.Count; index++)
                if (_occupants[index].Player == player) { occupantIndex = index; break; }
            if (occupantIndex < 0) return false;

            var state = _occupants[occupantIndex];
            _occupants.RemoveAt(occupantIndex);
            MovePlayer(player, state.ReturnPosition, state.ReturnRotation);
            interactor.GetComponent<PlayerInventory>()?.ShowMessage("Has salido de la camioneta.");
            return true;
        }

        private void BuildInterior() => _interiorRoot = VanCabinBuilder.Build(this, _vanTrigger, _supplies);

        private Vector3 GetEntryPosition() => VanCabinBuilder.EntryPosition(_vanTrigger, this);

        private void MovePlayer(Transform player, Vector3 position, Quaternion rotation)
        {
            var controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            player.SetPositionAndRotation(position, rotation);
            if (controller != null) controller.enabled = true;
        }

        private void CacheSupplies()
        {
            _supplies.Clear();
            foreach (var pickup in GetComponentsInChildren<PickupInteractable>(true))
                if (pickup != null) _supplies.Add(pickup);
        }

        private void CacheVehicleParts()
        {
            _vehicleRenderers.Clear();
            _vehicleRendererStates.Clear();
            _vehicleColliderStates.Clear();
            _vehicleColliders.Clear();
            if (_vanTrigger == null) return;
            var bounds = _vanTrigger.bounds;
            var parent = transform.parent != null ? transform.parent : transform;
            foreach (var renderer in parent.GetComponentsInChildren<Renderer>(true))
                if (renderer != null && !renderer.transform.IsChildOf(transform) &&
                    bounds.Contains(renderer.bounds.min) && bounds.Contains(renderer.bounds.max))
                {
                    _vehicleRenderers.Add(renderer);
                    _vehicleRendererStates.Add(renderer.enabled);
                }
            foreach (var collider in parent.GetComponentsInChildren<Collider>(true))
                if (collider != null && collider != _vanTrigger && !collider.transform.IsChildOf(transform) &&
                    bounds.Contains(collider.bounds.min) && bounds.Contains(collider.bounds.max))
                {
                    _vehicleColliders.Add(collider);
                    _vehicleColliderStates.Add(collider.enabled);
                }
        }

        private void SetVehicleVisible(bool visible)
        {
            for (var index = 0; index < _vehicleRenderers.Count; index++)
                if (_vehicleRenderers[index] != null) _vehicleRenderers[index].enabled = visible && _vehicleRendererStates[index];
            for (var index = 0; index < _vehicleColliders.Count; index++)
                if (_vehicleColliders[index] != null) _vehicleColliders[index].enabled = visible && _vehicleColliderStates[index];
        }

        private void SetSuppliesVisible(bool visible)
        {
            foreach (var pickup in _supplies)
            {
                if (pickup == null) continue;
                foreach (var renderer in pickup.GetComponentsInChildren<Renderer>(true)) renderer.enabled = visible;
                if (useSharedStock)
                {
                    if (pickup.TryGetComponent<Collider>(out var interaction)) interaction.enabled = visible;
                }
                else
                {
                    foreach (var collider in pickup.GetComponentsInChildren<Collider>(true)) collider.enabled = visible;
                }
            }
        }

        private void OnDisable()
        {
            for (var index = _occupants.Count - 1; index >= 0; index--)
            {
                var state = _occupants[index];
                if (state.Player != null) MovePlayer(state.Player, state.ReturnPosition, state.ReturnRotation);
            }
            _occupants.Clear();
            SetSuppliesVisible(false);
            if (_interiorRoot != null) _interiorRoot.SetActive(false);
            SetVehicleVisible(true);
            if (_vanTrigger != null) _vanTrigger.enabled = _vanTriggerWasEnabled;
        }

        private readonly struct PlayerReturnState
        {
            public readonly Transform Player;
            public readonly Vector3 ReturnPosition;
            public readonly Quaternion ReturnRotation;

            public PlayerReturnState(Transform player, Vector3 returnPosition, Quaternion returnRotation)
            {
                Player = player;
                ReturnPosition = returnPosition;
                ReturnRotation = returnRotation;
            }
        }
    }
}
