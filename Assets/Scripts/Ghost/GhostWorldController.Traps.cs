using Fusion;
using UltimaCinta.Data;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.Ghost
{
    public struct SpectralCapture : INetworkStruct
    {
        public PlayerRef Victim;
        public int Count;
        public NetworkBool Carried;
        public NetworkBool InPrison;
        public int RescueCode;
        public int RescueStep;
        public float SlowUntil;
        public float ReleaseAt;
        public Vector3 Anchor;
    }

    public struct SpectralPatch : INetworkStruct
    {
        public Vector3 Position;
        public float Expires;
        public float Recast;
    }

    public sealed partial class GhostWorldController
    {
        [Networked, Capacity(4)] private NetworkArray<SpectralCapture> Captures => default;

        [Networked] private SpectralPatch Water { get; set; }
        private SpectralPatch soloWater;
        private readonly GameObject[] devices = new GameObject[6];
        private NetworkItemCatalog trapCatalog;
        private float TrapTime => IsNetworkSession ? (float)Runner.SimulationTime : Time.time;

        private int CaptureSlot(PlayerRef player)
        {
            for (int i = 0; i < Captures.Length; i++)
                if (Captures[i].Victim == player) return i;
            return -1;
        }

        public float CageRemaining(PlayerRef player)
        {
            if (!Possessed || ReadyToLeave) return 0f;
            int slot = CaptureSlot(player);
            if (slot >= 0 && Captures[slot].InPrison) return float.PositiveInfinity;
            return slot < 0 ? 0f : Mathf.Max(0f, Captures[slot].ReleaseAt - TrapTime);
        }

        public bool IsCaged(PlayerRef player) => CageRemaining(player) > 0f;

        private bool CanCapture(PlayerRef player)
        {
            int slot = CaptureSlot(player);
            return slot < 0 || !Captures[slot].InPrison && (Captures[slot].Count == 0 || (
                TrapTime >= Captures[slot].ReleaseAt + gameConfig.releaseGrace));
        }

        private void Capture(NetworkPlayerAvatar victim)
        {
            var player = victim.Object.StateAuthority;
            int slot = CaptureSlot(player);
            if (slot < 0)
                for (int i = 0; i < Captures.Length; i++)
                    if (Captures[i].Victim == PlayerRef.None) { slot = i; break; }
            if (slot < 0 || !CanCapture(player)) return;
            var entry = Captures[slot];
            entry.Victim = player;
            entry.Count++;
            entry.Anchor = victim.transform.position;
            entry.Carried = entry.Count >= 3;
            if (entry.Count == 2)
            {
                if (!ChoosePrison(victim, out var prison)) return;
                entry.InPrison = true;
                entry.Anchor = prison;
                entry.RescueCode = Random.Range(0,27);
                entry.RescueStep = 0;
            }
            entry.ReleaseAt = TrapTime + (entry.Carried ? gameConfig.carrySeconds : gameConfig.cageSeconds);
            Captures.Set(slot, entry);

        }

        public bool PlaceWater(GameObject actor, int slot)
        {
            if (!actor || LocalHunter || !_clock || _clock.HasEnded || ReadyToLeave) return false;
            if (IsNetworkSession) RPC_PourWater(slot);
            else
            {
                if (!actor.TryGetComponent<PlayerInventory>(out var bag) || bag.GetItem(slot)?.DisplayName != "Agua bendita" ||
                    (actor.TryGetComponent<SanityController>(out var sanity) && sanity.IsDead) ||
                    !TryPatch(actor.transform, soloWater, out var patch)) return false;
                soloWater = patch;
            }
            return true;
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_PourWater(int slot, RpcInfo info = default)
        {
            if (!_clock || _clock.HasEnded || ReadyToLeave || IsHunter(info.Source) || IsCaged(info.Source) || (uint)slot >= 3) return;
            var actor = LivingInvestigator(info.Source);
            if (!actor || actor.IsHidden || actor.InsideVan) return;
            if (!trapCatalog) trapCatalog = Resources.Load<NetworkItemCatalog>("NetworkItemCatalog");
            if (!trapCatalog || trapCatalog.GetItem(actor.GetInventoryItemIndex(slot))?.DisplayName != "Agua bendita") return;
            if (TryPatch(actor.transform, Water, out var placed)) Water = placed;
        }

        private bool TryPatch(Transform actor, SpectralPatch previous, out SpectralPatch patch)
        {
            patch = default;
            if (previous.Recast > TrapTime || !IndoorMap.Contains(actor.position)) return false;
            Vector3 forward = actor.position + actor.forward * gameConfig.trapOffset;
            if (!IndoorMap.TrySample(forward, gameConfig.trapSnap, out var floor) ||
                !IndoorMap.StaysInside(actor.position, floor) ||
                UnityEngine.AI.NavMesh.Raycast(actor.position, floor, out _, UnityEngine.AI.NavMesh.AllAreas)) return false;
            patch = new SpectralPatch { Position = floor, Expires = TrapTime + gameConfig.trapLifetime,
                Recast = TrapTime + gameConfig.trapCooldown };
            return true;
        }

        public bool OnPatch(Vector3 point, bool ghost)
        {
            if (!gameConfig || ReadyToLeave || !ghost) return false;
            var patch = IsNetworkSession ? Water : soloWater;
            if (patch.Expires <= TrapTime || (point - patch.Position).sqrMagnitude > gameConfig.trapRadius * gameConfig.trapRadius)
                return false;
            return IndoorMap.IsSameLevel(point, patch.Position) &&
                !UnityEngine.AI.NavMesh.Raycast(point, patch.Position, out _, UnityEngine.AI.NavMesh.AllAreas);
        }

        private void PresentDevices()
        {
            if (!gameConfig) return;
            var water = IsNetworkSession ? Water : soloWater;
            ShowDevice(0, "AguaHelada", water.Position, !ReadyToLeave && water.Expires > TrapTime);
            if (!IsNetworkSession) return;
            for (int i = 0; i < Captures.Length; i++)
            {
                var c = Captures[i];
                ShowDevice(i + 2, "Jaula", c.Anchor, Possessed && !ReadyToLeave && !c.Carried && c.Count > 0 && (c.InPrison || c.ReleaseAt > TrapTime));
                if (devices[i+2]) devices[i+2].transform.localScale = cageBaseScale * (c.InPrison ? gameConfig.prisonScale : 1f);
            }
        }

        private Vector3 cageBaseScale = Vector3.one;
        private void ShowDevice(int i, string model, Vector3 position, bool visible)
        {
            if (!visible) { if (devices[i] && devices[i].activeSelf) devices[i].SetActive(false); return; }
            if (!devices[i]) { devices[i] = Instantiate(Resources.Load<GameObject>("Trampas/" + model), transform); if(i>=2) cageBaseScale=devices[i].transform.localScale; }
            devices[i].transform.position = position;
            if (!devices[i].activeSelf) devices[i].SetActive(true);
        }
    }
}
