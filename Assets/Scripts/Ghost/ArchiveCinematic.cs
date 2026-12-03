using UnityEngine;
using UnityEngine.InputSystem;
using UltimaCinta.Player;

namespace UltimaCinta.Ghost
{
    // A local insert shot plays over the investigation; other players keep their own view.
    public sealed class ArchiveCinematic : MonoBehaviour
    {
        private Camera view, shot;
        private GhostWorldController world;
        private float started;
        private bool arrival, opened, firstLetter;
        private string caption;
        private Vector3 origin, focus;
        private Quaternion initial;
        private NetworkPlayerAvatar avatar;
        private GameObject phantom;
        private Animator performer;
        private int poseState;
        private Transform leftElbow, rightElbow;

        private void Reach(Transform elbow, float side, float rush)
        {
            if (!elbow || !elbow.parent) return;
            var shoulder = elbow.parent;
            var direction = -rear * Mathf.Lerp(.38f, 1f, rush) +
                Vector3.up * Mathf.Lerp(-.75f, .25f, rush) +
                phantom.transform.right * side * .24f;
            shoulder.rotation = Quaternion.FromToRotation(elbow.position - shoulder.position, direction) * shoulder.rotation;
        }
        private RenderTexture reflection;
        private Vector3 rear, feet;
        private float available;
        private bool failed;
        private int failures;
        private UltimaCinta.CameraSystem.CameraResourceController recorder;
        private GhostCameraInterference interference;

        public void PlayAt(Transform point, bool mistake)
        {
            if (!world || !world.Config || !world.CurrentType || !view || !view.enabled || shot ||
                (avatar && avatar.IsNetworkStarted && (!avatar.IsLocalPlayer || avatar.IsDead)) ||
                (recorder && !recorder.IsPowered) || PlayerDeathSequence.IsPlaying ||
                (world.Agent && world.Agent.State == GhostState.Hunting) ||
                (!mistake && Time.unscaledTime < available) || UltimaCinta.UI.GameSettingsStore.ReducedScares) return;
            var eye = view.transform.position;
            var axis = Vector3.ProjectOnPlane(point == transform ? -transform.forward : eye - point.position, Vector3.up);
            rear = axis.sqrMagnitude > .001f ? axis.normalized : -transform.forward;
            feet = transform.position;
            float distance = world.Config.archiveGhostDistance;
            float Clearance(Vector3 direction) =>
                Physics.Raycast(eye, direction, out var wall, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    ? wall.distance * .8f : distance;
            float space = Clearance(rear);
            var original = rear;
            foreach (float angle in new float[] { 35, -35, 70, -70 })
            {
                if (space >= distance * .8f) break;
                var candidate = Quaternion.AngleAxis(angle, Vector3.up) * original;
                float room = Clearance(candidate);
                if (room > space) { rear = candidate; space = room; }
            }
            distance = Mathf.Max(.3f, space);
            feet += rear * distance;
            phantom = GhostAgent.CreateVisualOnly(world.CurrentType.GhostPrefab);
            if (!phantom) return;
            leftElbow = rightElbow = null;
            foreach (var bone in phantom.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == "CodoI") leftElbow = bone;
                if (bone.name == "CodoD") rightElbow = bone;
            }
            failed = mistake;
            phantom.transform.SetPositionAndRotation(feet, Quaternion.LookRotation(-rear));
            performer = phantom.GetComponentInChildren<Animator>();
            poseState = Animator.StringToHash(mistake ? "Base Layer.Cubrir" : "Base Layer.Vigilar");
            if (performer && performer.runtimeAnimatorController && performer.HasState(0, poseState))
            {
                performer.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                performer.speed = 0;
            }
            else performer = null;
            StartShot(eye, eye + rear, mistake ? "ERROR DE LECTURA   /   No te vuelvas" : "REFLEJO   /   Detr·s de ti");
            shot.cullingMask |= LayerMask.GetMask("Ghost");
            reflection = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            shot.targetTexture = reflection;
            available = Time.unscaledTime + world.Config.archiveShotRest;
            firstLetter = true;
            interference?.ArchivePulse(mistake);
        }

