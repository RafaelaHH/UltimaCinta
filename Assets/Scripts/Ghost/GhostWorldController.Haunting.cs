using Fusion;
using UltimaCinta.Data;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.Ghost
{
    public sealed partial class GhostWorldController
    {
        [Networked] private TickTimer PowerTimer { get; set; }
        [Networked] private TickTimer FearTimer { get; set; }
        [Networked] private TickTimer HarmTimer { get; set; }
        public float PowerWait => Possessed ? PowerTimer.RemainingTime(Runner) ?? 0 : 0;
        public float FearWait => Possessed ? FearTimer.RemainingTime(Runner) ?? 0 : 0;
        public string PowerName => CurrentType ? CurrentType.SoundProfile switch {
            GhostSoundProfile.Wraith => "Frío sepulcral", GhostSoundProfile.Vampire => "Mirada hipnótica",
            GhostSoundProfile.Ghoul => "Acecho del Ghoul", _ => "Presión poltergeist"
        } : "";
        public string PowerGuide => CurrentType ? CurrentType.SoundProfile switch {
            GhostSoundProfile.Wraith => "Enfría a quienes estén en tu sala y a tu vista.",
            GhostSoundProfile.Vampire => "Mira a un investigador de frente para frenar sus pasos.",
            GhostSoundProfile.Ghoul => "Oye pasos a distancia y la respiración de quien esté muy cerca.",
            _ => "Una sacudida frena a los investigadores cercanos a tu vista."
        } : "";
        private int HeldSlot {
            get {
                if (!Possessed) return -1;
                for (int i=0;i<Captures.Length;i++)
                    if (Captures[i].Carried && Captures[i].ReleaseAt > TrapTime) return i;
                return -1;
            }
        }
        public bool Holding => HeldSlot >= 0;
        public bool HeldIsVulnerable
        {
            get { int slot = HeldSlot; return slot >= 0 && Captures[slot].Count >= 3; }
        }
        public int CaptureCount(PlayerRef actor) {
            int slot=Possessed ? CaptureSlot(actor) : -1;
            return slot < 0 ? 0 : Captures[slot].Count;
        }
        public bool IsSlowed(PlayerRef actor) {
            int slot=Possessed ? CaptureSlot(actor) : -1;
            return slot >= 0 && Captures[slot].SlowUntil > TrapTime;
        }
        public bool CarryPoint(PlayerRef actor, out Vector3 point) {
            point=default;
            int slot=HeldSlot;
            if (slot<0 || Captures[slot].Victim!=actor || ReadyToLeave) return false;
            point=Captures[slot].Anchor;
            return true;
        }
        private NetworkPlayerAvatar Avatar(PlayerRef id) => NetworkPlayerAvatar.ActivePlayers.Find(p=>Participant(p) && p.Object.StateAuthority==id);
        private bool MayAct(PlayerRef source) => IsHunter(source) && !HunterParalyzed && !ReadyToLeave && _clock && !_clock.HasEnded;
        private void UpdateCarry()
        {
            int slot=HeldSlot;
            if (slot<0) return;
            var c=Captures[slot];
            var hunter=Avatar(Adversary);
            var victim=Avatar(c.Victim);
            if (!hunter || hunter.IsDead || !victim || victim.IsDead || HunterParalyzed || ReadyToLeave) {
                c.Carried=false; c.ReleaseAt=TrapTime; Captures.Set(slot,c); return;
            }
            var front=hunter.transform.position+hunter.transform.forward*gameConfig.carryOffset;
            if (IndoorMap.TrySample(front,gameConfig.trapSnap,out var point) &&
                IndoorMap.StaysInside(c.Anchor,point) &&
                !UnityEngine.AI.NavMesh.Raycast(c.Anchor,point,out _,UnityEngine.AI.NavMesh.AllAreas))
            { c.Anchor=point; Captures.Set(slot,c); }
        }
        [Rpc(RpcSources.All,RpcTargets.StateAuthority)]
        private void RPC_Enclose(RpcInfo info=default)
        {
            int slot=HeldSlot;
            if(slot<0 || !MayAct(info.Source)) return;
            var c=Captures[slot];
            var actor=Avatar(c.Victim);
            if(!actor || actor.IsDead) return;
            c.Anchor=actor.transform.position; c.Carried=false;
            c.ReleaseAt=TrapTime+gameConfig.cageSeconds;
            Captures.Set(slot,c);
        }
        public void HurtHeld() { if(LocalHunter) RPC_HurtHeld(); }
        [Rpc(RpcSources.All,RpcTargets.StateAuthority)]
        private void RPC_HurtHeld(RpcInfo info=default)
        {
            int slot=HeldSlot;
            if(slot<0 || !MayAct(info.Source) || !HarmTimer.ExpiredOrNotRunning(Runner)) return;
            var c=Captures[slot]; var victim=Avatar(c.Victim); var hunter=Avatar(info.Source);
            if(!victim || victim.IsDead || !hunter || Vector3.Distance(hunter.transform.position,victim.transform.position)>gameConfig.InteractionReachMeters) return;
            HarmTimer=TickTimer.CreateFromSeconds(Runner,gameConfig.possessionRecovery);
            if(c.Count>=3) { c.Carried=false;c.ReleaseAt=TrapTime;Captures.Set(slot,c);victim.RequestDeath(); }
            else victim.RequestSanityDrain(gameConfig.captiveSanityDamage);
        }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private float nextProbeTrace;
#endif
        public void InvokePresence(bool fright) { if(LocalHunter) RPC_Presence(fright); }
        [Rpc(RpcSources.All,RpcTargets.StateAuthority)]
        private void RPC_Presence(NetworkBool scare,RpcInfo info=default)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            bool diagnostic = TrapTime > nextProbeTrace && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ucPossessionProbe") >= 0;
            if(diagnostic) { nextProbeTrace=TrapTime+5;Debug.Log($"[Presencia autoridad] permitido={MayAct(info.Source)} fuente={info.Source}"); }
#endif
            if (!MayAct(info.Source) || !(scare ? FearTimer : PowerTimer).ExpiredOrNotRunning(Runner)) return;
            var hunter=Avatar(info.Source);
            if (!hunter || hunter.IsDead || !IndoorMap.Contains(hunter.transform.position)) return;
            bool affected=false;
            foreach (var p in NetworkPlayerAvatar.ActivePlayers)
            {
                if (!Participant(p) || p==hunter || p.IsHidden || p.IsDead || p.InsideVan) continue;
                var delta=p.transform.position-hunter.transform.position;
                if (delta.magnitude > gameConfig.hauntingRange || !IndoorMap.IsSameLevel(hunter.transform.position,p.transform.position)) continue;
                bool blocked=false;
                foreach(var hit in Physics.RaycastAll(hunter.transform.position+Vector3.up,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if(!hit.transform.IsChildOf(p.transform) && !hit.transform.IsChildOf(hunter.transform)) {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                        if(diagnostic) Debug.Log("[Presencia QA] Obstáculo: "+hit.transform.name);
#endif
                        blocked=true;break;
                    }
                if(blocked) continue;
                if (!scare) {
                    var profile=CurrentType.SoundProfile;
                    if(profile==GhostSoundProfile.Ghoul && p.MovementState!=1 && p.MovementState!=2 && delta.magnitude>gameConfig.InteractionReachMeters) continue;
                    if(profile==GhostSoundProfile.Vampire && Vector3.Dot(hunter.transform.forward,delta.normalized)<.5f) continue;
                    if(profile==GhostSoundProfile.Wraith && IndoorMap.RoomAt(p.transform.position)!=IndoorMap.RoomAt(hunter.transform.position)) continue;
                    int slot=CaptureSlot(p.Object.StateAuthority);
                    if(slot<0) for(int i=0;i<Captures.Length;i++) if(Captures[i].Victim==PlayerRef.None){slot=i;break;}
                    if(slot<0) continue;
                    var entry=Captures[slot];entry.Victim=p.Object.StateAuthority;entry.SlowUntil=TrapTime+gameConfig.hauntingDuration;Captures.Set(slot,entry);
                }
                RPC_FeelPresence(p.Object.StateAuthority,scare);
                affected=true;
            }
            if(!affected) return;
            if(scare) FearTimer=TickTimer.CreateFromSeconds(Runner,gameConfig.scareCooldown);
            else PowerTimer=TickTimer.CreateFromSeconds(Runner,gameConfig.hauntingCooldown);
        }
        internal int LocalScares {get;private set;}
        [Rpc(RpcSources.StateAuthority,RpcTargets.All)]
        private void RPC_FeelPresence([RpcTarget] PlayerRef target, NetworkBool scare)
        {
            var actor=Avatar(Runner.LocalPlayer);
            if(!actor || actor.IsDead) return;
            if(scare) { LocalScares++; actor.GetComponent<GhostCameraInterference>()?.PlayerScare(CurrentType); }
            UltimaCinta.UI.SubtitleOverlay.Show(scare ? "Una presencia irrumpe a tu lado." : PowerName+" · Tus pasos se vuelven pesados.");
        }
    }
}
