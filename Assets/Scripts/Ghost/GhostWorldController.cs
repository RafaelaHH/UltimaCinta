using UnityEngine;
using UnityEngine.AI;
using Fusion;
using System;
using System.Linq;
using UltimaCinta.Data;

namespace UltimaCinta.Ghost
{
    [DisallowMultipleComponent]
    public sealed partial class GhostWorldController : NetworkBehaviour
    {
        [SerializeField] private GameConfig gameConfig;
        [SerializeField] private GhostType[] ghostTypes;
        [SerializeField] private GhostRoomMarker[] favoriteRoomMarkers;
        [SerializeField] private GhostType forcedGhostForTesting;
        [SerializeField] private bool randomizeAtStart = true;
        [Networked] private NetworkBool NetworkSessionInitialized { get; set; }
        [Networked] private int NetworkSeed { get; set; }
        [Networked] private int NetworkTypeIndex { get; set; }
        [Networked] private int NetworkRoomIndex { get; set; }
        [Networked] private float NetworkAggression { get; set; }
        [Networked] private int NetworkEvidenceMask { get; set; }
        [Networked] private int NetworkSelectedGhostIndex { get; set; }
        [Networked] private int NetworkRitualSelection { get; set; }
        [Networked] private byte NetworkRitualPlacedItems { get; set; }
        [Networked, Capacity(3)] private NetworkArray<PlayerRef> OfferingOwners => default;
        public bool PlacedByLocalPlayer(int slot) => IsNetworkSession && slot >= 0 && slot < NetworkRitualPlacedItems &&
            OfferingOwners[slot] == Runner.LocalPlayer;
        [Networked] private byte NetworkRitualLitCandles { get; set; }
        [Networked] private byte NetworkRitualWave { get; set; }
        [Networked] private float NetworkRitualWaveElapsed { get; set; }
        [Networked] private NetworkBool NetworkRitualActive { get; set; }
        [Networked] private NetworkBool NetworkRitualWavesComplete { get; set; }
        [Networked] private NetworkBool NetworkRitualFailed { get; set; }
        [Networked] private NetworkBool NetworkRitualVictory { get; set; }
        [Networked] private NetworkBool NetworkRitualItem0Picked { get; set; }
        [Networked] private NetworkBool NetworkRitualItem1Picked { get; set; }
        [Networked] private NetworkBool NetworkRitualItem2Picked { get; set; }
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_DropEquipment(int itemIndex, Vector3 position, Quaternion rotation)
        {
            UltimaCinta.Interaction.NetworkDroppedItem.SpawnAt(itemIndex, position, rotation, Runner);
        }

        private GhostAgent _agent;
        private Transform _ritualCircle;
        private float _nextRitualSummon;
        private NightClock _clock;
        private GhostIndoorMap _indoorMap;
        private void Awake()
        {
            _clock = FindAnyObjectByType<NightClock>();
            localRitual = FindAnyObjectByType<RitualController>();
            if (UsesTapeInvestigation) gameObject.AddComponent<MansionFractures>().Initialize(this);
        }
        private GhostType _localType;
        private GhostRoomMarker _localFavoriteRoom;
        private float _localAggression;
        private Transform[] _players = System.Array.Empty<Transform>();
        private bool _activated;
        private bool _networkStarted;
        private bool _lastStateAuthority;
        private float _playerRefreshTimer;
        private int _localEvidenceMask;
        private GhostType _localSelectedGhost;
        private byte _localRitualPlacedItems;
        private byte _localRitualLitCandles;

