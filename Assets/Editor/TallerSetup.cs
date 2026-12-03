#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UltimaCinta.Data;
using UltimaCinta.Interaction;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UltimaCinta.Editor
{
    public static class TallerSetup
    {
        internal const string Models = "Assets/Resources/Taller/";
        private const string Config = "Assets/Scripts/Data/GameConfig.asset";
        private const string Generated = "Assets/Art/Taller";
        private static readonly string[] Ghosts = { "Espectro", "Ghoul", "Poltergeist", "Vampiro" };
        private static readonly string[] States = { "Idle","Walk","Run","Crawl","Stalk","Turn","Rise","Recover",
            "Search","Attack","Appear","Vigilar","Cubrir","Sobresalto" };
        private static readonly string[] Palette = {"Hueso","Luto","Lacre","Cardenillo","Oro","Nacar","Nogal","Pizarra","Ascua"};
        private static readonly string[] Swatches = {"D9C6A4","352E43","A73643","539996","D39E53","E0E8D8","78513B","58646E","FFA744"};
        private static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(Models+name+".fbx");

        private static void ImportModels()
        {
            if (!AssetDatabase.IsValidFolder(Generated)) AssetDatabase.CreateFolder("Assets/Art","Taller");
            var materials = new Material[Palette.Length];
            for (int i=0;i<Palette.Length;i++)
            {
                var path=Generated+"/"+Palette[i]+".mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat,path);}
                ColorUtility.TryParseHtmlString("#"+Swatches[i],out var color);
                mat.SetColor("_BaseColor",color);
                mat.SetFloat("_Metallic",Palette[i]=="Oro"?.58f:.03f);
                mat.SetFloat("_Smoothness",Palette[i]=="Oro"?.55f:.25f);
                materials[i]=mat;EditorUtility.SetDirty(mat);
            }
            foreach(var file in Directory.GetFiles(Models,"*.fbx"))
            {
                var path=file.Replace('\\','/');
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                bool animated=Ghosts.Contains(Path.GetFileNameWithoutExtension(path));
                importer.importCameras=false;importer.importLights=false;
                importer.importAnimation=animated;
                importer.animationType=animated?ModelImporterAnimationType.Generic:ModelImporterAnimationType.None;
                if (animated) importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
                for(int i=0;i<Palette.Length;i++)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),Palette[i]),materials[i]);
                if(animated)
                {
                    var clips=importer.defaultClipAnimations;
                    foreach(var clip in clips)
                    {
                        clip.name=clip.takeName.Split('|').Last();
                        clip.loopTime=clip.name is "Idle" or "Walk" or "Run" or "Crawl" or "Stalk" or "Vigilar" or "Search";
                    }
                    importer.clipAnimations=clips;
                }
                importer.SaveAndReimport();
            }
        }

        internal static void BindGhost(GameObject prefab,string name)
        {
            var model=Model(name);
            if(!model) throw new InvalidOperationException("Falta el modelo "+name);
            var clips=AssetDatabase.LoadAllAssetsAtPath(Models+name+".fbx").OfType<AnimationClip>().ToArray();
            var path=Generated+"/"+name+".controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path) ?? AnimatorController.CreateAnimatorControllerAtPath(path);
            if(controller.layers.Length==0) controller.AddLayer("Base Layer");
            var machine=controller.layers[0].stateMachine;
            foreach(var label in States)
            {
                var clip=clips.FirstOrDefault(c=>c.name==label);
                if(!clip || clip.empty || clip.length<=0f) throw new InvalidOperationException(name+" sin "+label+"; disponibles: "+string.Join(",",clips.Select(c=>c.name)));
                var state=machine.states.Select(c=>c.state).FirstOrDefault(s=>s.name==label) ?? machine.AddState(label);
                state.motion=clip;
                if(label=="Idle") machine.defaultState=state;
            }
            var old=prefab.transform.Find("GhostRig");
            if(old) Object.DestroyImmediate(old.gameObject);
            foreach(var source in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer=source.GetComponent<MeshRenderer>();
                if(renderer) Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(source);
            }
            var rig=(GameObject)PrefabUtility.InstantiatePrefab(model,prefab.transform);
            rig.name="GhostRig";
            var animator=rig.GetComponent<Animator>();
            if(!animator) animator=rig.AddComponent<Animator>();
            animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
            foreach(var t in rig.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=LayerMask.NameToLayer("Ghost");
            var skins = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var skin = skins.OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
            if (skins.Length == 3 && !rig.GetComponentInChildren<LODGroup>(true))
            {
                var sorted = skins.OrderBy(r => r.name, StringComparer.Ordinal).ToArray();
                var group = rig.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(.30f, new Renderer[]{sorted[0]}),
                    new LOD(.12f, new Renderer[]{sorted[1]}), new LOD(.006f, new Renderer[]{sorted[2]}) });
                group.RecalculateBounds();
            }
            if(!skin || skin.sharedMesh.GetIndexCount(0)/3>5500 || skin.sharedMaterials.Any(m=>!m || m.shader.name!="Universal Render Pipeline/Lit"))
                throw new InvalidOperationException("Piel o materiales incompatibles: "+name);
            var restHeight=skin.bounds.size.y;
            if(restHeight<1f || restHeight>3f) throw new InvalidOperationException($"{name} mide {restHeight:F2} m en reposo.");
            var preview=Object.Instantiate(rig);
            var sample=new Mesh();
            try
            {
                var previewSkin=preview.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name==skin.name);
                Vector3[] Pose(string label)
                {
                    var c=clips.Single(a=>a.name==label);
                    c.SampleAnimation(preview,c.length*.5f);
                    previewSkin.BakeMesh(sample);
                    return sample.vertices;
                }
                var idle=Pose("Idle");
                foreach(var label in new[]{"Vigilar","Cubrir","Sobresalto"})
                    if(!Pose(label).Where((v,i)=>(v-idle[i]).sqrMagnitude>.000001f).Any())
                        throw new InvalidOperationException(name+" no deforma la malla en "+label);
            }
            finally {Object.DestroyImmediate(sample);Object.DestroyImmediate(preview);}
            EditorUtility.SetDirty(controller);
        }

        internal static void PlaceSceneObjects()
        {
            var scene=EditorSceneManager.OpenScene(MansionGeneratorConstants.ScenePath);
            FitBasementExit();
            // El corredor B-COR tiene apenas 1,8 m: las cajas de su puerta van a la bodega.
            MoveBasementProp("B-GEN", "generador", "B-GEN", new Vector2(4.5f, 6.2f));
            MoveBasementProp("B-BOD", "cajasdealmacen", "B-BOD", new Vector2(10.8f, 6.3f));
            MoveBasementProp("B-COR", "cajasdealmacen", "B-BOD", new Vector2(7.2f, 6.3f));
            var bay = GameObject.Find("B-BOD").transform.Find("Decoracion");
            int crateIndex = 0;
            foreach (Transform crate in bay)
            {
                if (!crate.name.StartsWith("cajasdealmacen")) continue;
                var center = crate.GetComponentInChildren<Collider>().bounds.center;
                var point = new Vector2(7.1f + (crateIndex % 4) * 1.02f, 6.7f - crateIndex / 4 * 1.02f);
                crate.position += new Vector3(point.x - center.x, 0, point.y - center.z);
                crateIndex++;
            }
            var archive=GameObject.Find("Archivo de las voces").transform;
            foreach(var pickup in Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include))
            {
                var item=pickup.Item;
                if(!item || !AssetDatabase.GetAssetPath(item).StartsWith("Assets/Scripts/Data/RitualItems/")) continue;
                var previousModel=pickup.transform.Find("Modelo_"+item.DisplayName);
                if(previousModel) Object.DestroyImmediate(previousModel.gameObject);
                ItemVisualFactory.CreateVisual(item,pickup.transform,.4f);
            }
            var previous=archive.Find("Sintonizador del archivo");
            if(previous) Object.DestroyImmediate(previous.gameObject);
            var desk=new GameObject("Sintonizador del archivo").transform;desk.SetParent(archive,false);
            for(int i=0;i<3;i++)
            {
                var seal=Object.FindObjectsByType<ArchiveInscription>().Single(s=>s.seal && s.symbol==i);
                var dial=new GameObject("Canal "+(i+1)).AddComponent<ArchiveTuningDial>();
                dial.channel=i;dial.transform.SetParent(desk,false);
                var bounds=seal.GetComponent<Collider>().bounds;
                dial.transform.position=new Vector3(bounds.center.x,bounds.max.y+.01f,bounds.center.z);
                dial.wheel=new GameObject("Rueda").transform;
                dial.wheel.SetParent(dial.transform,false);
                PrefabUtility.InstantiatePrefab(Model("Dial"),dial.wheel);
                var box=dial.gameObject.AddComponent<BoxCollider>();
                box.center=Vector3.up*.05f;box.size=new Vector3(.39f,.10f,.39f);
            }
            foreach (var note in Object.FindObjectsByType<ArchiveInscription>().Where(n => !n.seal))
            {
                var name = "Transmisor " + note.symbol;
                var previousStation = desk.Find(name);
                if (previousStation) Object.DestroyImmediate(previousStation.gameObject);
                var station = (GameObject)PrefabUtility.InstantiatePrefab(Model("Telegrafo"), desk);
                station.name = name;
                var bounds = note.GetComponent<Collider>().bounds;
                station.transform.position = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                // El pedestal recibe el rayo de interacción también al apuntar a la tecla.
                var button = station.AddComponent<BoxCollider>();
                var key = station.AddComponent<TransmitterKey>();
                key.note = note;
                var visible = station.GetComponentInChildren<Renderer>().bounds;
                button.center = station.transform.InverseTransformPoint(visible.center);
                var dimensions = station.transform.InverseTransformVector(visible.size);
                button.size = new Vector3(Mathf.Abs(dimensions.x), Mathf.Abs(dimensions.y), Mathf.Abs(dimensions.z));
            }
            var music=GameObject.Find("G-Salón de música").transform;
            var organ=music.Find("Armonio de nogal");
            if(organ) Object.DestroyImmediate(organ.gameObject);
            organ=new GameObject("Armonio de nogal").transform;
            organ.SetParent(music,false);
            organ.SetPositionAndRotation(new Vector3(-41.7f,0,1.7f),Quaternion.Euler(0,90,0));
            PrefabUtility.InstantiatePrefab(Model("Armonio"),organ);
            var body=organ.gameObject.AddComponent<BoxCollider>();
            body.center=new Vector3(0,.75f,0);body.size=new Vector3(1.45f,1.5f,.85f);
            Physics.SyncTransforms();
            if(body.bounds.size.y>1.6f) throw new InvalidOperationException("Escala de la colisión del armonio.");
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException("No se guardó el taller.");
        }

        private static void FitBasementExit()
        {
            var stairs = GameObject.Find("Exterior_Escalera_Sotano").transform;
            var ramp = stairs.Find("RampaColisionable_P-B7");
            var hinge = Object.FindObjectsByType<DoorInteractable>().Single(d => d.name.StartsWith("P-B7 ")).transform.Find("Hinge");
            float lower = hinge.position.y, upper = MansionGeneratorConstants.ExteriorGroundY;
            float sill = hinge.position.z, landing = .75f;
            int count = MansionGeneratorConstants.BasementExitRiserCount;
            float run = count * MansionGeneratorConstants.StairTreadDepth - landing;
            float tread = run / count;
            var middle = new Vector3(ramp.position.x, (lower + upper) / 2, sill - landing - run / 2);
            ramp.rotation = Quaternion.Euler(Mathf.Atan2(upper - lower, run) * Mathf.Rad2Deg, 0, 0);
            ramp.localScale = new Vector3(MansionGeneratorConstants.StairWidth, .08f, Mathf.Sqrt(run*run + (upper-lower)*(upper-lower)) + .06f);
            ramp.position = middle - ramp.up * .04f;
            for (int i = 0; i < count; i++)
            {
                var step = stairs.Find("Escalon_P-B7_" + (i+1));
                step.position = new Vector3(middle.x, Mathf.Lerp(lower, upper, (i+1f)/count) - step.localScale.y/2, sill-landing-(i+.5f)*tread);
                step.localScale = new Vector3(step.localScale.x, step.localScale.y, tread);
                step.GetComponent<Collider>().enabled = false;
            }
            var slab = stairs.Find("Descanso inferior");
            if (!slab)
            {
                slab = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                slab.name = "Descanso inferior";
                slab.SetParent(stairs, false);
            }
            slab.GetComponent<Renderer>().sharedMaterial = ramp.GetComponent<Renderer>().sharedMaterial;
            slab.localScale = new Vector3(ramp.localScale.x, .10f, landing+.08f);
            slab.position = new Vector3(middle.x, lower-.05f, sill-landing/2);
        }

        private static void MoveBasementProp(string room, string name, string destination, Vector2 point)
        {
            var decor = GameObject.Find(room).transform.Find("Decoracion");
            var holder = decor.Find(name);
            if (!holder) return;
            var target = GameObject.Find(destination).transform.Find("Decoracion");
            if (decor != target)
            {
                holder.SetParent(target, true);
                holder.name = name + " de " + room;
            }
            var center = holder.GetComponentInChildren<Collider>().bounds.center;
            holder.position += new Vector3(point.x - center.x, 0, point.y - center.z);
        }

        public static void AuditPassages()
        {
            EditorSceneManager.OpenScene(MansionGeneratorConstants.ScenePath);
            var doors = Object.FindObjectsByType<DoorInteractable>();
            int tested = 0;
            foreach (var door in doors)
            {
                var leaf = door.transform.Find("Hinge/DoorLeaf");
                if (!leaf) continue;
                var hinge = leaf.parent;
                var rest = hinge.localRotation;
                var center = leaf.position;
                var tangent = Vector3.ProjectOnPlane(center - hinge.position, Vector3.up).normalized;
                var normal = Vector3.Cross(Vector3.up, tangent);
                foreach (int side in new[]{-1, 1})
                {
                    var opener = hinge.position + normal * side;
                    hinge.localRotation = rest;
                    Physics.SyncTransforms();
                    // Awake no se ejecuta en modo edición. Prueba la geometría con la inicialización de producción.
                    typeof(DoorInteractable).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Instance).Invoke(door, null);
                    var sign = (float)typeof(DoorInteractable).GetMethod("OpeningSign", System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Instance).Invoke(door, new object[]{opener});
                    if (sign * side >= 0) throw new InvalidOperationException("Giro invertido: " + door.name);
                    hinge.localRotation = rest * Quaternion.Euler(0, 90 * sign, 0);
                    Physics.SyncTransforms();
                    var start = new Vector3(center.x, hinge.position.y, center.z) + normal * (.58f * side);
                    var probe = new GameObject("Cápsula QA");
                    try
                    {
                        var foot = start + Vector3.up * .04f;
                        var footing = Physics.RaycastAll(start + Vector3.up, Vector3.down, 1.5f)
                            .Where(h => h.normal.y > .7f && !h.collider.isTrigger).OrderBy(h => h.distance).FirstOrDefault();
                        if (footing.collider) foot.y = footing.point.y + .04f;
                        probe.transform.position = foot;
                        var capsule = probe.AddComponent<CharacterController>();
                        capsule.radius = .30f; capsule.height = 1.8f; capsule.center = Vector3.up * .9f;
                        capsule.stepOffset = .30f;
                        for (int step = 0; step < 24; step++)
                            capsule.Move(-normal * side * (.049f) + Vector3.down * .018f);
                        var progress = Vector3.Dot(probe.transform.position - start, -normal * side);
                        if (progress < 1.03f)
                            throw new InvalidOperationException($"Paso bloqueado {door.name}, lado {side}, avance {progress:F2} m");
                    }
                    finally { Object.DestroyImmediate(probe); }
                    tested++;
                }
                hinge.localRotation = rest;
            }
            Physics.SyncTransforms();
            Debug.Log("[Paso] Sentidos examinados: " + tested);
        }

        internal static void PrepareActors()
        {
            ImportModels();
            foreach(var name in Ghosts)
            {
                string path="Assets/Prefabs/Generated/Fantasmas/"+name+".prefab";
                var prefab=PrefabUtility.LoadPrefabContents(path);
                try { BindGhost(prefab,name); if(!PrefabUtility.SaveAsPrefabAsset(prefab,path)) throw new IOException(path); }
                finally { PrefabUtility.UnloadPrefabContents(prefab); }
            }
        }

        public static void Prepare()
        {
            PrepareActors();
            var items=AssetDatabase.FindAssets("t:InventoryItem",new[]{"Assets/Scripts/Data/RitualItems"});
            foreach(var guid in items)
            {
                var item=AssetDatabase.LoadAssetAtPath<InventoryItem>(AssetDatabase.GUIDToAssetPath(guid));
                var model=Model(item.name);
                if(!model) throw new InvalidOperationException("Falta la ofrenda "+item.name);
                var data=new SerializedObject(item);data.FindProperty("visualPrefab").objectReferenceValue=model;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            var config=new SerializedObject(AssetDatabase.LoadAssetAtPath<GameConfig>(Config));
            config.FindProperty("realNightDurationMinutes").floatValue=480;
            config.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(MansionGeneratorConstants.ScenePath);
            if(!GameObject.Find("Alas de la familia")) MansionWings.Apply();
            PlaceSceneObjects(); MansionNavMeshBaker.BakeMansionNavMesh(); MansionWings.Verify(); AuditPassages();
            Debug.Log($"[Taller QA] Cuatro actores, {Ghosts.Length*States.Length} clips en controladores, {items.Length} ofrendas y tres diales.");
        }
    }
}
#endif
