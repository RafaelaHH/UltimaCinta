using UnityEngine;
using UltimaCinta.Data;

namespace UltimaCinta.Ghost
{
    [DisallowMultipleComponent]
    public sealed class GhostSpectatorController : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private GameConfig gameConfig;
        private void Awake() { if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>(); }
        public void SetGameConfig(GameConfig config) => gameConfig = config;
        private float pitch, yaw;
        private GhostIndoorMap _house;
        private void OnEnable()
        {
            if (!playerCamera) return;
            _house = new GhostIndoorMap(gameObject.scene);
            yaw = playerCamera.transform.eulerAngles.y;
            pitch = Mathf.DeltaAngle(0f, playerCamera.transform.eulerAngles.x);
            playerCamera.cullingMask &= ~LayerMask.GetMask("Ghost");
        }
        private void OnGUI()
        {
            GUI.Box(new Rect(Screen.width * .5f - 210f, 20f, 420f, 34f), "ESPÍRITU   ·   WASD moverse   ·   Ratón mirar");
        }
        private void LateUpdate()
        {
            if (!playerCamera || !gameConfig || Cursor.lockState != CursorLockMode.Locked || Time.timeScale <= 0f) return;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (keyboard == null || mouse == null) return;
            var delta = mouse.delta.ReadValue() * .1f * UltimaCinta.UI.GameSettingsStore.LookSensitivity(gameConfig);
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -85f, 85f);
            var eye = playerCamera.transform;
            eye.rotation = Quaternion.Euler(pitch, yaw, 0f);
            var direction = new Vector3(keyboard.dKey.ReadValue() - keyboard.aKey.ReadValue(), 0f,
                keyboard.wKey.ReadValue() - keyboard.sKey.ReadValue());
            var step = eye.rotation * Vector3.ClampMagnitude(direction, 1f) * (gameConfig.WalkSpeed * Time.deltaTime);
            if (_house.Contains(eye.position + step)) eye.position += step;
            if (mouse.leftButton.wasPressedThisFrame) BlinkLookedAtLight();
        }
        private void BlinkLookedAtLight()
        {
            if (playerCamera == null || gameConfig == null || !Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out var hit, gameConfig.SpectatorLightRange)) return;
            var light = hit.collider.GetComponentInParent<Light>();
            if (light != null) light.enabled = !light.enabled;
        }
    }
}