        public GhostType CurrentType => IsNetworkSession ? (NetworkSessionInitialized ? GetTypeAt(NetworkTypeIndex) : null) : _localType;
        public GhostRoomMarker FavoriteRoom => IsNetworkSession ? (NetworkSessionInitialized ? GetRoomAt(NetworkRoomIndex) : null) : _localFavoriteRoom;
        public float Aggression => IsNetworkSession ? NetworkAggression : _localAggression;
        public GhostType SelectedGhost => IsNetworkSession ? GetTypeAt(NetworkSelectedGhostIndex) : _localSelectedGhost;
        public int MarkedEvidenceMask => IsNetworkSession ? NetworkEvidenceMask : _localEvidenceMask;
        public bool IsNetworkSession => _networkStarted && StateBufferIsValid;
        public bool HasRitualAuthority => !IsNetworkSession || HasStateAuthority;
        public int RitualPlacedItems => IsNetworkSession ? NetworkRitualPlacedItems : _localRitualPlacedItems;
        public int RitualLitCandles => IsNetworkSession ? NetworkRitualLitCandles : _localRitualLitCandles;
        public int RitualWave => IsNetworkSession ? NetworkRitualWave : 0;
        public bool RitualActive => IsNetworkSession && NetworkRitualActive;
        public bool RitualWavesComplete => IsNetworkSession && NetworkRitualWavesComplete;
        public bool RitualFailed => IsNetworkSession && NetworkRitualFailed;
        public bool RitualVictory => IsNetworkSession && NetworkRitualVictory;
        public bool IsRitualItemPicked(int index) => index switch
        {
            0 => IsNetworkSession && NetworkRitualItem0Picked,
            1 => IsNetworkSession && NetworkRitualItem1Picked,
            2 => IsNetworkSession && NetworkRitualItem2Picked,
            _ => true
        };
        public GhostAgent Agent => _agent;
        public GameConfig Config => gameConfig;
        internal GhostIndoorMap IndoorMap => _indoorMap ??= new GhostIndoorMap(gameObject.scene);

        private void Start()
        {
            if (randomizeAtStart && !IsNetworkSession) InitializeSession();
        }

        public override void Spawned()
        {
            _networkStarted = true;
            _lastStateAuthority = HasStateAuthority;
            if (HasStateAuthority && !NetworkSessionInitialized)
            {
                NetworkEvidenceMask = 0;
                NetworkSelectedGhostIndex = -1;
                InitializeSession();
            }
            // Si ya existe un fantasma (p. ej. tras migrar la autoridad) no se genera otro.
            _activated = FindFirstObjectByType<GhostAgent>() != null;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            EndScare();
            _networkStarted = false;
            _localType = null;
            _localFavoriteRoom = null;
            _localAggression = 0f;
        }

        public override void FixedUpdateNetwork()
        {
            if (!IsNetworkSession) return;
            if (HasStateAuthority != _lastStateAuthority)
            {
                _lastStateAuthority = HasStateAuthority;
                Debug.Log($"[Fusion] Autoridad del estado del fantasma transferida: activa={_lastStateAuthority}.", this);
            }
            if (!HasStateAuthority) return;
            if (!NetworkSessionInitialized) InitializeSession();
            var clock = _clock;
            if (clock != null && !clock.HasEnded)
            {
                TickPossession();
                TickPairs();
                TickEncounter();
                TickFootageOnline();
                if (!ReadyToLeave) TickNetworkScares();
                if (!ReadyToLeave) BeginRitual();
                if (gameConfig != null) AdvanceRitual(Runner.DeltaTime, gameConfig.RitualWaveDurationSeconds);
            }
            if (!NetworkRitualWavesComplete || NetworkRitualFailed || NetworkRitualVictory) return;
            NetworkRitualVictory = GetTypeAt(NetworkRitualSelection) == CurrentType;
            NetworkRitualFailed = !NetworkRitualVictory;
            if (NetworkRitualVictory) CompleteInvestigation();
            else Agent?.Enrage(gameConfig != null ? gameConfig.RitualFailureSpeedMultiplier : 1f);
        }

        private void Update()
        {
            if (!IsNetworkSession && _clock && !_clock.HasEnded) TickEncounter();
            PresentDevices();
            UpdateFootage();
            UpdateScarePresentation();
            InitializeRegisteredAgent();
            if (IsNetworkSession && !HasStateAuthority) return;
            if (IsNetworkSession && (!ModeDrawn || PlayerOnly)) return;
            if (!Awakened || ReadyToLeave || _activated || FavoriteRoom == null || gameConfig == null) return;
            if (UsesTapeInvestigation)
            {
                ActivateAtFavoriteRoom();
                return;
            }
            _playerRefreshTimer -= Time.deltaTime;
            if (_playerRefreshTimer <= 0f)
            {
                if (IsNetworkSession)
                {
                    var avatars = FindObjectsByType<UltimaCinta.Player.NetworkPlayerAvatar>(FindObjectsSortMode.None);
                    _players = new Transform[avatars.Length];
                    for (var index = 0; index < avatars.Length; index++) _players[index] = avatars[index].transform;
                }
                else
                {
                    var found = FindObjectsByType<UltimaCinta.Player.FirstPersonMovementController>(FindObjectsSortMode.None);
                    _players = new Transform[found.Length];
                    for (var index = 0; index < found.Length; index++) _players[index] = found[index].transform;
                }
                _playerRefreshTimer = gameConfig.GhostTargetRefreshSeconds;
            }
            var radiusSquared = gameConfig.GhostRoomActivationRadius * gameConfig.GhostRoomActivationRadius;
            foreach (var player in _players)
            {
                if (player == null || (player.position - FavoriteRoom.transform.position).sqrMagnitude > radiusSquared) continue;
                ActivateAtFavoriteRoom();
                break;
            }
        }

