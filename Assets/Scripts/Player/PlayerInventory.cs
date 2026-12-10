using System;
using System.Collections.Generic;
using UnityEngine;
namespace UltimaCinta.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerInventory : MonoBehaviour
    {
        [SerializeField, Min(1)] private int capacity = 3;
        [SerializeField, Min(0.1f)] private float notificationDurationSeconds = 2.5f;
        private UltimaCinta.Data.InventoryItem[] _items;
        private readonly HashSet<UltimaCinta.Data.InventoryItem> _collectedItems = new();
        public IReadOnlyCollection<UltimaCinta.Data.InventoryItem> CollectedItems => _collectedItems;
        public bool HasCollected(UltimaCinta.Data.InventoryItem item) => _collectedItems.Contains(item);
        private string _notification;
        private float _notificationExpiresAt;
        private Transform _heldProp;
        public event Action<int, UltimaCinta.Data.InventoryItem> SlotChanged;
        public event Action<bool> CamcorderChanged;
        public int SelectedSlot { get; private set; }
        public int Capacity => capacity;
        public bool HasCamcorder => true;
        public bool HasJournal => _hasFieldJournal || ContainsItem("diario") || ContainsItem("journal");
        private bool _hasFieldJournal;
        private void Awake() { _items = new UltimaCinta.Data.InventoryItem[Mathf.Max(1, capacity)]; }
        private void Start()
        {
            var van = FindAnyObjectByType<UltimaCinta.Interaction.VanSupplyInteractable>();
            _hasFieldJournal = van != null && van.UsesSharedStock;
            RefreshHeldProp();
        }
        private void OnGUI()
        {
            const float left = 24f;
            const float width = 180f;
            var staminaY = Screen.height - 96f;
            var barY = Screen.height - 70f;
            var toolsY = Screen.height - 38f;
            if (TryGetComponent<StaminaResource>(out var stamina))
            {
                GUI.Label(new Rect(left, staminaY, width, 22f), "STAMINA");
                GUI.color = new Color(0f, 0f, 0f, 0.75f);
                GUI.Box(new Rect(left, barY, width, 16f), GUIContent.none);
                GUI.color = new Color(0.25f, 0.9f, 0.4f, 1f);
                GUI.Box(new Rect(left + 2f, barY + 2f, (width - 4f) * stamina.NormalizedValue, 12f), GUIContent.none);
                GUI.color = Color.white;
            }
            var tools = $"TOOLS [1] {GetItem(0)?.Label ?? "Vacío"}  [2] {GetItem(1)?.Label ?? "Vacío"}  [3] {GetItem(2)?.Label ?? "Vacío"}  |  {(HasCamcorder ? "CAMCORDER" : "SIN CAMCORDER")}  [Q] Usar [G] Soltar";
            GUI.Label(new Rect(left, toolsY, Screen.width - left * 2f, 24f), tools);
            if (!string.IsNullOrEmpty(_notification) && Time.unscaledTime < _notificationExpiresAt)
            {
                UltimaCinta.UI.FieldMessage.Draw(_notification, .4f);
            }
        }
        public UltimaCinta.Data.InventoryItem GetItem(int slot) => _items != null && slot >= 0 && slot < _items.Length ? _items[slot] : null;
        public bool TryAdd(UltimaCinta.Data.InventoryItem item)
        {
            if (item == null || _items == null) return false;
            if (string.Equals(item.DisplayName, "camcorder", StringComparison.OrdinalIgnoreCase))
            {
                ShowMessage("Ya llevas la cámara personal.");
                return false;
            }
            for (var i = 0; i < _items.Length; i++)
                if (_items[i] == null)
                {
                    _items[i] = item;
                    _collectedItems.Add(item);
                    if (item.IsProgressionKey) ShowMessage(item.Label + " recogida. " + item.KeyInstruction);
                    SlotChanged?.Invoke(i, item);
                    if (i == SelectedSlot) RefreshHeldProp();
                    return true;
                }
            return false;
        }

        public bool Equip(UltimaCinta.Data.InventoryItem item, int slot)
        {
            if (item == null || _items == null || slot < 0 || slot >= _items.Length) return false;
            var existingSlot = -1;
            for (var index = 0; index < _items.Length; index++)
                if (_items[index] != null && string.Equals(_items[index].DisplayName, item.DisplayName, StringComparison.OrdinalIgnoreCase))
                { existingSlot = index; break; }
            if (existingSlot == slot) return true;

            var displaced = _items[slot];
            _items[slot] = item;
            if (existingSlot >= 0) _items[existingSlot] = displaced;
            SlotChanged?.Invoke(slot, item);
            if (existingSlot >= 0) SlotChanged?.Invoke(existingSlot, displaced);
            if (slot == SelectedSlot || existingSlot == SelectedSlot) RefreshHeldProp();
            return true;
        }

        public bool ContainsItem(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName) || _items == null) return false;
            foreach (var item in _items)
                if (item != null && string.Equals(item.DisplayName, displayName, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
        public bool TryRemove(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || _items == null) return false;
            for (var i = 0; i < _items.Length; i++)
            {
                if (_items[i] == null || !string.Equals(_items[i].DisplayName, itemId, StringComparison.Ordinal)) continue;
                _items[i] = null;
                SlotChanged?.Invoke(i, null);
                if (i == SelectedSlot) RefreshHeldProp();
                return true;
            }
            return false;
        }
        public void ShowMessage(string message)
        {
            _notification = message;
            _notificationExpiresAt = Time.unscaledTime + notificationDurationSeconds;
        }
        public void Select(int slot) { if (slot >= 0 && slot < capacity) { SelectedSlot = slot; RefreshHeldProp(); } }

        public bool DropSelected()
        {
            var item = GetItem(SelectedSlot);
            if (item == null) { ShowMessage("No hay ningún objeto en esta ranura"); return false; }
            if (!UltimaCinta.Interaction.DroppedItemSpawner.Spawn(item, transform))
            {
                ShowMessage("No se pudo soltar el objeto");
                return false;
            }
            _items[SelectedSlot] = null;
            SlotChanged?.Invoke(SelectedSlot, null);
            RefreshHeldProp();
            ShowMessage($"Soltaste {item.DisplayName}");
            return true;
        }

        public bool UseSelected()
        {
            if (GetItem(SelectedSlot)?.DisplayName == "Agua bendita")
            {
                var match = FindAnyObjectByType<UltimaCinta.Ghost.GhostWorldController>();
                return match && match.PlaceWater(gameObject, SelectedSlot);
            }
            if (UltimaCinta.Ghost.GhostWorldController.IsWard(GetItem(SelectedSlot)?.DisplayName))
            {
                var world = FindAnyObjectByType<UltimaCinta.Ghost.GhostWorldController>();
                if (world && world.Possessed && !world.LocalHunter) { world.UseWard(SelectedSlot); return true; }
            }
            var station = GetComponent<UltimaCinta.Interaction.PlayerInteractionController>()?.TargetStation;
            if (station) return station.Interact(gameObject);
            var item = GetItem(SelectedSlot);
            if (item == null) { ShowMessage("No hay ningún objeto en esta ranura"); return false; }
            var used = item.Kind switch
            {
                UltimaCinta.Data.InventoryItemKind.SanityPills when TryGetComponent<UltimaCinta.Ghost.SanityController>(out var sanity)
                    => sanity.RestoreFromPills(),
                UltimaCinta.Data.InventoryItemKind.CameraBattery when TryGetComponent<UltimaCinta.CameraSystem.CameraResourceController>(out var camera)
                    => camera.RestoreBattery(),
                UltimaCinta.Data.InventoryItemKind.CameraTape when TryGetComponent<UltimaCinta.CameraSystem.CameraResourceController>(out var recorder)
                    => recorder.ReplaceTape(),
                _ => false
            };
            if (!used) { ShowMessage("No puedes usar este objeto ahora"); return false; }
            _items[SelectedSlot] = null;
            SlotChanged?.Invoke(SelectedSlot, null);
            RefreshHeldProp();
            ShowMessage($"Usaste {item.DisplayName}");
            return true;
        }

        private void RefreshHeldProp()
        {
            if (_heldProp != null) Destroy(_heldProp.gameObject);
            _heldProp = null;
            var cameraTransform = GetComponentInChildren<Camera>()?.transform;
            var item = GetItem(SelectedSlot);
            if (cameraTransform == null || item == null || item.IsProgressionKey) return;

            var prop = new GameObject($"ObjetoEnMano_{item.DisplayName}");
            prop.name = $"ObjetoEnMano_{item.DisplayName}";
            prop.transform.SetParent(cameraTransform, false);
            prop.transform.localPosition = new Vector3(0.32f, -0.28f, 0.55f);
            prop.transform.localRotation = Quaternion.Euler(15f, 20f, 0f);
            var visual = UltimaCinta.Interaction.ItemVisualFactory.CreateVisual(item, prop.transform, 0.24f);
            if (visual == null) { Destroy(prop); return; }
            _heldProp = prop.transform;
        }
    }
}
