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
            var probe = new GameObject("QA de posesión");
            DontDestroyOnLoad(probe); probe.AddComponent<PossessionProbe>();
        }
        private float next, trace;
        private bool entered, aligned;
        private void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .25f;
            var team=NetworkPlayerAvatar.ActivePlayers.Where(p=>p && p.IsNetworkStarted && !p.Object.NetworkTypeId.IsSceneObject).ToArray();
            if (Time.unscaledTime >= trace)
            {
                trace=Time.unscaledTime+5;
                var w=FindAnyObjectByType<GhostWorldController>();
                Debug.Log($"[Posesion estado] equipo={team.Length} modo={w && w.Possessed} jugadores="+
                    string.Join(" / ",team.Select(a=>$"{a.Object.StateAuthority} {a.transform.position} van={a.InsideVan} muerto={a.IsDead}")));
            }
            if(team.Length!=2) return;
            var local=team.FirstOrDefault(p=>p.IsLocalPlayer);
            var world=FindAnyObjectByType<GhostWorldController>();
            if(!local || !world || !world.CurrentType) return;
            var pos=new Vector3(-38f,.1f,.3f);
            if(!entered || world.Possessed && !aligned)
            {
                var cc=local.GetComponent<CharacterController>();
                cc.enabled=false;
                local.transform.position=pos+(world.LocalHunter? Vector3.zero : Vector3.forward);
                local.GetComponent<Fusion.NetworkTransform>().Teleport(local.transform.position,Quaternion.identity);
                Physics.SyncTransforms();
                cc.enabled=true; entered=true; aligned=world.Possessed;
                return;
            }
            if(!world.Possessed || world.Agent) return;
            var target=team.Single(p=>!world.IsHunter(p.Object.StateAuthority));
            if(world.LocalHunter && !target.IsDead)
            {
                local.transform.LookAt(new Vector3(target.transform.position.x,local.transform.position.y,target.transform.position.z));
                world.TryStrike();
            }
            if(target.IsDead && local.HasCamcorder && FindAnyObjectByType<UltimaCinta.Data.NightClock>().HasEnded)
            {
                Debug.Log("[Posesion QA] PASS rol="+(world.LocalHunter?"poseído":"investigador")+" muerte replicada, cámara equipada y sin IA.");
                enabled=false;
            }
        }
    }
}
#endif
