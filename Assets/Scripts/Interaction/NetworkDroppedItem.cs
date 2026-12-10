using System;
using Fusion;
using UltimaCinta.Audio;
using UnityEngine;
using UltimaCinta.Data;
using UltimaCinta.Player;

namespace UltimaCinta.Interaction
{
    [DisallowMultipleComponent]
    public sealed class NetworkDroppedItem : NetworkBehaviour, IInteractable
    {
        public static event Action<NetworkDroppedItem> NetworkItemSpawned;

        [Networked] private int NetworkItemIndex { get; set; }
        [Networked] private NetworkBool NetworkPicked { get; set; }
        [Networked] private int NetworkClaimedPlayer { get; set; }
        [Networked] private int NetworkClaimSequence { get; set; }
        [Networked] private NetworkBool NetworkClaimComplete { get; set; }

        private NetworkItemCatalog _catalog;
        private InventoryItem _item;
        private int _renderedItemIndex = -1;
        private bool _renderedPicked;
        private int _processedClaimSequence;

        internal string MapLabel => _item ? _item.MapLabel : "";
        internal bool MapVisible => _item && !_renderedPicked && isActiveAndEnabled;
        public string Prompt => _item != null ? $"E — recoger {_item.DisplayName}" : "E — recoger objeto";

        public static bool TrySpawn(InventoryItem item, Transform dropper, NetworkRunner runner)
        {
            if (item == null || dropper == null || runner == null || !runner.IsRunning) return false;
            var catalog = Resources.Load<NetworkItemCatalog>("NetworkItemCatalog");
            if (catalog == null || catalog.DroppedItemPrefab == null) return false;
            var itemIndex = catalog.GetIndex(item);
            if (itemIndex < 0) return false;

            var position = dropper.position + dropper.forward * 0.8f + Vector3.up * 0.25f;
            var world = FindAnyObjectByType<UltimaCinta.Ghost.GhostWorldController>();
            if (!world || !world.Object || world.Runner != runner) return false;
            if (world.HasStateAuthority) return SpawnAt(itemIndex, position, dropper.rotation, runner);
            world.RPC_DropEquipment(itemIndex, position, dropper.rotation);
            return true;
        }

        internal static bool SpawnAt(int itemIndex, Vector3 position, Quaternion rotation, NetworkRunner runner)
        {
            var catalog = Resources.Load<NetworkItemCatalog>("NetworkItemCatalog");
            if (!catalog || !catalog.GetItem(itemIndex) || !catalog.DroppedItemPrefab) return false;
            var networkObject = runner.Spawn(catalog.DroppedItemPrefab, position, rotation);
            var droppedItem = networkObject != null ? networkObject.GetComponent<NetworkDroppedItem>() : null;
            if (droppedItem == null) return false;
            droppedItem.InitializeItem(itemIndex);
            return true;
        }

        public override void Spawned()
        {
            _catalog = Resources.Load<NetworkItemCatalog>("NetworkItemCatalog");
            ApplyNetworkState();
            ApplyClaim();
        }

        public override void Render()
        {
            ApplyNetworkState();
            ApplyClaim();
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || !NetworkPicked || NetworkClaimComplete || NetworkClaimedPlayer <= 0) return;
            foreach (var player in Runner.ActivePlayers)
                if (player.PlayerId == NetworkClaimedPlayer) return;
            ReleaseClaim();
        }

