using Fusion;
using UltimaCinta.Player;
using UnityEngine;
using UnityEngine.AI;

namespace UltimaCinta.Ghost
{
    public sealed partial class GhostWorldController
    {
        private bool ChoosePrison(NetworkPlayerAvatar victim, out Vector3 result)
        {
            result = default;
            float best = -1f;
            var origin = victim.transform.position;
            var path = new NavMeshPath();
            foreach (var marker in favoriteRoomMarkers)
            {
                if (!marker || !IndoorMap.TrySampleNearRoomMarker(marker.transform.position, out var point) ||
                    IndoorMap.RoomAt(origin) == IndoorMap.RoomAt(point) ||
                    !NavMesh.CalculatePath(origin, point, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                float distance = (origin-point).sqrMagnitude;
                foreach (var p in NetworkPlayerAvatar.ActivePlayers)
                    if (Participant(p) && !p.IsGhostPlayer && !IsHunter(p.Object.StateAuthority) && !p.IsDead && p != victim)
                        distance = Mathf.Min(distance,(point-p.transform.position).sqrMagnitude);
                if (distance <= best) continue;
                best = distance;
                result = point;
            }
            return best >= 0f;
        }

        public bool PrisonPoint(PlayerRef player, out Vector3 point)
        {
            point = default;
            int slot = Possessed && !ReadyToLeave ? CaptureSlot(player) : -1;
            if (slot < 0 || !Captures[slot].InPrison) return false;
            point = Captures[slot].Anchor;
            return true;
        }

        private bool CanRescue(NetworkPlayerAvatar actor, SpectralCapture captive)
        {
            if (!Participant(actor) || actor.IsDead || IsHunter(actor.Object.StateAuthority) || ReadyToLeave) return false;
            if (actor.Object.StateAuthority != captive.Victim)
                return !IsCaged(actor.Object.StateAuthority);
            foreach (var p in NetworkPlayerAvatar.ActivePlayers)
                if (Participant(p) && p != actor && !p.IsDead && !IsHunter(p.Object.StateAuthority) && !IsCaged(p.Object.StateAuthority))
                    return false;
            return true;
        }

        private int NearestPrison(NetworkPlayerAvatar actor)
        {
            if (!Possessed || ReadyToLeave) return -1;
            int found = -1;
            float best = float.PositiveInfinity;
            for (int i=0;i<Captures.Length;i++)
            {
                var c=Captures[i];
                if (!c.InPrison) continue;
                float distance=(actor.transform.position-c.Anchor).sqrMagnitude;
                if (distance < best) { best=distance; found=i; }
            }
            return found;
        }

        private static int Rune(int code, int step) => (code / (step == 0 ? 1 : step == 1 ? 3 : 9)) % 3;
        private static readonly string[] RuneNames = { "←", "↑", "→" };
        public string PrisonHint(NetworkPlayerAvatar actor)
        {
            int slot = NearestPrison(actor);
            if (slot < 0) return null;
            var c=Captures[slot];
            var room=IndoorMap.RoomAt(c.Anchor);
            string where=room ? FieldRoomGuide.Name(room.name) : "la mansión";
            if (!CanRescue(actor,c)) return actor.Object.StateAuthority == c.Victim ? "Sigues vivo en "+where+" · Espera el rescate" : null;
            if (Vector3.Distance(actor.transform.position,c.Anchor)>gameConfig.rescueReach)
                return "Rescata al cautivo en "+where;
            return $"Cerrojo {c.RescueStep}/3 · Pulsa las flechas en orden: {RuneNames[Rune(c.RescueCode,0)]} {RuneNames[Rune(c.RescueCode,1)]} {RuneNames[Rune(c.RescueCode,2)]}";
        }

        public void TryRescue(NetworkPlayerAvatar actor, int rune)
        {
            int slot=NearestPrison(actor);
            if (slot >= 0 && CanRescue(actor,Captures[slot]))
                RPC_Rescue(Captures[slot].Victim,rune);
        }

        [Rpc(RpcSources.All,RpcTargets.StateAuthority)]
        private void RPC_Rescue(PlayerRef prisoner,int rune,RpcInfo info=default)
        {
            if (!Possessed || rune<0 || rune>2) return;
            int slot=CaptureSlot(prisoner);
            if (slot<0) return;
            var c=Captures[slot];
            var actor=Avatar(info.Source);
            if (!c.InPrison || !CanRescue(actor,c) || Vector3.Distance(actor.transform.position,c.Anchor)>gameConfig.rescueReach ||
                !IndoorMap.IsSameLevel(actor.transform.position,c.Anchor)) return;
            c.RescueStep = Rune(c.RescueCode,c.RescueStep)==rune ? c.RescueStep+1 : 0;
            if (c.RescueStep==3) { c.InPrison=false; c.ReleaseAt=TrapTime; }
            Captures.Set(slot,c);
        }
    }
}
