using UnityEngine;

namespace UltimaCinta.Player
{
    public sealed class DeathOutline : MonoBehaviour
    {
        private float showAt;
        private GameObject body;
        private Material chalk;
        public bool Visible { get; private set; }

        public static DeathOutline Schedule(Vector3 feet, float yaw, float delay, GameObject corpse)
        {
            var trace = new GameObject("Contorno de tiza").AddComponent<DeathOutline>();
            trace.transform.SetPositionAndRotation(feet, Quaternion.Euler(0,yaw,0));
            trace.showAt=Time.unscaledTime+delay;
            trace.body=corpse;
            return trace;
        }

        private void Update()
        {
            if(Time.unscaledTime<showAt) return;
            if(body) body.SetActive(false);
            var path = new Vector2[] {
                new(-.105f,1.62f),new(-.12f,1.76f),new(-.07f,1.85f),new(.045f,1.86f),new(.12f,1.77f),new(.11f,1.66f),
                new(.075f,1.58f),new(.22f,1.53f),new(.29f,1.29f),new(.42f,1.16f),new(.46f,1.08f),new(.40f,1.04f),
                new(.22f,1.20f),new(.15f,1.31f),new(.14f,1.01f),new(.20f,.87f),new(.19f,.50f),new(.25f,.12f),
                new(.31f,.06f),new(.29f,-.015f),new(.16f,0),new(.08f,.44f),new(.015f,.75f),new(-.07f,.49f),
                new(-.15f,.12f),new(-.15f,.015f),new(-.27f,-.005f),new(-.28f,.065f),new(-.22f,.15f),new(-.18f,.55f),
                new(-.17f,.90f),new(-.13f,1.05f),new(-.17f,1.31f),new(-.32f,1.19f),new(-.46f,1.21f),new(-.51f,1.26f),
                new(-.46f,1.30f),new(-.34f,1.28f),new(-.21f,1.51f),new(-.08f,1.57f)
            };
            var line=gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace=false;line.loop=true;line.widthMultiplier=.023f;line.numCornerVertices=2;
            line.alignment=LineAlignment.TransformZ;
            // The line faces the floor normal; local Y follows the fallen body's forward axis.
            transform.rotation*=Quaternion.Euler(90,0,0);
            chalk=new Material(Shader.Find("Sprites/Default"));line.sharedMaterial=chalk;
            line.positionCount=path.Length;
            for(int i=0;i<path.Length;i++) {
                var point=transform.TransformPoint(new Vector3(path[i].x,path[i].y,0));
                if(Physics.Raycast(point+Vector3.up*.38f,Vector3.down,out var floor,.85f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    point.y=floor.point.y;
                line.SetPosition(i,transform.InverseTransformPoint(point+Vector3.up*.015f));
            }
            Visible=true;enabled=false;
        }
        private void OnDestroy(){if(chalk) Destroy(chalk);}
    }
}
