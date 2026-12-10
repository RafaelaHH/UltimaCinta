using Fusion;
using UnityEngine;
using UltimaCinta.CameraSystem;
using UltimaCinta.Interaction;

namespace UltimaCinta.Player
{
    [DisallowMultipleComponent]
    public sealed partial class NetworkPlayerAvatar : NetworkBehaviour
    {
        [SerializeField] private GameObject remoteBody;
        [SerializeField] private Light remoteFlashlight;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private Transform viewPivot;
        [SerializeField] private FlashlightController flashlightController;
        [SerializeField] private CameraResourceController cameraResources;
        [Networked] private byte NetworkMovementState { get; set; }
        public byte MovementState => _networkStarted ? NetworkMovementState : (byte)0;
        [Networked] private NetworkBool NetworkFlashlightOn { get; set; }
        public bool FlashlightOn => _networkStarted && NetworkFlashlightOn;
        [Networked] private NetworkBool NetworkCameraPowered { get; set; }
        [Networked] private NetworkBool NetworkCameraRecording { get; set; }
        public bool CameraRecording => _networkStarted && NetworkCameraRecording;
        public bool CameraPowered => _networkStarted && NetworkCameraPowered;
        [Networked] private NetworkBool NetworkNightVisionOn { get; set; }
        public bool NightVisionOn => _networkStarted && NetworkNightVisionOn;
        [Networked] private float NetworkViewPitch { get; set; }
        public float ViewPitch => _networkStarted ? NetworkViewPitch : 0f;
        private PlayerInteractionController archiveInput;
        [Networked] public int HeldLetter { get; private set; }
        [Networked] private NetworkBool NetworkDead { get; set; }
        public bool IsDead => _networkStarted && NetworkDead;
        public static readonly System.Collections.Generic.List<NetworkPlayerAvatar> ActivePlayers = new();
        [Networked] private NetworkBool NetworkInsideVan { get; set; }
        public bool InsideVan => _networkStarted && NetworkInsideVan;
        [Networked] private float NetworkCameraFieldOfView { get; set; }
        public float CameraFieldOfView => _networkStarted ? NetworkCameraFieldOfView : 60f;
        [Networked] private NetworkBool NetworkHidden { get; set; }
        public bool IsHidden => _networkStarted && NetworkHidden;
        [Networked] private float NetworkSanity { get; set; }
        public float Sanity => _networkStarted ? NetworkSanity : 100f;
        [Networked] private NetworkBool NetworkCarriesGarlic { get; set; }
        public bool CarriesGarlic => _networkStarted && NetworkCarriesGarlic;
        [Networked] private int NetworkInventorySlotOne { get; set; }
        [Networked] private int NetworkInventorySlotTwo { get; set; }
        [Networked] private int NetworkInventorySlotThree { get; set; }
        [Networked] private NetworkBool NetworkHasCamcorder { get; set; }
        public bool HasCamcorder => _networkStarted && NetworkHasCamcorder;
        public int GetInventoryItemIndex(int slot) => !_networkStarted ? -1 : slot switch
        {
            0 => NetworkInventorySlotOne - 1,
            1 => NetworkInventorySlotTwo - 1,
            2 => NetworkInventorySlotThree - 1,
            _ => -1
        };
        private UltimaCinta.Data.NetworkItemCatalog _itemCatalog;
        public Transform ViewPivot => viewPivot;
        private static readonly int[] RemoteAnimation = {
            Animator.StringToHash("Base Layer.Idle"), Animator.StringToHash("Base Layer.Walk"),
            Animator.StringToHash("Base Layer.Run"), Animator.StringToHash("Base Layer.Crouch"),
            Animator.StringToHash("Base Layer.Filmar"), Animator.StringToHash("Base Layer.Attack"),
            Animator.StringToHash("Base Layer.CrouchIdle")
        };
        private Animator _remoteAnimator;
        private int _remotePose = -1;
        private void Awake()
        {
            ActivePlayers.Add(this);
            if (remoteBody != null) remoteBody.SetActive(false);
        }
        private void OnDestroy() { if (spectralView) RenderSettings.ambientLight = previousAmbient; ReleaseVoice(); ActivePlayers.Remove(this); }
        [Networked] public NetworkBool ShelteredAfterEncounter { get; private set; }
        public void SetHidden(bool hidden)
        {
            if (!_networkStarted || !HasStateAuthority) return;
            NetworkHidden = hidden;
            if (hidden && investigation && investigation.Encounter == UltimaCinta.Ghost.EncounterPhase.Flee)
                ShelteredAfterEncounter = true;
        }
        private VanSupplyInteractable _van;
        private FirstPersonMovementController _movement;
        private FirstPersonLookController _look;
        private bool _showDiagnostics;
        private bool _networkStarted;
        private bool _deathReported;
        public bool IsNetworkStarted => _networkStarted;
        public bool IsLocalPlayer => _networkStarted && Object.HasStateAuthority && !Object.NetworkTypeId.IsSceneObject;
        public NetworkRunner ActiveRunner => _networkStarted ? Runner : null;

