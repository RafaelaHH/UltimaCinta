#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UltimaCinta.Ghost;
using UltimaCinta.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace UltimaCinta.Editor
{
    public static class MansionWings
    {
        private const string Root = "Alas de la familia";
        private const string Finish = "Assets/Generated/MansionMaterials/V203/";
        private static readonly float[] Rows = { -5, 5, 14, 25 };
        private static readonly string[] West = { "Salón de música", "Antesala de nogal", "Vestíbulo de poniente", "Sala de ensayo", "Salón de los retratos", "Sala de lectura", "Gabinete de radio", "Salón de invierno", "Anticámara norte" };
        private static readonly string[] East = { "Vestíbulo del Archivo", "Sala de embalaje", "Almacén de vajilla", "Taller de relojes", "Sala de patrones", "Taller de maniquíes", "Corredor de servicio", "Lavandería", "Cuarto de calderas" };
        // Pairs of neighbouring rooms. Missing pairs are solid partitions.
        private static readonly int[] WestDoors = { 1, 12, 3, 14, 34, 25, 36, 47, 58, 67, 78 };
        private static readonly int[] EastDoors = { 1, 12, 3, 25, 34, 45, 36, 58, 67, 78 };
        private static readonly string[] PropsWest = { "Mecedora", "Espejo de recibidor", "Sofá", "cajademusica", "fotografia", "Estantería con libros", "Radio", "maceta", "Reloj infantil" };
        private static readonly string[] PropsEast = { "Cajas de almacén", "Cajas de almacén", "Mesa de comedor con sillas", "Reloj infantil", "Máquina de escribir", "Maniquí", "mesaconlampara", "bañera", "caldera" };

        [MenuItem("Tools/UltimaCinta/Ampliar alas y verificar recorridos")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(MansionGeneratorConstants.ScenePath);
            var previous = GameObject.Find(Root);
            if (previous) Object.DestroyImmediate(previous);
            var root = new GameObject(Root).transform;
            BuildWing(root, true);
            BuildWing(root, false);
            var passage = Room(root, "G-Pasaje norte", -12.8f, 38f, 20, 25, "Cemento húmedo");
            Wall(passage, false, 25, -12.8f, 38, "Pintura azul gastada");
            Wall(passage, false, 20, -12.8f, -11, "Pintura azul gastada");
            Wall(passage, false, 20, -8.6f, -5, "Pintura azul gastada");
            Wall(passage, false, 20, -2.6f, 38, "Pintura azul gastada");
            foreach (float x in new[] { 1f, 13f, 25f })
            {
                Box(passage, "Pilar", new Vector3(x,1.6f,22.5f), new Vector3(.65f,3.2f,.65f), "Molduras de nogal", true);
                Lamp(passage, x, 24);
            }
            ExtendRoom(root, "G-EST", -12.8f, -6.8f);
            ExtendRoom(root, "G-BIB", -6.8f, -.8f);
            MoveTestimony(0, West[0], -37, -2);
            MoveTestimony(1, East[5], 62, 11);
            MoveTestimony(2, "biblioteca ampliada", -4, 17);
            var world = Object.FindAnyObjectByType<GhostWorldController>();
            var data = new SerializedObject(world);
            var rooms = data.FindProperty("favoriteRoomMarkers");
            var markers = Enumerable.Range(0, rooms.arraySize).Select(i => rooms.GetArrayElementAtIndex(i).objectReferenceValue as GhostRoomMarker)
                .Where(marker => marker).Concat(root.GetComponentsInChildren<GhostRoomMarker>()).Distinct().ToArray();
            rooms.arraySize = markers.Length;
            for (int i = 0; i < markers.Length; i++) rooms.GetArrayElementAtIndex(i).objectReferenceValue = markers[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se guardaron las alas.");
            MansionNavMeshBaker.BakeMansionNavMesh();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TallerSetup.Models+"Dial.fbx")) TallerSetup.PlaceSceneObjects();
            Verify();
        }

        private static void AddCloset(Transform room,float left,float right,float bottom,float top)
        {
            if (room.Find("Armario")) return;
            var closet = PlaceModel(room,"Assets/Generated/Herramientas/armario.fbx",right-1.5f,top-1.5f,2f,"Armario");
            var hide = closet.gameObject.AddComponent<HideoutInteractable>();
            hide.SetHideoutType("armario");
            hide.SetRoomBounds(new Vector2(left,bottom),new Vector2(right,top));
        }

        public static void BuildPossession()
        {
            var scene = EditorSceneManager.OpenScene(MansionGeneratorConstants.ScenePath);
            var root = GameObject.Find(Root).transform;
            foreach (bool west in new[]{true,false})
            {
                var names = west ? West : East;
                float left = west ? -42.8f : 38f;
                AddCloset(root.Find("G-"+names[3]),left,left+9,Rows[1],Rows[2]);
                AddCloset(root.Find("G-"+names[4]),left+9,left+21,Rows[1],Rows[2]);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se guardaron los armarios");
            MansionNavMeshBaker.BakeMansionNavMesh();
            Verify();
            UltimaCintaGeneratedMansionRestore.BuildMissionsQA();
        }

        private static void BuildWing(Transform root, bool west)
        {
            var names = west ? West : East;
            var edges = west ? WestDoors : EastDoors;
            float first = west ? -42.8f : 38f;
            float[] cols = { first, first + 9, first + 21, first + 30 };
            for (int id = 0; id < names.Length; id++)
            {
                int c = id % 3, r = id / 3;
                float left = cols[c], right = cols[c+1], bottom = Rows[r], top = Rows[r+1];
                var room = Room(root, "G-" + names[id], left, right, bottom, top, west ? "Roble desgastado" : "Baldosa agrietada");
                string paint = west ? "Pintura ocre desteñida" : "Pintura verdigrís";
                if (c == 0) SplitWall(room,true,left,bottom,top,!west && r == 0 ? 1f : !west && r == 2 ? 22.5f : float.NaN,paint);
                float eastGap = c < 2 && edges.Contains(id*10+id+1) ? Mathf.Lerp(bottom,top,(id%2==0 ? .38f : .63f)) : float.NaN;
                if (west && c == 2 && r != 1) eastGap = r == 0 ? .9f : 22.5f;
                SplitWall(room,true,right,bottom,top,eastGap,paint,west && id==2 ? 3.9f : 2.4f);
                if (r == 0) Wall(room,false,bottom,left,right,paint);
                float northGap = r < 2 && edges.Contains(id*10+id+3) ? Mathf.Lerp(left,right,id%2==0 ? .60f : .39f) : float.NaN;
                SplitWall(room,false,top,left,right,northGap,paint);
                float x = (left + right)/2, z = (bottom + top)/2;
                AddMarker(room,x,z);
                if (id%2==0) Lamp(room,x,z);
                var propName = (west ? PropsWest : PropsEast)[id];
                PlaceModel(room, "Assets/Generated/Ambientacion/" + propName + ".fbx", left+2.1f,bottom+2.1f,2.1f,propName);
                if (id is 1 or 3 or 4 or 5 or 7) AddCloset(room,left,right,bottom,top);
            }
            if (!west)
            {
                // The existing archive floor is 45 cm lower. Rise into the east vestibule.
                var room = root.Find("G-" + East[0]);
                var floor = room.Find("Floor");
                Object.DestroyImmediate(floor.gameObject);
                Slab(room,40,47,-5,5);
                Slab(room,38,40,-5,-.25f);
                Slab(room,38,40,2.25f,5);
                var ramp = Box(room,"Rampa_Colisionable",new Vector3(39,-.285f,1),new Vector3(Mathf.Sqrt(4+.45f*.45f),.12f,2.5f),"Baldosa agrietada",true);
                ramp.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(.45f,2)*Mathf.Rad2Deg);
            }
        }

        private static void ExtendRoom(Transform root,string original,float left,float right)
        {
            var old = GameObject.Find(original).transform;
            // The old north wall and its finish are now inside the enlarged room.
            foreach (var renderer in old.GetComponentsInChildren<MeshRenderer>(true))
            {
                var b=renderer.bounds;
                if (b.size.x>2 && b.size.z<.4f && Mathf.Abs(b.center.z-11)<.2f && b.center.y<2.8f)
                    renderer.gameObject.SetActive(false);
            }
            var room=Room(root,original+" norte",left,right,11,20,"Roble desgastado");
            Wall(room,true,left,11,20,"Pintura ocre desteñida");
            if(original=="G-BIB") Wall(room,true,right,11,20,"Pintura ocre desteñida");
            PlaceModel(room,"Assets/Generated/Ambientacion/Estantería con libros.fbx",left+1.4f,15,2f,"Anaquel");
        }

        private static Transform Room(Transform root,string name,float left,float right,float bottom,float top,string finish)
        {
            var room=new GameObject(name).transform;
            room.SetParent(root,false);
            var center=new Vector3((left+right)/2,-.1f,(bottom+top)/2);
            var size=new Vector3(right-left,.2f,top-bottom);
            Box(room,"Floor",center,size,finish);
            Box(room,"Ceiling",new Vector3(center.x,3.3f,center.z),size,"Cemento húmedo");
            return room;
        }

        private static void Slab(Transform room,float left,float right,float bottom,float top) =>
            Box(room,"Floor",new Vector3((left+right)/2,-.1f,(bottom+top)/2),new Vector3(right-left,.2f,top-bottom),"Baldosa agrietada");

        private static void SplitWall(Transform room,bool vertical,float side,float a,float b,float gap,string finish,float width=2.4f)
        {
            if (float.IsNaN(gap)) { Wall(room,vertical,side,a,b,finish); return; }
            Wall(room,vertical,side,a,gap-width/2,finish);
            Wall(room,vertical,side,gap+width/2,b,finish);
        }

        private static void Wall(Transform room,bool vertical,float side,float a,float b,string finish)
        {
            float mid=(a+b)/2;
            Box(room,"Wall",new Vector3(vertical?side:mid,1.6f,vertical?mid:side),
                new Vector3(vertical?.18f:b-a,3.2f,vertical?b-a:.18f),finish);
        }

        private static Transform Box(Transform parent,string name,Vector3 position,Vector3 size,string finish,bool navigation=false)
        {
            var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name=name; box.transform.SetParent(parent,false); box.transform.position=position; box.transform.localScale=size;
            var material=AssetDatabase.LoadAssetAtPath<Material>(Finish+finish+".mat");
            if (!material) throw new InvalidOperationException("Falta el material "+finish);
            box.GetComponent<Renderer>().sharedMaterial=material;
            if(navigation) box.layer=LayerMask.NameToLayer("MansionNavigation");
            return box.transform;
        }

        private static Transform PlaceModel(Transform room,string path,float x,float z,float extent,string name)
        {
            var holder=new GameObject(name).transform;
            holder.SetParent(room,false);
            holder.position=new Vector3(x,0,z);
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!asset) throw new InvalidOperationException(path);
            var model=((GameObject)PrefabUtility.InstantiatePrefab(asset,holder)).transform;
            Bounds BoundsOfModel() => model.GetComponentsInChildren<Renderer>().Select(r=>r.bounds)
                .Aggregate((a,b)=>{a.Encapsulate(b);return a;});
            var bounds=BoundsOfModel();
            model.localScale*=extent/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
            bounds=BoundsOfModel();
            model.position+=new Vector3(x-bounds.center.x,-bounds.min.y,z-bounds.center.z);
            bounds=BoundsOfModel();
            var collider=holder.gameObject.AddComponent<BoxCollider>();
            collider.center=holder.InverseTransformPoint(bounds.center);
            collider.size=bounds.size;
            // A box supplies a cheap obstacle to the bake without collecting the detailed render mesh.
            var obstacle=Box(holder,"Wall",bounds.center,bounds.size,"Madera ahumada",true);
            Object.DestroyImmediate(obstacle.GetComponent<BoxCollider>());
            obstacle.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            return holder;
        }

        private static void AddMarker(Transform room,float x,float z)
        {
            var marker=new GameObject("Habitación de la entidad").AddComponent<GhostRoomMarker>();
            marker.transform.SetParent(room,false);
            marker.transform.position=new Vector3(x,.05f,z);
        }

        private static void Lamp(Transform room,float x,float z)
        {
            var fixture=Box(room,"Aplique",new Vector3(x,3.09f,z),new Vector3(.5f,.16f,.5f),"Hierro oxidado");
            var light=fixture.gameObject.AddComponent<Light>();
            light.color=room.name.Contains("Pasaje") ? new Color(.55f,.72f,.78f) : new Color(.96f,.69f,.44f);
            light.intensity=.8f; light.range=8; light.shadows=LightShadows.None;
        }

        private static void MoveTestimony(int symbol,string room,float x,float z)
        {
            var clue=Object.FindObjectsByType<ArchiveInscription>().Single(i=>!i.seal && i.symbol==symbol);
            clue.transform.position=new Vector3(x,.55f,z);
            clue.location=room;
            EditorUtility.SetDirty(clue);
        }

        public static void Verify()
        {
            Physics.SyncTransforms();
            var root=GameObject.Find(Root).transform;
            Vector3 Sample(Vector3 p)
            {
                if(!NavMesh.SamplePosition(p,out var hit,.85f,NavMesh.AllAreas)) throw new InvalidOperationException("Sin ruta en "+p);
                return hit.position;
            }
            var path=new NavMeshPath();
            var start=Sample(new Vector3(-9.8f,0,18));
            foreach(var marker in root.GetComponentsInChildren<GhostRoomMarker>())
                if(!NavMesh.CalculatePath(start,Sample(marker.transform.position),NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)
                    throw new InvalidOperationException("Inaccesible: "+marker.transform.parent.name);
            foreach(float x in new[]{-9.8f,-3.8f})
                foreach(float z in new[]{11f,20f})
                {
                    var blockers=Physics.OverlapCapsule(new Vector3(x,.35f,z),new Vector3(x,1.65f,z),.26f,~0,QueryTriggerInteraction.Ignore);
                    if(blockers.Length>0)
                        throw new InvalidOperationException($"Umbral bloqueado en {x}, {z}: "+string.Join(", ",blockers.Select(c=>
                            $"{AnimationUtility.CalculateTransformPath(c.transform,null)} ({c.bounds})")));
                }
            if(root.GetComponentsInChildren<GhostRoomMarker>().Length!=18 || root.GetComponentsInChildren<HideoutInteractable>().Length!=10)
                throw new InvalidOperationException("Faltan salas o escondites de las alas.");
            Debug.Log("[Alas QA] 18 salas accesibles desde el estudio, 4 umbrales despejados y 10 armarios.");
        }
    }
}
#endif
