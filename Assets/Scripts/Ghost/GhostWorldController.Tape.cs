using Fusion;
using UltimaCinta.Data;
using UltimaCinta.Interaction;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.Ghost
{
    public sealed partial class GhostWorldController
    {
        [Networked] private NetworkBool NetworkDepartureRequested { get; set; }
        public bool DepartureRequested => IsNetworkSession && NetworkDepartureRequested;
        [Networked] private byte NetworkTapeStage { get; set; }
        [Networked] private Vector3 NetworkTapeView { get; set; }
        [Networked] private byte NetworkTraceRoute { get; set; }
        [Networked] private NetworkBool NetworkReadyToLeave { get; set; }

        [Networked] private NetworkBool NetworkDepartureReviewed { get; set; }
        [Networked] private NetworkBool NetworkBriefed { get; set; }
        private bool localBriefed;
        public bool Briefed => !UsesTapeInvestigation || (IsNetworkSession ? (bool)NetworkBriefed : localBriefed);
        private bool localDepartureReviewed;
        public bool DepartureReviewed => IsNetworkSession ? NetworkDepartureReviewed : localDepartureReviewed;
        private byte localTapeStage;
        private Vector3 localTapeView;
        private byte localTraceRoute;
        private bool localReadyToLeave;

        public int TapeStage => IsNetworkSession ? NetworkTapeStage : localTapeStage;
        public Vector3 TapeView => IsNetworkSession ? NetworkTapeView : localTapeView;
        public bool ReadyToLeave => IsNetworkSession ? NetworkReadyToLeave : localReadyToLeave;
        public bool UsesTapeInvestigation => gameObject.scene.name == "Mansion_Generated";

        public GhostEvidence? InvestigationTarget
        {
            get
            {
                if (!Briefed || !JournalUnlocked || ReadyToLeave || PairsPending || Possessed || !CurrentType ||
                    TapeStage == 1 || TapeStage == 2) return null;
                if (ConfirmedEvidence < RequiredEvidence)
                {
                    int measured = MarkedEvidenceMask | ExcludedMask;
                    for (int i = 0; i <= (int)GhostEvidence.Orbs; i++)
                        if ((measured & (1 << i)) == 0) return (GhostEvidence)i;
                }
                return TapeStage == 0 ? TapeTrace.Source(CurrentType.SoundProfile) : (GhostEvidence?)null;
            }
        }

        public EvidenceTerminal FindTapeSite(GhostEvidence evidence)
        {
            foreach (var station in FindObjectsByType<EvidenceTerminal>())
                if (station.Evidence == evidence && station.gameObject.scene == gameObject.scene) return station;
            return null;
        }

        public GhostEvidence TraceDestination
        {
            get
            {
                int variant = IsNetworkSession ? NetworkTraceRoute : localTraceRoute;
                return TapeTrace.Destination(CurrentType.SoundProfile, variant != 0);
            }
        }

        internal void CaptureTrace(EvidenceTerminal station, Vector3 eye)
        {
            if (!UsesTapeInvestigation || TapeStage != 0 || !CurrentType ||
                station.Evidence != TapeTrace.Source(CurrentType.SoundProfile)) return;
            if (!IsNetworkSession || HasStateAuthority) StoreTrace(eye);
            else RPC_CaptureTrace((byte)station.Evidence, eye);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_CaptureTrace(byte evidence, Vector3 eye, RpcInfo info = default)
        {
            var actor = LivingInvestigator(info.Source);
            if (!actor || !CurrentType || TapeStage != 0 || !actor.CameraRecording || actor.InsideVan ||
                evidence != (byte)TapeTrace.Source(CurrentType.SoundProfile)) return;
            var site = FindTapeSite((GhostEvidence)evidence);
            var reach = gameConfig.InteractionReachMeters + gameConfig.EvidenceConfirmationRange;
            if (!site || !(Vector3.Distance(site.transform.position, eye) <= reach) ||
                !(Vector3.Distance(actor.transform.position, eye) <= reach)) return;
            StoreTrace(eye);
        }

        private void StoreTrace(Vector3 eye)
        {
            if (_clock == null || _clock.HasEnded) return;
            int seed = IsNetworkSession ? NetworkSeed : localArchiveSeed;
            byte route = (byte)((seed + Chapter) & 1);
            if (IsNetworkSession)
            {
                NetworkTraceRoute = route;
                NetworkTapeView = eye;
            }
            else
            {
                localTraceRoute = route;
                localTapeView = eye;
            }
            SetTapeStage(1);
        }

        public void RequestTapeAction(byte step, GameObject player)
        {
            if (!player || !player.TryGetComponent<SanityController>(out var sanity) || sanity.IsDead) return;
            if (!IsNetworkSession) ApplyTapeAction(step, player.transform.position, PlayerRef.None);
            else if (HasStateAuthority)
            {
                var actor = LivingInvestigator(Runner.LocalPlayer);
                if (actor && actor.gameObject == player) ApplyTapeAction(step, actor.transform.position, Runner.LocalPlayer);
            }
            else RPC_TapeAction(step);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_TapeAction(byte step, RpcInfo info = default)
        {
            var actor = LivingInvestigator(info.Source);
            if (actor) ApplyTapeAction(step, actor.transform.position, info.Source);
        }

        private NetworkPlayerAvatar LivingInvestigator(PlayerRef player)
        {
            if (IsHunter(player)) return null;
            foreach (var actor in NetworkPlayerAvatar.ActivePlayers)
                if (Participant(actor) && !actor.IsDead && actor.Object.StateAuthority == player) return actor;
            return null;
        }

        private void ApplyTapeAction(byte step, Vector3 position, PlayerRef actor)
        {
            if (!UsesTapeInvestigation || !CurrentType || _clock == null || _clock.HasEnded) return;
            if (step == 0 && AtVan(position))
            {
                if (IsNetworkSession) NetworkBriefed = true;
                else localBriefed = true;
                return;
            }
            if (step == 2 && TapeStage == 1 && AtVan(position)) SetTapeStage(2);
            if (step == 3 && TapeStage == 2)
            {
                var site = FindTapeSite(TraceDestination);
                if (site && Vector3.Distance(position, site.transform.position) <= gameConfig.InteractionReachMeters +
                    gameConfig.EvidenceConfirmationRange) SetTapeStage(3);
            }
            if (step == 5 && ReadyToLeave && AtVan(position))
            {
                if (IsNetworkSession) NetworkDepartureReviewed = true;
                else localDepartureReviewed = true;
                return;
            }
            if (step != 4 || !ReadyToLeave || !DepartureReviewed || !AtVan(position)) return;
            if (IsNetworkSession)
                foreach (var investigator in NetworkPlayerAvatar.ActivePlayers)
                    if (Participant(investigator) && !investigator.IsDead && !IsHunter(investigator.Object.StateAuthority) &&
                        investigator.Object.StateAuthority != actor && !AtVan(investigator.transform.position)) return;
            if (IsNetworkSession) NetworkDepartureRequested = true;
            else _clock.FinishVictory();
        }

        private bool AtVan(Vector3 position)
        {
            var van = FindAnyObjectByType<VanSupplyInteractable>();
            return van && van.ContainsInvestigator(position);
        }

        private void SetTapeStage(byte value)
        {
            if (IsNetworkSession) NetworkTapeStage = value;
            else localTapeStage = value;
        }

        public void CompleteInvestigation()
        {
            if (!UsesTapeInvestigation) { _clock?.FinishVictory(); return; }
            if (IsNetworkSession) NetworkReadyToLeave = true;
            else localReadyToLeave = true;
        }

        public string RitualBlocker
        {
            get
            {
                if (!UsesTapeInvestigation) return null;
                if (Seals < 3) return "Resuelve los tres sellos de la galería.";
                if (ConfirmedEvidence < RequiredEvidence)
                    return $"Confirma {RequiredEvidence} evidencias con los instrumentos. Llevas {ConfirmedEvidence}.";
                if (SelectedGhost != CurrentType) return "Señala en el diario al ente que coincide con las lecturas.";
                return TapeStage < 3 ? "Recupera la pieza que revela la cinta rebobinada." : null;
            }
        }
    }
}
