#if UNITY_EDITOR
using System;
using System.Linq;
using UltimaCinta.Interaction;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UltimaCinta.Editor
{
    internal static class Facade
    {
        internal static void CloseExposedEdges(Transform parent, Material masonry)
        {
            var rooms = Object.FindObjectsByType<BoxCollider>().Where(c=>c.name=="Floor" && c.transform.parent &&
                !c.transform.parent.name.StartsWith("Exterior")).GroupBy(c=>c.transform.parent)
                .Select(g=>g.Select(c=>c.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;})).ToArray();
            var doors=Object.FindObjectsByType<DoorInteractable>().Select(d=>d.transform.Find("Hinge/DoorLeaf"))
                .Where(t=>t).Select(t=>t.GetComponent<BoxCollider>().bounds).ToArray();
            int sections=0;
            Physics.SyncTransforms();
            foreach(var room in rooms)
            foreach(var normal in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right})
            {
                Vector3 axis=normal.x==0?Vector3.right:Vector3.forward;
                float half=Vector3.Dot(room.extents,axis);
                int tiles=Mathf.Max(1,Mathf.CeilToInt(half*2/.18f));
                float width=half*2/tiles;
                var origin=new Vector3(room.center.x,room.max.y,room.center.z)+
                    normal*Mathf.Abs(Vector3.Dot(room.extents,normal))-axis*half;
                int begin=-1;
                for(int i=0;i<=tiles;i++)
                {
                    var p=origin+axis*((i+.5f)*width);
                    bool missing=i<tiles && Exposed(p,normal);
                    if(missing && begin<0) begin=i;
                    if(missing || begin<0) continue;
                    var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name="Wall";go.transform.SetParent(parent,false);
                    go.transform.position=origin+axis*((begin+i)*width*.5f)+Vector3.up*1.35f;
                    float length=(i-begin)*width;
                    go.transform.localScale=normal.x==0?new Vector3(length,2.7f,.16f):new Vector3(.16f,2.7f,length);
                    go.GetComponent<Renderer>().sharedMaterial=masonry;
                    sections++;begin=-1;
                }
            }
            Debug.Log("[Expediente] Tramos de fachada recuperados: "+sections);
            bool Exposed(Vector3 p,Vector3 n)
            {
                var across=p+n*.42f;
                if(rooms.Any(r=>Mathf.Abs(r.max.y-p.y)<.65f && across.x>r.min.x && across.x<r.max.x &&
                    across.z>r.min.z && across.z<r.max.z)) return false;
                if(doors.Any(b=>Mathf.Abs(b.min.y-p.y)<.7f && b.SqrDistance(p+Vector3.up)<.12f)) return false;
                foreach(var hit in Physics.RaycastAll(p+Vector3.up*1.25f-n*.55f,n,1.1f,~0,QueryTriggerInteraction.Ignore))
                {
                    string name=hit.collider.name;
                    if(name.Contains("Wall",StringComparison.OrdinalIgnoreCase) || name.Contains("Muro",StringComparison.OrdinalIgnoreCase)
                        || name.Contains("Ventana",StringComparison.OrdinalIgnoreCase) || name.Contains("Window",StringComparison.OrdinalIgnoreCase)
                        || name=="Fachada recuperada") return false;
                }
                return true;
            }
        }
    }
}
#endif
