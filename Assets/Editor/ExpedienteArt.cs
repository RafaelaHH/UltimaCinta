#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UltimaCinta.Editor
{
    // Los FBX del taller no traían coordenadas de textura. Proyección por eje dominante
    // en espacio del modelo, antes del rig, para que la superficie acompañe a la animación.
    internal sealed class TallerSurfaceImport : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(TallerSetup.Models)) return;
            var importer = (ModelImporter)assetImporter;
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.normalSmoothingAngle = 53f;
        }
        private void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.StartsWith(TallerSetup.Models)) return;
            foreach (var mesh in model.GetComponentsInChildren<MeshFilter>().Select(x => x.sharedMesh)
                .Concat(model.GetComponentsInChildren<SkinnedMeshRenderer>().Select(x => x.sharedMesh)).Distinct())
                ProjectUV(mesh);
        }
        internal static void ProjectUV(Mesh mesh)
        {
            var points = mesh.vertices;
            var normals = mesh.normals;
            var uv = new Vector2[points.Length];
            float scale = 3f / Mathf.Max(.001f, mesh.bounds.size.magnitude);
            for (int i = 0; i < uv.Length; i++)
            {
                Vector3 p = points[i] * scale, n = normals[i];
                uv[i] = Mathf.Abs(n.y) > Mathf.Max(Mathf.Abs(n.x), Mathf.Abs(n.z)) ? new Vector2(p.x,p.z) :
                    Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(p.z,p.y) : new Vector2(p.x,p.y);
            }
            mesh.uv = uv;
            mesh.RecalculateTangents();
        }
    }

    internal static class ExpedienteArt
    {
        private const string Base = "Assets/Art/Taller/";
        private const string Finishes = "Assets/Generated/MansionMaterials/V203/";
        private static Material Finish(string name) => AssetDatabase.LoadAssetAtPath<Material>(Finishes + name + ".mat");
        internal static void Prepare()
        {
            foreach (string path in Directory.GetFiles(TallerSetup.Models,"*.fbx"))
                AssetDatabase.ImportAsset(path.Replace('\\','/'), ImportAssetOptions.ForceUpdate);
            foreach (var entry in new[] { ("Nogal","Roble desgastado"), ("Luto","Cemento húmedo"), ("Oro","Hierro oxidado"),
                ("Cardenillo","Hierro oxidado"), ("Pizarra","Cemento húmedo"), ("Lacre","Madera ahumada"),
                ("Hueso","Baldosa agrietada"), ("Nacar","Vidrio opaco"), ("Ascua","Hierro oxidado") })
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(Base + entry.Item1 + ".mat");
                var src = Finish(entry.Item2);
                mat.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
                mat.SetTexture("_BumpMap", src.GetTexture("_BumpMap"));
                if (mat.GetTexture("_BumpMap")) mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_Metallic", entry.Item1 is "Oro" or "Cardenillo" ? .67f : .02f);
                mat.SetFloat("_Smoothness", entry.Item1 is "Nacar" or "Oro" ? .57f : .24f);
                EditorUtility.SetDirty(mat);
            }
            const string pathPlayer = "Assets/Prefabs/Player/Player.prefab";
            var player = PrefabUtility.LoadPrefabContents(pathPlayer);
            try
            {
                foreach (Transform variant in player.transform.Find("RemotePlayerBody"))
                    Dress(variant);
                if (!PrefabUtility.SaveAsPrefabAsset(player,pathPlayer)) throw new IOException(pathPlayer);
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
            AssetDatabase.SaveAssets();
            RestoreOfferings();
            var scene = EditorSceneManager.OpenScene(MansionGeneratorConstants.ScenePath);
            var old = GameObject.Find("Perímetro de la finca");
            if (old) Object.DestroyImmediate(old);
            var root = new GameObject("Perímetro de la finca").transform;
            var boxes = Object.FindObjectsByType<BoxCollider>();
            var ground = boxes.Where(b => b.name == "ExteriorGround").Select(b => b.bounds).Aggregate(Union);
            var hull = boxes.Where(b => b.name == "Floor").Select(b => b.bounds).Aggregate(ground,Union);
            float x0=hull.min.x-2, x1=hull.max.x+2, z0=hull.min.z-2, z1=hull.max.z+2, y=ground.max.y;
            var stone=Finish("Cemento húmedo");
            var soil=boxes.First(b=>b.name=="ExteriorGround").GetComponent<Renderer>().sharedMaterial;
            void Slab(string name,float left,float right,float bottom,float top,float height,float baseY,Material mat)
            {
                if(right<=left || top<=bottom) return;
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name=name;go.transform.SetParent(root,false);
                go.transform.position=new Vector3((left+right)/2,baseY+height/2,(bottom+top)/2);
                go.transform.localScale=new Vector3(right-left,height,top-bottom);
                go.GetComponent<Renderer>().sharedMaterial=mat;
            }
            Slab("Tierra oeste",x0,ground.min.x,z0,z1,.15f,y-.15f,soil);
            Slab("Tierra este",ground.max.x,x1,z0,z1,.15f,y-.15f,soil);
            Slab("Tierra norte",ground.min.x,ground.max.x,ground.max.z,z1,.15f,y-.15f,soil);
            Slab("Tierra sur",ground.min.x,ground.max.x,z0,ground.min.z,.15f,y-.15f,soil);
            Slab("Muro oeste",x0-.32f,x0,z0-.32f,z1+.32f,3.4f,y,stone);
            Slab("Muro este",x1,x1+.32f,z0-.32f,z1+.32f,3.4f,y,stone);
            Slab("Muro sur",x0,x1,z0-.32f,z0,3.4f,y,stone);
            Slab("Muro norte",x0,x1,z1,z1+.32f,3.4f,y,stone);
            Physics.SyncTransforms();
            foreach (Transform wall in root)
            {
                if (!wall.name.StartsWith("Muro")) continue;
                var bounds=wall.GetComponent<BoxCollider>().bounds;
                var normal=bounds.size.x>bounds.size.z ? Vector3.forward : Vector3.right;
                var axis=normal==Vector3.forward ? Vector3.right : Vector3.forward;
                float half=Vector3.Dot(bounds.extents,axis);
                for(float d=-half+.1f; d<half; d+=.45f)
                {
                    var start=bounds.center+axis*d-normal;
                    if(!wall.GetComponent<BoxCollider>().Raycast(new Ray(start,normal),out _,2))
                        throw new InvalidOperationException("Hueco en "+wall.name);
                }
            }
            Facade.CloseExposedEdges(root,stone);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            Debug.Log($"[Expediente] Perímetro continuo {x1-x0:F1} × {z1-z0:F1} m.");
        }
        private static void RestoreOfferings()
        {
            foreach (var entry in new[] { ("Campana","campana"), ("Crucifijo","crusifijo"),
                ("Espejo","espejo roto"), ("Sal","sal"), ("Vela negra","vela negra") })
            {
                string folder = "Assets/Generated/Ritual/";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "Restaurados/" + entry.Item2 + ".fbx");
                var maps = Directory.GetFiles(folder + "Texturas/" + entry.Item2, "*.png")
                    .Select(p=>p.Replace('\\','/')).ToArray();
                var color = maps.Single(p=>!p.EndsWith("_normal.png") && !p.EndsWith("_roughness.png") && !p.EndsWith("_metallic.png"));
                var matPath = Base + entry.Item1 + " restaurado.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!mat) { mat=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat,matPath); }
                mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(color));
                var normalPath=maps.Single(p=>p.EndsWith("_normal.png"));
                var imp=(TextureImporter)AssetImporter.GetAtPath(normalPath);
                if(imp.textureType!=TextureImporterType.NormalMap){imp.textureType=TextureImporterType.NormalMap;imp.SaveAndReimport();}
                mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_Smoothness",entry.Item1=="Espejo"?.8f:.36f);
                mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(maps.Single(p=>p.EndsWith("_metallic.png"))));
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");EditorUtility.SetDirty(mat);
                var root=new GameObject(entry.Item1);
                try
                {
                    var child=(GameObject)PrefabUtility.InstantiatePrefab(model,root.transform);
                    foreach(var renderer in child.GetComponentsInChildren<Renderer>())
                        renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>mat).ToArray();
                    var prefab=PrefabUtility.SaveAsPrefabAsset(root,Base+entry.Item1+" restaurado.prefab");
                    var item=AssetDatabase.LoadAssetAtPath<UltimaCinta.Data.InventoryItem>("Assets/Scripts/Data/RitualItems/"+entry.Item1+".asset");
                    var data=new SerializedObject(item);
                    data.FindProperty("visualPrefab").objectReferenceValue=prefab;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                finally {Object.DestroyImmediate(root);}
            }
            AssetDatabase.SaveAssets();
            TallerSetup.PlaceSceneObjects();
        }

        private static Bounds Union(Bounds a,Bounds b){a.Encapsulate(b);return a;}
        private static void Dress(Transform variant)
        {
            var skin=variant.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var animator=variant.GetComponentInChildren<Animator>(true);
            if(!skin || !animator || animator.runtimeAnimatorController.animationClips.Length<4)
                throw new InvalidOperationException("Falta rig de investigador: "+variant.name);
            string id=variant.name;
            var source=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Generated/Jugadores/Animacion/"+id+"/Malla.asset");
            if(!source) throw new IOException(id);
            skin.sharedMesh=source;
            var v=source.vertices;
            animator.runtimeAnimatorController = GhostRigClips.Build("Assets/Generated/Jugadores/Animacion/"+id,
                animator.transform, skin.bones, skin, id, true);
            var elbow = skin.bones[8];
            var previous = elbow.Find("Modelo_camcorder");
            if (previous) Object.DestroyImmediate(previous.gameObject);
            var itemCamera = AssetDatabase.LoadAssetAtPath<UltimaCinta.Data.InventoryItem>("Assets/Generated/KeyItems/camcorder.asset");
            var prop=UltimaCinta.Interaction.ItemVisualFactory.CreateVisual(itemCamera,elbow,.19f);
            var handTarget = new Vector3(source.bounds.extents.x*.74f,source.bounds.min.y+source.bounds.size.y*.51f,0);
            var hand = v.OrderBy(point => (point-handTarget).sqrMagnitude).First();
            prop.transform.position += animator.transform.TransformPoint(hand) - elbow.position;
            prop.transform.localRotation=Quaternion.Euler(0,90,0);
            string textures = Base+"Vestuario/"+id+"-";
            string path = Base+id+" indumentaria.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat) { mat=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat,path); }
            var normalPath=textures+"Normal.png";
            var normalImport=(TextureImporter)AssetImporter.GetAtPath(normalPath);
            if(normalImport.textureType!=TextureImporterType.NormalMap){normalImport.textureType=TextureImporterType.NormalMap;normalImport.SaveAndReimport();}
            var metalPath=textures+"PBR.png";
            var maskImport=(TextureImporter)AssetImporter.GetAtPath(metalPath);
            if(maskImport.sRGBTexture){maskImport.sRGBTexture=false;maskImport.SaveAndReimport();}
            mat.SetColor("_BaseColor",Color.white);
            mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(textures+"Color.png"));
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(metalPath));
            mat.SetFloat("_Smoothness",1);mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.EnableKeyword("_NORMALMAP");
            skin.sharedMaterials=new[]{mat};EditorUtility.SetDirty(mat);
            Debug.Log("[Expediente] Vestuario y seis clips: "+id);
        }
    }
}
#endif
