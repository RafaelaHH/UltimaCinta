using Fusion;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.Ghost
{
    public sealed partial class GhostWorldController
    {
        [Networked] public int StartingPartySize { get; private set; }
        public bool SingleAltarRound => IsNetworkSession && StartingPartySize is 2 or 3;
        [Networked] private NetworkBool ModeDrawn { get; set; }
        [Networked] private PlayerRef Adversary { get; set; }
        [Networked] private TickTimer NextStrike { get; set; }
        [Networked] private TickTimer Paralysis { get; set; }
        [Networked] private TickTimer WardRecovery { get; set; }
        private readonly Collider[] cursedSeals = new Collider[3];
        public void RegisterCursedSeal(int symbol, Collider target) => cursedSeals[symbol] = target;
        [Networked] public NetworkBool HunterArmed { get; private set; }
        [Networked] public int PassageNumber { get; private set; }
        [Networked] public Vector3 PassagePoint { get; private set; }
        [Networked] private TickTimer NextPassage { get; set; }
        public int RelicSeal => ArchiveSymbol(0);
        public bool CanPass => Possessed && HeldSlot < 0 && !HunterParalyzed && !ReadyToLeave && NextPassage.ExpiredOrNotRunning(Runner);
        public void RequestPassage() { if (LocalHunter && CanPass) RPC_Passage(); }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_Passage(RpcInfo info = default)
        {
            if (!IsHunter(info.Source) || !CanPass || !_clock || _clock.HasEnded || !FavoriteRoom) return;
            var actor = NetworkPlayerAvatar.ActivePlayers.Find(p => Participant(p) && p.Object.StateAuthority == info.Source);
            if (!actor || actor.IsDead || OnPatch(actor.transform.position, true) || !IndoorMap.Contains(actor.transform.position)) return;
            for (int i = 1; i <= favoriteRoomMarkers.Length; i++)
            {
                int index = (int)(((long)NetworkRoomIndex + PassageNumber + i) % favoriteRoomMarkers.Length);
                var marker = GetRoomAt(index);
                if (!marker || IndoorMap.RoomAt(actor.transform.position) == marker.transform.parent ||
                    !IndoorMap.TrySampleNearRoomMarker(marker.transform.position, out var point) || !IndoorMap.Contains(point)) continue;
                PassagePoint = point;
                PassageNumber += i;
                NextPassage = TickTimer.CreateFromSeconds(Runner, gameConfig.hunterPassageCooldown);
                NextStrike = TickTimer.CreateFromSeconds(Runner, Mathf.Max(NextStrike.RemainingTime(Runner) ?? 0f, gameConfig.hunterArrivalDelay));
                break;
            }
        }

        private bool PlayerOnly => Possessed;
        public bool HunterParalyzed => Possessed && !Paralysis.ExpiredOrNotRunning(Runner);
        public bool Possessed => IsNetworkSession && ModeDrawn && Adversary != PlayerRef.None;
        public bool IsHunter(PlayerRef player) => Possessed && player == Adversary;
        public bool LocalHunter => Possessed && IsHunter(Runner.LocalPlayer);

        private void TickPossession()
        {
            if (_clock == null || _clock.HasEnded) return;
            if (!ModeDrawn)
            {
                // Espera al avatar de cada participante antes de asignar el rol.
                int count = 0;
                int expected = 0;
                foreach (var player in Runner.ActivePlayers) expected++;
                PlayerRef pick = PlayerRef.None;
                foreach (var p in NetworkPlayerAvatar.ActivePlayers)
                {
                    if (!Participant(p) || p.IsDead) continue;
                    if (Random.Range(0, ++count) == 0) pick = p.Object.StateAuthority;
                }
                if (count < expected || count == 0 || !FavoriteRoom) return;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                var args = System.Environment.GetCommandLineArgs();
                int rosterArgument = System.Array.IndexOf(args, "-ucRosterProbe");
                if (rosterArgument >= 0 && rosterArgument + 1 < args.Length &&
                    int.TryParse(args[rosterArgument + 1],out int roster) && count != roster) return;
                bool demo = System.Array.IndexOf(args, "-ucHunterDemo") >= 0;
                if (demo && count != 4) return;
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ucPossessionProbe") >= 0 && count != 4) return;
#endif
                StartingPartySize = count;
                ModeDrawn = true;
                Adversary = count == 4 ? pick : PlayerRef.None;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (demo) { Adversary = Runner.LocalPlayer; Debug.Log("[Demo] Creador Poseído, cuatro jugadores, sin IA."); }
                if (System.Array.IndexOf(args, "-ucGraphicsProbe") >= 0 || System.Array.IndexOf(args, "-ucTapeProbe") >= 0)
                    Adversary = PlayerRef.None;
                if (count == 4 && System.Array.IndexOf(args, "-ucPossessionProbe") >= 0) Adversary = Runner.LocalPlayer;
                if (rosterArgument >= 0 && System.Array.IndexOf(args,"-ucLettersCheck") >= 0)
                {
                    AdvanceEncounter(EncounterPhase.Research);
                    TouchArchive(2,false);
                    TouchArchive(2,false);
                    TouchArchive(0,false);
                    bool incomplete = ReadPages == 5 && Seals == 0;
                    TouchArchive(1,false);
                    TickPairs();
                    bool expectedShort = count is 2 or 3;
                    if (incomplete && ReadPages == 7 && SingleAltarRound == expectedShort &&
                        (Seals == 0 && PairsPending && (expectedShort ? RoundCount == 1 && Mechanism == 1 && RightSymbol == 2 && LeftSymbol == 1 : RoundCount == 4)))
                        Debug.Log("[Cartas QA] PASS jugadores="+count);
                }
                if (rosterArgument >= 0) Debug.Log($"[Plantilla QA] jugadores={count} jugadorFantasma={Possessed}");
#endif
            }
            if (!Possessed) return;
            UpdateCarry();
            bool hunterPresent = false, survivor = false;
            foreach (var p in NetworkPlayerAvatar.ActivePlayers)
            {
                if (!Participant(p)) continue;
                if (IsHunter(p.Object.StateAuthority)) { hunterPresent = !p.IsDead; continue; }
                if (p.IsDead) continue;
                survivor = true;

            }
            if (!hunterPresent) { Adversary = PlayerRef.None; return; }
            if (!survivor) _clock.FinishDeath();

        }

        private bool Participant(NetworkPlayerAvatar p) => p && p.IsNetworkStarted &&
            p.ActiveRunner == Runner && !p.Object.NetworkTypeId.IsSceneObject;

        [Networked] private TickTimer StrikePose { get; set; }
        public bool IsStriking(PlayerRef player) => IsHunter(player) && !StrikePose.ExpiredOrNotRunning(Runner);

        public void TryStrike()
        {
            if (!LocalHunter) return;
            if (HeldSlot >= 0) RPC_Enclose();
            else RPC_Strike(-1);
        }

        public void StrikeFromSeal(int symbol)
        {
            if (LocalHunter) RPC_Strike(symbol);
        }

        public static bool IsWard(string item) => item is "Crucifijo" or "Sal";

        public void UseWard(int slot)
        {
            if (Possessed && !LocalHunter) RPC_UseWard(slot);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_UseWard(int slot, RpcInfo info = default)
        {
            if (!Possessed || !_clock || _clock.HasEnded || ReadyToLeave || (uint)slot >= 3 || !WardRecovery.ExpiredOrNotRunning(Runner)) return;
            var actor = LivingInvestigator(info.Source);
            var hunter = NetworkPlayerAvatar.ActivePlayers.Find(p => Participant(p) && IsHunter(p.Object.StateAuthority));
            if (!actor || actor.IsHidden || actor.InsideVan || !hunter || hunter.IsDead || !IndoorMap.Contains(actor.transform.position)) return;
            var catalog = Resources.Load<UltimaCinta.Data.NetworkItemCatalog>("NetworkItemCatalog");
            var item = catalog ? catalog.GetItem(actor.GetInventoryItemIndex(slot)) : null;
            if (!item || !IsWard(item.DisplayName)) return;
            var delta = hunter.transform.position - actor.transform.position;
            if (delta.magnitude > gameConfig.wardRange || Vector3.Dot(actor.transform.forward,delta.normalized) < .5f) return;
            foreach (var hit in Physics.RaycastAll(actor.transform.position + Vector3.up,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(actor.transform) && !hit.transform.IsChildOf(hunter.transform)) return;
            Paralysis = TickTimer.CreateFromSeconds(Runner, gameConfig.wardDuration);
            WardRecovery = TickTimer.CreateFromSeconds(Runner, gameConfig.wardDuration + gameConfig.wardRecovery);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_Strike(int seal, RpcInfo info = default)
        {
            if (HunterParalyzed || !IsHunter(info.Source) || !_clock || _clock.HasEnded || !NextStrike.ExpiredOrNotRunning(Runner)) return;
            var hunter = NetworkPlayerAvatar.ActivePlayers.Find(p => Participant(p) && IsHunter(p.Object.StateAuthority));
            if (ReadyToLeave || !hunter || hunter.IsDead || hunter.IsHidden || hunter.InsideVan || !IndoorMap.Contains(hunter.transform.position)) return;
            if (HeldSlot >= 0) return;
            NetworkPlayerAvatar victim = null;
            float reach = gameConfig.GhostHuntDistance;
            var origin = hunter.transform.position + Vector3.up;
            if (seal != -1)
            {
                if ((uint)seal >= cursedSeals.Length || !cursedSeals[seal] ||
                    Vector3.Distance(origin, cursedSeals[seal].ClosestPoint(origin)) > gameConfig.InteractionReachMeters + .5f) return;
                if (!HunterArmed)
                {
                    if (seal == RelicSeal) HunterArmed = true;
                    return;
                }
                reach = gameConfig.cursedSealRange;
            }
            if (!HunterArmed) return;
            foreach (var p in NetworkPlayerAvatar.ActivePlayers)
            {
                if (!Participant(p) || p == hunter || !CanCapture(p.Object.StateAuthority) || p.IsDead || p.IsHidden || p.InsideVan || !IndoorMap.Contains(p.transform.position)) continue;
                var delta = p.transform.position + Vector3.up - origin;
                if (delta.magnitude > reach || seal == -1 && Vector3.Dot(hunter.transform.forward, delta.normalized) <= .5f) continue;
                bool blocked = false;
                foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(hunter.transform) && !hit.transform.IsChildOf(p.transform)) { blocked = true; break; }
                if (!blocked) { victim = p; reach = delta.magnitude; }
            }
            if (!victim) return;
            NextStrike = TickTimer.CreateFromSeconds(Runner, gameConfig.possessionRecovery);
            StrikePose = TickTimer.CreateFromSeconds(Runner, gameConfig.possessionStrikePose);
            Capture(victim);
        }
    }
}
