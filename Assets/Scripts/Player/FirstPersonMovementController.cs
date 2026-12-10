using UltimaCinta.Data;
using UnityEngine;

namespace UltimaCinta.Player
{
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class FirstPersonMovementController : MonoBehaviour
    {
        [SerializeField] private GameConfig gameConfig;
        [SerializeField] private Transform viewPivot;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private StaminaResource stamina;
        private CharacterController _characterController;
        private float _verticalVelocity;
        private Vector3 _groundVelocity;
        public const byte CrouchedIdle = 6;
        public byte MovementState { get; private set; }
        private float _targetHeight;
        private float _standingViewHeight;
        private bool _simulateInNetwork;

        public void UseNetworkSimulation() => _simulateInNetwork = true;

        private void OnDisable()
        {
            _groundVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            MovementState = 0;
        }

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _characterController.excludeLayers |= LayerMask.GetMask("LooseItems");
            _targetHeight = _characterController.height;
            if (viewPivot != null) _standingViewHeight = viewPivot.localPosition.y;
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (stamina == null) stamina = GetComponent<StaminaResource>();
        }

        private void Update()
        {
            if (!_simulateInNetwork) Simulate(Time.deltaTime);
        }

        internal float TravelFactor { get; set; } = 1f;
        public byte Simulate(float deltaTime)
        {
            if (inputReader == null) return MovementState = 0;
            return Simulate(deltaTime, inputReader.Move, inputReader.SprintHeld, inputReader.CrouchHeld);
        }

        public byte Simulate(float deltaTime, Vector2 move, bool sprintHeld, bool crouchHeld)
        {
            if (!isActiveAndEnabled || gameConfig == null || !_characterController.enabled)
            {
                _groundVelocity = Vector3.zero;
                return MovementState = 0;
            }
            if (deltaTime <= 0f) return MovementState;

            UpdateCrouch(deltaTime, crouchHeld);
            var input = Vector2.ClampMagnitude(move, 1f);
            var direction = transform.forward * input.y + transform.right * input.x;
            var moving = input.sqrMagnitude > 0.01f;
            var sprinting = moving && !crouchHeld && sprintHeld &&
                stamina != null && stamina.TryDrain(deltaTime);
            if (!sprinting && stamina != null)
            {
                stamina.Recover(deltaTime);
            }

            var speed = crouchHeld ? gameConfig.CrouchSpeed :
                sprinting ? gameConfig.SprintSpeed : gameConfig.WalkSpeed;
            if (_characterController.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = 0f;
            }

            _verticalVelocity += gameConfig.PlayerGravity * deltaTime;
            var targetVelocity = moving ? direction * (speed * TravelFactor) : Vector3.zero;
            var slowing = Vector3.Dot(_groundVelocity, targetVelocity - _groundVelocity) < 0f;
            _groundVelocity = Vector3.MoveTowards(_groundVelocity, targetVelocity,
                (slowing ? gameConfig.MovementBraking : gameConfig.MovementAcceleration) * deltaTime);
            var velocity = _groundVelocity;
            velocity.y = _verticalVelocity;
            var before = transform.position;
            _characterController.Move(velocity * deltaTime);
            var displacement = transform.position - before;
            displacement.y = 0f;
            bool stepped = displacement.sqrMagnitude > 0.01f * deltaTime * deltaTime;
            if (crouchHeld) return MovementState = stepped ? (byte)3 : CrouchedIdle;
            return MovementState = !stepped ? (byte)0 : sprinting ? (byte)2 : (byte)1;
        }

        private void UpdateCrouch(float deltaTime, bool crouchHeld)
        {
            _targetHeight = crouchHeld ? gameConfig.CrouchedHeight : gameConfig.StandingHeight;
            _characterController.height = Mathf.MoveTowards(
                _characterController.height,
                _targetHeight,
                gameConfig.CrouchTransitionSpeed * deltaTime);
            _characterController.center = new Vector3(0f, _characterController.height * 0.5f, 0f);
            if (viewPivot != null)
            {
                var desiredCameraHeight = gameConfig.StandingHeight > 0f
                    ? _standingViewHeight * _characterController.height / gameConfig.StandingHeight
                    : 0f;
                var position = viewPivot.localPosition;
                position.y = desiredCameraHeight;
                viewPivot.localPosition = position;
            }
        }
    }
}


