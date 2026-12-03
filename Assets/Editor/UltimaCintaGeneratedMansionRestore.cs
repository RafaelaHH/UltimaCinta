#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace UltimaCinta.Editor
{
    public static class UltimaCintaGeneratedMansionRestore
    {
        [MenuItem("Tools/UltimaCinta/Restaurar y validar mansiÃ³n generada")]
        public static void RestoreAndVerify()
        {
            UltimaCintaPhaseThreeSetup.CompletePlayableSceneSetup();
            UltimaCintaPhaseFourSetup.ConfigureMansion();
            global::UltimaCintaHorrorSetup.Prepare();
            UltimaCintaPhaseFiveSetup.PreparePhaseFive();
            UltimaCintaPhaseSixSetup.PreparePhaseSix();
            MansionNavMeshBaker.BakeMansionNavMesh();
            UltimaCintaPhaseFourSetup.CreateAcceleratedTestScene();
            UltimaCintaRitualVerification.VerifyAllRituals();
            UltimaCintaPhaseSixSetup.VerifyPhaseSix();
            AssetDatabase.SaveAssets();
            Debug.Log("MansiÃ³n generada restaurada; reloj, fantasma, ritual, multiplayer, audio, cÃ¡mara y pruebas QA listos.");
        }

        public static void BuildArchiveProbe() => BuildWindows(true, true, "Builds/V2-08-Archivo-QA/UltimaCinta.exe");

        public static void BuildArchivePlayers()
        {
            ArchiveSetup.DetachLegacyMeshes();
            UltimaCintaRitualVerification.VerifyAllRituals();
            UltimaCintaPhaseSixSetup.VerifyPhaseSix();
            BuildWindows(true, true, "Builds/V2-08-Archivo-QA/UltimaCinta.exe");
            BuildWindows(true, false, "Builds/V2-08-Archivo/UltimaCinta.exe");
        }

        public static void BuildVerifiedPlayers()
        {
            UltimaCintaRitualVerification.VerifyAllRituals();
            UltimaCintaPhaseSixSetup.VerifyPhaseSix();
            BuildWindows(true, true);
            BuildWindows(true);
        }

        public static void PrepareReleaseCandidate()
        {
            MansionAmbientPass.ApplyToProductionScene();
            BuildReleaseCandidate();
        }

        public static void BuildReleaseCandidate()
        {
            UltimaCintaRitualVerification.VerifyAllRituals();
            UltimaCintaPhaseSixSetup.VerifyPhaseSix();
            BuildWindows(true);
        }

        public static void BuildCourtyardRelease()
        {
            MansionGenerator.ApplyCourtyardWall();
            UltimaCintaRitualVerification.VerifyAllRituals();
            UltimaCintaPhaseSixSetup.VerifyPhaseSix();
            BuildWindows(true, false, "Builds/V2-08-Archivo-Patio/UltimaCinta.exe");
        }

        [MenuItem("Tools/UltimaCinta/Construir juego Windows")]
        public static void BuildWindowsPlayer() => BuildWindows(false);

        public static void BuildExpandedMansion()
        {
            MansionWings.Apply();
            UltimaCintaRitualVerification.VerifyAllRituals();
            UltimaCintaPhaseSixSetup.VerifyPhaseSix();
            BuildWindows(true, false, "Builds/V2-08-Mansion-Ampliada/UltimaCinta.exe");
        }

        public static void BuildPossession()
        {
            ExpedienteArt.Prepare();
            if (UnityEngine.SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) ExpedientePreview.RenderCast();
            MansionNavMeshBaker.BakeMansionNavMesh();
            MansionWings.Verify();
            TallerSetup.AuditPassages();
            UltimaCintaPhaseSixSetup.VerifyPhaseSix();
            BuildWindows(true,false,"Builds/V2-09-Posesion/UltimaCinta.exe");
            BuildWindows(true,true,"Builds/V2-09-Posesion-QA/UltimaCinta.exe");
        }

        public static void BuildVoice()
        {
            TallerSetup.AuditPassages();
            UltimaCintaPhaseSixSetup.VerifyPhaseSix();
            BuildWindows(true, false, "Builds/V2-08-Ecos-Voz/UltimaCinta.exe");
            BuildWindows(true, true, "Builds/V2-08-Ecos-Voz-QA/UltimaCinta.exe");
        }

        public static void BuildEchoes()
        {
            TallerSetup.Prepare();
            UltimaCintaRitualVerification.VerifyAllRituals();
            UltimaCintaPhaseSixSetup.VerifyPhaseSix();
            BuildWindows(true, false, "Builds/V2-08-Ecos/UltimaCinta.exe");
            BuildWindows(true, true, "Builds/V2-08-Ecos-QA/UltimaCinta.exe");
        }

        public static void BuildWorkshop()
        {
            TallerSetup.Prepare();
            UltimaCintaRitualVerification.VerifyAllRituals();
            UltimaCintaPhaseSixSetup.VerifyPhaseSix();
            BuildWindows(true,false,"Builds/V2-08-Bestiario/UltimaCinta.exe");
        }

        public static void BuildInvestigation()
        {
            InvestigationSetup.Prepare();
            BuildWindows(true, false, "Builds/V2-10-Investigacion/UltimaCinta.exe");
        }

        public static void BuildRebobinado()
        {
            PrepareTapeMaterials();
            BuildWindows(true, false, "Builds/V2-11-Rebobinado/UltimaCinta.exe");
        }

        public static void BuildRebobinadoQA()
        {
            PrepareTapeMaterials();
            BuildWindows(true, true, "Builds/V2-11-Rebobinado-QA/UltimaCinta.exe");
        }

        public static void BuildFieldRepairs()
        {
            InvestigationSetup.Prepare();
            PrepareTapeMaterials();
            BuildWindows(true, false, "Builds/V2-12-Rebobinado/UltimaCinta.exe");
        }

        public static void BuildMissionsQA() => BuildWindows(true, true, "Builds/V2-14-Misiones-QA/UltimaCinta.exe");

        public static void BuildMissions() => BuildWindows(true, false, "Builds/V2-14-Misiones/UltimaCinta.exe");

        public static void BuildMansionBestiary()
        {
            BestiaryImport.Verify();
            BuildWindows(true, false, "Builds/V2-15-Bestiario/UltimaCinta.exe");
        }

        public static void BuildVanRepairs()
        {
            VanRepairsCheck.PrepareScene();
            BuildWindows(true, false, "Builds/V2-13-Rebobinado/UltimaCinta.exe");
        }

        public static void BuildRebobinadoDistribution()
        {
            BuildRebobinado();
            BuildRebobinadoQA();
        }

        private static void PrepareTapeMaterials()
        {
            foreach (var model in new[] { "LlaveCuna", "LlaveJuego", "Medallon", "Placa" })
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath($"Assets/Resources/Rebobinado/{model}.fbx");
                if (!importer) throw new System.InvalidOperationException("Falta la pieza de la cinta " + model);
                foreach (var finish in new[] { ("Laton picado", "Oro"), ("Hierro ahumado", "Luto"), ("Lacre envejecido", "Lacre") })
                {
                    var material = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Taller/{finish.Item2}.mat");
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), finish.Item1), material);
                }
                importer.SaveAndReimport();
            }
        }

        private static void BuildWindows(bool release, bool probe = false, string destination = null)
        {
            var outputPath = probe ? "Builds/V2-08-QA/UltimaCinta.exe" : release ? "Builds/V2-08/UltimaCinta.exe" : "Builds/PhaseSix/UltimaCinta.exe";
            if (destination != null) outputPath = destination;
            var arguments = System.Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length - 1; index++)
                if (arguments[index] == "-buildOutput") { outputPath = arguments[index + 1]; break; }

            var scenes = new List<string>();
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.enabled && (!release || scene.path is "Assets/Scenes/Bootstrap.unity" or "Assets/Scenes/Lobby.unity" or "Assets/Scenes/Mansion_Generated.unity")) scenes.Add(scene.path);
            if (scenes.Count == 0) throw new System.InvalidOperationException("No hay escenas activas en Build Settings.");

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = release && !probe ? BuildOptions.None : BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.InvalidOperationException("No se pudo construir la build Windows: " + report.summary.result);
            Debug.Log($"Build Windows lista: {report.summary.outputPath} | escenas={scenes.Count}");
        }
    }
}
#endif
