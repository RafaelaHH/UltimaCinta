using System;
using UltimaCinta.Data;
using UnityEngine;
namespace UltimaCinta.CameraSystem
{
    [DisallowMultipleComponent]
    public sealed class CameraResourceController : MonoBehaviour, ICameraResource
    {
        [SerializeField] private GameConfig gameConfig;
        [SerializeField] private Camera playerCamera;
        private float _batteryMinutes, _tapeMinutes, _zoom = 1f;
        private UltimaCinta.Player.PlayerInventory _inventory;
        private bool _nightVision, _powered;
        public event Action ResourcesChanged;
        public float BatteryNormalized => gameConfig == null || gameConfig.BatteryDurationMinutes <= 0 ? 0 : _batteryMinutes / gameConfig.BatteryDurationMinutes;
        public float TapeNormalized => gameConfig == null || gameConfig.TapeDurationMinutes <= 0 ? 0 : _tapeMinutes / gameConfig.TapeDurationMinutes;
        public float WarningThreshold => gameConfig != null ? gameConfig.CameraLowResourceThreshold : 0.2f;
        private bool recordingRequested;
        public bool IsRecording => IsPowered && recordingRequested;
        public float RecordedTime { get; private set; }
        public void ToggleRecording()
        {
            if (!_powered) return;
            recordingRequested = !recordingRequested;
            ResourcesChanged?.Invoke();
        }
        public bool TryGetViewPosition(out Vector3 position)
        {
            position = playerCamera ? playerCamera.transform.position : default;
            return playerCamera && IsRecording;
        }
        public bool IsPowered => _powered;
        public bool BatteryDepleted => _inventory && _inventory.HasCamcorder && _batteryMinutes <= 0f;
        public float CurrentFieldOfView => playerCamera != null ? playerCamera.fieldOfView : gameConfig.CameraFieldOfView;
        public bool NightVisionEnabled => _nightVision;
        private NightClock _partyClock;
        private Vector3 Party => _partyClock ? _partyClock.PartyFactors : Vector3.one;

        private void Awake()
        {
            _partyClock = FindAnyObjectByType<NightClock>(FindObjectsInactive.Include);
            if (gameConfig == null) gameConfig = Resources.Load<GameConfig>("GameConfig");
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            _inventory = GetComponent<UltimaCinta.Player.PlayerInventory>();
            if (_inventory != null)
            {
                _powered = _inventory.HasCamcorder;
                _inventory.CamcorderChanged += OnCamcorderChanged;
            }
            if (gameConfig != null) { _batteryMinutes = gameConfig.BatteryDurationMinutes; _tapeMinutes = gameConfig.TapeDurationMinutes; }
            ApplyZoom();
        }
        private void OnDestroy() { if (_inventory != null) _inventory.CamcorderChanged -= OnCamcorderChanged; }
        private void OnCamcorderChanged(bool available) { _powered = available; if (!available) _nightVision = false; ResourcesChanged?.Invoke(); }
        public void ToggleNightVision() { if (!_powered) return; _nightVision = !_nightVision; ResourcesChanged?.Invoke(); }
        public void SetZoom(float inputDelta)
        {
            if (!_powered || gameConfig == null || Mathf.Approximately(inputDelta, 0f)) return;
            _zoom = Mathf.Clamp(_zoom + inputDelta * gameConfig.CameraZoomSensitivity, 1f, gameConfig.CameraMaximumZoom);
            ApplyZoom();
        }
        public void Tick(float deltaTime)
        {
            if (!_powered || gameConfig == null) return;
            var drainMultiplier = _nightVision ? gameConfig.NightVisionBatteryMultiplier : 1f;
            _batteryMinutes = Mathf.Max(0f, _batteryMinutes - deltaTime / 60f * drainMultiplier / Party.y);
            if (IsRecording)
            {
                RecordedTime += deltaTime;
                _tapeMinutes = Mathf.Max(0f, _tapeMinutes - deltaTime / 60f / Party.y);
            }
            if (_batteryMinutes <= 0f || _tapeMinutes <= 0f) { _powered = false; _nightVision = false; }
            ResourcesChanged?.Invoke();
        }
        public void DebugSetBatteryNormalized(float normalized)
        {
            if (gameConfig == null) return;
            _batteryMinutes = gameConfig.BatteryDurationMinutes * Mathf.Clamp01(normalized);
            _powered = _inventory && _inventory.HasCamcorder && _batteryMinutes > 0f && _tapeMinutes > 0f;
            if (!_powered) _nightVision = false;
            ResourcesChanged?.Invoke();
        }
        public void DebugSetTapeNormalized(float normalized)
        {
            if (gameConfig == null) return;
            _tapeMinutes = gameConfig.TapeDurationMinutes * Mathf.Clamp01(normalized);
            ResourcesChanged?.Invoke();
        }
        public void DebugRestoreResources()
        {
            if (gameConfig == null) return;
            _batteryMinutes = gameConfig.BatteryDurationMinutes;
            _tapeMinutes = gameConfig.TapeDurationMinutes;
            _nightVision = false;
            _powered = true;
            ResourcesChanged?.Invoke();
        }
        public void DrainBatteryForGhost(float seconds)
        {
            if (gameConfig == null || seconds <= 0f || !_powered) return;
            _batteryMinutes = Mathf.Max(0f, _batteryMinutes - seconds / 60f);
            if (_batteryMinutes <= 0f) { _powered = false; _nightVision = false; }
            ResourcesChanged?.Invoke();
        }
        public bool RestoreBattery()
        {
            if (gameConfig == null || _inventory == null || !_inventory.HasCamcorder ||
                _batteryMinutes >= gameConfig.BatteryDurationMinutes) return false;
            _batteryMinutes = Mathf.Min(gameConfig.BatteryDurationMinutes,
                _batteryMinutes + gameConfig.BatteryDurationMinutes * gameConfig.CameraBatteryRefillFraction);
            _powered = _batteryMinutes > 0f && _tapeMinutes > 0f;
            ResourcesChanged?.Invoke();
            return true;
        }
        public bool ReplaceTape()
        {
            if (gameConfig == null || _inventory == null || !_inventory.HasCamcorder ||
                _tapeMinutes >= gameConfig.TapeDurationMinutes) return false;
            _tapeMinutes = gameConfig.TapeDurationMinutes;
            _powered = _batteryMinutes > 0f && _tapeMinutes > 0f;
            ResourcesChanged?.Invoke();
            return true;
        }
        private void ApplyZoom() { if (playerCamera != null && gameConfig != null) playerCamera.fieldOfView = gameConfig.CameraFieldOfView / _zoom; }
    }
}