        public override void Spawned()
        {
            _networkStarted = true;
            archiveInput = GetComponent<PlayerInteractionController>();
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (flashlightController == null) flashlightController = GetComponent<FlashlightController>();
            if (cameraResources == null) cameraResources = GetComponent<CameraResourceController>();
            _itemCatalog = Resources.Load<UltimaCinta.Data.NetworkItemCatalog>("NetworkItemCatalog");
            if (viewPivot == null) viewPivot = GetComponentInChildren<Camera>(true)?.transform.parent;

            // La mansión conserva un avatar de escena para el modo individual. En online
            // se retira al cargar la escena; jamás debe activar una segunda cámara/input.
            var isLocalPlayer = Object.HasStateAuthority && !Object.NetworkTypeId.IsSceneObject;
            var localBehaviours = GetComponentsInChildren<MonoBehaviour>(true);
            foreach (var behaviour in localBehaviours)
            {
                if (behaviour == this || behaviour is SimulationBehaviour || behaviour is NetworkObject ||
                    behaviour is UltimaCinta.Audio.PlayerAudioController ||
                    behaviour is CamcorderRecording ||
                    behaviour is UltimaCinta.UI.PauseMenuController ||
                    behaviour is UltimaCinta.UI.VanTutorialGuide) continue;
                behaviour.enabled = isLocalPlayer;
            }
            GetComponent<UltimaCinta.Audio.PlayerAudioController>()?.ConfigureRole(isLocalPlayer);
            GetComponent<UltimaCinta.CameraSystem.FoundFootageEffects>()?.ConfigureRole(isLocalPlayer);
            GetComponent<UltimaCinta.UI.PauseMenuController>()?.ConfigureRole(isLocalPlayer);
            GetComponent<UltimaCinta.UI.VanTutorialGuide>()?.ConfigureRole(isLocalPlayer);

            var cameras = GetComponentsInChildren<Camera>(true);
            foreach (var playerCamera in cameras) playerCamera.enabled = isLocalPlayer;
            var listeners = GetComponentsInChildren<AudioListener>(true);
            foreach (var listener in listeners) listener.enabled = isLocalPlayer;
            if (remoteBody != null)
            {
                remoteBody.SetActive(!isLocalPlayer);
                var children = remoteBody.transform.childCount;
                for (var i = 0; i < children; i++)
                {
                    var choice = remoteBody.transform.GetChild(i);
                    var selected = i == Object.StateAuthority.AsIndex % children;
                    choice.gameObject.SetActive(selected);
                    if (selected) _remoteAnimator = choice.Find("PlayerRig")?.GetComponent<Animator>();
                }
                _remotePose = -1;
            }
            // Fusion posiciona el clon al aparecer. Reiniciar la cápsula aplica esa pose al motor físico.
            if (TryGetComponent<CharacterController>(out var controller))
            {
                controller.enabled = false;
                controller.enabled = isLocalPlayer;
            }
            if (isLocalPlayer)
            {
                // Dos instancias en el mismo PC o una ventana sin foco no deben congelar el juego.
                Application.runInBackground = true;
                if (Time.timeScale <= 0f) Time.timeScale = 1f;
                _van = FindAnyObjectByType<VanSupplyInteractable>();
                _movement = GetComponent<FirstPersonMovementController>();
                _look = GetComponent<FirstPersonLookController>();
                _movement?.UseNetworkSimulation();
                _look?.UseNetworkSimulation();
                NetworkInsideVan = _van != null && _van.ContainsInvestigator(transform.position);
                NetworkSanity = 100f;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            ApplyRemoteVisuals();
        }

        private UltimaCinta.Ghost.GhostWorldController investigation;
        public bool IsGhostPlayer => investigation && IsLocalPlayer && investigation.LocalHunter;
        public bool Captive => IsNetworkStarted && investigation && investigation.IsCaged(Object.StateAuthority);
        public bool IsBanished => IsGhostPlayer && investigation.ReadyToLeave;
        private bool spectralView;
        private Color previousAmbient;
        private int heardPassage, appliedPassage;
        private GameObject ghostModel;
        private Animator ghostAnimator;
        private int ghostPose = -1;
        private static readonly int[] HunterPoses = {
            Animator.StringToHash("Base Layer.Idle"), Animator.StringToHash("Base Layer.Walk"),
            Animator.StringToHash("Base Layer.Run"), Animator.StringToHash("Base Layer.Stalk"),
            Animator.StringToHash("Base Layer.Attack"), Animator.StringToHash("Base Layer.Cubrir")
        };

        private void ConfigureSpectralView()
        {
            spectralView = true;
            previousAmbient = RenderSettings.ambientLight;
            RenderSettings.ambientLight = investigation.Config.spectralAmbient;
            if (flashlightController && flashlightController.IsOn) flashlightController.Toggle();
            GetComponent<FoundFootageEffects>()?.ConfigureRole(false);
            var camera = GetComponentInChildren<Camera>();
            if (camera) camera.cullingMask |= LayerMask.GetMask("Ghost");
            foreach (var behaviour in GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour is PlayerActionRouter or PlayerInventory or PlayerStatusOverlay or FlashlightController or
                    CameraResourceController or CamcorderRecording or CamcorderOverlay or PlayerCameraInput or FoundFootageEffects or
                    UltimaCinta.Ghost.ArchiveCinematic or UltimaCinta.Ghost.GhostCameraInterference or UltimaCinta.Ghost.SanityController or
                    UltimaCinta.UI.TapeObjectives or UltimaCinta.UI.FieldMinimap or UltimaCinta.UI.VanTutorialGuide)
                    behaviour.enabled = false;
        }

        private bool transportedToPrison;
        private void Update()
        {
            UpdateVoice();
            if (!investigation) investigation = FindAnyObjectByType<UltimaCinta.Ghost.GhostWorldController>();
            if (_networkStarted && investigation && investigation.Possessed && investigation.IsHunter(Object.StateAuthority) && heardPassage != investigation.PassageNumber)
            {
                heardPassage = investigation.PassageNumber;
                AudioSource.PlayClipAtPoint(UltimaCinta.Audio.AudioCueLibrary.Impact(), investigation.PassagePoint + Vector3.up);
            }
            if (!IsLocalPlayer) return;
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (investigation && investigation.Possessed && !IsGhostPlayer && !IsDead && keys != null && Cursor.lockState == CursorLockMode.Locked)
            {
                int rune = keys.leftArrowKey.wasPressedThisFrame ? 0 : keys.upArrowKey.wasPressedThisFrame ? 1 : keys.rightArrowKey.wasPressedThisFrame ? 2 : -1;
                if (rune >= 0) investigation.TryRescue(this,rune);
            }
            if (IsGhostPlayer && Cursor.lockState == CursorLockMode.Locked &&
                UnityEngine.InputSystem.Keyboard.current?.bKey.wasPressedThisFrame == true) investigation.InvokePresence(false);
            if (IsGhostPlayer && Cursor.lockState == CursorLockMode.Locked)
            {
                if (UnityEngine.InputSystem.Keyboard.current?.rKey.wasPressedThisFrame == true) investigation.InvokePresence(true);
                if (UnityEngine.InputSystem.Mouse.current?.rightButton.wasPressedThisFrame == true) investigation.HurtHeld();
            }
            if (IsGhostPlayer && !spectralView) ConfigureSpectralView();
            if (IsGhostPlayer && Cursor.lockState == CursorLockMode.Locked && UnityEngine.InputSystem.Keyboard.current?.tKey.wasPressedThisFrame == true)
                investigation.RequestPassage();
            if (investigation && investigation.LocalHunter && !IsDead && Cursor.lockState == CursorLockMode.Locked &&
                UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame == true)
                investigation.TryStrike();
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.f3Key.wasPressedThisFrame)
                _showDiagnostics = !_showDiagnostics;
        }

