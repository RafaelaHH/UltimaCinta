#if UNITY_EDITOR
using System;
using System.Linq;
using UltimaCinta.Ghost;
using UnityEditor;
using UnityEngine;

namespace UltimaCinta.Editor
{
    public static class BestiaryImport
    {
        private const string Art = "Assets/Art/Taller/Bestiario/";
        private static readonly string[] Names = { "Ghoul", "Espectro", "Vampiro", "Poltergeist" };

        [MenuItem("Tools/UltimaCinta/Integrar bestiario de la mansión")]
        public static void Prepare()
        {
            foreach (var name in Names)
            {
                var path = TallerSetup.Models + name + ".fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + ".png");
                if (!atlas || !importer) throw new InvalidOperationException("Falta el atlas o el FBX de " + name);
                importer.importCameras = false;
                importer.importLights = false;
                importer.importAnimation = true;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                var clips = importer.defaultClipAnimations;
                foreach (var clip in clips)
                {
                    clip.name = clip.takeName.Split('|').Last();
                    clip.loopTime = clip.name is "Idle" or "Walk" or "Run" or "Crawl" or "Stalk" or "Search" or "Vigilar" or "Cubrir";
                }
                importer.clipAnimations = clips;
                foreach (var slot in new[] { "Piel", "Iris" })
                {
                    var key = name + "_" + slot;
                    var materialPath = Art + key + ".mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (!mat)
                    {
                        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        AssetDatabase.CreateAsset(mat, materialPath);
                    }
                    if (slot == "Piel")
                    {
                        mat.SetTexture("_BaseMap", atlas);
                        mat.SetFloat("_Smoothness", .22f);
                    }
                    else
                    {
                        var color = new Color(1f, name == "Vampiro" ? .04f : .44f, .014f);
                        mat.SetColor("_BaseColor", color);
                        mat.SetColor("_EmissionColor", color * 4f);
                        mat.EnableKeyword("_EMISSION");
                    }
                    EditorUtility.SetDirty(mat);
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), key), mat);
                }
                importer.SaveAndReimport();
                var prefabPath = "Assets/Prefabs/Generated/Fantasmas/" + name + ".prefab";
                var actor = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    TallerSetup.BindGhost(actor, name);
                    if (!PrefabUtility.SaveAsPrefabAsset(actor, prefabPath))
                        throw new InvalidOperationException("No se guardó " + prefabPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(actor); }
                var type = AssetDatabase.LoadAssetAtPath<GhostType>("Assets/Scripts/Data/Ghosts/" + name + ".asset");
                var film = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Retratos/" + type.SoundProfile + "-susto.png");
                if (!film) throw new InvalidOperationException("Falta el primer plano de " + name);
                film.mipmapEnabled = false;
                film.wrapMode = TextureWrapMode.Clamp;
                film.npotScale = TextureImporterNPOTScale.None;
                film.maxTextureSize = 2048;
                film.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            Verify();
        }

        public static void BuildSpectralMotion()
        {
            Verify();
            foreach (var name in Names)
            {
                var type = AssetDatabase.LoadAssetAtPath<GhostType>("Assets/Scripts/Data/Ghosts/" + name + ".asset");
                var actor = UnityEngine.Object.Instantiate(type.GhostPrefab.transform.Find("GhostRig").gameObject);
                try
                {
                    var clips = actor.GetComponent<Animator>().runtimeAnimatorController.animationClips;
                    var bones = actor.GetComponentsInChildren<Transform>(true);
                    var shoulder = bones.First(b => b.name == "BrazoD");
                    var elbow = bones.First(b => b.name == "CodoD");
                    var knee = bones.First(b => b.name == "PiernaI");
                    clips.First(c => c.name == "Idle").SampleAnimation(actor, 0);
                    if (elbow.position.y >= shoulder.position.y) throw new InvalidOperationException(name + " no baja los brazos en reposo");
                    foreach (var label in new[] { "Walk", "Run", "Stalk" })
                    {
                        var clip = clips.First(c => c.name == label);
                        clip.SampleAnimation(actor, 0);
                        var start = knee.position;
                        clip.SampleAnimation(actor, clip.length * .5f);
                        if (Vector3.Distance(start, knee.position) < .03f)
                            throw new InvalidOperationException(name + " sin zancada en " + label);
                    }
                    Debug.Log("[Marcha QA] " + name + " brazos bajos y zancadas verificadas.");
                }
                finally { UnityEngine.Object.DestroyImmediate(actor); }
            }
            UltimaCintaGeneratedMansionRestore.BuildMissionsQA();
        }

        public static void Verify()
        {
            foreach (var name in Names)
            {
                var type = AssetDatabase.LoadAssetAtPath<GhostType>("Assets/Scripts/Data/Ghosts/" + name + ".asset");
                var rig = type.GhostPrefab.transform.Find("GhostRig");
                var animator = rig.GetComponent<Animator>();
                var lods = rig.GetComponentInChildren<LODGroup>(true).GetLODs();
                var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + ".png");
                if (lods.Length != 3 || animator.applyRootMotion || !type.Portrait)
                    throw new InvalidOperationException("LOD, retrato o animador incorrecto en " + name);
                int previous = int.MaxValue;
                foreach (var lod in lods)
                {
                    var skin = lod.renderers.Single() as SkinnedMeshRenderer;
                    if (!skin || !skin.sharedMesh || skin.bones.Any(b => !b) || skin.bones.Length < 10 ||
                        skin.gameObject.layer != LayerMask.NameToLayer("Ghost") || skin.sharedMesh.vertexCount >= previous ||
                        !skin.sharedMaterials.Any(m => m && m.mainTexture == atlas))
                        throw new InvalidOperationException("LOD sin malla, rig, capa o atlas correcto en " + name);
                    previous = skin.sharedMesh.vertexCount;
                }
                var controller = animator.runtimeAnimatorController;
                var film = Resources.Load<Texture2D>("Retratos/" + type.SoundProfile + "-susto");
                if (!film || film.width != 2048 || film.height != 576 || !controller || controller.animationClips.Length != 14)
                    throw new InvalidOperationException("Secuencia o clips incompletos en " + name);
                Debug.Log($"[Bestiario] {name}: 3 LOD, textura, rig, 14 clips, 8 fotogramas, retrato y prefab de partida verificados.");
            }
        }
    }
}
#endif
