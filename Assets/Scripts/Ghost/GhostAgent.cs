using System;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using UnityEngine;
using UnityEngine.AI;
using UltimaCinta.Data;

namespace UltimaCinta.Ghost
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class GhostAgent : NetworkBehaviour
    {
        private const float MaximumGhostSpeed = 6.5f;
        private const float MinimumTeleportDistance = 8f;
        private const float MaximumTeleportDistance = 14f;
        private const float KillRetrySeconds = 1.5f;

        [SerializeField] private NavMeshAgent navigation;
        [Networked] private byte NetworkState { get; set; }
        [Networked] private float NetworkStateTimer { get; set; }
        [Networked] private float NetworkWanderTimer { get; set; }
        [Networked] private float NetworkHuntCooldown { get; set; }
        [Networked] private float NetworkPlayerScanTimer { get; set; }
        [Networked] private float NetworkBehaviorTickTimer { get; set; }
        [Networked] private float NetworkActiveHuntDuration { get; set; }
        [Networked] private float NetworkHuntDurationMultiplier { get; set; }
        [Networked] private float NetworkSessionTimer { get; set; }
        [Networked] private float NetworkRestDuration { get; set; }
        [Networked] private NetworkBool NetworkHasHunted { get; set; }
        [Networked] private NetworkBool NetworkRitualHunt { get; set; }
        [Networked] private NetworkBool NetworkBlackout { get; set; }
        [Networked] private Vector3 NetworkPosition { get; set; }
        [Networked] private float NetworkYaw { get; set; }
        [Networked] private Vector3 NetworkLastSeen { get; set; }
        [Networked] private float NetworkSearchRemaining { get; set; }
        [Networked] private float NetworkAttackProgress { get; set; }
        [Networked] private NetworkBool NetworkPhasing { get; set; }
        [Networked] private Vector3 NetworkPhaseOrigin { get; set; }
        private GhostType _type;
        private GameConfig _config;
        private Transform[] _players = Array.Empty<Transform>();
        private UltimaCinta.CameraSystem.CameraResourceController[] _cameraResources = Array.Empty<UltimaCinta.CameraSystem.CameraResourceController>();
        private SanityController[] _sanityControllers = Array.Empty<SanityController>();
        private UltimaCinta.Player.PlayerInventory[] _inventories = Array.Empty<UltimaCinta.Player.PlayerInventory>();
        private UltimaCinta.Player.NetworkPlayerAvatar[] _networkAvatars = Array.Empty<UltimaCinta.Player.NetworkPlayerAvatar>();
        private UltimaCinta.Interaction.VanSupplyInteractable _van;
        private UltimaCinta.Interaction.HideoutInteractable[] _hideouts = Array.Empty<UltimaCinta.Interaction.HideoutInteractable>();
        private float _aggression;
        private float _stateTimer;
        private float _wanderTimer;
        private float _huntCooldown;
        private float _playerScanTimer;
        private float _behaviorTickTimer;
        private float _activeHuntDuration;
        private float _huntDurationMultiplier = 1f;
        private float _sessionTimer;
        private float _restDuration;
        private float _speedScale = 1f;
        private bool _enraged;
        private float _enragedScale = 1f;
        private float _currentSpeed;
        private Light[] _lights = Array.Empty<Light>();
        private bool[] _lightStates = Array.Empty<bool>();
        private bool _blackoutApplied;
        private UltimaCinta.Interaction.DoorInteractable[] _doors = Array.Empty<UltimaCinta.Interaction.DoorInteractable>();
        private Vector3 _homePosition;
        private bool _isInitialized;
        private bool _networkStarted;
        private bool _lastStateAuthority;
        private bool _syncTransformManually;
        private bool _phasing;
        private Vector3 _phaseOrigin;
        private Vector3 _lastSeen;
        private float _searchRemaining;
        private Vector3 _heardPosition;
        private float _heardUntil;
        private GhostIndoorMap _indoorMap;
        private NavMeshPath _path;
        private readonly Vector3[] _pathCorners = new Vector3[64];
        private GhostState _localState = GhostState.Wandering;
        private GhostState _renderedState;
        private float _localInterference;
        private bool _navigationWarningLogged;
        private bool _pathLogged;
        private bool _hasHunted;
        private bool _ritualHunt;
        private float _nextPathTime;
        private float _nextDoorSlam;
        private float _nextKillTime;
        private NightClock _clock;
        private Transform _attackTarget;
        private float _attackContact;
        private readonly RaycastHit[] _attackObstructions = new RaycastHit[16];
        private float _nextSearchTime;
        private readonly Collider[] _nearbyObjectBuffer = new Collider[32];

        public GhostType Type => _type;
        private bool NetworkReady => _networkStarted && StateBufferIsValid;
        public GhostState State => NetworkReady ? (GhostState)NetworkState : _localState;
        public float Interference => _localInterference;
        public bool IsInitialized => _isInitialized;
        public float AttackProgress => NetworkReady ? NetworkAttackProgress :
            (_config != null ? Mathf.Clamp01(_attackContact / Mathf.Max(0.01f, _config.GhostAttackContactSeconds)) : 0f);
        public bool IsSearching
        {
            get
            {
                var remaining = NetworkReady ? NetworkSearchRemaining : _searchRemaining;
                return _config != null && State == GhostState.Hunting && remaining > 0f &&
                    remaining < _config.Atmosphere.GhostSearchSeconds - 0.01f;
            }
        }
        public event Action<GhostAgent, Transform> PlayerKilled;
        public event Action<GhostAgent, GhostState> StateChanged;
        public event Action<GhostEvidence> EvidenceProduced;

        public void Initialize(GhostType type, GameConfig config, GhostRoomMarker favoriteRoom, float aggression)
        {
            if (_isInitialized && _type == type && _config == config && Mathf.Approximately(_aggression, aggression)) return;
            _type = type;
            _config = config;
            _indoorMap ??= FindAnyObjectByType<GhostWorldController>()?.IndoorMap ?? new GhostIndoorMap(gameObject.scene);
            _path ??= new NavMeshPath();
            _aggression = Mathf.Clamp01(aggression);
            _homePosition = favoriteRoom != null ? favoriteRoom.transform.position : transform.position;
            if (navigation == null) navigation = GetComponent<NavMeshAgent>();
            if (navigation != null)
            {
                navigation.acceleration = Mathf.Max(navigation.acceleration, 16f);
                navigation.angularSpeed = Mathf.Max(navigation.angularSpeed, 360f);
                navigation.stoppingDistance = 0.3f;
            }
            _isInitialized = true;
            ApplySpeed();
            if (GhostSessionDraw.QaEnabled)
                Debug.Log($"[V2-04 QA] IA lista: {_type.DisplayName}; sala={favoriteRoom?.RoomName ?? "sin sala"}; agresividad={_aggression:0.00}; velocidad={_currentSpeed:0.00}.", this);
            _lights = CollectLights();
            _lightStates = new bool[_lights.Length];
            _doors = FindObjectsByType<UltimaCinta.Interaction.DoorInteractable>(FindObjectsSortMode.None);
            if (!_networkStarted || HasStateAuthority)
            {
                ChangeState(GhostState.Wandering);
                ProduceEvidence(GhostEvidence.Apparition);
            }
        }

        public override void Spawned()
        {
            _networkStarted = true;
            _lastStateAuthority = HasStateAuthority;
            // Si el prefab no trae NetworkTransform, sincronizamos la posición nosotros.
            _syncTransformManually = GetComponent("NetworkTransform") == null;
            if (HasStateAuthority && _isInitialized)
            {
                NetworkState = (byte)_localState;
                StoreNetworkTimers();
            }
            if (HasStateAuthority && _syncTransformManually)
            {
                NetworkPosition = transform.position;
                NetworkYaw = transform.eulerAngles.y;
            }
            if (navigation != null) navigation.enabled = HasStateAuthority;
            _renderedState = State;
            FindFirstObjectByType<GhostWorldController>()?.RegisterAgent(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            ApplyBlackout(false);
            _networkStarted = false;
        }

        public override void FixedUpdateNetwork()
        {
            if (!NetworkReady) return;
            var hasAuthority = HasStateAuthority;
            if (hasAuthority != _lastStateAuthority)
            {
                _lastStateAuthority = hasAuthority;
                Debug.Log($"[Fusion] Autoridad de IA transferida: activa={hasAuthority}.", this);
                if (navigation != null) navigation.enabled = false;
                if (hasAuthority)
                {
                    RestoreNetworkTimers();
                    if (_phasing) StopPhasing();
                    else if (navigation != null) navigation.enabled = true;
                }
            }
            if (!hasAuthority) return;
            Tick(Runner.DeltaTime);
            StoreNetworkTimers();
            if (_syncTransformManually)
            {
                NetworkPosition = transform.position;
                NetworkYaw = transform.eulerAngles.y;
            }
        }

        private void StoreNetworkTimers()
        {
            NetworkStateTimer = _stateTimer;
            NetworkWanderTimer = _wanderTimer;
            NetworkHuntCooldown = _huntCooldown;
            NetworkPlayerScanTimer = _playerScanTimer;
            NetworkBehaviorTickTimer = _behaviorTickTimer;
            NetworkActiveHuntDuration = _activeHuntDuration;
            NetworkHuntDurationMultiplier = _huntDurationMultiplier;
            NetworkSessionTimer = _sessionTimer;
            NetworkRestDuration = _restDuration;
            NetworkHasHunted = _hasHunted;
            NetworkRitualHunt = _ritualHunt;
            NetworkLastSeen = _lastSeen;
            NetworkSearchRemaining = _searchRemaining;
            NetworkPhasing = _phasing;
            NetworkPhaseOrigin = _phaseOrigin;
            NetworkAttackProgress = _config != null
                ? Mathf.Clamp01(_attackContact / Mathf.Max(0.01f, _config.GhostAttackContactSeconds)) : 0f;
        }

        private void RestoreNetworkTimers()
        {
            _stateTimer = NetworkStateTimer;
            _wanderTimer = NetworkWanderTimer;
            _huntCooldown = NetworkHuntCooldown;
            _playerScanTimer = NetworkPlayerScanTimer;
            _behaviorTickTimer = NetworkBehaviorTickTimer;
            _activeHuntDuration = NetworkActiveHuntDuration;
            _huntDurationMultiplier = NetworkHuntDurationMultiplier;
            _sessionTimer = NetworkSessionTimer;
            _restDuration = NetworkRestDuration;
            _hasHunted = NetworkHasHunted;
            _ritualHunt = NetworkRitualHunt;
            _lastSeen = NetworkLastSeen;
            _searchRemaining = NetworkSearchRemaining;
            _phasing = NetworkPhasing;
            _phaseOrigin = NetworkPhaseOrigin;
        }

        private void Awake()
        {
            _clock = FindAnyObjectByType<NightClock>(FindObjectsInactive.Include);
            _van = FindAnyObjectByType<UltimaCinta.Interaction.VanSupplyInteractable>();
            _indoorMap = FindAnyObjectByType<GhostWorldController>()?.IndoorMap ?? new GhostIndoorMap(gameObject.scene);
            _path = new NavMeshPath();
            if (navigation == null) navigation = GetComponent<NavMeshAgent>();
            // Ghosts attack through hunt logic; their body must not physically shove players.
            foreach (var ghostCollider in GetComponentsInChildren<Collider>(true))
                ghostCollider.isTrigger = true;
        }

        private void Update()
        {
            if (_networkStarted) return;
            Tick(Time.deltaTime);
        }

        public override void Render()
        {
            if (!NetworkReady) return;
            // La oscuridad de la cacería se replica a todos los jugadores.
            if ((bool)NetworkBlackout != _blackoutApplied) ApplyBlackout(NetworkBlackout);
            if (!HasStateAuthority && _syncTransformManually)
            {
                var blend = 1f - Mathf.Exp(-14f * Time.deltaTime);
                var target = NetworkPosition;
                if ((transform.position - target).sqrMagnitude > 25f) transform.position = target;
                else transform.position = Vector3.Lerp(transform.position, target, blend);
                var yaw = Mathf.LerpAngle(transform.eulerAngles.y, NetworkYaw, blend);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
            var state = State;
            if (state == _renderedState) return;
            _renderedState = state;
            StateChanged?.Invoke(this, state);
        }

        private GhostWorldController investigation;

        private void Tick(float deltaTime)
        {
            if (_networkStarted && !HasStateAuthority) return;
            if (!_isInitialized || _config == null) return;
            if (!investigation) investigation = FindAnyObjectByType<GhostWorldController>();
            if (investigation && investigation.ReadyToLeave)
            {
                if (navigation && navigation.enabled && navigation.isOnNavMesh) navigation.isStopped = true;
                ApplyBlackout(false);
                return;
            }
            bool wet = investigation && investigation.OnPatch(transform.position, true);
            if (slowedByWater != wet) { slowedByWater = wet; ApplySpeed(); }
            _stateTimer += deltaTime;
            _sessionTimer += deltaTime;
            _wanderTimer += deltaTime;
            _huntCooldown = Mathf.Max(0f, _huntCooldown - deltaTime * HuntRate);
            _playerScanTimer -= deltaTime;
            if (_playerScanTimer <= 0f)
            {
                CachePlayers();
                _playerScanTimer = _config.GhostTargetRefreshSeconds;
            }
            UpdateInterference();
            _behaviorTickTimer += deltaTime;
            if (_behaviorTickTimer >= _config.GhostTargetRefreshSeconds)
            {
                var elapsed = _behaviorTickTimer;
                _behaviorTickTimer = 0f;
                UpdateBehavior(elapsed);
                if (_type != null && (_type.Behavior & GhostBehavior.SlamsDoors) != 0 &&
                    Time.time >= _nextDoorSlam && State != GhostState.Resting)
                {
                    SlamNearbyDoors();
                    _nextDoorSlam = Time.time + _config.Atmosphere.DoorSlamCooldown;
                }
            }

            switch (State)
            {
                case GhostState.Wandering: UpdateWandering(); break;
                case GhostState.Activity: UpdateActivity(); break;
                case GhostState.Hunting: UpdateHunting(deltaTime); break;
                case GhostState.Resting: UpdateResting(); break;
            }
        }

        /// <summary>
        /// Llamado por el emisor de ruido de cada jugador. Si no somos la autoridad del fantasma
        /// el aviso viaja al host por RPC, porque la IA solo corre allí.
        /// </summary>
        public void HearNoise(Vector3 position, float loudness)
        {
            if (_networkStarted && !HasStateAuthority)
            {
                RPC_HearNoise(position, loudness);
                return;
            }
            HandleNoise(position, loudness);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_HearNoise(Vector3 position, float loudness)
        {
            HandleNoise(position, loudness);
        }

        private void HandleNoise(Vector3 position, float loudness)
        {
            if (!_isInitialized || _config == null || _type == null) return;
            if ((_type.Behavior & GhostBehavior.HuntsBySound) == 0) return;
            if (!_indoorMap.Contains(position)) return;
            var state = State;
            if (state == GhostState.Resting) return;
            if (Vector3.Distance(transform.position, position) > _config.GhostHearingRange * Mathf.Clamp(loudness, 0.1f, 2f)) return;
            _heardPosition = position;
            _heardUntil = Time.time + _config.Atmosphere.GhostSearchSeconds;
            if (state == GhostState.Hunting) return;
            SetDestination(position);
            if (state == GhostState.Wandering) ChangeState(GhostState.Activity);
            if ((_type.Behavior & GhostBehavior.NoiseReducesSanity) != 0)
                for (var index = 0; index < _players.Length; index++)
                    if (_players[index] != null && Vector3.Distance(_players[index].position, position) <= _config.GhostHearingRange)
                        ReduceSanityOf(index, _config.GhostSanityDrainPerSecond);
        }

        private void ReduceSanityOf(int index, float amount)
        {
            if (index < _networkAvatars.Length && _networkAvatars[index] != null && _networkAvatars[index].IsNetworkStarted)
            {
                _networkAvatars[index].RequestSanityDrain(amount);
                return;
            }
            if (index < _sanityControllers.Length) _sanityControllers[index]?.Reduce(amount);
        }

        public bool HasEvidence(GhostEvidence evidence) => _type != null && _type.Evidences.Contains(evidence);

        public void TriggerHunt()
        {
            if (_networkStarted && !HasStateAuthority) return;
            if (!_isInitialized || State == GhostState.Hunting || IsArrival()) return;
            var vampiricDarknessRule = (_type.Behavior & GhostBehavior.HuntsOnlyInDarkness) != 0 && AnyRoomLightOn();
            if (vampiricDarknessRule || _huntCooldown > 0f) return;
            BeginHunt();
        }

        private void BeginHunt()
        {
            _hasHunted = true;
            _searchRemaining = 0f;
            ResetAttack();
            ChangeState(GhostState.Hunting);
            _activeHuntDuration = UnityEngine.Random.Range(_config.GhostHuntDurationMinimumSeconds, _config.GhostHuntDurationMaximumSeconds) * _huntDurationMultiplier;
            _huntDurationMultiplier = 1f;
            if (GhostSessionDraw.QaEnabled)
                Debug.Log($"[V2-04 QA] Cacería de {_type.DisplayName}; duración={_activeHuntDuration:0.0}s; velocidad={_currentSpeed:0.00}.", this);
            SetBlackout(true);
            ProduceEvidence(GhostEvidence.EmfLevelFive);
        }

        public bool MoveToRitual(Vector3 position, Quaternion rotation)
        {
            if (!_isInitialized || (_networkStarted && !HasStateAuthority) || !_indoorMap.Contains(position)) return false;
            if (navigation != null)
            {
                if (navigation.enabled && navigation.isOnNavMesh)
                {
                    if (!navigation.Warp(position)) return false;
                }
                else
                {
                    navigation.enabled = false;
                    transform.position = position;
                    navigation.enabled = true;
                }
                if (navigation.isOnNavMesh) navigation.ResetPath();
                ApplySpeed();
            }
            _phasing = false;
            transform.SetPositionAndRotation(position, rotation);
            if (_networkStarted && TryGetComponent<NetworkTransform>(out var networkTransform))
                networkTransform.Teleport(position, rotation);
            return true;
        }

        public void TriggerRitualHunt(float durationMultiplier, float speedMultiplier)
        {
            if (_networkStarted && !HasStateAuthority) return;
            if (!_isInitialized) return;
            _ritualHunt = true;
            ResetAttack();
            _huntCooldown = 0f;
            _huntDurationMultiplier = Mathf.Max(0.1f, durationMultiplier);
            _speedScale = Mathf.Max(0.1f, speedMultiplier) * (_enraged ? _enragedScale : 1f);
            if (State == GhostState.Hunting)
            {
                // Nueva oleada con el fantasma ya cazando: se renueva la duración sin tocar las luces.
                _stateTimer = 0f;
                _searchRemaining = 0f;
                _activeHuntDuration = UnityEngine.Random.Range(_config.GhostHuntDurationMinimumSeconds, _config.GhostHuntDurationMaximumSeconds) * _huntDurationMultiplier;
                _huntDurationMultiplier = 1f;
                ApplySpeed();
                return;
            }
            // El ritual ignora la regla de oscuridad del vampiro y fuerza la cacería.
            BeginHunt();
        }

        public void Enrage(float speedMultiplier)
        {
            if (_networkStarted && !HasStateAuthority) return;
            _enraged = true;
            _enragedScale = Mathf.Max(1f, speedMultiplier);
            _speedScale = _enragedScale;
            ApplySpeed();
        }

        private float HuntRate => (investigation ? Mathf.Lerp(1f, _config.angerHuntRate, investigation.Anger) : 1f)
            * (_clock ? _clock.PartyFactors.z : 1f);

        private float BaseSpeed()
        {
            if (_type == null) return 0f;
            var multiplier = _config != null ? _config.GhostMovementSpeedMultiplier : 1f;
            return _type.MovementSpeed * multiplier * _speedScale;
        }

        private bool slowedByWater;
        private void ApplySpeed()
        {
            if (_type == null) return;
            var boost = State == GhostState.Hunting && _config != null ? Mathf.Max(1f, _config.GhostHuntSpeedBoost * Mathf.Lerp(_config.soloHuntSpeedFactor, 1f, Mathf.Clamp01((_players.Length - 1) / 3f))) : 1f;
            _currentSpeed = Mathf.Min(BaseSpeed() * boost * (State == GhostState.Hunting && investigation ? Mathf.Lerp(1f, _config.angerHuntSpeed, investigation.Anger) : 1f), MaximumGhostSpeed);
            if (slowedByWater) _currentSpeed *= _config.trapSpeedFactor;
            if (navigation != null) navigation.speed = _currentSpeed;
        }

        private void UpdateWandering()
        {
            if (_phasing) StopPhasing();
            if (_stateTimer >= _config.GhostActivityIntervalSeconds)
            {
                ChangeState(GhostState.Activity);
                ProduceEvidence(GhostEvidence.Writing);
                return;
            }
            if (_wanderTimer >= _config.GhostWanderIntervalSeconds)
            {
                _wanderTimer = 0f;
                var nearest = FindNearestPlayer(requireDetection: true);
                if (nearest && _type.SoundProfile == GhostSoundProfile.Vampire)
                {
                    // Sigue al investigador cuando le da la espalda.
                    if (Vector3.Dot(nearest.forward, transform.position - nearest.position) <= 0f)
                        SetDestination(nearest.position);
                    else if (navigation && navigation.isOnNavMesh) navigation.ResetPath();
                }
                else if (nearest && _type.SoundProfile == GhostSoundProfile.Wraith)
                    SetDestination(_homePosition);
                else if (_type.SoundProfile == GhostSoundProfile.Poltergeist)
                {
                    WanderNearHome();
                    _wanderTimer = UnityEngine.Random.Range(0f, _config.GhostWanderIntervalSeconds);
                }
                else if ((_type.Behavior & GhostBehavior.TeleportsNearPlayers) == 0 || !TeleportNearRandomPlayer())
                    WanderNearHome();
            }
            if (ShouldHunt()) TriggerHunt();
        }

        private void UpdateActivity()
        {
            if (_stateTimer >= _config.GhostRestDurationSeconds)
            {
                _restDuration = _config.GhostRestDurationSeconds;
                ChangeState(GhostState.Resting);
                ProduceEvidence(GhostEvidence.FreezingTemperature);
                return;
            }
            if (ShouldHunt()) TriggerHunt();
        }

        private void UpdateHunting(float deltaTime)
        {
            if (_stateTimer >= _activeHuntDuration)
            {
                EndHunt();
                return;
            }
            var target = FindNearestPlayer(requireDetection: true);
            if (target == null)
            {
                ResetAttack();
                if (_searchRemaining > 0f)
                {
                    _searchRemaining -= deltaTime;
                    if ((_type.Behavior & GhostBehavior.PassesThroughWalls) != 0 &&
                        (_lastSeen - transform.position).sqrMagnitude > 1f && Mathf.Abs(_lastSeen.y - transform.position.y) < 0.4f &&
                        _indoorMap.IsSameLevel(transform.position, _lastSeen) && _indoorMap.StaysInside(transform.position, _lastSeen))
                        PhaseToward(_lastSeen, deltaTime);
                    else
                    {
                        if (_phasing) StopPhasing();
                        SetDestination(_lastSeen);
                    }
                    return;
                }
                _searchRemaining = 0f;
                if (_phasing) StopPhasing();
                if (Time.time >= _nextSearchTime)
                {
                    _nextSearchTime = Time.time + 3f;
                    var point = transform.position + UnityEngine.Random.insideUnitSphere * 6f;
                    point.y = transform.position.y;
                    SetDestination(point);
                }
                return;
            }

            _lastSeen = target.position;
            _searchRemaining = _config.Atmosphere.GhostSearchSeconds;
            if (_phasing) StopPhasing();
            SetDestination(target.position);
            UpdateAttack(target, Vector3.Distance(transform.position, target.position), deltaTime);
        }

        private bool IsArrival() => _clock != null && _clock.Act == NightAct.Arrival;

        private void UpdateAttack(Transform target, float distance, float deltaTime)
        {
            if ((IsArrival() && !_ritualHunt) || _stateTimer < _config.GhostHuntWarningSeconds ||
                distance > _config.GhostHuntDistance || !HasClearAttack(target))
            {
                ResetAttack();
                return;
            }

            if (_attackTarget != target)
            {
                ResetAttack();
                _attackTarget = target;
            }
            _attackContact += deltaTime;
            if (navigation != null && navigation.enabled && navigation.isOnNavMesh) navigation.isStopped = true;
            if (_attackContact >= _config.GhostAttackContactSeconds) TryKill(target);
        }

        private void ResetAttack()
        {
            if (_attackTarget != null && navigation != null && navigation.enabled && navigation.isOnNavMesh)
                navigation.isStopped = false;
            _attackTarget = null;
            _attackContact = 0f;
        }

        private bool HasClearAttack(Transform target)
        {
            var origin = transform.position + Vector3.up;
            var height = target.TryGetComponent<CharacterController>(out var capsule) ? capsule.height * 0.55f : 1f;
            var line = target.position + Vector3.up * height - origin;
            var distance = line.magnitude;
            if (distance <= 0.001f) return true;

            var hits = Physics.RaycastNonAlloc(origin, line / distance, _attackObstructions, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var index = 0; index < hits; index++)
            {
                var obstacle = _attackObstructions[index].transform;
                if (obstacle != null && !obstacle.IsChildOf(transform) && !obstacle.IsChildOf(target)) return false;
            }
            return hits < _attackObstructions.Length;
        }

        private void TryKill(Transform target)
        {
            if (Time.time < _nextKillTime) return;
            var avatar = target.GetComponent<UltimaCinta.Player.NetworkPlayerAvatar>();
            if (avatar != null && avatar.IsNetworkStarted && (avatar.IsDead || avatar.Captive || investigation && investigation.IsHunter(avatar.Object.StateAuthority))) return;
            var sanity = target.GetComponent<SanityController>();
            if (sanity != null && sanity.IsDead) return;
            // La réplica de NetworkDead tarda en llegar; sin este margen se pediría la muerte en cada tick.
            _nextKillTime = Time.time + KillRetrySeconds;
            PlayerKilled?.Invoke(this, target);
            if (avatar != null && avatar.IsNetworkStarted) avatar.RequestDeath();
            else sanity?.Die();
        }

        private void EndHunt()
        {
            _ritualHunt = false;
            ResetAttack();
            _searchRemaining = 0f;
            _huntCooldown = _config.GhostHuntCooldownSeconds *
                ((_type.Behavior & GhostBehavior.FrequentShortHunts) != 0 ? _config.PoltergeistHuntCooldownMultiplier : 1f);
            if (_phasing) StopPhasing();
            SetBlackout(false);
            _speedScale = _enraged ? _enragedScale : 1f;
            RetreatFromNearestPlayer();
            if (GhostSessionDraw.QaEnabled) Debug.Log("[V2-04 QA] Cacería terminada.", this);
            _restDuration = _config.GhostPostHuntRetreatSeconds;
            ChangeState(GhostState.Resting);
        }

        private void UpdateResting()
        {
            if (_stateTimer < _restDuration) return;
            ChangeState(GhostState.Wandering);
        }

        private void PhaseToward(Vector3 destination, float deltaTime)
        {
            if (!_phasing)
            {
                _phaseOrigin = transform.position;
                _phasing = true;
                if (navigation != null && navigation.enabled) navigation.enabled = false;
            }
            destination.y = transform.position.y;
            transform.position = Vector3.MoveTowards(transform.position, destination, _currentSpeed * deltaTime);
            var flat = destination - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(flat, Vector3.up);
        }

        private void StopPhasing()
        {
            if (!_phasing) return;
            if (navigation == null) { _phasing = false; return; }
            if (!_indoorMap.TrySample(transform.position, 0.8f, out var destination)) destination = _phaseOrigin;
            transform.position = destination;
            navigation.enabled = true;
            ApplySpeed();
            _phasing = false;
        }

        private void RetreatFromNearestPlayer()
        {
            var target = FindNearestPlayer();
            if (navigation == null || !navigation.enabled || !navigation.isOnNavMesh) return;

            var retreatPoint = _homePosition;
            if (target != null)
            {
                var direction = transform.position - target.position;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.01f) direction = -target.forward;
                retreatPoint = transform.position + direction.normalized * _config.GhostHearingRange;
            }

            navigation.ResetPath();
            _nextPathTime = 0f;
            if (SetDestination(retreatPoint)) return;
            _nextPathTime = 0f;
            SetDestination(_homePosition);
        }

        private void UpdateBehavior(float elapsedSeconds)
        {
            if (_type == null) return;
            if ((_type.Behavior & GhostBehavior.DrainsBatteryNearby) != 0)
                for (var index = 0; index < _players.Length; index++)
                {
                    if (_players[index] == null || index >= _cameraResources.Length || _cameraResources[index] == null) continue;
                    var localInterference = InterferenceAt(_players[index].position);
                    if (localInterference > 0.5f) _cameraResources[index].DrainBatteryForGhost(elapsedSeconds * localInterference);
                }
            if ((_type.Behavior & GhostBehavior.RepelledByLight) != 0 && State != GhostState.Hunting)
                MoveAwayFromNearestLight();
            if ((_type.Behavior & GhostBehavior.RepelledByGarlic) != 0 && State != GhostState.Hunting)
                MoveAwayFromGarlicCarrier();
        }

        private bool ShouldHunt()
        {
            if (IsArrival()) return false;
            if (!_hasHunted && _sessionTimer < _config.GhostInitialHuntGraceSeconds) return false;
            if (_huntCooldown > 0f || _players.Length == 0) return false;
            if (_type != null && (_type.Behavior & GhostBehavior.HuntsOnlyInDarkness) != 0 && AnyRoomLightOn()) return false;
            var nearest = FindNearestPlayer(requireDetection: true);
            if (nearest == null) return false;
            var distance = Vector3.Distance(transform.position, nearest.position);
            var extended = AveragePlayerSanity() <= _config.ExtendedDetectionSanityThreshold;
            return _stateTimer >= _config.GhostActivityIntervalSeconds * (1f - _aggression) / HuntRate &&
                   distance <= _config.GhostHuntStartDistance * (extended ? 1.5f : 1f);
        }

        private void CachePlayers()
        {
            if (_networkStarted)
            {
                var avatars = FindObjectsByType<UltimaCinta.Player.NetworkPlayerAvatar>(FindObjectsSortMode.None);
                _networkAvatars = avatars;
                _players = new Transform[avatars.Length];
                _cameraResources = new UltimaCinta.CameraSystem.CameraResourceController[avatars.Length];
                _sanityControllers = new SanityController[avatars.Length];
                _inventories = new UltimaCinta.Player.PlayerInventory[avatars.Length];
                for (var index = 0; index < avatars.Length; index++)
                {
                    _players[index] = avatars[index].transform;
                    _cameraResources[index] = avatars[index].GetComponentInChildren<UltimaCinta.CameraSystem.CameraResourceController>(true);
                    _sanityControllers[index] = avatars[index].GetComponent<SanityController>();
                    _inventories[index] = avatars[index].GetComponent<UltimaCinta.Player.PlayerInventory>();
                }
                _hideouts = FindObjectsByType<UltimaCinta.Interaction.HideoutInteractable>(FindObjectsSortMode.None);
                return;
            }

            var found = FindObjectsByType<UltimaCinta.Player.FirstPersonMovementController>(FindObjectsSortMode.None);
            _hideouts = FindObjectsByType<UltimaCinta.Interaction.HideoutInteractable>(FindObjectsSortMode.None);
            _networkAvatars = Array.Empty<UltimaCinta.Player.NetworkPlayerAvatar>();
            _players = new Transform[found.Length];
            _cameraResources = new UltimaCinta.CameraSystem.CameraResourceController[found.Length];
            _sanityControllers = new SanityController[found.Length];
            _inventories = new UltimaCinta.Player.PlayerInventory[found.Length];
            for (var index = 0; index < found.Length; index++)
            {
                _players[index] = found[index].transform;
                _cameraResources[index] = found[index].GetComponentInChildren<UltimaCinta.CameraSystem.CameraResourceController>();
                _sanityControllers[index] = found[index].GetComponent<SanityController>();
                _inventories[index] = found[index].GetComponent<UltimaCinta.Player.PlayerInventory>();
            }
        }

        private bool IsUntargetable(int index)
        {
            var player = _players[index];
            if (player == null || !_indoorMap.Contains(player.position) || (_van != null && _van.ContainsInvestigator(player.position))) return true;
            if (index < _networkAvatars.Length && _networkAvatars[index] != null)
            {
                var avatar = _networkAvatars[index];
                if (avatar.IsNetworkStarted && (avatar.IsDead || avatar.Captive || avatar.InsideVan || avatar.IsHidden || investigation && investigation.IsHunter(avatar.Object.StateAuthority))) return true;
            }
            if (index < _sanityControllers.Length && _sanityControllers[index] != null && _sanityControllers[index].IsDead) return true;
            return IsHidden(player.gameObject);
        }

        private Transform FindNearestPlayer(bool requireDetection = false)
        {
            Transform nearest = null;
            var nearestDistance = float.PositiveInfinity;
            for (var index = 0; index < _players.Length; index++)
            {
                if (IsUntargetable(index)) continue;
                var player = _players[index];
                var distance = (player.position - transform.position).sqrMagnitude;
                if (distance >= nearestDistance || (requireDetection && !CanDetect(player, distance))) continue;
                nearestDistance = distance;
                nearest = player;
            }
            return nearest;
        }

        private bool CanDetect(Transform player, float squaredDistance)
        {
            var range = _config.GhostHuntStartDistance * (AveragePlayerSanity() <= _config.ExtendedDetectionSanityThreshold ? 1.5f : 1f);
            if (squaredDistance <= range * range && HasClearAttack(player)) return true;
            return (_type.Behavior & GhostBehavior.HuntsBySound) != 0 && Time.time < _heardUntil &&
                (player.position - _heardPosition).sqrMagnitude <= 1f;
        }

        private bool IsHidden(GameObject player)
        {
            foreach (var hideout in _hideouts)
                if (hideout != null && hideout.IsOccupant(player)) return true;
            return false;
        }

        private float SanityOf(int index)
        {
            if (index < _networkAvatars.Length && _networkAvatars[index] != null && _networkAvatars[index].IsNetworkStarted)
                return _networkAvatars[index].Sanity;
            return index < _sanityControllers.Length && _sanityControllers[index] != null ? _sanityControllers[index].Value : 100f;
        }

        private float AveragePlayerSanity()
        {
            if (_players.Length == 0) return 100f;
            var sum = 0f;
            var count = 0;
            for (var index = 0; index < _players.Length; index++)
            {
                if (_players[index] == null) continue;
                if (index < _networkAvatars.Length && _networkAvatars[index] != null && _networkAvatars[index].IsDead) continue;
                if (index < _sanityControllers.Length && _sanityControllers[index] != null && _sanityControllers[index].IsDead) continue;
                sum += SanityOf(index);
                count++;
            }
            return count == 0 ? 100f : sum / count;
        }

        private void UpdateInterference()
        {
            var nearest = FindNearestPlayer();
            _localInterference = nearest == null ? 0f : 1f - Mathf.Clamp01(Vector3.Distance(transform.position, nearest.position) / Mathf.Max(0.01f, _config.GhostInterferenceRange));
        }

        private void WanderNearHome()
        {
            var radius = Mathf.Max(1f, _config.GhostHearingRange * 0.5f);
            for (var attempt = 0; attempt < 8; attempt++)
            {
                var offset = UnityEngine.Random.insideUnitCircle * radius;
                var candidate = _homePosition + new Vector3(offset.x, 0f, offset.y);
                if (!_indoorMap.TrySample(candidate, 0.8f, out var point) ||
                    (point - transform.position).sqrMagnitude < 0.5f) continue;
                SetDestination(point);
                return;
            }
        }

        private bool TeleportNearRandomPlayer()
        {
            // Solo jugadores vivos, visibles y fuera de la camioneta.
            var candidates = new List<Transform>();
            for (var index = 0; index < _players.Length; index++)
                if (!IsUntargetable(index)) candidates.Add(_players[index]);
            return candidates.Count > 0 && TeleportNear(candidates[UnityEngine.Random.Range(0, candidates.Count)]);
        }

        private bool TeleportNear(Transform target)
        {
            if (target == null) return false;
            // Aparece a una distancia que se note, nunca pegado al jugador.
            var minimum = Mathf.Max(MinimumTeleportDistance, _config.GhostTeleportRadius);
            var maximum = Mathf.Max(MaximumTeleportDistance, minimum + 2f);
            for (var attempt = 0; attempt < 8; attempt++)
            {
                var direction = UnityEngine.Random.insideUnitCircle.normalized;
                var distance = UnityEngine.Random.Range(minimum, maximum);
                var destination = target.position + new Vector3(direction.x, 0f, direction.y) * distance;
                if (!_indoorMap.TrySample(destination, 1f, out var sampled) ||
                    !_indoorMap.IsSameLevel(transform.position, sampled) || !_indoorMap.IsSameLevel(target.position, sampled) ||
                    TooCloseToAnyPlayer(sampled, minimum * 0.75f)) continue;
                if (navigation == null || !navigation.enabled || !navigation.isOnNavMesh || !navigation.Warp(sampled)) continue;
                if (_networkStarted && TryGetComponent<NetworkTransform>(out var networkTransform))
                    networkTransform.Teleport(sampled, transform.rotation);
                return true;
            }
            return false;
        }

        private bool TooCloseToAnyPlayer(Vector3 position, float distance)
        {
            var squared = distance * distance;
            foreach (var player in _players)
                if (player != null && (player.position - position).sqrMagnitude < squared) return true;
            return false;
        }

        private bool SetDestination(Vector3 point)
        {
            if (navigation != null && navigation.enabled && navigation.isOnNavMesh)
            {
                if (Time.time < _nextPathTime) return false;
                _nextPathTime = Time.time + 1f / _config.Atmosphere.NavigationRefresh;
                if (!_indoorMap.TrySample(point, 1f, out var sampled) || !navigation.CalculatePath(sampled, _path) ||
                    _path.status != NavMeshPathStatus.PathComplete) return false;
                var corners = _path.GetCornersNonAlloc(_pathCorners);
                if (corners >= _pathCorners.Length) return false;
                for (var i = 1; i < corners; i++)
                    if (!_indoorMap.StaysInside(_pathCorners[i - 1], _pathCorners[i])) return false;
                var installed = navigation.SetPath(_path);
                if (installed && GhostSessionDraw.QaEnabled && !_pathLogged)
                {
                    _pathLogged = true;
                    Debug.Log($"[V2-04 QA] Ruta interior completa ({corners} puntos).", this);
                }
                return installed;
            }

            if (_phasing) return false;
            if (!_navigationWarningLogged)
            {
                _navigationWarningLogged = true;
                Debug.LogWarning($"{_type?.DisplayName ?? name} no se mueve porque no está conectado al NavMesh.", this);
            }
            return false;
        }

        private void PushLooseObject()
        {
            var hitCount = Physics.OverlapSphereNonAlloc(transform.position, _config.PoltergeistObjectThrowRadius,
                _nearbyObjectBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (var index = 0; index < hitCount; index++)
            {
                var hit = _nearbyObjectBuffer[index];
                _nearbyObjectBuffer[index] = null;
                if (hit == null || hit.GetComponentInParent<GhostAgent>() != null ||
                    hit.GetComponentInParent<UltimaCinta.Interaction.PickupInteractable>() != null) continue;
                if (Mathf.Max(hit.bounds.size.x, Mathf.Max(hit.bounds.size.y, hit.bounds.size.z)) > _config.PoltergeistObjectMaximumSize) continue;

                var body = hit.attachedRigidbody;
                if (body == null)
                {
                    body = hit.gameObject.AddComponent<Rigidbody>();
                    body.collisionDetectionMode = CollisionDetectionMode.Continuous;
                    hit.isTrigger = false;
                }
                if (body.isKinematic) continue;
                hit.gameObject.layer = LayerMask.NameToLayer("LooseItems");
                body.AddForce((hit.transform.position - transform.position + Vector3.up) * _config.PoltergeistObjectThrowForce,
                    ForceMode.Impulse);
                break;
            }
        }

        private bool AnyRoomLightOn()
        {
            foreach (var light in _lights)
                if (light != null && light.enabled && light.intensity > 0f && Vector3.Distance(light.transform.position, transform.position) <= _config.GhostHearingRange) return true;
            return false;
        }

        private void MoveAwayFromNearestLight()
        {
            var closest = float.PositiveInfinity;
            Light source = null;
            foreach (var light in _lights)
            {
                if (light == null || !light.enabled || light.intensity <= 0f) continue;
                var distance = (light.transform.position - transform.position).sqrMagnitude;
                if (distance < closest) { closest = distance; source = light; }
            }
            if (source != null && closest < _config.GhostHearingRange * _config.GhostHearingRange)
            {
                SetDestination(transform.position + (transform.position - source.transform.position).normalized * _config.GhostHearingRange);
            }
        }

        private void MoveAwayFromGarlicCarrier()
        {
            Transform nearest = null;
            var shortest = float.PositiveInfinity;
            for (var index = 0; index < _players.Length; index++)
            {
                var player = _players[index];
                if (player == null || !CarriesGarlic(index)) continue;
                var distance = (player.position - transform.position).sqrMagnitude;
                if (distance < shortest) { shortest = distance; nearest = player; }
            }
            if (nearest != null && shortest < _config.GhostHearingRange * _config.GhostHearingRange)
            {
                SetDestination(transform.position + (transform.position - nearest.position).normalized * _config.GhostHearingRange);
            }
        }

        private bool CarriesGarlic(int index)
        {
            // Los inventarios de otros jugadores no existen en el host: se usa el valor replicado.
            if (index < _networkAvatars.Length && _networkAvatars[index] != null &&
                _networkAvatars[index].IsNetworkStarted && !_networkAvatars[index].IsLocalPlayer)
                return _networkAvatars[index].CarriesGarlic;
            var inventory = index < _inventories.Length ? _inventories[index] : null;
            if (inventory == null) return false;
            for (var slot = 0; slot < inventory.Capacity; slot++)
                if (inventory.GetItem(slot) != null && inventory.GetItem(slot).DisplayName == "Ajo") return true;
            return false;
        }

        private void SlamNearbyDoors()
        {
            foreach (var door in _doors)
                if (door != null && Vector3.Distance(transform.position, door.transform.position) <= _config.Atmosphere.DoorSlamRadius)
                    door.ForceSlamFromGhost();
        }

        private void ProduceEvidence(GhostEvidence evidence)
        {
            if (!HasEvidence(evidence)) return;
            Debug.Log($"[Fase 3] Evidencia producida por {_type.DisplayName}: {evidence}.", this);
            EvidenceProduced?.Invoke(evidence);
        }

        private void ChangeState(GhostState state)
        {
            if (_networkStarted)
            {
                if (!HasStateAuthority) return;
                NetworkState = (byte)state;
            }
            else
            {
                _localState = state;
            }
            _stateTimer = 0f;
            ApplySpeed();
            if (GhostSessionDraw.QaEnabled) Debug.Log($"[V2-04 QA] Estado IA -> {state}.", this);
            if (!_networkStarted) StateChanged?.Invoke(this, state);
            if (state == GhostState.Activity && _type != null)
            {
                if ((_type.Behavior & GhostBehavior.ThrowsObjects) != 0) PushLooseObject();
                if ((_type.Behavior & GhostBehavior.SlamsDoors) != 0) SlamNearbyDoors();
            }
        }

        // ---- Oscuridad de la cacería ----

        private static Light[] CollectLights()
        {
            var all = FindObjectsByType<Light>(FindObjectsSortMode.None);
            var result = new List<Light>(all.Length);
            foreach (var light in all)
            {
                if (light == null) continue;
                // Las linternas de los jugadores y las luces del propio fantasma no cuentan como luces de la casa.
                if (light.GetComponentInParent<UltimaCinta.Player.NetworkPlayerAvatar>() != null ||
                    light.GetComponentInParent<UltimaCinta.Player.FirstPersonMovementController>() != null ||
                    light.GetComponentInParent<GhostAgent>() != null) continue;
                result.Add(light);
            }
            return result.ToArray();
        }

        private void SetBlackout(bool on)
        {
            if (_networkStarted)
            {
                if (!HasStateAuthority) return;
                NetworkBlackout = on;
            }
            ApplyBlackout(on);
        }

        private void ApplyBlackout(bool on)
        {
            if (on == _blackoutApplied) return;
            if (on)
            {
                _lights = CollectLights();
                _lightStates = new bool[_lights.Length];
                for (var index = 0; index < _lights.Length; index++)
                {
                    _lightStates[index] = _lights[index] != null && _lights[index].enabled;
                    if (_lights[index] != null) _lights[index].enabled = false;
                }
                _blackoutApplied = true;
                return;
            }
            for (var index = 0; index < _lights.Length; index++)
                if (_lights[index] != null && index < _lightStates.Length && _lightStates[index]) _lights[index].enabled = true;
            _blackoutApplied = false;
        }

        public float InterferenceAt(Vector3 position)
        {
            return _config == null ? 0f : 1f - Mathf.Clamp01(Vector3.Distance(position, transform.position) / Mathf.Max(0.01f, _config.GhostInterferenceRange));
        }

        private void OnDisable() => ApplyBlackout(false);

        /// <summary>
        /// Crea una copia solo visual del fantasma (screamer, alucinaciones) sin ningún componente
        /// de juego ni de red, para que nadie la confunda con el fantasma real.
        /// </summary>
        public static GameObject CreateVisualOnly(GameObject prefab, Transform parent = null)
        {
            if (prefab == null) return null;
            var clone = parent != null ? Instantiate(prefab, parent) : Instantiate(prefab);
            foreach (var behaviour in clone.GetComponentsInChildren<NetworkBehaviour>(true)) DestroyImmediate(behaviour);
            foreach (var networkObject in clone.GetComponentsInChildren<NetworkObject>(true)) DestroyImmediate(networkObject);
            foreach (var audio in clone.GetComponentsInChildren<UltimaCinta.Audio.GhostAudioController>(true)) DestroyImmediate(audio);
            foreach (var agent in clone.GetComponentsInChildren<NavMeshAgent>(true)) DestroyImmediate(agent);
            foreach (var body in clone.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(body);
            foreach (var collider in clone.GetComponentsInChildren<Collider>(true)) DestroyImmediate(collider);
            return clone;
        }
    }
}
