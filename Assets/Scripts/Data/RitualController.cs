using System.Collections.Generic;
using UnityEngine;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;
using UltimaCinta.Player;
namespace UltimaCinta.Data
{
    [DisallowMultipleComponent]
    public sealed class RitualController : MonoBehaviour
    {
        [SerializeField] private GameConfig gameConfig;
        [SerializeField] private GhostWorldController ghostWorld;
        [SerializeField] private GhostJournal journal;
        [SerializeField] private NightClock nightClock;
        [SerializeField] private bool useVanStock;
        [SerializeField] private Transform[] ritualItemPoints;
        [SerializeField] private Transform ritualCircle;
        [SerializeField] private Transform[] candlePoints;
        private GhostType _preparedType;
        private int _placedItems;
        private int _litCandles;
        private int _wave;
        private float _waveTimer;
        private bool _ritualActive;
        private GhostType _ritualSelection;
        private GhostType ChosenGhost => ghostWorld?.SelectedGhost ?? journal?.SelectedGhost;
        public string CirclePrompt => _ritualComplete ? "Ritual terminado" : _ritualActive ? $"Oleada {_wave + 1}/3" :
            _placedItems < 3 ? "E — colocar ofrenda" : _litCandles < 3 ? "E — encender vela" :
            ChosenGhost == null ? "J — selecciona el fantasma para iniciar" : "Invocando al fantasma";
        private bool _ritualFailed;
        private bool _ritualComplete;
        private bool _isNetworkSession;
        private bool _networkRequestPending;
        private PlayerInventory _claimInventory;
        private InventoryItem _pendingOffering;
        private int _requestedSlot;
        private float _retryAt;