        private void OnGUI()
        {
            if (IsLocalPlayer && !IsDead && Cursor.lockState == CursorLockMode.Locked)
                GUI.Box(new Rect(12f, 12f, 220f, 30f), voiceStatus ?? "V · Mantener para hablar");
            if (IsLocalPlayer && investigation && investigation.Possessed && !IsDead && Cursor.lockState == CursorLockMode.Locked)
                GUI.Box(new Rect(12, 48, Mathf.Min(490,Screen.width-24), 30), PossessionHint());
            if (!_showDiagnostics || !_networkStarted || !Object.HasStateAuthority) return;
            var movement = GetComponent<FirstPersonMovementController>();
            var look = GetComponent<FirstPersonLookController>();
            var controller = GetComponent<CharacterController>();
            var text = $"[F3] jugador local={Object.StateAuthority} autoridad={Object.HasStateAuthority}\n" +
                       $"input={(inputReader != null && inputReader.enabled)} mover={(movement != null && movement.enabled)} mirar={(look != null && look.enabled)}\n" +
                       $"cc={(controller != null && controller.enabled)} move={(inputReader != null ? inputReader.Move : Vector2.zero)} timeScale={Time.timeScale}\n" +
                       $"cursor={Cursor.lockState} foco={Application.isFocused} pos={transform.position} muerto={NetworkDead}";
            GUI.Box(new Rect(10f, 240f, 520f, 92f), text);
        }

