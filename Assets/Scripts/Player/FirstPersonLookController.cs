using UltimaCinta.Data;
using UltimaCinta.UI;
using UnityEngine;

namespace UltimaCinta.Player
{
    [DisallowMultipleComponent]
    public sealed class FirstPersonLookController : MonoBehaviour
    {
        [SerializeField] private GameConfig gameConfig;
        [SerializeField] private Transform viewPivot;
        [SerializeField] private PlayerInputReader inputReader;
        private float _pitch;
        private float _standingViewHeight;
        private bool _temporaryLookLimit;
        private float _temporaryYawCenter;
        private float _temporaryYawOffset;
        private float _temporaryYawRange;
        private float _savedPitch;
        private float _temporaryPitchCenter;
        private float _temporaryPitchRange;
        private bool _simulateInNetwork;
        private float _pendingYaw;

        public void UseNetworkSimulation() => _simulateInNetwork = true;

        public void ApplyNetworkYaw()
        {
            if (isActiveAndEnabled) ApplyYaw(_pendingYaw);
            _pendingYaw = 0f;
        }

        private void OnDisable() => _pendingYaw = 0f;

        private void Awake()
        {
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (viewPivot != null)
            {
                _standingViewHeight = viewPivot.localPosition.y;
            }
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            if (gameConfig == null || inputReader == null || viewPivot == null)
            {
                return;
            }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (inputReader.DemoHold) return;
#endif
            var look = inputReader.LookDelta * gameConfig.LookSensitivity *
                GameSettingsStore.LookSensitivity(gameConfig);
            if (_simulateInNetwork) _pendingYaw += look.x;
            else ApplyYaw(look.x);

            _pitch = _temporaryLookLimit
                ? Mathf.Clamp(_pitch - look.y, _temporaryPitchCenter - _temporaryPitchRange, _temporaryPitchCenter + _temporaryPitchRange)
                : Mathf.Clamp(_pitch - look.y, -89f, 89f);
            viewPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void ApplyYaw(float delta)
        {
            if (!_temporaryLookLimit)
            {
                transform.Rotate(Vector3.up, delta, Space.Self);
                return;
            }

            _temporaryYawOffset = Mathf.Clamp(_temporaryYawOffset + delta, -_temporaryYawRange, _temporaryYawRange);
            var yaw = transform.eulerAngles;
            yaw.y = _temporaryYawCenter + _temporaryYawOffset;
            transform.eulerAngles = yaw;
        }

        public float StandingViewHeight => _standingViewHeight;

        public void BeginTemporaryLookLimit(float degrees)
        {
            _temporaryLookLimit = true;
            _temporaryYawCenter = transform.eulerAngles.y;
            _temporaryYawOffset = 0f;
            _temporaryYawRange = Mathf.Abs(degrees);
            _savedPitch = _pitch;
            _pitch = _temporaryPitchCenter = 0f;
            _temporaryPitchRange = 0f;
            if (viewPivot) viewPivot.localRotation = Quaternion.identity;
        }

        public void EndTemporaryLookLimit()
        {
            if (_temporaryLookLimit)
            {
                _pitch = _savedPitch;
                if (viewPivot != null) viewPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
            _temporaryLookLimit = false;
        }
    }
}