        private int _visualPlacedItems;
        private float _deathCheckTimer;
        private SanityController[] _players = System.Array.Empty<SanityController>();
        private string _status = "Encuentra los tres objetos rituales y llevalos al sotano.";
        public GhostType PreparedType => _preparedType;
        public bool IsActive => _ritualActive;
        public int PlacedItems => _placedItems;
        public int LitCandles => _litCandles;
        public void Configure(GameConfig config, GhostWorldController world, GhostJournal selectedJournal, NightClock clock,
            Transform[] itemPoints, Transform circle, Transform[] candles)
        {
            gameConfig = config; ghostWorld = world; journal = selectedJournal; nightClock = clock;
            ritualItemPoints = itemPoints; ritualCircle = circle; candlePoints = candles;
            if (ghostWorld != null) ghostWorld.SetRitualCircle(ritualCircle);
        }
        private void Awake()
        {
            if (ghostWorld != null) ghostWorld.SetRitualCircle(ritualCircle);
            if (journal == null) journal = FindFirstObjectByType<GhostJournal>();
            _players = FindObjectsByType<SanityController>(FindObjectsSortMode.None);
        }
        private void Update()
        {
            var networkReady = ghostWorld != null && ghostWorld.IsNetworkSession;
            if (_isNetworkSession && !networkReady) return;

            PrepareItemsWhenGhostChosen();
            if (networkReady)
            {
                _isNetworkSession = true;
                SyncNetworkRitual();
                return;
            }
            if (!_ritualActive && !_ritualComplete && _placedItems == 3 && _litCandles == 3)
                StartRitual();
            if (_ritualActive && (nightClock == null || !nightClock.HasEnded)) UpdateWaves();
            if (nightClock == null) return;
            _deathCheckTimer -= Time.deltaTime;
            if (_deathCheckTimer <= 0f)
            {
                _deathCheckTimer = 1f;
                var alive = 0;
                foreach (var player in _players) if (player != null && !player.IsDead) alive++;
                if (_players.Length > 0 && alive == 0) nightClock.FinishDeath();
            }
        }
        private void PrepareItemsWhenGhostChosen()
        {
            var type = ghostWorld == null ? null : ghostWorld.CurrentType;
            if (type == null || type == _preparedType || type.RitualItems == null || type.RitualItems.Count != 3) return;
            _preparedType = type;
            if (useVanStock) return;
            if (ritualItemPoints == null || ritualItemPoints.Length < 3)
            {
                Debug.LogError("RitualController necesita al menos tres puntos POI_ObjetoRitual.", this);
                return;
            }
            var available = new List<Transform>(ritualItemPoints);
            var stableSeed = 17;
            foreach (var character in type.name) stableSeed = unchecked(stableSeed * 31 + character);
            var random = new System.Random(stableSeed);
            for (var index = 0; index < type.RitualItems.Count; index++)
            {
                var pointIndex = random.Next(0, available.Count);
                var point = available[pointIndex];
                available.RemoveAt(pointIndex);
                var pickupObject = new GameObject("ObjetoRitual_" + type.RitualItems[index].DisplayName);
                pickupObject.transform.SetPositionAndRotation(point.position, point.rotation);
                var collider = pickupObject.AddComponent<SphereCollider>();
                collider.radius = 0.7f;
                var pickup = pickupObject.AddComponent<PickupInteractable>();
                pickup.SetItem(type.RitualItems[index]);
                if (ghostWorld.IsNetworkSession) pickup.ConfigureNetworkRitualItem(ghostWorld, index);
                if (ghostWorld.IsRitualItemPicked(index))
                {
                    foreach (var renderer in pickupObject.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
                    foreach (var pickupCollider in pickupObject.GetComponentsInChildren<Collider>(true)) pickupCollider.enabled = false;
                }
            }
        }
        public bool TryPlace(GameObject interactor)
        {
            if (_preparedType == null || interactor == null || (nightClock != null && nightClock.HasEnded)) return false;
            if (interactor.TryGetComponent<SanityController>(out var sanity) && sanity.IsDead) return false;
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (Application.isPlaying && ghostWorld && ghostWorld.Seals < 3 &&
                gameObject.scene.name == "Mansion_Generated")
            {
                inventory?.ShowMessage("Abre los tres sellos del archivo antes del ritual. Consulta el diario.");
                return false;
            }
            if (Application.isPlaying && ghostWorld && gameObject.scene.name == "Mansion_Generated" &&
                ghostWorld.ConfirmedEvidence < ghostWorld.RequiredEvidence)
            {
                inventory?.ShowMessage($"Esta cinta necesita {ghostWorld.RequiredEvidence} evidencias válidas en el diario.");
                return false;
            }
            if (inventory == null) return false;
            var placedCount = _isNetworkSession ? ghostWorld.RitualPlacedItems : _placedItems;
            var candleCount = _isNetworkSession ? ghostWorld.RitualLitCandles : _litCandles;
            if (_networkRequestPending) return false;
            if (placedCount < 3)
            {
                var required = _preparedType.RitualItems[placedCount];
                if (!inventory.TryRemove(required.DisplayName))
                {
                    inventory.ShowMessage("Falta " + required.DisplayName + " para el circulo.");
                    return false;
                }
                if (_isNetworkSession)
                {
                    _claimInventory = inventory;
                    _pendingOffering = required;
                    _requestedSlot = placedCount;
                    _retryAt = Time.unscaledTime + gameConfig.GhostTargetRefreshSeconds;
                    ghostWorld.RequestRitualItemPlacement(placedCount);
                    _networkRequestPending = true;
                }
                else
                {
                    CreateOffering(placedCount);
                    _placedItems++;
                }
                _status = $"Objetos colocados: {placedCount + 1}/3";
                inventory.ShowMessage(_status);
                return true;
            }
            if (candleCount < 3)
            {
                if (_isNetworkSession)
                {
                    _requestedSlot = candleCount;
                    _retryAt = Time.unscaledTime + gameConfig.GhostTargetRefreshSeconds;
                    ghostWorld.RequestRitualCandleLighting(candleCount);
                    _networkRequestPending = true;
                }
                else
                {
                    _litCandles++;
                    SetCandleLit(_litCandles - 1, true);
                }
                _status = $"Velas encendidas: {candleCount + 1}/3";
                inventory.ShowMessage(_status);
                if (!_isNetworkSession && _litCandles == 3) StartRitual();
                return true;
            }
            return false;
        }
        private void CreateCandleLight(Transform point)
        {
            var lightObject = new GameObject("LlamaVela");
            lightObject.transform.SetParent(point, false);
            lightObject.transform.localPosition = Vector3.up * 0.45f;
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.2f);
            light.range = gameConfig.RitualCandleLightRange;
            light.intensity = gameConfig.RitualCandleLightIntensity;
        }

        private void CreateOffering(int index)
        {
            if (ritualCircle == null || _preparedType == null || index < 0 || index >= _preparedType.RitualItems.Count) return;
            var required = _preparedType.RitualItems[index];
            var visualRoot = new GameObject("Ofrenda_" + required.DisplayName);
            visualRoot.transform.SetParent(ritualCircle, false);
            visualRoot.transform.localPosition = Vector3.up * 0.12f + Quaternion.Euler(0f, 120f * index, 0f) * Vector3.forward * 0.65f;
            ItemVisualFactory.CreateVisual(required, visualRoot.transform, 0.35f);
        }

        private void SetCandleLit(int index, bool lit)
        {
            if (candlePoints == null || index < 0 || index >= candlePoints.Length || candlePoints[index] == null) return;
            var candleLight = candlePoints[index].Find("LlamaVela")?.GetComponent<Light>();
            if (candleLight == null) candleLight = candlePoints[index].GetComponentInChildren<Light>(true);
            if (candleLight == null)
            {
                CreateCandleLight(candlePoints[index]);
                candleLight = candlePoints[index].Find("LlamaVela")?.GetComponent<Light>();
            }
            if (candleLight != null) candleLight.enabled = lit;
        }

