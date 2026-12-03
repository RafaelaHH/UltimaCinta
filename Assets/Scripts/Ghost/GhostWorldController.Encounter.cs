using Fusion;
using UltimaCinta.CameraSystem;
using UltimaCinta.Data;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.Ghost
{
    public enum EncounterPhase : byte { Explore, Investigate, Face, Flee, Research }

    public sealed partial class GhostWorldController
    {
        [Networked] private EncounterPhase SharedEncounter { get; set; }
        [Networked] private TickTimer EncounterTimer { get; set; }
        [Networked] private TickTimer AwakeningTimer { get; set; }
        private EncounterPhase localEncounter;
        private float localDeadline, localAwakening;
        private RitualController localRitual;
        private CameraResourceController soloCamera;

        public EncounterPhase Encounter => UsesTapeInvestigation
            ? (IsNetworkSession ? SharedEncounter : localEncounter) : EncounterPhase.Research;
        public bool JournalUnlocked => Encounter == EncounterPhase.Research;
        public bool Awakened => Encounter >= EncounterPhase.Face;
        public bool RitualFury => UsesTapeInvestigation && !ReadyToLeave &&
            (IsNetworkSession ? RitualActive : localRitual && localRitual.IsActive);

        public float Anger
        {
            get
            {
                if (!UsesTapeInvestigation || !Awakened || !gameConfig) return 0f;
                if (RitualFury) return 1f;
                float remaining = IsNetworkSession ? AwakeningTimer.RemainingTime(Runner) ?? 0f : localAwakening - Time.time;
                float time = 1f - Mathf.Clamp01(remaining / gameConfig.awakeningSeconds);
                float evidence = ConfirmedEvidence / 3f;
                return Mathf.Lerp(time, evidence, gameConfig.evidenceAngerWeight);
            }
        }

        internal bool InFavoriteRoom(Vector3 position) => FavoriteRoom &&
            IndoorMap.RoomAt(position) == FavoriteRoom.transform.parent;

        private void TickEncounter()
        {
            if (!Briefed || !UsesTapeInvestigation || !CurrentType || !FavoriteRoom || !gameConfig || JournalUnlocked || ReadyToLeave) return;
            bool inside = false, filming = false, sheltered = false;
            if (IsNetworkSession)
            {
                foreach (var avatar in NetworkPlayerAvatar.ActivePlayers)
                {
                    if (!Participant(avatar) || avatar.IsDead || IsHunter(avatar.Object.StateAuthority)) continue;
                    sheltered |= avatar.ShelteredAfterEncounter;
                    if (avatar.InsideVan || avatar.IsHidden || !InFavoriteRoom(avatar.transform.position)) continue;
                    inside = true;
                    filming |= avatar.NightVisionOn;
                }
            }
            else
            {
                if (!_solo) _solo = FindAnyObjectByType<SanityController>();
                if (!_solo || _solo.IsDead) return;
                inside = InFavoriteRoom(_solo.transform.position);
                if (!soloCamera) soloCamera = _solo.GetComponent<CameraResourceController>();
                filming = inside && soloCamera && soloCamera.NightVisionEnabled;
            }

            switch (Encounter)
            {
                case EncounterPhase.Explore when inside:
                    AdvanceEncounter(EncounterPhase.Investigate, gameConfig.investigationWarningSeconds);
                    break;
                case EncounterPhase.Investigate when filming && EncounterDelayOver:
                    AdvanceEncounter(EncounterPhase.Face, gameConfig.encounterFaceSeconds);
                    if (IsNetworkSession) AwakeningTimer = TickTimer.CreateFromSeconds(Runner, gameConfig.awakeningSeconds);
                    else localAwakening = Time.time + gameConfig.awakeningSeconds;
                    break;
                case EncounterPhase.Face when EncounterDelayOver:
                    AdvanceEncounter(EncounterPhase.Flee);
                    break;
                case EncounterPhase.Flee when sheltered:
                    AdvanceEncounter(EncounterPhase.Research);
                    break;
            }
        }

        private bool EncounterDelayOver => IsNetworkSession ? EncounterTimer.Expired(Runner) : Time.time >= localDeadline;

        private void AdvanceEncounter(EncounterPhase next, float delay = 0f)
        {
            if (IsNetworkSession)
            {
                SharedEncounter = next;
                EncounterTimer = delay > 0f ? TickTimer.CreateFromSeconds(Runner, delay) : default;
            }
            else
            {
                localEncounter = next;
                localDeadline = Time.time + delay;
            }
        }

        internal void EnterSoloShelter()
        {
            if (!IsNetworkSession && Encounter == EncounterPhase.Flee) AdvanceEncounter(EncounterPhase.Research);
        }
    }
}
