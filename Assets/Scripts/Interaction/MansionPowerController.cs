using Fusion;
using UnityEngine;

namespace UltimaCinta.Interaction
{
    [RequireComponent(typeof(NetworkObject))]
    [DisallowMultipleComponent]
    public sealed class MansionPowerController : NetworkBehaviour
    {
        [Networked] private NetworkBool NetworkPowered { get; set; }
        private bool isPowered;

        public bool IsPowered => isPowered;

        private void Awake()
        {
            isPowered = false;
            ApplyPowerState();
        }

        public void RegisterSwitch(SwitchInteractable roomSwitch)
        {
            if (roomSwitch == null) return;
            roomSwitch.SetPowerAvailable(isPowered);
        }

        public override void Spawned() => ApplyNetworkState();
        public override void Render() => ApplyNetworkState();

        private void ApplyNetworkState()
        {
            if (NetworkPowered) PowerOn();
        }

        public void Activate()
        {
            if (Object == null || !Object.IsValid)
            {
                PowerOn();
                return;
            }

            if (HasStateAuthority) ActivateNetwork();
            else RPC_Activate();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_Activate() => ActivateNetwork();

        private void ActivateNetwork()
        {
            NetworkPowered = true;
            PowerOn();
        }

        private void PowerOn()
        {
            if (isPowered) return;

            isPowered = true;
            Debug.Log($"Generador {name}: activado; alimentando luces de habitaciones según sus interruptores.", this);
            ApplyPowerState();
        }

        private void ApplyPowerState()
        {
            foreach (var roomSwitch in FindObjectsByType<SwitchInteractable>(FindObjectsInactive.Include))
                if (roomSwitch.gameObject.scene == gameObject.scene)
                    roomSwitch.SetPowerAvailable(isPowered);
        }
    }
}
