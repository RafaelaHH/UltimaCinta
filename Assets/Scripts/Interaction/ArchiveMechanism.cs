using UnityEngine;
using UltimaCinta.Ghost;

namespace UltimaCinta.Interaction
{
    public sealed class ArchiveMechanism : MonoBehaviour, IInteractable
    {
        private GhostWorldController world;
        private readonly GameObject[] bodies = new GameObject[3];
        private Transform lever;
        private GameObject flame;
        private TextMesh channel;
        private readonly System.Collections.Generic.List<Material> materials = new();
        private void OnDestroy()
        {
            foreach (var material in materials) if (material) Destroy(material);
        }
        public int Symbol { get; private set; }
        public bool Ready => world && world.PairsPending && world.Prepared(Symbol);
        public string Prompt => !world || !world.PairsPending ? "" : Ready ? "Mantén E · " + ArchiveInscription.Symbols[Symbol] :
            world.Mechanism switch {
                0 => world.FirstStation(Symbol) ? "E · Subir palanca" : "E · Rearmar fusible",
                1 => "E · Encender altar",
                _ => $"E · Cambiar canal {world.Channel(Symbol)} → objetivo {world.NeededChannel}"
            };

        public static void Create(GhostWorldController world, ArchiveInscription note, Bounds desk)
        {
            var root = new GameObject("Mecanismos · " + note.location);
            root.transform.position = new Vector3(desk.center.x,desk.max.y+.02f,desk.center.z);
            root.transform.SetParent(note.transform,true);
            var device=root.AddComponent<ArchiveMechanism>();
            device.world=world;
            device.Symbol=note.symbol;
            device.Build();
        }
        private void Build()
        {
            for (int i=0;i<bodies.Length;i++)
            {
                bodies[i]=new GameObject(new[]{"Cuadro eléctrico","Altar de cera","Radio de onda corta"}[i]);
                bodies[i].transform.SetParent(transform,false);
            }
            GameObject Part(int model,PrimitiveType shape,Vector3 offset,Vector3 size,Color tint)
            {
                var part=GameObject.CreatePrimitive(shape);
                part.transform.SetParent(bodies[model].transform,false);
                part.transform.localPosition=offset;
                part.transform.localScale=size;
                var material=VanCabinBuilder.CabinColor(tint.r,tint.g,tint.b);
                materials.Add(material);
                part.GetComponent<Renderer>().sharedMaterial=material;
                return part;
            }
            Part(0,PrimitiveType.Cube,new Vector3(0,.15f,0),new Vector3(.48f,.3f,.18f),Color.gray);
            lever=Part(0,PrimitiveType.Cube,new Vector3(0,.19f,-.12f),new Vector3(.12f,.2f,.08f),Color.red).transform;
            Part(1,PrimitiveType.Cylinder,new Vector3(0,.05f,0),new Vector3(.38f,.04f,.38f),new Color(.26f,.17f,.12f));
            Part(1,PrimitiveType.Cylinder,new Vector3(0,.17f,0),new Vector3(.09f,.1f,.09f),new Color(.92f,.83f,.58f));
            flame=Part(1,PrimitiveType.Sphere,new Vector3(0,.29f,0),new Vector3(.04f,.08f,.04f),new Color(1,.55f,.08f));
            Part(2,PrimitiveType.Cube,new Vector3(0,.13f,0),new Vector3(.44f,.26f,.19f),new Color(.18f,.27f,.23f));
            Part(2,PrimitiveType.Cylinder,new Vector3(.16f,.37f,0),new Vector3(.012f,.15f,.012f),Color.gray);
            var screen=new GameObject("Canal",typeof(TextMesh));
            screen.transform.SetParent(bodies[2].transform,false);
            screen.transform.localPosition=new Vector3(0,.14f,-.101f);
            channel=screen.GetComponent<TextMesh>();
            channel.anchor=TextAnchor.MiddleCenter;
            channel.characterSize=.035f;
            channel.fontSize=44;
            Update();
        }
        private void Update()
        {
            int visible=world && world.PairsPending && world.PairUses(Symbol) ? world.Mechanism : -1;
            for (int i=0;i<bodies.Length;i++)
                if (bodies[i].activeSelf!=(visible==i)) bodies[i].SetActive(visible==i);
            if (visible==0) lever.localRotation=Quaternion.Euler(Ready ? -40 : 40,0,0);
            if (visible==1 && flame.activeSelf!=Ready) flame.SetActive(Ready);
            if (visible==2) channel.text="CH "+world.Channel(Symbol);
        }
        public bool Interact(GameObject player)
        {
            if (!world || !world.PairsPending || !world.PairUses(Symbol)) return false;
            world.OperateStation(Symbol);
            return true;
        }
    }
}
