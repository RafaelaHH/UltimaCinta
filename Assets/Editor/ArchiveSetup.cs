#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UltimaCinta.Interaction;
using Object = UnityEngine.Object;

namespace UltimaCinta.Editor
{
    internal sealed class ArchiveModelImport : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Art/KayKit/")) return;
            var model = (ModelImporter)assetImporter;
            model.importAnimation = false;
            model.importCameras = false;
            model.importLights = false;
            model.isReadable = true;
            model.materialImportMode = ModelImporterMaterialImportMode.None;
        }
    }

    public static class ArchiveSetup
    {
        private const string Dir = "Assets/Art/KayKit/";
        public static void DetachLegacyMeshes()
        {
            foreach (string type in new[] { "Ghoul", "Vampiro", "Poltergeist", "Espectro" })
            {
                var path = $"Assets/Prefabs/Generated/Fantasmas/{type}.prefab";
                if (AssetDatabase.GetDependencies(path).Contains(TallerSetup.Models+type+".fbx")) continue;
                var preview = EditorSceneManager.NewPreviewScene();
                try
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var prefab = (GameObject)PrefabUtility.InstantiatePrefab(asset, preview);
                    var mesh = prefab.GetComponentInChildren<MeshFilter>(true);
                    if (!mesh || !AssetDatabase.GetAssetPath(mesh.sharedMesh).StartsWith(Dir))
                        throw new InvalidOperationException("El reemplazo no está aplicado: " + type);
                    PrefabUtility.UnpackPrefabInstance(prefab, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    if (!PrefabUtility.SaveAsPrefabAsset(prefab,path))
                        throw new InvalidOperationException("No se pudo independizar " + type);
                }
                finally { EditorSceneManager.ClosePreviewScene(preview); }
                if (AssetDatabase.GetDependencies(path).Any(d => d.StartsWith("Assets/Generated/Fantasmas/") && d.EndsWith(".fbx")))
                    throw new InvalidOperationException("El prefab aún depende de un modelo antiguo: " + type);
            }
            var roots = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Concat(AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
                .Select(AssetDatabase.GUIDToAssetPath).Where(path => path.EndsWith(".prefab") || path.EndsWith(".unity")).ToArray();
            var dependencies = new HashSet<string>(AssetDatabase.GetDependencies(roots,true));
            foreach (var name in new[] { "Ghoul", "Vampiro", "Poltergeist", "Espectro", "Fantasma", "Nuevos/Ghoul", "Nuevos/Vampiro" })
            {
                var file = "Assets/Generated/Fantasmas/" + name + ".fbx";
                if (!AssetDatabase.LoadMainAssetAtPath(file)) continue;
                if (dependencies.Contains(file)) throw new InvalidOperationException("Modelo antiguo aún utilizado: " + file);
                if (!AssetDatabase.DeleteAsset(file)) throw new InvalidOperationException("No se pudo retirar " + file);
            }
        }

        public static void Prepare()
        {
            string[] types = { "Ghoul", "Vampiro", "Poltergeist", "Espectro" };
            string[] sources = { "Minion", "Rogue", "Warrior", "Mage" };
            var bone = Material("Marfil", new Color(.62f,.58f,.53f));
            bone.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Skeletons/skeleton_texture.png");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TallerSetup.Models+"Ghoul.fbx")) TallerSetup.PrepareActors();
            else for (int i = 0; i < types.Length; i++) Replace(types[i], sources[i], bone);
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Mansion_Generated.unity");
            var previous = GameObject.Find("Archivo de las voces");
            if (previous) Object.DestroyImmediate(previous);
            var gallery = new GameObject("Archivo de las voces").transform;
            var stone = Material("Pizarra", new Color(.20f,.22f,.25f));
            var brass = Material("Bronce", new Color(.55f,.36f,.17f));
            Box(gallery,"Floor",new Vector3(31,-.54f,1),new Vector3(14,.18f,13),stone);
            Box(gallery,"Ceiling",new Vector3(31,3.45f,1),new Vector3(14,.2f,13),stone);
            foreach(float z in new[]{-5.5f,7.5f}) Box(gallery,"Wall",new Vector3(31,1.5f,z),new Vector3(14,3.9f,.2f),stone);
            foreach(float z in new[]{-2.7f,4.7f}) Box(gallery,"Wall",new Vector3(38,1.5f,z),new Vector3(.18f,3.9f,5.6f),stone);
            for (int i=0;i<3;i++)
            {
                float x=27+i*4;
                foreach(float z in new[]{-4.8f,6.8f}) Prop(gallery,"pillar_decorated",new Vector3(x,-.45f,z),2.8f,stone);
                Prop(gallery,"torch_mounted",new Vector3(x,1,7.25f),.65f,brass);
                var lamp=new GameObject("Lámpara de archivo").AddComponent<Light>();
                lamp.transform.SetParent(gallery); lamp.transform.position=new Vector3(x,2,4);
                lamp.color=new Color(.94f,.66f,.39f); lamp.intensity=2; lamp.range=5; lamp.shadows=LightShadows.None;
                Station(gallery,i,true,new Vector3(x,-.45f,5.5f),brass);
            }
            Station(gallery,0,false,new Vector3(6.7f,0,-1.4f),brass);
            Station(gallery,1,false,new Vector3(-10.5f,0,6.2f),brass);
            Station(gallery,2,false,new Vector3(-3.6f,0,6.2f),brass);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            MansionWings.Apply();
            Debug.Log("[Archivo] Cuatro adversarios reemplazados, seis inscripciones y 182 m² de galería.");
        }

        private static void Replace(string type,string source,Material material)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Skeletons/Skeleton_"+source+".fbx");
            if (!asset) throw new InvalidOperationException(source);
            var instance = Object.Instantiate(asset);
            var path = "Assets/Prefabs/Generated/Fantasmas/"+type+".prefab";
            var prefab = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var parts=new List<CombineInstance>();
                foreach(var r in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var mesh=new Mesh(); r.BakeMesh(mesh);
                    for(int k=0;k<mesh.subMeshCount;k++) parts.Add(new CombineInstance{mesh=mesh,subMeshIndex=k,transform=r.localToWorldMatrix});
                }
                foreach(var f in instance.GetComponentsInChildren<MeshFilter>(true))
                    for(int k=0;k<f.sharedMesh.subMeshCount;k++) parts.Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=k,transform=f.transform.localToWorldMatrix});
                if(parts.Count==0) throw new InvalidOperationException("Sin mallas: "+source);
                var combined=new Mesh{name=source}; combined.CombineMeshes(parts.ToArray());
                var meshPath=Dir+"Skeletons/"+source+".asset";
                var baked=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if(baked) EditorUtility.CopySerialized(combined,baked);
                else { AssetDatabase.CreateAsset(combined,meshPath); baked=combined; }
                var filter=prefab.GetComponentsInChildren<MeshFilter>(true).Single();
                var nested = PrefabUtility.GetOutermostPrefabInstanceRoot(filter.gameObject);
                if (nested && nested != prefab)
                    PrefabUtility.UnpackPrefabInstance(nested, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                filter.sharedMesh=baked;
                filter.GetComponent<MeshRenderer>().sharedMaterial=material;
                GhostRigBuilder.Build(prefab,type);
                foreach(var t in prefab.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=LayerMask.NameToLayer("Ghost");
                PrefabUtility.SaveAsPrefabAsset(prefab,path);
            }
            finally {Object.DestroyImmediate(instance); PrefabUtility.UnloadPrefabContents(prefab);}
        }

        private static Material Material(string name, Color color)
        {
            var path=Dir+name+".mat"; var result=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!result){result=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(result,path);}
            result.color=color;
            EditorUtility.SetDirty(result);
            return result;
        }
        private static GameObject Box(Transform parent,string name,Vector3 position,Vector3 size,Material mat)
        {
            var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name=name;box.transform.SetParent(parent);box.transform.position=position;box.transform.localScale=size;
            box.GetComponent<Renderer>().sharedMaterial=mat;return box;
        }
        private static void Station(Transform parent,int index,bool seal,Vector3 basePoint,Material material)
        {
            var box=Box(parent,(seal?"Sello ":"Testimonio ")+ArchiveInscription.Symbols[index],basePoint+Vector3.up*.55f,new Vector3(.52f,1.1f,.42f),material);
            var inscription=box.AddComponent<ArchiveInscription>();inscription.symbol=index;inscription.seal=seal;
        }
        private static void Prop(Transform parent,string model,Vector3 position,float height,Material material)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Architecture/"+model+".fbx");
            var prop=Object.Instantiate(asset,parent);prop.transform.position=position;
            var renders=prop.GetComponentsInChildren<Renderer>();
            var bounds=renders[0].bounds;foreach(var render in renders){bounds.Encapsulate(render.bounds);render.sharedMaterial=material;}
            prop.transform.localScale*=height/Mathf.Max(.01f,bounds.size.y);
            var bottom=renders.Min(r=>r.bounds.min.y);prop.transform.position+=Vector3.up*(position.y-bottom);
        }
    }
}
#endif