        public void InitializeItem(int itemIndex)
        {
            if (HasStateAuthority) NetworkItemIndex = itemIndex;
            else RPC_SetItemIndex(itemIndex);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SetItemIndex(int itemIndex)
        {
            if (_catalog != null && _catalog.GetItem(itemIndex) != null) NetworkItemIndex = itemIndex;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestPickup(int playerId) => TryClaim(playerId);

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_AcknowledgePickup(int playerId, int sequence, bool received)
        {
            CompleteClaim(playerId, sequence, received);
        }

        private void TryClaim(int playerId)
        {
            if (!HasStateAuthority || NetworkPicked || playerId <= 0) return;
            var present = false;
            foreach (var player in Runner.ActivePlayers)
                if (player.PlayerId == playerId) { present = true; break; }
            if (!present) return;
            NetworkClaimedPlayer = playerId;
            NetworkClaimSequence++;
            NetworkClaimComplete = false;
            NetworkPicked = true;
            ApplyNetworkState();
            ApplyClaim();
        }

        private void ApplyClaim()
        {
            if (Runner == null || NetworkClaimSequence == 0 || NetworkClaimSequence == _processedClaimSequence ||
                NetworkClaimedPlayer != Runner.LocalPlayer.PlayerId || _item == null) return;
            var playerObject = Runner.GetPlayerObject(Runner.LocalPlayer);
            if (playerObject == null) return;
            _processedClaimSequence = NetworkClaimSequence;
            var inventory = playerObject.GetComponent<PlayerInventory>();
            var received = inventory != null && inventory.TryAdd(_item);
            if (HasQaFlag("-ucPickTest"))
                Debug.Log($"[Fusion QA] Reclamación de {_item.DisplayName}: secuencia={NetworkClaimSequence}, concedida={received}, ranura0={inventory?.GetItem(0)?.DisplayName ?? "vacía"}.");
            if (received) playerObject.GetComponent<PlayerAudioController>()?.PlayPickupCue();
            else inventory?.ShowMessage("Inventario lleno");
            if (HasStateAuthority) CompleteClaim(Runner.LocalPlayer.PlayerId, NetworkClaimSequence, received);
            else RPC_AcknowledgePickup(Runner.LocalPlayer.PlayerId, NetworkClaimSequence, received);
        }

        private void CompleteClaim(int playerId, int sequence, bool received)
        {
            if (!HasStateAuthority || !NetworkPicked || NetworkClaimComplete ||
                NetworkClaimedPlayer != playerId || NetworkClaimSequence != sequence) return;
            if (received) NetworkClaimComplete = true;
            else ReleaseClaim();
        }

        private void ReleaseClaim()
        {
            NetworkPicked = false;
            NetworkClaimedPlayer = 0;
            NetworkClaimComplete = false;
        }

        private void ApplyNetworkState()
        {
            if (_catalog == null) _catalog = Resources.Load<NetworkItemCatalog>("NetworkItemCatalog");
            if (_catalog != null && _renderedItemIndex != NetworkItemIndex)
            {
                _renderedItemIndex = NetworkItemIndex;
                _item = _catalog.GetItem(_renderedItemIndex);
                BuildVisual();
                if (_item != null)
                {
                    if (HasQaFlag("-ucDropTest") || HasQaFlag("-ucPickTest"))
                        Debug.Log($"[Fusion QA] Objeto de red visible: {_item.DisplayName}, índice={_renderedItemIndex}.");
                    NetworkItemSpawned?.Invoke(this);
                }
            }
            if (_renderedPicked == NetworkPicked) return;
            _renderedPicked = NetworkPicked;
            if (_renderedPicked && (HasQaFlag("-ucDropTest") || HasQaFlag("-ucPickTest")))
                Debug.Log($"[Fusion QA] Objeto de red marcado como recogido: {_item?.DisplayName ?? "desconocido"}.");
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
                if (renderer.transform != transform) renderer.enabled = !_renderedPicked;
            foreach (var collider in GetComponentsInChildren<Collider>(true)) collider.enabled = !_renderedPicked;
        }

        private void BuildVisual()
        {
            for (var index = transform.childCount - 1; index >= 0; index--)
                Destroy(transform.GetChild(index).gameObject);
            if (_item == null) return;
            var visual = ItemVisualFactory.CreateVisual(_item, transform, 0.4f);
            if (visual == null) return;
            var bounds = ItemVisualFactory.GetVisualBounds(visual);
            gameObject.layer = LayerMask.NameToLayer("LooseItems");
            var collider = GetComponent<BoxCollider>();
            if (collider == null) collider = gameObject.AddComponent<BoxCollider>();
            collider.center = transform.InverseTransformPoint(bounds.center);
            var localSize = transform.InverseTransformVector(bounds.size);
            collider.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
            collider.enabled = !_renderedPicked;
        }

        public bool Interact(GameObject interactor)
        {
            if (_item == null || NetworkPicked || interactor == null) return false;
            var avatar = interactor.GetComponent<NetworkPlayerAvatar>();
            if (avatar == null || !avatar.IsLocalPlayer || Runner == null) return false;
            if (HasStateAuthority) TryClaim(Runner.LocalPlayer.PlayerId);
            else RPC_RequestPickup(Runner.LocalPlayer.PlayerId);
            return true;
        }

        private static bool HasQaFlag(string flag)
        {
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length; index++)
                if (string.Equals(arguments[index], flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
