using Fusion;
using UnityEngine;
using UltimaCinta.Player;
using UltimaCinta.Interaction;

namespace UltimaCinta.Ghost
{
    public sealed partial class GhostWorldController
    {
        [Networked] private int PairRound { get; set; }
        [Networked] private NetworkBool PairRequired { get; set; }
        [Networked] private TickTimer HoldUntil { get; set; }
        [Networked] private TickTimer RetryUntil { get; set; }
        [Networked] private PlayerRef LeftReader { get; set; }
        [Networked] private PlayerRef RightReader { get; set; }
        [Networked] private int BrokenPairs { get; set; }
        private readonly Collider[] letterTargets = new Collider[3];
        public void RegisterLetter(int symbol, Collider target) => letterTargets[symbol] = target;
        private int RoundCount => SingleAltarRound ? 1 : 2 + UltimaCinta.Data.GameConfig.PartyIndex(StartingPartySize);
        public bool PairsPending => IsNetworkSession && PairRequired && PairRound < RoundCount;
        public int Mechanism => SingleAltarRound ? 1 : (ArchiveSymbol(0) + PairRound) % 3;
        private static readonly string[] Mechanisms = { "Electricidad", "Altares", "Radios" };
        [Networked] private int PreparedStations { get; set; }
        [Networked] private int RadioChannels { get; set; }
        public int Channel(int station) => 1 + ((RadioChannels >> (2 * station)) & 3);
        public int NeededChannel => 1 + (ArchiveSymbol(0) + PairRound) % 4;
        public bool Prepared(int station) => (PreparedStations & (1 << station)) != 0;
        public bool FirstStation(int station) => station == LeftSymbol;
        public void OperateStation(int station)
        {
            if (!PairsPending || !PairUses(station)) return;
            if (HasStateAuthority) ApplyOperation(station, PairRound, Runner.LocalPlayer);
            else RPC_OperateStation(station, PairRound);
        }
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_OperateStation(int station, int round, RpcInfo info = default) =>
            ApplyOperation(station, round, info.Source);

        private void ApplyOperation(int station, int round, PlayerRef actor)
        {
            if (!PairsPending || round != PairRound || !PairUses(station) || !RetryUntil.ExpiredOrNotRunning(Runner) ||
                Prepared(station) || !letterTargets[station]) return;
            var player = LivingInvestigator(actor);
            if (!player || IsHunter(actor)) return;
            var pos = player.transform.position + Vector3.up;
            if (Vector3.Distance(pos,letterTargets[station].ClosestPoint(pos)) > gameConfig.InteractionReachMeters + 1f) return;
            if (Mechanism == 2)
            {
                int shift = 2 * station;
                int code = Channel(station) % 4;
                RadioChannels = (RadioChannels & ~(3 << shift)) | (code << shift);
                if (Channel(station) != NeededChannel) return;
            }
            if (Mechanism == 0 && station == RightSymbol && !Prepared(LeftSymbol)) return;
            if (Mechanism == 1 && station == LeftSymbol && !Prepared(RightSymbol)) return;
            PreparedStations |= 1 << station;
        }

        private int LeftSymbol => SingleAltarRound ? 1 : ArchiveSymbol(PairRound % 3);
        private int RightSymbol => SingleAltarRound ? 2 : ArchiveSymbol((PairRound + 1) % 3);
        public bool PairUses(int symbol) => symbol == LeftSymbol || symbol == RightSymbol;
        public int PairFailures => IsNetworkSession ? BrokenPairs : 0;
        public bool WasReader => IsNetworkSession && (Runner.LocalPlayer == LeftReader || Runner.LocalPlayer == RightReader);
        public string PairHint
        {
            get
            {
                if (!PairsPending) return "";
                float wait = RetryUntil.RemainingTime(Runner) ?? 0;
                if (wait > 0) return $"Circuito interrumpido · reintento en {Mathf.CeilToInt(wait)} s";
                string pair = ArchiveInscription.Symbols[LeftSymbol] + " + " + ArchiveInscription.Symbols[RightSymbol];
                float remaining = HoldUntil.RemainingTime(Runner) ?? gameConfig.pairedHoldSeconds;
                if (Mechanism == 1)
                {
                    string first = ArchiveInscription.Symbols[RightSymbol];
                    string second = ArchiveInscription.Symbols[LeftSymbol];
                    return $"Altares · Pulsa E para encender la vela de {first}. Después, otro jugador enciende la de {second} con E. Apunten cada uno a su vela y mantengan E a la vez ({Mathf.CeilToInt(remaining)} s).";
                }
                string action = Mechanism == 0
                    ? "Sube la palanca en " + ArchiveInscription.Symbols[LeftSymbol] + " y rearma el fusible en " + ArchiveInscription.Symbols[RightSymbol]
                    : $"Sintoniza ambas radios en el canal {NeededChannel}";
                return $"{Mechanisms[Mechanism]} · {pair} · {action}. Mantengan E los dos ({Mathf.CeilToInt(remaining)} s).";
            }
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal static readonly bool AltarShowcase = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ucAltarShowcase") >= 0;
#endif
        private void TickPairs()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (AltarShowcase && !SingleAltarRound && ModeDrawn && UsesTapeInvestigation) ArchiveRead = 7;
#endif
            if (!ModeDrawn || !UsesTapeInvestigation || ReadPages != 7 || Seals > 0 || PairRound >= RoundCount) return;
            int living = 0;
            PlayerRef left = PlayerRef.None, right = PlayerRef.None;
            bool running = HoldUntil.IsRunning;
            foreach (var p in NetworkPlayerAvatar.ActivePlayers)
            {
                if (!Participant(p) || p.IsDead || IsHunter(p.Object.StateAuthority)) continue;
                living++;
                int symbol = p.HeldLetter - 1;
                if ((uint)symbol >= 3 || !Prepared(symbol) || !letterTargets[symbol]) continue;
                var pos = p.transform.position + Vector3.up;
                if (Vector3.Distance(pos, letterTargets[symbol].ClosestPoint(pos)) > gameConfig.InteractionReachMeters + 1f) continue;
                var reader = p.Object.StateAuthority;
                if (symbol == LeftSymbol && (!running || reader == LeftReader)) left = reader;
                if (symbol == RightSymbol && (!running || reader == RightReader)) right = reader;
            }
            PairRequired = living >= 2;
            if (living < 2) { HoldUntil = default; RetryUntil = default; return; }
            if (!RetryUntil.ExpiredOrNotRunning(Runner)) return;
            if (left == PlayerRef.None || right == PlayerRef.None || left == right)
            {
                if (!running) return;
                HoldUntil = default;
                PreparedStations = RadioChannels = 0;
                BrokenPairs++;
                RetryUntil = TickTimer.CreateFromSeconds(Runner, gameConfig.pairedRetrySeconds[UltimaCinta.Data.GameConfig.PartyIndex(StartingPartySize)]);
                Agent?.HearNoise(letterTargets[LeftSymbol].bounds.center, 1f);
                return;
            }
            if (!running)
            {
                LeftReader = left;
                RightReader = right;
                HoldUntil = TickTimer.CreateFromSeconds(Runner, gameConfig.pairedHoldSeconds);
            }
            else if (HoldUntil.Expired(Runner))
            {
                HoldUntil = default;
                PreparedStations = RadioChannels = 0;
                PairRound++;
                EchoStep = PairRound >= RoundCount ? 4 : 2;
            }
        }
    }
}