        public void InitializeSession()
        {
            var online = IsNetworkSession;
            if (online ? !HasStateAuthority || NetworkSessionInitialized : _localType != null) return;
            if (!online && Application.isPlaying && NetworkRunner.Instances.Any(runner =>
                runner != null && runner.IsRunning && runner.GameMode == GameMode.Shared)) return;
            if (ghostTypes == null || ghostTypes.Length == 0 || favoriteRoomMarkers == null || favoriteRoomMarkers.Length == 0)
            {
                Debug.LogError("GhostWorldController necesita GhostType y GhostRoomMarker asignados.", this);
                return;
            }

            var (seed, typeIndex, roomIndex, aggression) = GhostSessionDraw.Choose(ghostTypes, favoriteRoomMarkers.Length,
                gameConfig != null ? gameConfig.GhostHuntStartAggressionMinimum : 0.5f,
                gameConfig != null ? gameConfig.GhostHuntStartAggressionMaximum : 0.5f, forcedGhostForTesting);

            if (online)
            {
                NetworkSeed = seed;
                NetworkTypeIndex = typeIndex;
                NetworkRoomIndex = roomIndex;
                NetworkAggression = aggression;
                NetworkSessionInitialized = true;
            }
            StartChapter(online);
            localArchiveSeed = seed;
            _localType = ghostTypes[typeIndex];
            _localFavoriteRoom = favoriteRoomMarkers[roomIndex];
            _localAggression = aggression;
            _activated = false;

            if (GhostSessionDraw.QaEnabled)
                Debug.Log($"[V2-04 QA] Sorteo semilla={seed} tipo={CurrentType?.DisplayName} sala={FavoriteRoom?.RoomName} agresividad={aggression:0.000}", this);
            if (CurrentType.GhostPrefab == null)
                Debug.LogError($"GhostType {CurrentType.DisplayName} no tiene prefab asignado.", CurrentType);
        }

        public void RegisterAgent(GhostAgent agent)
        {
            _agent = agent;
            if (agent != null) _activated = true;
            InitializeRegisteredAgent();
        }

        private void InitializeRegisteredAgent()
        {
            if (_agent == null || _agent.IsInitialized) return;
            var type = CurrentType;
            if (type != null) _agent.Initialize(type, gameConfig, FavoriteRoom, Aggression);
        }

        [Networked] private int NetworkExcludedMask { get; set; }
        private int _localExcludedMask;
        public int ExcludedMask => IsNetworkSession ? NetworkExcludedMask : _localExcludedMask;

