#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UltimaCinta.Editor
{
    public static class ExpedientePreview
    {
        public static void RenderCast()
        {
            ShaderUtil.allowAsyncCompilation = false;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var player=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab");
            var bodies=player.transform.Find("RemotePlayerBody");
            for(int i=0;i<bodies.childCount;i++)
            {
                var actor=Object.Instantiate(bodies.GetChild(i).gameObject);
                actor.SetActive(true);
                actor.transform.SetPositionAndRotation(new Vector3((i-1.5f)*1.05f,0,0),Quaternion.Euler(0,180,0));
                var rig=actor.transform.Find("PlayerRig");
                foreach (var renderer in actor.GetComponentsInChildren<Renderer>())
                    if(renderer.enabled) Debug.Log("[Retrato] "+renderer.name+" · "+string.Join(" / ",renderer.sharedMaterials.Select(m=>m.name+" "+m.color)));
                var controller=rig.GetComponent<Animator>().runtimeAnimatorController;
                var clip=controller.animationClips.First(c=>c.name=="Filmar");
                clip.SampleAnimation(rig.gameObject,.6f);
            }
            var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/MansionMaterials/V203/Roble desgastado.mat");
            var key=new GameObject("Luz de ventana").AddComponent<Light>();
            key.type=LightType.Directional;key.intensity=1.7f;key.transform.rotation=Quaternion.Euler(38,28,0);
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.55f,.54f,.52f);
            var cam=new GameObject("Retrato").AddComponent<Camera>();
            cam.transform.position=new Vector3(0,1.12f,-5);
            cam.transform.LookAt(new Vector3(0,.94f,0));cam.orthographic=true;cam.orthographicSize=1.12f;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.15f,.17f,.19f);
            var target=new RenderTexture(1280,600,24);target.Create();
            for(int draw=0; draw<3; draw++) RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
            RenderTexture.active=target;
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
            File.WriteAllBytes("Docs/Investigadores-V209.png",image.EncodeToPNG());
            RenderTexture.active=null;target.Release();
            Debug.Log("[Expediente] Retrato de los cuatro personajes de la build.");
        }
    }
}
#endif