        private void Start()
        {
            view = GetComponentInChildren<Camera>();
            recorder = GetComponent<UltimaCinta.CameraSystem.CameraResourceController>();
            interference = GetComponent<GhostCameraInterference>();
            avatar = GetComponent<NetworkPlayerAvatar>();
            world = FindAnyObjectByType<GhostWorldController>();
        }
        private void LateUpdate()
        {
            if (!view || !world || (avatar && avatar.IsNetworkStarted && !avatar.IsLocalPlayer)) return;
            if (world.PairFailures != failures)
            {
                failures = world.PairFailures;
                if (world.WasReader) PlayAt(transform, true);
            }
            if (shot)
            {
                float t = (Time.unscaledTime - started) / (phantom ? world.Config.archiveShotSeconds : 2.5f);
                if (t >= 1 || (phantom && recorder && !recorder.IsPowered) || UltimaCinta.UI.GameSettingsStore.ReducedScares || Keyboard.current?.escapeKey.wasPressedThisFrame == true || PlayerDeathSequence.IsPlaying ||
                    (world.Agent && world.Agent.State == GhostState.Hunting)) { End(); return; }
                if (phantom)
                {
                    float rush = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .9f, t));
                    if (performer)
                    {
                        int attack = Animator.StringToHash("Base Layer.Sobresalto");
                        bool lunge = failed && t >= .48f && performer.HasState(0, attack);
                        performer.Play(lunge ? attack : poseState, 0,
                            lunge ? Mathf.InverseLerp(.48f, .8f, t) : Mathf.Lerp(.22f, .86f, t));
                        performer.Update(0);
                    }
                    var side = Vector3.Cross(Vector3.up, rear);
                    var pose = Vector3.Lerp(feet, transform.position, rush * (failed ? .84f : .48f));
                    phantom.transform.position = pose + side * (.18f * Mathf.Sin(t * Mathf.PI * 2));
                    phantom.transform.rotation = Quaternion.LookRotation(-rear) * Quaternion.Euler(0, 18 * Mathf.Cos(t * Mathf.PI), 0);
                    Reach(leftElbow, -1, rush);
                    Reach(rightElbow, 1, rush);
                    shot.transform.rotation = Quaternion.LookRotation(rear) * Quaternion.Euler(8, Mathf.Lerp(-14, 0, rush), 3 * Mathf.Sin(t * Mathf.PI));
                    shot.fieldOfView = view.fieldOfView - rush * world.Config.GhostScreamerFovKickDegrees;
                    return;
                }
                shot.transform.position = Vector3.Lerp(origin, focus, Mathf.SmoothStep(0, .12f, t));
                shot.transform.rotation = Quaternion.Slerp(initial, Quaternion.LookRotation(focus - origin), Mathf.SmoothStep(0,1,t));
                return;
            }
            if (!view.enabled || !world.CurrentType || PlayerDeathSequence.IsPlaying) return;
            if (!arrival)
            {
                arrival = true;
                StartShot(new Vector3(3.4f,1.6f,-5.6f), new Vector3(3.4f,1.3f,-3), "CINTA 01   /   Llegada");
            }
            else if (!firstLetter && world.ReadPages != 0)
            {
                firstLetter = true;
                var organ = GameObject.Find("Armonio de nogal");
                if (organ && (!world.Agent || world.Agent.State != GhostState.Hunting))
                {
                    var focusPoint = organ.transform.position + Vector3.up;
                    StartShot(focusPoint + Vector3.right * 2 + Vector3.up * .45f, focusPoint, "INTERLUDIO   /   La tecla que nadie toc√≥");
                }
            }
            else if (!opened && world.Seals == 3)
            {
                opened = true;
                if (!world.Agent || world.Agent.State != GhostState.Hunting)
                    StartShot(new Vector3(31,1.65f,2.8f),new Vector3(31,1,5.5f),"CINTA 02   /   El archivo responde");
            }
        }
        private void StartShot(Vector3 start,Vector3 target,string title)
        {
            if (UltimaCinta.UI.GameSettingsStore.ReducedScares) return;
            shot = new GameObject("Inserto de cinta").AddComponent<Camera>();
            shot.CopyFrom(view);
            var ambience = shot.gameObject.AddComponent<AudioSource>();
            ambience.clip = Resources.Load<AudioClip>("ArchiveAudio/Voces");
            ambience.volume = .16f;
            if (ambience.clip) ambience.Play();
            shot.cullingMask &= ~LayerMask.GetMask("Ghost");
            initial = Quaternion.LookRotation(target - start) * Quaternion.Euler(0,-13,0);
            shot.transform.SetPositionAndRotation(start, initial);
            origin=start;focus=target;caption=title;started=Time.unscaledTime;
            view.enabled=false;
        }
        private void End()
        {
            if (!shot) return;
            shot.enabled=false;
            if (phantom) Destroy(phantom);
            phantom = null;
            performer = null;
            shot.targetTexture = null;
            if (reflection) RenderTexture.ReleaseTemporary(reflection);
            reflection = null;
            Destroy(shot.gameObject);
            shot=null;
            if(view) view.enabled=true;
        }
        private void OnDisable() => End();
        private void OnGUI()
        {
            if (!shot || (reflection && Event.current.type != EventType.Repaint)) return;
            var saved=GUI.color;
            if (reflection)
            {
                float t = (Time.unscaledTime - started) / world.Config.archiveShotSeconds;
                GUI.color = Color.white;
                var frame = new Rect(0, 0, Screen.width, Screen.height);
                GUI.DrawTextureWithTexCoords(frame, reflection, new Rect(1, 0, -1, 1));
                if (failed && t > .6f)
                    GhostFaceSequence.Draw(world.CurrentType, Mathf.InverseLerp(.6f, 1, t), recorder && recorder.NightVisionEnabled);
                GUI.color = new Color(.65f,.88f,.82f,.28f);
                for (int i=0; i<7; i++)
                    GUI.DrawTexture(new Rect(0, Mathf.Repeat(t*3+i*.163f,1)*Screen.height, Screen.width, 2+i%3), Texture2D.whiteTexture);
            }
            GUI.color=Color.black;
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height*.1f),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0,Screen.height*.88f,Screen.width,Screen.height*.12f),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(new Rect(24,Screen.height*.90f,400,32),caption+"     [Esc] omitir");
            GUI.color=saved;
        }
    }
}
