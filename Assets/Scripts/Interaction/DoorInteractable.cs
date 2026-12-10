using UnityEngine;
using Fusion;
using UltimaCinta.Audio;
using UltimaCinta.UI;
namespace UltimaCinta.Interaction
{
    [DisallowMultipleComponent]
    public sealed class DoorInteractable : NetworkBehaviour, IInteractable
    {
        [SerializeField] private UltimaCinta.Data.GameConfig gameConfig;
        [SerializeField] private Transform hinge;
        [SerializeField] private string keyId = "NONE";
        [SerializeField] private float swingSign = 1f;
        [SerializeField] private float openAngle = -1f;
        private bool _open;
        private float ghostOpenUntil;
        private bool PrivateOpen => world && world.LocalHunter && ghostOpenUntil > Time.time;
        private float openingSign;
        private Vector3 leafOffset;
        [Networked] private float NetworkOpeningSign { get; set; }
        private bool _slamming;
        private int _lastSlam;
        [Networked] private int NetworkSlamSequence { get; set; }
        private bool _unlocked;
        private Quaternion _closedRotation;
        private bool _networkStarted;
        private bool _stateInitialized;
        private bool _renderedOpen;
        private AudioSource _audioSource;
        [Networked] private NetworkBool NetworkOpen { get; set; }
        [Networked] private NetworkBool NetworkUnlocked { get; set; }
        private UltimaCinta.Ghost.GhostWorldController world;
        public string GhostPrompt => _open ? "E · Cerrar puerta" : "E · Abrir puerta";
        public string Prompt => _open ? "E · Cerrar puerta" : !_unlocked ? $"E · Abrir con {keyId}" : "E · Abrir puerta";
        public void ForceSlamFromGhost()
        {
            if (!_unlocked || !_open) return;
            if (!_networkStarted) { _open = false; BeginSlam(); return; }
            if (HasStateAuthority) { NetworkOpen = false; NetworkSlamSequence++; }
            else RPC_ForceClosed();
        }
        public void UnlockForAct()
        {
            if (!_networkStarted) { _unlocked = true; return; }
            if (HasStateAuthority) NetworkUnlocked = true;
            else RPC_Unlock();
        }
        public string RequiredKey => keyId;
        private void Awake()
        {
            world = FindAnyObjectByType<UltimaCinta.Ghost.GhostWorldController>();
            if (hinge == null) hinge = transform;
            _closedRotation = hinge.localRotation;
            var leaf = hinge.Find("DoorLeaf")?.GetComponent<BoxCollider>() ?? hinge.GetComponentInChildren<BoxCollider>();
            leafOffset = leaf ? hinge.InverseTransformPoint(leaf.transform.TransformPoint(leaf.center)) : Vector3.right;
            openingSign = swingSign;
            _unlocked = keyId == "NONE";
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 1f;
            _audioSource.dopplerLevel = 0f;
            _audioSource.rolloffMode = AudioRolloffMode.Linear;
        }
        public override void Spawned()
        {
            _networkStarted = true;
            if (HasStateAuthority)
            {
                NetworkOpen = _open;
                NetworkUnlocked = _unlocked;
            }
            ApplyNetworkState();
            _renderedOpen = _open;
            _lastSlam = NetworkSlamSequence;
            _stateInitialized = true;
        }
        public override void Render() { if (_networkStarted) ApplyNetworkState(); }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_RequestToggle(NetworkBool unlockWithKey, NetworkBool open, Vector3 opener, RpcInfo info = default)
        {
            if ((bool)NetworkOpen == (bool)open) return;
            bool ghost = world && world.IsHunter(info.Source);
            if (!NetworkUnlocked && (ghost || !unlockWithKey)) return;
            if (open && !ghost && unlockWithKey) NetworkUnlocked = true;
            if (open) NetworkOpeningSign = OpeningSign(opener);
            NetworkOpen = open;
            RPC_ConfirmDoor(info.Source, open);
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ConfirmDoor([RpcTarget] PlayerRef player, NetworkBool open) => ConfirmDoor(open);

        private void ConfirmDoor(bool open)
        {
            SubtitleOverlay.Show(open ? "Abriste la puerta." : "Cerraste la puerta.");
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            LocalConfirmations++;
#endif
        }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal int LocalConfirmations { get; private set; }
        internal bool IsLockedForProbe => _networkStarted && !NetworkUnlocked;
        internal bool IsOpenForProbe => _networkStarted && _open;
#endif

        private float OpeningSign(Vector3 opener)
        {
            var rest = hinge.parent ? hinge.parent.rotation * _closedRotation : _closedRotation;
            var tangent = Vector3.Cross(rest * Vector3.up, rest * leafOffset);
            // El borde libre se aleja del lado del investigador.
            return Vector3.Dot(tangent, opener - hinge.position) >= 0f ? -1f : 1f;
        }
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_Unlock() { NetworkUnlocked = true; }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_ForceClosed() { if (NetworkUnlocked && NetworkOpen) { NetworkOpen = false; NetworkSlamSequence++; } }

        private void ApplyNetworkState()
        {
            if (_lastSlam != NetworkSlamSequence) { _lastSlam = NetworkSlamSequence; BeginSlam(); }
            _open = NetworkOpen || (!NetworkUnlocked && PrivateOpen);
            if (NetworkOpen) openingSign = NetworkOpeningSign;
            _unlocked = NetworkUnlocked;
        }
        private void Update()
        {
            if (!_stateInitialized)
            {
                _renderedOpen = _open;
                _stateInitialized = true;
            }
            else if (_renderedOpen != _open)
            {
                _renderedOpen = _open;
                if (!_slamming) PlayDoorCue();
            }

            if (gameConfig == null) return;
            _audioSource.minDistance = gameConfig.Audio.DoorMinDistanceMeters;
            _audioSource.maxDistance = gameConfig.Audio.DoorMaxDistanceMeters;
            var angle = openAngle > 0f ? openAngle : gameConfig.DoorOpenAngle;
            var target = _open ? _closedRotation * Quaternion.Euler(0f, angle * openingSign, 0f) : _closedRotation;
            hinge.localRotation = Quaternion.RotateTowards(hinge.localRotation, target, (_slamming && !_open ? gameConfig.Atmosphere.DoorSlamSpeed : gameConfig.DoorOpenSpeed) * Time.deltaTime);
            if (Quaternion.Angle(hinge.localRotation, target) < 0.01f) _slamming = false;
        }

        private void BeginSlam()
        {
            _slamming = true;
            if (gameConfig == null || _audioSource == null) return;
            _audioSource.PlayOneShot(AudioCueLibrary.Impact(), gameConfig.Atmosphere.ImpactVolume);
            SubtitleOverlay.ShowAt(transform.position, gameConfig.Audio.DoorMaxDistanceMeters, "¡Un portazo violento!");
        }

        private void PlayDoorCue()
        {
            if (gameConfig == null || _audioSource == null) return;
            _audioSource.PlayOneShot(AudioCueLibrary.Door(_open), gameConfig.Audio.DoorVolume);

        }
        public bool Interact(GameObject interactor)
        {
            if (!interactor) return false;
            var inventory = interactor == null ? null : interactor.GetComponent<UltimaCinta.Player.PlayerInventory>();
            bool ghost = world && world.LocalHunter;
            if (ghost && !_unlocked)
            {
                bool opening = !PrivateOpen;
                ghostOpenUntil = opening ? Time.time + gameConfig.ghostDoorSeconds : 0f;
                if (opening) openingSign = OpeningSign(interactor.transform.position);
                _open = opening;
                ConfirmDoor(opening);
                return true;
            }
            var consumesKey = !ghost && !_open && !_unlocked && keyId != "NONE";
            if (consumesKey && !HasKey(inventory, keyId))
            {
                inventory?.ShowMessage($"Se necesita {keyId}");
                return false;
            }
            if (_networkStarted)
            {
                RPC_RequestToggle(consumesKey, !_open, interactor.transform.position);
            }
            else
            {
                if (consumesKey) _unlocked = true;
                if (!_open) openingSign = OpeningSign(interactor.transform.position);
                _open = !_open;
                ConfirmDoor(_open);
            }
            if (consumesKey)
            {
                var remainingUses = CountLockedDoors(keyId);
                if (remainingUses == 0)
                {
                    if (inventory == null || !inventory.TryRemove(keyId))
                    {
                        Debug.LogError($"Door {name}: no se pudo retirar {keyId} del inventario tras desbloquear.", this);
                    }
                    else Debug.Log($"Llave {keyId} usada en puerta {DoorId}; eliminada del inventario", this);
                }
                else Debug.Log($"Llave {keyId} usada en puerta {DoorId}; quedan {remainingUses} usos", this);
            }
            return true;
        }

        private string DoorId
        {
            get
            {
                var separator = name.IndexOf(" [", System.StringComparison.Ordinal);
                return separator < 0 ? name : name.Substring(0, separator);
            }
        }

        private static bool HasKey(UltimaCinta.Player.PlayerInventory inventory, string requiredKey)
        {
            if (inventory == null) return false;
            for (var slot = 0; slot < inventory.Capacity; slot++)
            {
                var item = inventory.GetItem(slot);
                if (item != null && item.DisplayName == requiredKey) return true;
            }
            return false;
        }

        private static int CountLockedDoors(string requiredKey)
        {
            var count = 0;
            foreach (var door in FindObjectsOfType<DoorInteractable>(true))
                if (!door._unlocked && door.keyId == requiredKey) count++;
            return count;
        }
    }
}
