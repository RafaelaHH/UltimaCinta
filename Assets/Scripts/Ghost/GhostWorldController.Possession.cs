using Fusion;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.Ghost
{
    public sealed partial class GhostWorldController
    {
        [Networked] private NetworkBool ModeDrawn { get; set; }
        [Networked] private PlayerRef Adversary { get; set; }
        [Networked] private TickTimer NextStrike { get; set; }
        public bool Possessed => IsNetworkSession && ModeDrawn && Adversary != PlayerRef.None;
        public bool IsHunter(PlayerRef player) => Possessed && player == Adversary;
        public bool LocalHunter => Possessed && IsHunter(Runner.LocalPlayer);

        private void TickPossession()
        {
            if (_clock == null || _clock.HasEnded) return;
            if (!ModeDrawn)
            {
                // Sorteo al entrar por primera vez: los avatares ya salieron del lobby.
                int count = 0;
                bool inside = false;
                PlayerRef pick = PlayerRef.None;
                foreach (var p in NetworkPlayerAvatar.ActivePlayers)
                {
                    if (!Participant(p) || p.IsDead) continue;
                    if (Random.Range(0, ++count) == 0) pick = p.Object.StateAuthority;
                    inside |= !p.InsideVan && IndoorMap.Contains(p.transform.position);
                }
                if (!inside) return;
                ModeDrawn = true;
                Adversary = count > 1 && Random.value < gameConfig.possessionChance ? pick : PlayerRef.None;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                var args = System.Environment.GetCommandLineArgs();
                if (System.Array.IndexOf(args, "-ucGraphicsProbe") >= 0 || System.Array.IndexOf(args, "-ucTapeProbe") >= 0)
                    Adversary = PlayerRef.None;
                if (count > 1 && System.Array.IndexOf(args, "-ucPossessionProbe") >= 0) Adversary = pick;
#endif
            }
            if (!Possessed) return;
            bool hunterPresent = false, survivor = false, escaped = false;
            foreach (var p in NetworkPlayerAvatar.ActivePlayers)
            {
                if (!Participant(p)) continue;
                if (IsHunter(p.Object.StateAuthority)) { hunterPresent = !p.IsDead; continue; }
                if (p.IsDead) continue;
                survivor = true;
                escaped |= p.InsideVan;
            }
            if (!hunterPresent) { Adversary = PlayerRef.None; return; }
            if (!survivor) _clock.FinishDeath();
            else if (Seals == 3 && escaped && !ReadyToLeave) CompleteInvestigation();
        }

        private bool Participant(NetworkPlayerAvatar p) => p && p.IsNetworkStarted &&
            p.ActiveRunner == Runner && !p.Object.NetworkTypeId.IsSceneObject;

        [Networked] private TickTimer StrikePose { get; set; }
        public bool IsStriking(PlayerRef player) => IsHunter(player) && !StrikePose.ExpiredOrNotRunning(Runner);

        public void TryStrike()
        {
            if (LocalHunter) RPC_Strike();
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_Strike(RpcInfo info = default)
        {
            if (!Awakened || !IsHunter(info.Source) || !_clock || _clock.HasEnded || !NextStrike.ExpiredOrNotRunning(Runner)) return;
            var hunter = NetworkPlayerAvatar.ActivePlayers.Find(p => Participant(p) && IsHunter(p.Object.StateAuthority));
            if (ReadyToLeave || !hunter || hunter.IsDead || hunter.IsHidden || hunter.InsideVan || !IndoorMap.Contains(hunter.transform.position)) return;
            NetworkPlayerAvatar victim = null;
            float reach = gameConfig.GhostHuntDistance;
            var origin = hunter.transform.position + Vector3.up;
            foreach (var p in NetworkPlayerAvatar.ActivePlayers)
            {
                if (!Participant(p) || p == hunter || p.IsDead || p.IsHidden || p.InsideVan || !IndoorMap.Contains(p.transform.position)) continue;
                var delta = p.transform.position + Vector3.up - origin;
                if (delta.magnitude > reach || Vector3.Dot(hunter.transform.forward, delta.normalized) <= .5f) continue;
                bool blocked = false;
                foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(hunter.transform) && !hit.transform.IsChildOf(p.transform)) { blocked = true; break; }
                if (!blocked) { victim = p; reach = delta.magnitude; }
            }
            if (!victim) return;
            NextStrike = TickTimer.CreateFromSeconds(Runner, gameConfig.possessionRecovery);
            StrikePose = TickTimer.CreateFromSeconds(Runner, gameConfig.possessionStrikePose);
            victim.RequestDeath();
        }
    }
}
