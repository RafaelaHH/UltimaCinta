#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Linq;
using UltimaCinta.Ghost;
using UltimaCinta.Player;
using UnityEngine;

namespace UltimaCinta.UI
{
    internal sealed class PossessionProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Environment.GetCommandLineArgs().Contains("-ucPossessionProbe")) return;
            var probe = new GameObject("QA de posesiÃ³n");
            DontDestroyOnLoad(probe); probe.AddComponent<PossessionProbe>();
        }
        private float next, doorOpened;
        private int doorStage, runeIndex;
        private bool aligned, mini, prison, rescued, approached;
        private void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .35f;
            var team=NetworkPlayerAvatar.ActivePlayers.Where(p=>p && p.IsNetworkStarted && !p.Object.NetworkTypeId.IsSceneObject)
                .OrderBy(p=>p.Object.StateAuthority.PlayerId).ToArray();
            var world=FindAnyObjectByType<GhostWorldController>();
            if (team.Length!=4 || !world || !world.Possessed || world.Agent) return;
            var local=team.Single(p=>p.IsLocalPlayer);
            var hunter=team.Single(p=>world.IsHunter(p.Object.StateAuthority));
            var civilians=team.Where(p=>p!=hunter).ToArray();
            var target=civilians[0];
            var victim=target.Object.StateAuthority;
            var door=FindObjectsByType<UltimaCinta.Interaction.DoorInteractable>().Where(d=>d.RequiredKey!="NONE" && d.IsLockedForProbe)
                .OrderBy(d=>d.Object.Id.Raw).First();
            if (doorStage==0)
            {
                if (local==hunter && (!door.Interact(local.gameObject) || !door.IsOpenForProbe)) return;
                if (local!=hunter && (door.IsOpenForProbe || door.Interact(local.gameObject))) return;
                doorOpened=Time.unscaledTime;
                doorStage++;
            }
            if (doorStage==1)
            {
                if (Time.unscaledTime-doorOpened < world.Config.ghostDoorSeconds+1 || door.IsOpenForProbe) return;
                if (local==hunter && (!door.Interact(local.gameObject) || !door.IsOpenForProbe)) return;
                Debug.Log("[Puerta QA] Paso privado y cerradura comprobados.");
                doorStage++;
            }
            var seal=FindObjectsByType<UltimaCinta.Interaction.ArchiveInscription>().First(s=>s.seal && s.symbol==world.RelicSeal);
            if (!aligned)
            {
                if (!UnityEngine.AI.NavMesh.SamplePosition(seal.transform.position-Vector3.forward*1.8f,out var hit,2,UnityEngine.AI.NavMesh.AllAreas)) return;
                if (local==hunter || local==target)
                    local.PlaceForPossessionProbe(hit.position+(local==hunter?Vector3.zero:Vector3.forward*1.05f));
                aligned=true;
                return;
            }
            int count=world.CaptureCount(victim);
            if (count==1 && world.IsCaged(victim) && !target.IsDead) mini=true;
            if (world.PrisonPoint(victim,out var point))
            {
                if (!prison && Vector3.Distance(target.transform.position,point)<1f && Vector3.Distance(hunter.transform.position,point)>3f)
                {
                    prison=true;
                    Debug.Log("[Prision QA] Cautivo vivo trasladado.");
                }
                if (local==civilians[1] && prison)
                {
                    if (!approached) { local.PlaceForPossessionProbe(point+Vector3.forward); approached=true; next+=2; return; }
                    var hint=world.PrisonHint(local);
                    if (hint!=null && hint.StartsWith("Cerrojo"))
                    {
                        runeIndex=hint[8]-'0';
                        string[] runes=hint.Substring(hint.LastIndexOf(':')+1).Trim().Split(' ');
                        int rune=Array.IndexOf(new[]{"←","↑","→"},runes[runeIndex]);
                        world.TryRescue(local,rune);
                        next+=.35f;
                    }
                }
                return;
            }
            if (prison && count==2 && !target.IsDead && !rescued)
            {
                rescued=true;
                Debug.Log("[Rescate QA] Investigador liberado por el cerrojo.");
                if(local==target) local.PlaceForPossessionProbe(hunter.transform.position+Vector3.forward);
            }
            if (local==hunter && !target.IsDead)
            {
                if (!world.HunterArmed) { world.StrikeFromSeal(world.RelicSeal); return; }
                if (count>=3 && world.Holding) { world.HurtHeld(); return; }
                if (!world.IsCaged(victim))
                {
                    local.transform.LookAt(new Vector3(target.transform.position.x,local.transform.position.y,target.transform.position.z));
                    world.TryStrike();
                }
            }
            if(mini && prison && rescued && count==3 && target.IsDead && target.Outline && target.Outline.Visible)
            {
                Debug.Log("[Posesion QA] PASS minijaula, traslado, rescate y muerte en tercera captura.");
                enabled=false;
            }
        }
    }
}
#endif