        public void RecordReading(GhostEvidence evidence)
        {
            if (!CurrentType || LocalHunter) return;
            if (IsNetworkSession && !HasStateAuthority) RPC_RecordReading((byte)evidence);
            else ApplyReading(evidence);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RecordReading(byte index, RpcInfo info = default)
        {
            if (!IsHunter(info.Source) && Enum.IsDefined(typeof(GhostEvidence), (int)index))
                ApplyReading((GhostEvidence)index);
        }

        private void ApplyReading(GhostEvidence evidence)
        {
            if (!CurrentType) return;
            if (CurrentType.Evidences.Contains(evidence)) MarkEvidence(evidence);
            else if (IsNetworkSession) NetworkExcludedMask |= 1 << (int)evidence;
            else _localExcludedMask |= 1 << (int)evidence;
        }

        public void MarkEvidence(GhostEvidence evidence)
        {
            if (!IsNetworkSession)
            {
                _localEvidenceMask |= 1 << (int)evidence;
                return;
            }
            if (HasStateAuthority) AddEvidence(evidence);
            else RPC_MarkEvidence((byte)evidence);
        }

        public void SelectGhost(GhostType ghost)
        {
            var index = ghostTypes == null ? -1 : Array.IndexOf(ghostTypes, ghost);
            if (index < 0) return;
            if (!IsNetworkSession) _localSelectedGhost = ghost;
            else if (HasStateAuthority) NetworkSelectedGhostIndex = index;
            else RPC_SelectGhost(index);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_MarkEvidence(byte evidenceIndex)
        {
            var evidence = (GhostEvidence)evidenceIndex;
            if (Enum.IsDefined(typeof(GhostEvidence), evidence) && CurrentType != null && CurrentType.Evidences.Contains(evidence))
                AddEvidence(evidence);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SelectGhost(int typeIndex)
        {
            if (GetTypeAt(typeIndex) != null) NetworkSelectedGhostIndex = typeIndex;
        }

        private void AddEvidence(GhostEvidence evidence) => NetworkEvidenceMask |= 1 << (int)evidence;

        public void RequestRitualItemPlacement(int slot)
        {
            if (!IsNetworkSession) { _localRitualPlacedItems = (byte)Mathf.Min(3, _localRitualPlacedItems + 1); return; }
            if (HasStateAuthority) AddRitualItem(slot, Runner.LocalPlayer); else RPC_PlaceRitualItem(slot);
        }

        public void RequestRitualCandleLighting(int slot)
        {
            if (!IsNetworkSession) { _localRitualLitCandles = (byte)Mathf.Min(3, _localRitualLitCandles + 1); return; }
            if (HasStateAuthority) AddRitualCandle(slot); else RPC_LightRitualCandle(slot);
        }

        public void RequestRitualItemPickup(int index)
        {
            if (index < 0 || index >= 3 || !IsNetworkSession) return;
            if (HasStateAuthority) MarkRitualItemPicked(index);
            else RPC_PickRitualItem(index);
        }

        public void BeginRitual()
        {
            if (!IsNetworkSession || !HasStateAuthority || NetworkRitualActive || NetworkRitualWavesComplete) return;
            if (NetworkRitualPlacedItems < 3 || NetworkRitualLitCandles < 3 ||
                SelectedGhost == null || RitualBlocker != null || (!Possessed && !TrySummonAtRitualCircle())) return;
            NetworkRitualSelection = NetworkSelectedGhostIndex;
            NetworkRitualActive = true;
            NetworkRitualWave = 0;
            NetworkRitualWaveElapsed = 0f;
            TriggerNetworkRitualWave();
        }

        public void AdvanceRitual(float deltaTime, float waveDuration)
        {
            if (!IsNetworkSession || !HasStateAuthority || !NetworkRitualActive || waveDuration <= 0f) return;
            NetworkRitualWaveElapsed += deltaTime;
            if (NetworkRitualWaveElapsed < waveDuration) return;
            NetworkRitualWaveElapsed = 0f;
            if (NetworkRitualWave < 2) NetworkRitualWave++;
            else
            {
                NetworkRitualActive = false;
                NetworkRitualWavesComplete = true;
            }
            if (NetworkRitualActive) TriggerNetworkRitualWave();
        }

        public void SetRitualCircle(Transform circle) => _ritualCircle = circle;

        public bool TrySummonAtRitualCircle()
        {
            if (PlayerOnly) return false;
            if (_ritualCircle == null || CurrentType == null || (IsNetworkSession && !HasStateAuthority) ||
                Time.unscaledTime < _nextRitualSummon) return false;

            var center = _ritualCircle.position;
            foreach (var direction in new[] { _ritualCircle.forward, _ritualCircle.right, -_ritualCircle.forward, -_ritualCircle.right })
            {
                if (!NavMesh.SamplePosition(center + direction * 2.1f, out var hit, 0.85f, NavMesh.AllAreas) ||
                    Mathf.Abs(hit.position.y - center.y) > 0.85f ||
                    Physics.Linecast(center + Vector3.up, hit.position + Vector3.up, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) continue;

                _agent = _agent != null ? _agent : FindAnyObjectByType<GhostAgent>();
                var facing = Quaternion.LookRotation(-direction, Vector3.up);
                if (_agent == null)
                {
                    SpawnAgent(hit.position, facing);
                    if (_agent != null && _agent.IsInitialized) return true;
                }
                else if (_agent.MoveToRitual(hit.position, facing)) return true;
            }
            _nextRitualSummon = Time.unscaledTime + 1f;
            return false;
        }

        public void ActivateForRitual()
        {
            if (IsNetworkSession && !HasStateAuthority) return;
            ActivateAtFavoriteRoom();
        }

        private void TriggerNetworkRitualWave()
        {
            if (Possessed) return;
            var waveScale = NetworkRitualWave + 1f;
            var durationScale = gameConfig != null ? gameConfig.RitualWaveHuntDurationMultiplier : 1f;
            var speedScale = gameConfig != null ? gameConfig.RitualWaveSpeedMultiplier : 1f;
            Agent?.TriggerRitualHunt(durationScale * waveScale, speedScale * waveScale);
        }

        public void ResolveRitual(bool victory)
        {
            if (!IsNetworkSession || !HasStateAuthority || !NetworkRitualWavesComplete) return;
            NetworkRitualVictory = victory;
            NetworkRitualFailed = !victory;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_PlaceRitualItem(int slot, RpcInfo info = default) => AddRitualItem(slot, info.Source);

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_LightRitualCandle(int slot) => AddRitualCandle(slot);

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_PickRitualItem(int index) => MarkRitualItemPicked(index);

        private void MarkRitualItemPicked(int index)
        {
            if (!HasStateAuthority) return;
            switch (index)
            {
                case 0: NetworkRitualItem0Picked = true; break;
                case 1: NetworkRitualItem1Picked = true; break;
                case 2: NetworkRitualItem2Picked = true; break;
            }
        }

        private void AddRitualItem(int slot, PlayerRef claimant)
        {
            if (!HasStateAuthority || slot != NetworkRitualPlacedItems || slot >= 3) return;
            OfferingOwners.Set(slot, claimant);
            NetworkRitualPlacedItems++;
        }

        private void AddRitualCandle(int slot)
        {
            if (HasStateAuthority && NetworkRitualPlacedItems >= 3 && slot == NetworkRitualLitCandles && slot < 3)
                NetworkRitualLitCandles++;
        }

        private void ActivateAtFavoriteRoom()
        {
            if (_activated || FavoriteRoom == null || CurrentType == null || CurrentType.GhostPrefab == null) return;
            var existing = FindFirstObjectByType<GhostAgent>();
            if (existing != null)
            {
                _agent = existing;
                _activated = true;
                return;
            }
            var position = FavoriteRoom.transform.position;
            if (!IndoorMap.TrySampleNearRoomMarker(position, out var destination)) return;
            SpawnAgent(destination, FavoriteRoom.transform.rotation);
        }

        private void SpawnAgent(Vector3 position, Quaternion rotation)
        {
            if (PlayerOnly || CurrentType == null || CurrentType.GhostPrefab == null) return;
            if (IsNetworkSession)
            {
                var ghostObject = Runner.Spawn(CurrentType.GhostPrefab, position, rotation, null,
                    (runner, spawnedObject) => spawnedObject.GetComponent<GhostAgent>()?.Initialize(CurrentType, gameConfig, FavoriteRoom, Aggression));
                _agent = ghostObject != null ? ghostObject.GetComponent<GhostAgent>() : null;
            }
            else
            {
                var ghost = Instantiate(CurrentType.GhostPrefab, position, rotation);
                _agent = ghost.GetComponent<GhostAgent>();
                if (_agent == null) _agent = ghost.AddComponent<GhostAgent>();
                _agent.Initialize(CurrentType, gameConfig, FavoriteRoom, Aggression);
            }
            _activated = _agent != null;
        }

        private GhostType GetTypeAt(int index) => ghostTypes != null && index >= 0 && index < ghostTypes.Length ? ghostTypes[index] : null;
        private GhostRoomMarker GetRoomAt(int index) => favoriteRoomMarkers != null && index >= 0 && index < favoriteRoomMarkers.Length ? favoriteRoomMarkers[index] : null;
    }
}
