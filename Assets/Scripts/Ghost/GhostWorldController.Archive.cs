using Fusion;
using UnityEngine;
using UltimaCinta.Interaction;
using UltimaCinta.Player;

namespace UltimaCinta.Ghost
{
    public sealed partial class GhostWorldController
    {
        [Networked] private int ArchiveRead { get; set; }
        [Networked] private int ArchiveProgress { get; set; }
        private const string AlbumKey = "ultima-cinta.archivo.cintas";
        private static readonly string[] Titles = { "El primer mensaje", "Los testigos", "La bobina invertida", "La casa escuchaba", "Voces en el vidrio", "La cara B", "El último testigo", "La grabación maestra" };
        [Networked] private int NetworkChapter { get; set; }
        private int localChapter;
        private int localArchiveSeed, localRead, localProgress;
        [Networked] private int NetworkDials { get; set; }
        private int localDials;
        public bool HasTuningDesk { get; private set; }
        public int Dial(int slot) => ((IsNetworkSession ? NetworkDials : localDials) >> (slot * 2)) & 3;
        public int Frequency(int slot)
        {
            uint seed = (uint)(IsNetworkSession ? NetworkSeed : localArchiveSeed);
            return 1 + (int)(((seed >> (slot * 5)) + (uint)Chapter) % 3);
        }
        public bool Tuned => !HasTuningDesk || (Dial(0)==Frequency(0) && Dial(1)==Frequency(1) && Dial(2)==Frequency(2));
        public void RegisterTuningDesk() => HasTuningDesk = true;
        public void TurnDial(int slot)
        {
            if ((uint)slot >= 3 || Seals != 0) return;
            int expected = Dial(slot);
            if (IsNetworkSession && !HasStateAuthority) RPC_TurnDial(slot, expected);
            else ApplyDial(slot, expected);
        }
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_TurnDial(int slot, int expected) => ApplyDial(slot, expected);
        private void ApplyDial(int slot, int expected)
        {
            if ((uint)slot >= 3 || Seals != 0 || Dial(slot) != expected) return;
            int shift = slot * 2;
            int packed = IsNetworkSession ? NetworkDials : localDials;
            packed = (packed & ~(3 << shift)) | (((expected + 1) & 3) << shift);
            if (IsNetworkSession) NetworkDials = packed;
            else localDials = packed;
        }
        public int Chapter => IsNetworkSession ? NetworkChapter : localChapter;
        public string ChapterTitle => Titles[Mathf.Clamp(Chapter, 0, 7)];
        public bool Reversed => Chapter == 2 || Chapter == 5 || Chapter == 7;
        public int RequiredEvidence => UsesTapeInvestigation ? 3 : Mathf.Min(3, (Chapter + 1) / 2);
        public int ConfirmedEvidence
        {
            get
            {
                int count = 0;
                if (CurrentType) foreach (var evidence in CurrentType.Evidences)
                    if ((MarkedEvidenceMask & (1 << (int)evidence)) != 0) count++;
                return count;
            }
        }
        private void StartChapter(bool online)
        {
            localChapter = Mathf.Clamp(PlayerPrefs.GetInt(AlbumKey, 0), 0, 7);
            if (online) NetworkChapter = localChapter;
            StartFootage(localChapter,online);
        }
        public bool SaveCompletedChapter()
        {
            SaveFootage();
            if (UsesTapeInvestigation ? !(DepartureReviewed || Possessed) : !FootageComplete) return false;
            int count = Mathf.Max(PlayerPrefs.GetInt(AlbumKey, 0), Chapter + 1);
            PlayerPrefs.SetInt(AlbumKey, count);
            PlayerPrefs.Save();
            return true;
        }
        public int ReadPages => IsNetworkSession ? ArchiveRead : localRead;
        public int Seals => SingleAltarRound && PairRound >= 1 ? 3 : IsNetworkSession ? ArchiveProgress : localProgress;
        public int ArchiveSymbol(int rank)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (AltarShowcase) return (1 + rank) % 3;
#endif
            int seed = (IsNetworkSession ? NetworkSeed : localArchiveSeed) & int.MaxValue;
            return (seed % 3 + rank * (1 + seed / 3 % 2)) % 3;
        }
        public int ArchiveRank(int symbol)
        {
            for (int i = 0; i < 3; i++) if (ArchiveSymbol(i) == symbol) return i + 1;
            return 0;
        }
        public string Testimony(int symbol)
        {
            int rank = ArchiveRank(symbol);
            string clue = rank == 3 ? "No abrí la cinta." : $"Antes que {ArchiveInscription.Symbols[ArchiveSymbol(rank)]}.";
            if (!HasTuningDesk) return clue;
            int tone = Frequency(symbol);
            string signal = (Chapter % 3) switch
            {
                0 => $"{tone} pulsos",
                1 => $"4 pulsos, {4-tone} mudos",
                _ => $"{tone*2} ecos por parejas"
            };
            return $"{clue} Canal {symbol+1}: {signal}.";
        }
        public void TouchArchive(int symbol, bool seal)
        {
            if (!Awakened || (uint)symbol >= 3 || Seals >= 3) return;
            if (IsNetworkSession)
            {
                if (HasStateAuthority) ApplyArchive(symbol, seal, Seals);
                else RPC_Archive(symbol, seal, Seals);
            }
            else ApplyArchive(symbol, seal, Seals);
        }
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_Archive(int symbol, NetworkBool seal, int expected) => ApplyArchive(symbol, seal, expected);
        private void ApplyArchive(int symbol, bool seal, int expected)
        {
            if (!Awakened || (uint)symbol >= 3 || Seals >= 3) return;
            if (!seal)
            {
                if (IsNetworkSession) ArchiveRead |= 1 << symbol;
                else localRead |= 1 << symbol;
                return;
            }
            if (SingleAltarRound || PairsPending || ReadPages != 7 || !Tuned || expected != Seals) return;
            int next = ArchiveSymbol(Reversed ? 2 - Seals : Seals) == symbol ? Seals + 1 : 0;
            if (IsNetworkSession) ArchiveProgress = next;
            else localProgress = next;
            if (next == 0) Agent?.HearNoise(transform.position, 1f);
        }
    }
}