        private void SyncNetworkRitual()
        {
            var placed = ghostWorld.RitualPlacedItems;
            var candles = ghostWorld.RitualLitCandles;
            if (_networkRequestPending)
            {
                bool confirmed = (_pendingOffering ? placed : candles) > _requestedSlot;
                if (confirmed)
                {
                    if (_pendingOffering && !ghostWorld.PlacedByLocalPlayer(_requestedSlot) && _claimInventory)
                    {
                        var sanity = _claimInventory.GetComponent<SanityController>();
                        if ((sanity && sanity.IsDead) || !_claimInventory.TryAdd(_pendingOffering))
                            if (!DroppedItemSpawner.Spawn(_pendingOffering, _claimInventory.transform)) return;
                    }
                    _pendingOffering = null;
                    _claimInventory = null;
                    _networkRequestPending = false;
                }
                else if (Time.unscaledTime >= _retryAt)
                {
                    _retryAt = Time.unscaledTime + gameConfig.GhostTargetRefreshSeconds;
                    if (_pendingOffering) ghostWorld.RequestRitualItemPlacement(_requestedSlot);
                    else ghostWorld.RequestRitualCandleLighting(_requestedSlot);
                }
            }
            while (_visualPlacedItems < placed)
            {
                CreateOffering(_visualPlacedItems);
                _visualPlacedItems++;
            }
            for (var index = 0; index < 3; index++) SetCandleLit(index, index < candles);

            _placedItems = placed;
            _litCandles = candles;
            _wave = ghostWorld.RitualWave;
            _ritualActive = ghostWorld.RitualActive;
            _ritualComplete = ghostWorld.RitualWavesComplete;
            _ritualFailed = ghostWorld.RitualFailed;
            if (ghostWorld.RitualVictory) _status = "EL FANTASMA FUE EXPULSADO - VICTORIA";
            else if (_ritualFailed) _status = "RITUAL FALLIDO - EL FANTASMA SE HA ENFURECIDO";
            else if (_ritualActive) _status = $"OLEADA {_wave + 1}/3 - Resiste dentro del circulo.";
            else if (_placedItems == 3 && _litCandles == 3) _status = ReadyStatus();
            else if (_litCandles > 0) _status = $"Velas encendidas: {_litCandles}/3";
            else _status = $"Objetos colocados: {_placedItems}/3";
        }
        private string ReadyStatus() => ChosenGhost == null
            ? "Círculo listo. Pulsa J y selecciona un fantasma para iniciar."
            : "Círculo listo. Invocando al fantasma en el sótano…";

        private void StartRitual()
        {
            if (nightClock == null || nightClock.HasEnded || gameConfig == null) return;
            var selection = ChosenGhost;
            if (selection == null)
            {
                _status = ReadyStatus();
                return;
            }
            if (ghostWorld == null || !ghostWorld.TrySummonAtRitualCircle())
            {
                _status = "La invocación está esperando un punto libre en la sala.";
                return;
            }
            _ritualSelection = selection;
            _ritualActive = true;
            _wave = 0;
            _waveTimer = 0f;
            _status = "OLEADA 1/3 — El fantasma está en la sala.";
            StartWave();
        }
        private void UpdateWaves()
        {
            _waveTimer += Time.deltaTime;
            if (_waveTimer < gameConfig.RitualWaveDurationSeconds) return;
            _waveTimer = 0f;
            _wave++;
            if (_wave >= 3)
            {
                _ritualActive = false;
                _ritualComplete = true;
                if (_ritualSelection == _preparedType)
                {
                    _status = "EL FANTASMA FUE EXPULSADO - VICTORIA";
                    nightClock.FinishVictory();
                }
                else
                {
                    _ritualFailed = true;
                    _status = "RITUAL FALLIDO - EL FANTASMA SE HA ENFURECIDO";
                    ghostWorld.Agent?.Enrage(gameConfig.RitualFailureSpeedMultiplier);
                }
                return;
            }
            _status = $"OLEADA {_wave + 1}/3 - La caceria se intensifica.";
            StartWave();
        }
        private void StartWave()
        {
            var ghost = ghostWorld == null ? null : ghostWorld.Agent;
            if (ghost == null) return;
            var scale = _wave + 1f;
            ghost.TriggerRitualHunt(gameConfig.RitualWaveHuntDurationMultiplier * scale,
                gameConfig.RitualWaveSpeedMultiplier * scale);
        }
        private void OnGUI()
        {
            if (_placedItems == 0 && _litCandles == 0) return;
            GUI.color = Color.white;
            GUI.Label(new Rect(24f, 214f, 720f, 28f), _status);
            if (_ritualFailed) GUI.Label(new Rect(24f, 242f, 620f, 24f), "Escapa o sobrevive hasta el amanecer.");
        }
    }
}
