using System;
using System.Collections.Generic;
using UnityEngine;
namespace UltimaCinta.Interaction
{
    [DisallowMultipleComponent]
    public sealed class PlayerInteractionController : MonoBehaviour
    {
        [SerializeField] private UltimaCinta.Data.GameConfig gameConfig;
        [SerializeField] private Transform view;
        [SerializeField] private UltimaCinta.Player.PlayerInputReader input;
        [SerializeField] private LayerMask interactionLayers = Physics.DefaultRaycastLayers;
        public event Action<string> PromptChanged;
        private string _prompt;
        private Collider lastTargetCollider;
        private IInteractable lastInteractable;
        private readonly RaycastHit[] _hitBuffer = new RaycastHit[32];
        private static readonly IComparer<RaycastHit> HitDistanceComparer = new RaycastHitDistanceComparer();
        private void OnGUI() => UltimaCinta.UI.FieldMessage.Draw(_prompt, .70f);
        public int HeldLetter => isActiveAndEnabled && input && input.enabled && input.InteractHeld &&
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            (input.DemoHold || Cursor.lockState == CursorLockMode.Locked) &&
#else
            Cursor.lockState == CursorLockMode.Locked &&
#endif
            lastInteractable is ArchiveMechanism device && device && device.Ready
            ? device.Symbol + 1 : 0;
        public float InteractionDistance => gameConfig != null ? gameConfig.InteractionReachMeters : 0f;

        public UltimaCinta.Ghost.EvidenceTerminal TargetStation => enabled ? lastInteractable as UltimaCinta.Ghost.EvidenceTerminal : null;

        private UltimaCinta.Player.NetworkPlayerAvatar avatar;
        private void Awake()
        {
            avatar = GetComponent<UltimaCinta.Player.NetworkPlayerAvatar>();
            if (view == null) view = GetComponentInChildren<Camera>()?.transform;
            if (input == null) input = GetComponent<UltimaCinta.Player.PlayerInputReader>();
            if (gameConfig == null) Debug.LogError($"PlayerInteractionController {name}: falta GameConfig; no hay distancia de interacción.", this);
            if (view == null) Debug.LogError($"PlayerInteractionController {name}: no encuentra la cámara de interacción.", this);
        }
        private void Update()
        {
            if (avatar && avatar.Captive)
            {
                lastInteractable = null; lastTargetCollider = null;
                if (_prompt != null) { _prompt = null; PromptChanged?.Invoke(null); }
                return;
            }
            IInteractable target = null;
            Collider targetCollider = null;
            if (gameConfig != null && view != null)
            {
                var hitCount = Physics.RaycastNonAlloc(view.position, view.forward, _hitBuffer, gameConfig.InteractionReachMeters,
                    interactionLayers, QueryTriggerInteraction.Collide);
                Array.Sort(_hitBuffer, 0, hitCount, HitDistanceComparer);
                for (var index = 0; index < hitCount; index++)
                {
                    var hit = _hitBuffer[index];
                    var collider = hit.collider;
                    if (collider == null || collider.transform == transform || collider.transform.IsChildOf(transform)) continue;
                    var candidate = collider.GetComponentInParent<IInteractable>();
                    if (candidate is VanDeparture departure && !departure.CanInteract(gameObject)) continue;
                    if (candidate is VanExitInteractable vanExit && !vanExit.CanInteract(gameObject)) continue;
                    if (candidate is VanSupplyInteractable van && van.UsesPhysicalAccess(gameObject)) continue;
                    if (avatar && avatar.IsGhostPlayer && candidate != null && (!(candidate is ArchiveInscription inscription && inscription.seal) && !(candidate is DoorInteractable) || avatar.IsBanished)) break;
                    if (candidate != null)
                    {
                        target = candidate;
                        targetCollider = collider;
                        break;
                    }
                    if (IsStructuralCollider(collider))
                    {
                        if (IsFloorOrCeiling(collider)) continue;
                        targetCollider = collider;
                        break;
                    }
                }
            }

            if (targetCollider != lastTargetCollider || !ReferenceEquals(target, lastInteractable))
            {
                lastTargetCollider = targetCollider;
                lastInteractable = target;
            }

            var prompt = target is FuseBoxInteractable fuseBox ? fuseBox.GetPrompt(gameObject) :
                target is DoorInteractable door && avatar && avatar.IsGhostPlayer ? door.GhostPrompt : target?.Prompt;
            if (prompt != _prompt) { _prompt = prompt; PromptChanged?.Invoke(_prompt); }
            if (input != null && input.InteractPressed)
            {
                if (target != null) target.Interact(gameObject);
            }
        }

        private sealed class RaycastHitDistanceComparer : IComparer<RaycastHit>
        {
            public int Compare(RaycastHit left, RaycastHit right) => left.distance.CompareTo(right.distance);
        }

        private static bool IsStructuralCollider(Collider collider)
        {
            var objectName = collider.name.ToLowerInvariant();
            return objectName.Contains("wall") || objectName.Contains("muro") || objectName.Contains("doorframe") ||
                   objectName.Contains("doorlintel") || objectName.Contains("doorjamb") ||
                   objectName.Contains("doorframeheader") ||
                   objectName.Contains("jamba") || objectName.Contains("doorleaf") || objectName.Contains("hinge") ||
                   objectName.Contains("floor") || objectName.Contains("suelo") || objectName.Contains("ceiling") ||
                   objectName.Contains("techo") || objectName.Contains("roof") || objectName.Contains("ramp") ||
                   objectName.Contains("rampa") || objectName.Contains("rail") || objectName.Contains("baranda") ||
                   objectName.Contains("pasamanos") || objectName.Contains("step") || objectName.Contains("escalon") ||
                   objectName.Contains("huella") || objectName.Contains("contrahuella") || objectName.Contains("pozo") ||
                   objectName.Contains("stair") || objectName.Contains("escalera");
        }

        private static bool IsFloorOrCeiling(Collider collider)
        {
            var objectName = collider.name.ToLowerInvariant();
            return objectName.Contains("floor") || objectName.Contains("suelo") || objectName.Contains("ceiling") ||
                   objectName.Contains("techo") || objectName.Contains("roof");
        }
    }
}
