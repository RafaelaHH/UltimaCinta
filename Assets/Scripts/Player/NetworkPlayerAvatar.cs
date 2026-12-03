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
            Animator.StringToHash("Base Layer.Filmar"), Animator.StringToHash("Base Layer.Attack")
        };
        private Animator _remoteAnimator;
        private int _remotePose = -1;
        private void Awake()
        {
            ActivePlayers.Add(this);
            if (remoteBody != null) remoteBody.SetActive(false);
        }
        private void OnDestroy() { ReleaseVoice(); ActivePlayers.Remove(this); }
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
        private void Update()
        {
            UpdateVoice();
            if (!IsLocalPlayer) return;
            if (!investigation) investigation = FindAnyObjectByType<UltimaCinta.Ghost.GhostWorldController>();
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
            if (IsLocalPlayer && investigation && investigation.Possessed && !IsDead)
                GUI.Box(new Rect(12, 48, Mathf.Min(430,Screen.width-24), 30), investigation.LocalHunter ?
                    "POSEÍDO · Clic izquierdo para atacar dentro de la casa" : "Abre los tres sellos y vuelve a la camioneta");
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

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            ReleaseVoice();
            _networkStarted = false;
        }

        private bool hunterInside;
        private Vector3 lastIndoorPoint;
        private void KeepPossessionInside()
        {
            if (!investigation || !investigation.LocalHunter) { hunterInside=false; return; }
            if (investigation.IndoorMap.Contains(transform.position))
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
            hunterInside=true;
        }

        public override void FixedUpdateNetwork()
        {
            if (!IsLocalPlayer || NetworkDead) return;
            HeldLetter = archiveInput ? archiveInput.HeldLetter : 0;
            _look?.ApplyNetworkYaw();
            NetworkMovementState = _movement != null ? _movement.Simulate(Runner.DeltaTime) : (byte)0;
            KeepPossessionInside();
            NetworkInsideVan = _van != null && _van.ContainsInvestigator(transform.position);
            NetworkFlashlightOn = flashlightController != null && flashlightController.IsOn;
            NetworkCameraPowered = cameraResources != null && cameraResources.IsPowered;
            NetworkCameraRecording = cameraResources != null && cameraResources.IsRecording;
            NetworkCameraFieldOfView = cameraResources != null ? cameraResources.CurrentFieldOfView : 60f;
            NetworkNightVisionOn = cameraResources != null && cameraResources.NightVisionEnabled;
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
                NetworkHasCamcorder = inventory.HasCamcorder;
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
            if (Object.HasStateAuthority) NetworkDead = true;
            else RPC_RequestDeath();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestDeath()
        {
            if (!NetworkDead) NetworkDead = true;
        }

        private void ApplyDeath()
        {
            if (_deathReported) return;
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