        internal string PossessionHint()
        {
            if (investigation.LocalHunter)
            {
                if (investigation.ReadyToLeave) return "EXPULSADO · El ritual te ha vencido";
                if (investigation.HunterParalyzed) return "PARALIZADO · Una protección te inmoviliza";
                if (investigation.Holding)
                    return investigation.HeldIsVulnerable ? "Tercera captura · Clic: encerrar · Derecho: matar" : "Lo llevas vivo · Clic: encerrar · Derecho: dañar cordura";
                return investigation.HunterArmed ? "Clic · Agarrar   |   R · Asustar   |   B · Poder   |   T · Traslado" :
                    "J · Ver dónde está tu fragmento   |   R · Asustar   |   B · Poder";
            }
            if (investigation.CarryPoint(Object.StateAuthority,out _)) return "Sigues vivo · El fantasma te está llevando";
            var rescue = investigation.PrisonHint(this);
            if (rescue != null && (!Captive || investigation.PrisonPoint(Object.StateAuthority,out _))) return rescue;
            if (investigation.IsSlowed(Object.StateAuthority) && !Captive) return investigation.PowerName + " · Movimiento reducido";
            int seconds = Mathf.CeilToInt(investigation.CageRemaining(Object.StateAuthority));
            return seconds > 0 ? $"Sales en {seconds} s · Sigues vivo" :
                "Q con agua bendita: colocar charco · Sal o crucifijo: paralizar";
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            ReleaseVoice();
            _networkStarted = false;
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal void PlaceForPossessionProbe(Vector3 point)
        {
            if (!IsLocalPlayer) return;
            var cc = GetComponent<CharacterController>();
            cc.enabled = false;
            transform.position = lastIndoorPoint = point;
            hunterInside = IsGhostPlayer;
            GetComponent<NetworkTransform>().Teleport(point, transform.rotation);
            Physics.SyncTransforms();
            cc.enabled = true;
        }
#endif
        private bool hunterInside;
        private Vector3 lastIndoorPoint;
        private void KeepPossessionInside()
        {
            if (!investigation || !investigation.LocalHunter) { hunterInside=false; return; }
            bool passed = appliedPassage != investigation.PassageNumber;
            if (passed)
            {
                lastIndoorPoint = investigation.PassagePoint;
                appliedPassage = investigation.PassageNumber;
                hunterInside = true;
            }
            if (!passed && hunterInside && investigation.IndoorMap.Contains(transform.position) && investigation.IndoorMap.StaysInside(lastIndoorPoint, transform.position))
            {
                hunterInside=true; lastIndoorPoint=transform.position; return;
            }
            if (!hunterInside && (!investigation.FavoriteRoom ||
                !investigation.IndoorMap.TrySampleNearRoomMarker(investigation.FavoriteRoom.transform.position,out lastIndoorPoint))) return;
            var capsule=GetComponent<CharacterController>();
            capsule.enabled=false;
            transform.position=lastIndoorPoint+Vector3.up*.02f;
            GetComponent<NetworkTransform>().Teleport(transform.position,transform.rotation);
            Physics.SyncTransforms();
            capsule.enabled=true;
            if (!hunterInside) Debug.Log("[Posesión] Aparición en " + investigation.FavoriteRoom.transform.parent.name);
            hunterInside=true;
        }

        public override void FixedUpdateNetwork()
        {
            if (!IsLocalPlayer || NetworkDead) return;
            HeldLetter = archiveInput ? archiveInput.HeldLetter : 0;
            _look?.ApplyNetworkYaw();
            if (_movement) _movement.TravelFactor = investigation && (IsGhostPlayer ? investigation.OnPatch(transform.position,true) : investigation.IsSlowed(Object.StateAuthority)) ?
                investigation.Config.trapSpeedFactor : 1f;
            NetworkMovementState = _movement == null || Captive ? (byte)0 :
                investigation && investigation.LocalHunter && (investigation.ReadyToLeave || investigation.HunterParalyzed) ? (byte)0 : _movement.Simulate(Runner.DeltaTime);
            if (investigation && investigation.CarryPoint(Object.StateAuthority,out var hand))
            {
                var controller=GetComponent<CharacterController>();
                var step=Vector3.ClampMagnitude(hand-transform.position,investigation.Config.carrySpeed*Runner.DeltaTime);
                if(controller.enabled) controller.Move(step);
            }
            if (investigation && investigation.PrisonPoint(Object.StateAuthority,out var prison))
            {
                if (!transportedToPrison)
                {
                    var controller = GetComponent<CharacterController>();
                    controller.enabled = false;
                    transform.position = prison;
                    GetComponent<NetworkTransform>().Teleport(prison, transform.rotation);
                    controller.enabled = true;
                    transportedToPrison = true;
                }
            }
            else transportedToPrison = false;
            KeepPossessionInside();
            NetworkInsideVan = _van != null && _van.ContainsInvestigator(transform.position);
            NetworkFlashlightOn = flashlightController != null && flashlightController.IsOn;
            NetworkCameraPowered = !IsGhostPlayer && cameraResources != null && cameraResources.IsPowered;
            NetworkCameraRecording = !IsGhostPlayer && cameraResources != null && cameraResources.IsRecording;
            NetworkCameraFieldOfView = cameraResources != null ? cameraResources.CurrentFieldOfView : 60f;
            NetworkNightVisionOn = !IsGhostPlayer && cameraResources != null && cameraResources.NightVisionEnabled;
            if (viewPivot != null) NetworkViewPitch = Mathf.DeltaAngle(0f, viewPivot.localEulerAngles.x);
            // El host necesita estos datos de cada jugador porque allí no corren sus scripts locales.
            var sanity = GetComponent<UltimaCinta.Ghost.SanityController>();
            if (sanity != null) NetworkSanity = Mathf.Max(0f, sanity.Value);
            NetworkCarriesGarlic = InventoryHasGarlic();
            var inventory = GetComponent<PlayerInventory>();
            if (inventory != null && _itemCatalog != null)
            {
                NetworkInventorySlotOne = InventoryIndex(inventory, 0);
                NetworkInventorySlotTwo = InventoryIndex(inventory, 1);
                NetworkInventorySlotThree = InventoryIndex(inventory, 2);
                NetworkHasCamcorder = !IsGhostPlayer && inventory.HasCamcorder;
            }
        }

        private int InventoryIndex(PlayerInventory inventory, int slot)
        {
            var item = inventory.GetItem(slot);
            return item == null ? 0 : _itemCatalog.GetIndex(item) + 1;
        }

        private bool InventoryHasGarlic()
        {
            var inventory = GetComponent<PlayerInventory>();
            if (inventory == null) return false;
            for (var slot = 0; slot < inventory.Capacity; slot++)
            {
                var item = inventory.GetItem(slot);
                if (item != null && item.DisplayName == "Ajo") return true;
            }
            return false;
        }

        /// <summary>El fantasma vive en el host: la pérdida de cordura se le pide al dueño del avatar.</summary>
        public void RequestSanityDrain(float amount)
        {
            if (!_networkStarted || amount <= 0f) return;
            if (Object.HasStateAuthority) GetComponent<UltimaCinta.Ghost.SanityController>()?.Reduce(amount);
            else RPC_ReduceSanity(amount);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ReduceSanity(float amount)
        {
            GetComponent<UltimaCinta.Ghost.SanityController>()?.Reduce(amount);
        }

        public override void Render()
        {
            if (IsDead) { ApplyDeath(); return; }
            if (Object.HasStateAuthority) return;
            ApplyRemoteVisuals();
        }

        public void RequestDeath()
        {
            if (!_networkStarted) return;
            if (Object.HasStateAuthority) MarkDeath();
            else RPC_RequestDeath();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestDeath()
        {
            MarkDeath();
        }

        [Networked] private Vector3 DeathFeet {get;set;}
        [Networked] private float DeathYaw {get;set;}
        [Networked] private TickTimer ChalkTimer {get;set;}
        internal DeathOutline Outline {get;private set;}
        private void MarkDeath()
        {
            if (NetworkDead) return;
            NetworkDead = true;
            DeathFeet=transform.position;
            DeathYaw=transform.eulerAngles.y;
            ChalkTimer=TickTimer.CreateFromSeconds(Runner, (investigation ? investigation.Config : Resources.Load<UltimaCinta.Data.GameConfig>("GameConfig")).chalkDelay);
        }

        private void ApplyDeath()
        {
            if (_deathReported) return;
            Outline = DeathOutline.Schedule(DeathFeet, DeathYaw, Mathf.Max(0f,ChalkTimer.RemainingTime(Runner) ?? 0f), remoteBody);
            if (!IsLocalPlayer)
            {
                _deathReported = true;
                if (remoteFlashlight) remoteFlashlight.enabled = false;
                if (remoteBody)
                {
                    remoteBody.SetActive(true);
                    if (_remoteAnimator) _remoteAnimator.enabled = false;
                    remoteBody.transform.rotation = Quaternion.AngleAxis(86f, transform.right) * remoteBody.transform.rotation;
                    var meshes = remoteBody.GetComponentsInChildren<SkinnedMeshRenderer>();
                    if (meshes.Length > 0 && Physics.Raycast(transform.position + Vector3.up, Vector3.down, out var floor, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        float bottom = float.PositiveInfinity;
                        foreach (var mesh in meshes) bottom = Mathf.Min(bottom, mesh.bounds.min.y);
                        remoteBody.transform.position += Vector3.up * (floor.point.y - bottom);
                    }
                }
                AudioSource.PlayClipAtPoint(UltimaCinta.Audio.AudioCueLibrary.Impact(), transform.position, .7f);
                return;
            }
            _deathReported = true;
            GetComponent<UltimaCinta.Ghost.SanityController>()?.Die();
            UnityEngine.Object.FindAnyObjectByType<UltimaCinta.Data.NightClock>()?.ReportDeadPlayer(Object.StateAuthority.PlayerId);
        }

        private void ApplyRemoteVisuals()
        {
            if (remoteFlashlight != null) remoteFlashlight.enabled = !IsLocalPlayer && FlashlightOn;
            if (remoteFlashlight != null) remoteFlashlight.transform.localRotation = Quaternion.Euler(ViewPitch, 0f, 0f);
            if (remoteBody == null) return;
            if (Object.HasStateAuthority) return;
            if (investigation && investigation.IsHunter(Object.StateAuthority) && investigation.CurrentType)
            {
                remoteBody.SetActive(false);
                if (!ghostModel)
                {
                    var rig = investigation.CurrentType.GhostPrefab.transform.Find("GhostRig");
                    if (!rig) return;
                    ghostModel = Instantiate(rig, transform, false).gameObject;
                    int layer = LayerMask.NameToLayer("Ghost");
                    foreach (var node in ghostModel.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = layer;
                    ghostAnimator = ghostModel.GetComponent<Animator>();
                }
                ghostModel.SetActive(!investigation.ReadyToLeave);
                int next = investigation.IsStriking(Object.StateAuthority) ? 4 : investigation.HunterParalyzed ? 5 :
                    MovementState == 2 ? 2 : MovementState == 3 ? 3 : MovementState == 1 ? 1 : 0;
                if (ghostAnimator && next != ghostPose && ghostAnimator.HasState(0, HunterPoses[next]))
                {
                    ghostAnimator.CrossFadeInFixedTime(HunterPoses[next], .12f, 0);
                    ghostPose = next;
                }
                return;
            }
            remoteBody.SetActive(!NetworkHidden);
            if (NetworkHidden) { _remotePose = -1; return; }
            var pose = Mathf.Min((int)MovementState, RemoteAnimation.Length - 1);
            if (!investigation) investigation = FindAnyObjectByType<UltimaCinta.Ghost.GhostWorldController>();
            if (investigation && investigation.IsStriking(Object.StateAuthority)) pose = 5;
            else if (pose == 0 && CameraPowered) pose = 4;
            if (_remoteAnimator == null || pose == _remotePose) return;
            _remoteAnimator.CrossFadeInFixedTime(RemoteAnimation[pose], 0.12f, 0);
            _remotePose = pose;
        }
    }
}
