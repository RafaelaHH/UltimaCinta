#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.AI;
using UltimaCinta.Player;

namespace UltimaCinta.UI
{
    [DefaultExecutionOrder(100)]
    internal sealed class DemoCompanion : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-ucCompanion");
            int slot=0;
            if (index >= 0 && index+1 < args.Length) int.TryParse(args[index+1],out slot);
            if (slot==0 && !UltimaCinta.Ghost.GhostWorldController.AltarShowcase) return;
            var go = new GameObject("Compañero de demostración");
            DontDestroyOnLoad(go);
            go.AddComponent<DemoCompanion>().slot = slot;
        }

        private UltimaCinta.Interaction.ArchiveMechanism altar;
        private UltimaCinta.Ghost.GhostWorldController world;
        private bool placed, recorded, completed;
        private float activateAt;
        private void ShowAltars(NetworkPlayerAvatar actor)
        {
            if (!world) world=FindAnyObjectByType<UltimaCinta.Ghost.GhostWorldController>();
            if (!world || !world.PairsPending) return;
            if (!altar) altar=Array.Find(FindObjectsByType<UltimaCinta.Interaction.ArchiveMechanism>(), a=>a.Symbol==(slot==0?2:1));
            if (!altar) return;
            var input=actor.GetComponent<PlayerInputReader>();
            if(world.Mechanism!=1) {
                input.DemoHold=false;
                if(!completed){ completed=true; Debug.Log("[Altares] Ronda resuelta"); }
                return;
            }
            var pos=altar.transform.position;
            if(!placed){
                var offset=slot==2 ? new Vector3(1.6f,0,-1.6f) : Vector3.back*(slot==1?2.8f:1.15f);
                if(!NavMesh.SamplePosition(pos+offset,out var floor,3,NavMesh.AllAreas)) return;
                actor.PlaceForPossessionProbe(floor.position);
                actor.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(pos-floor.position,Vector3.up));
                placed=true; Debug.Log("[Altares] En puesto "+slot+" "+pos);
            }
            if(slot==0) return;
            var delta=Vector3.ProjectOnPlane(pos-actor.transform.position,Vector3.up);
            actor.transform.rotation=Quaternion.LookRotation(delta);
            input.ProbeMove=slot==1 && delta.magnitude>1.3f ? Vector2.up*.42f : Vector2.zero;
            var cam=actor.GetComponentInChildren<Camera>();
            if(cam && cam.enabled) actor.ViewPivot.rotation=Quaternion.LookRotation(pos+Vector3.up*.17f-cam.transform.position);
            if(slot!=1 || delta.magnitude>1.8f) return;
            if(!input.DemoHold) Debug.Log("[Altares] Compañero listo ante el Pozo a "+delta.magnitude+" m");
            input.DemoHold=true;
            if(world.Prepared(2) && !altar.Ready && Time.time>activateAt){
                activateAt=Time.time+.5f;
                altar.Interact(actor.gameObject);
            }
            if(!recorded && actor.HeldLetter==2){recorded=true; Debug.Log("[Altares] Pozo mantiene E");}
        }

        private int slot;
        private float nextPath, nextTrace;
        private Vector3 waypoint, last;
        private readonly NavMeshPath path = new NavMeshPath();

        private void Update()
        {
            var actor = NetworkPlayerAvatar.ActivePlayers.Find(p => p && p.IsLocalPlayer);
            if (!actor) return;
            if (UltimaCinta.Ghost.GhostWorldController.AltarShowcase) { ShowAltars(actor); return; }
            var leader = NetworkPlayerAvatar.ActivePlayers.Find(p => p && p.IsNetworkStarted &&
                !p.Object.NetworkTypeId.IsSceneObject && p.Object.StateAuthority.PlayerId == 1);
            var input = actor.GetComponent<PlayerInputReader>();
            input.ProbeMove = Vector2.zero;
            if (!leader || actor.IsDead || actor.Captive) return;
            var here = actor.transform.position;
            if (Time.time >= nextPath)
            {
                nextPath = Time.time + .5f;
                float angle = Time.time * .25f + slot * Mathf.PI;
                Vector3 goal = leader.transform.position + new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*3;
                waypoint = goal;
                if (NavMesh.SamplePosition(here,out var start,1.5f,NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(goal,out var end,1.5f,NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path) && path.corners.Length>1)
                    waypoint = path.corners[1];
            }
            var delta = Vector3.ProjectOnPlane(waypoint-here,Vector3.up);
            if (delta.magnitude>.45f)
            {
                actor.transform.rotation = Quaternion.RotateTowards(actor.transform.rotation,Quaternion.LookRotation(delta),90*Time.deltaTime);
                var local=actor.transform.InverseTransformDirection(delta.normalized);
                input.ProbeMove=new Vector2(local.x,local.z)*.48f;
            }
            if (Time.time>=nextTrace)
            {
                Debug.Log($"[Companero {slot}] posicion={here} recorrido={Vector3.Distance(here,last):F2} estado={actor.MovementState}");
                last=here;
                nextTrace=Time.time+5;
            }
        }
    }
}
#endif
