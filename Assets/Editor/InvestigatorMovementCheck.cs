#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UltimaCinta.Player;

namespace UltimaCinta.Editor
{
    [InitializeOnLoad]
    internal static class InvestigatorMovementCheck
    {
        private const string SessionKey = "UC.CheckInvestigatorMovement";
        private const string PlayerPath = "Assets/Prefabs/Player/Player.prefab";

        static InvestigatorMovementCheck()
        {
            if (SessionState.GetBool(SessionKey, false)) EditorApplication.update += Check;
        }

        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            SessionState.SetBool(SessionKey, true);
            EditorApplication.update -= Check;
            EditorApplication.update += Check;
            EditorApplication.EnterPlaymode();
        }

        private static void Require(bool result, string detail)
        {
            if (!result) throw new InvalidOperationException(detail);
        }

        private static void Check()
        {
            if (!Application.isPlaying || !EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            EditorApplication.update -= Check;
            SessionState.EraseBool(SessionKey);
            try
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath);
                var models = prefab.transform.Find("RemotePlayerBody");
                Require(models.childCount == 4, "Se esperaban cuatro investigadores");
                foreach (Transform variant in models)
                {
                    var model = UnityEngine.Object.Instantiate(variant.gameObject);
                    model.SetActive(true);
                    CheckRig(model.transform.Find("PlayerRig"));
                    UnityEngine.Object.DestroyImmediate(model);
                }

                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.transform.position = Vector3.down * .5f;
                floor.transform.localScale = new Vector3(50, 1, 50);
                var actor = UnityEngine.Object.Instantiate(prefab);
                var motor = actor.GetComponent<FirstPersonMovementController>();
                var capsule = actor.GetComponent<CharacterController>();
                capsule.enabled = false;
                actor.transform.SetPositionAndRotation(Vector3.up * .015f, Quaternion.identity);
                capsule.enabled = true;
                Physics.SyncTransforms();
                CheckMotion(motor);
                Debug.Log("MOVIMIENTO PASS: cuatro rigs, aceleración, frenada, carrera, reposo agachado y pasos agachados.");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        private static void CheckRig(Transform rig)
        {
            var clips = rig.GetComponent<Animator>().runtimeAnimatorController.animationClips;
            var skin = rig.GetComponent<SkinnedMeshRenderer>();
            var mesh = new Mesh();
            try
            {
                foreach (string name in new[] { "Walk", "Run", "Crouch", "CrouchIdle" })
                {
                    var clip = clips.Single(c => c.name == name);
                    clip.SampleAnimation(rig.gameObject, 0);
                    var thigh = skin.bones[5];
                    var first = thigh.localRotation;
                    clip.SampleAnimation(rig.gameObject, .5f * clip.length);
                    float swing = Quaternion.Angle(first, thigh.localRotation);
                    Require(name == "CrouchIdle" ? swing < .1f : swing > 30f, rig.parent.name + "/" + name + ": " + swing);
                    for (int i = 0; i < 16; i++)
                    {
                        clip.SampleAnimation(rig.gameObject, i * clip.length / 16f);
                        skin.BakeMesh(mesh);
                        Require(Mathf.Abs(mesh.bounds.min.y) < .015f, "Contacto con el suelo: " + name + " " + mesh.bounds.min.y);
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }

        private static void CheckMotion(FirstPersonMovementController motor)
        {
            const float dt = 1f / 60f;
            Vector2 axis = Vector2.zero;
            bool sprint = false, crouch = false;
            float Step()
            {
                var before = motor.transform.position;
                motor.Simulate(dt, axis, sprint, crouch);
                return (motor.transform.position.z - before.z) / dt;
            }
            for (int i = 0; i < 10; i++) Step();
            axis = Vector2.up;
            float first = Step();
            for (int i = 0; i < 30; i++) Step();
            float walk = Step();
            Require(first > 0 && first < walk * .5f && motor.MovementState == 1, "Arranque " + first + "/" + walk);
            sprint = true;
            for (int i = 0; i < 30; i++) Step();
            float run = Step();
            Require(run > walk && motor.MovementState == 2, "Carrera");
            sprint = false;
            axis = Vector2.zero;
            float braking = Step();
            Require(braking > 0 && braking < run, "Frenada inicial");
            for (int i = 0; i < 20; i++) Step();
            Require(Mathf.Abs(Step()) < .01f && motor.MovementState == 0, "Parada");
            crouch = true;
            for (int i = 0; i < 30; i++) Step();
            Require(motor.MovementState == FirstPersonMovementController.CrouchedIdle, "Reposo agachado");
            axis = Vector2.up;
            for (int i = 0; i < 20; i++) Step();
            Require(motor.MovementState == 3 && Step() < walk, "Paso agachado");
            Debug.Log($"MOVIMIENTO primer paso={first:F2}, marcha={walk:F2}, carrera={run:F2}, primera frenada={braking:F2} m/s.");
        }
    }
}
#endif
