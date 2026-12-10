#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace UltimaCinta.Editor
{
    internal static class GhostRigClips
    {
        private static readonly (string name, float seconds, bool loop)[] States =
        {
            ("Idle", 2.0f, true), ("Stalk", 1.35f, true), ("Walk", 0.92f, true), ("Run", 0.63f, true),
            ("Turn", 0.48f, true), ("Search", 1.15f, true), ("Attack", 0.65f, false),
            ("Recover", 0.65f, false), ("Appear", 0.55f, false), ("Crawl", 1.25f, true), ("Rise", 0.55f, false)
        };

        private static readonly (string name, float seconds, bool loop)[] PlayerStates =
        {
            ("Idle", 2f, true), ("Walk", 0.72f, true), ("Run", 0.54f, true), ("Crouch", 0.92f, true),
            ("CrouchIdle", 2f, true), ("Filmar", 2f, true), ("Attack", .65f, false)
        };

        [MenuItem("Tools/UltimaCinta/Actualizar movimiento de los investigadores")]
        public static void RebuildPlayerGaits()
        {
            const string prefabPath = "Assets/Prefabs/Player/Player.prefab";
            var player = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                foreach (Transform variant in player.transform.Find("RemotePlayerBody"))
                {
                    var rig = variant.Find("PlayerRig");
                    var skin = rig.GetComponent<SkinnedMeshRenderer>();
                    Build("Assets/Generated/Jugadores/Animacion/" + variant.name, rig, skin.bones, skin,
                        variant.name, true, true);
                }
                AssetDatabase.SaveAssets();
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
        }

        internal static AnimatorController Build(string folder, Transform rig, Transform[] bones, SkinnedMeshRenderer skin,
            string type, bool player, bool onlyGaits = false)
        {
            var path = folder + "/Movimiento.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path) ?? AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            foreach (var (name, seconds, loop) in player ? PlayerStates : States)
            {
                bool playerGait = player && (name is "Walk" or "Run" or "Crouch" or "CrouchIdle");
                if (onlyGaits && !playerGait) continue;
                var source = MakeClip(rig, bones, type, name, seconds, loop, playerGait);
                PlantOnFloor(source, rig, bones, skin, type, name);
                var clip = GhostRigBuilder.Save(source, folder + "/" + name + ".anim");
                var state = Array.Find(machine.states, candidate => candidate.state.name == name).state ?? machine.AddState(name);
                state.motion = clip;
                if (name == "Idle") machine.defaultState = state;
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void PlantOnFloor(AnimationClip clip, Transform rig, Transform[] bones, SkinnedMeshRenderer skin,
            string type, string state)
        {
            var hip = bones[0];
            var bindPositions = Array.ConvertAll(bones, bone => bone.localPosition);
            var bindRotations = Array.ConvertAll(bones, bone => bone.localRotation);
            var samples = 16;
            var curve = new AnimationCurve();
            var mesh = new Mesh();
            try
            {
                for (var index = 0; index <= samples; index++)
                {
                    var phase = index / (float)samples;
                    var time = phase * clip.length;
                    clip.SampleAnimation(rig.gameObject, time);
                    skin.BakeMesh(mesh);
                    var lift = type == "Espectro" ? 0.06f + 0.035f * Mathf.Sin(Mathf.PI * phase) : 0f;
                    if (type == "Espectro" && state == "Appear") lift += 0.13f * (1f - phase);
                    curve.AddKey(time, hip.localPosition.y + lift - mesh.bounds.min.y);
                }
            }
            finally
            {
                for (var index = 0; index < bones.Length; index++)
                {
                    bones[index].localPosition = bindPositions[index];
                    bones[index].localRotation = bindRotations[index];
                }
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            clip.SetCurve(AnimationUtility.CalculateTransformPath(hip, rig), typeof(Transform), "m_LocalPosition.y", curve);
        }

        private static AnimationClip MakeClip(Transform rig, Transform[] bones, string type, string state, float length, bool loop, bool playerGait)
        {
            var clip = new AnimationClip { name = state, frameRate = 30 };
            var sampleTimes = new[] { 0f, 0.24f, 0.5f, 0.76f, 1f };
            if (playerGait)
            {
                sampleTimes = new float[17];
                for (int i = 0; i < sampleTimes.Length; i++) sampleTimes[i] = i / 16f;
            }
            for (var bone = 0; bone < bones.Length; bone++)
            {
                var path = AnimationUtility.CalculateTransformPath(bones[bone], rig);
                var rx = new AnimationCurve();
                var ry = new AnimationCurve();
                var rz = new AnimationCurve();
                var rw = new AnimationCurve();
                var y = new AnimationCurve();
                var hasPositionCurve = bone == 0 || type == "Ghoul";
                var previous = Quaternion.identity;
                foreach (var sample in sampleTimes)
                {
                    var (rotation, offset) = playerGait ? InvestigatorPose(state, bone, sample) : Pose(type, state, bone, sample);
                    var q = Quaternion.Euler(rotation);
                    if (Quaternion.Dot(previous, q) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    previous = q;
                    var t = sample * length;
                    rx.AddKey(t, q.x);
                    ry.AddKey(t, q.y);
                    rz.AddKey(t, q.z);
                    rw.AddKey(t, q.w);
                    if (hasPositionCurve) y.AddKey(t, bones[bone].localPosition.y + offset);
                }
                if (playerGait)
                    foreach (var curve in new[] { rx, ry, rz, rw })
                        for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0f);
                clip.SetCurve(path, typeof(Transform), "m_LocalRotation.x", rx);
                clip.SetCurve(path, typeof(Transform), "m_LocalRotation.y", ry);
                clip.SetCurve(path, typeof(Transform), "m_LocalRotation.z", rz);
                clip.SetCurve(path, typeof(Transform), "m_LocalRotation.w", rw);
                if (hasPositionCurve) clip.SetCurve(path, typeof(Transform), "m_LocalPosition.y", y);
            }
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            clip.EnsureQuaternionContinuity();
            return clip;
        }

        private static (Vector3 rotation, float offset) InvestigatorPose(string state, int bone, float phase)
        {
            bool running = state == "Run";
            bool low = state is "Crouch" or "CrouchIdle";
            bool still = state == "CrouchIdle";
            float angle = (phase % 1f) * 2f * Mathf.PI;
            float swing = still ? 0f : Mathf.Cos(angle);
            float side = bone >= 7 ? -1f : 1f;
            float leg = swing * side;
            // The knee folds as the trailing foot lifts and opens again before heel contact.
            float lift = still ? 0f : Mathf.Max(0f, -Mathf.Sin(angle) * side);
            float stride = running ? 41f : low ? 21f : 30f;
            float lean = low ? 16f : running ? 10f : 3f;
            var rotation = bone switch
            {
                0 => new Vector3(0f, swing * 4f, still ? 0f : Mathf.Sin(angle) * 2f),
                1 => new Vector3(lean, -swing * (running ? 11f : 7f), 0f),
                2 => new Vector3(-lean * .8f, swing * 3f, 0f),
                3 or 7 => new Vector3((low ? -19f : 2f) + leg * stride * .8f, 0f, 4f * side),
                4 or 8 => new Vector3(-(running ? 63f : low ? 38f : 18f) + 8f * leg, 0f, 0f),
                5 or 9 => new Vector3(-(low ? 47f : 6f) - stride * leg, 0f, 0f),
                _ => new Vector3((low ? 75f : 8f) + lift * (running ? 68f : low ? 22f : 43f), 0f, 0f)
            };
            return (rotation, 0f); // PlantOnFloor computes hip height from the posed skin.
        }

        private static (Vector3 rotation, float offset) Pose(string type, string state, int bone, float phase)
        {
            var spectral = type == "Espectro";
            var poltergeist = type == "Poltergeist";
            var vampiro = type == "Vampiro";
            var ghoul = type == "Ghoul";
            var side = bone >= 7 ? -1f : 1f;
            var limb = bone < 3 ? -1 : (bone - 3) % 4;
            var stride = phase == 1f ? 0f : Mathf.Sin(2f * Mathf.PI * phase);
            var weightShift = 1f - Mathf.Abs(2f * phase - 1f);
            if (state == "Filmar")
            {
                return (bone switch {
                    1 => new Vector3(4, 5, stride),
                    2 => new Vector3(-3, -6, -2),
                    7 => new Vector3(-19 + stride, -7, -8),
                    8 => new Vector3(-21, 4, 0),
                    3 => new Vector3(-10, 6, 6),
                    4 => new Vector3(-16, 6, 0),
                    _ => Vector3.zero
                }, 0f);
            }
            if (state == "Crouch")
            {
                return (bone switch
                {
                    0 => new Vector3(15f, 0, 2f * stride),
                    1 => new Vector3(12f, 4f * stride, 0),
                    2 => new Vector3(-14f, 0, 0),
                    _ when limb == 0 => new Vector3(-27f - 9f * side * stride, 0, 4f * side),
                    _ when limb == 1 => new Vector3(-36f, 0, 0),
                    _ when limb == 2 => new Vector3(-53f + 15f * side * stride, 0, 0),
                    _ => new Vector3(65f - 16f * side * stride, 0, 0)
                }, bone == 0 ? -0.34f + 0.018f * weightShift : 0f);
            }
            var crouch = state == "Crawl" ? 1f : state == "Rise" ? 1f - phase : 0f;
            if (crouch > 0f || state == "Rise")
            {
                var crawlRotation = bone switch
                {
                    0 => new Vector3(9f, 0, 3f * stride),
                    1 => new Vector3(12f, 9f * stride, 0),
                    2 => new Vector3(-16f, 14f * stride, 0),
                    _ when limb == 0 => new Vector3(-18f + 18f * side * stride, 0, 9f * side),
                    _ when limb == 1 => new Vector3(12f * side * stride, 0, 0),
                    _ when limb == 2 => new Vector3(-38f + 16f * side * stride, 0, 8f * side),
                    _ => new Vector3(50f - 16f * side * stride, 0, 0)
                };
                var crawlOffset = bone == 0 ? -0.33f + 0.024f * weightShift : !ghoul ? 0f : bone switch
                {
                    1 => -0.18f,
                    2 => -0.10f,
                    _ when limb == 2 => 0.12f,
                    _ when limb == 3 => 0.15f,
                    _ => 0f
                };
                return (crawlRotation * crouch, crawlOffset * crouch);
            }

            if (state == "Attack")
            {
                var strike = Mathf.Clamp01(1f - Mathf.Abs(phase - 0.75f) / 0.32f);
                var prepare = Mathf.Clamp01(1f - Mathf.Abs(phase - 0.25f) / 0.25f);
                return (bone switch
                {
                    0 => new Vector3(12f * strike - 7f * prepare, 0, 0),
                    1 => new Vector3((vampiro ? 35f : 22f) * strike, poltergeist ? 24f * strike : 8f * side * strike, 0),
                    2 => new Vector3(vampiro ? 18f * strike : -14f * strike, -12f * prepare, 4f * strike),
                    _ when limb == 0 => new Vector3(-(poltergeist && side < 0 ? 44f : 92f) * strike - 38f * prepare, 15f * side * strike, 14f * side),
                    _ when limb == 1 => new Vector3(-32f * prepare - 17f * strike, 0, 0),
                    _ => Vector3.zero
                }, bone == 0 ? -0.09f * strike : 0f);
            }

            if (state is "Appear" or "Recover")
            {
                var envelope = 1f - phase;
                return (bone switch
                {
                    0 => new Vector3(11f * envelope, 0, 5f * envelope),
                    1 => new Vector3(18f * envelope, 11f * envelope, 0),
                    2 => new Vector3(-22f * envelope, -18f * envelope, 0),
                    _ when limb == 0 => new Vector3(-22f * envelope, 0, side * 11f * envelope),
                    _ => Vector3.zero
                }, bone == 0 ? (state == "Appear" && spectral ? 0.20f * envelope : -0.15f * envelope) : 0f);
            }

            var gait = state switch { "Stalk" => 9f, "Walk" => 22f, "Run" => ghoul ? 39f : 33f, "Search" => 8f, _ => 0f };
            var scan = state is "Search" or "Turn";
            var bias = vampiro && state == "Stalk" ? 10f : poltergeist ? -5f : 0f;
            var rotation = bone switch
            {
                0 => new Vector3(gait * 0.23f + bias, 0, (spectral ? 5f : 2f) * stride),
                1 => new Vector3(3f * stride, (scan ? 15f : 0.26f * gait) * stride, poltergeist ? 7f * stride : 0f),
                2 => new Vector3((poltergeist ? 8f : 3f) * stride, (scan ? 32f : 5f) * stride, poltergeist ? -10f : 0f),
                _ when limb == 0 => new Vector3(gait * stride * -0.68f * side - (vampiro ? 8f : 0f), 0, (poltergeist ? 12f : 3f) * side),
                _ when limb == 1 => new Vector3(-Mathf.Abs(stride) * gait * 0.4f, 0, 0),
                _ when limb == 2 => new Vector3(gait * stride * side * (spectral ? 0.21f : 1f), 0, 0),
                _ => new Vector3(Mathf.Max(0f, stride * side) * gait * 0.8f, 0, 0)
            };
            return (rotation, bone != 0 ? 0f : spectral ? 0.08f + 0.038f * weightShift : (gait > 0f ? 0.031f : 0.011f) * weightShift);
        }
    }
}
#endif

