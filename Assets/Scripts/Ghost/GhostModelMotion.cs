using UnityEngine;

namespace UltimaCinta.Ghost
{
    [DisallowMultipleComponent]
    public sealed class GhostModelMotion : MonoBehaviour
    {
        private static readonly int Veil = Animator.StringToHash("Base Layer.Cubrir");
        private static readonly int Watch = Animator.StringToHash("Base Layer.Vigilar");
        private static readonly int Startle = Animator.StringToHash("Base Layer.Sobresalto");
        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
        private static readonly int Crawl = Animator.StringToHash("Base Layer.Crawl");
        private static readonly int Walk = Animator.StringToHash("Base Layer.Walk");
        private static readonly int Run = Animator.StringToHash("Base Layer.Run");
        private static readonly int Stalk = Animator.StringToHash("Base Layer.Stalk");
        private static readonly int Search = Animator.StringToHash("Base Layer.Search");
        private static readonly int Turn = Animator.StringToHash("Base Layer.Turn");
        private static readonly int Attack = Animator.StringToHash("Base Layer.Attack");
        private static readonly int Recover = Animator.StringToHash("Base Layer.Recover");
        private static readonly int Appear = Animator.StringToHash("Base Layer.Appear");
        private static readonly int Rise = Animator.StringToHash("Base Layer.Rise");

        private Animator animator;
        private GhostAgent agent;
        private Vector3 previousPosition;
        private float previousYaw;
        private float speed;
        private float appearanceUntil;
        private float riseUntil;
        private float recoveryUntil;
        private GhostState previousState;
        private int playing;

        private void Awake()
        {
            agent = GetComponent<GhostAgent>();
            animator = transform.Find("GhostRig")?.GetComponent<Animator>();
            previousPosition = transform.position;
            previousYaw = transform.eulerAngles.y;
            appearanceUntil = Time.time + 0.55f;
        }

        private void Update()
        {
            if (animator == null || animator.runtimeAnimatorController == null || agent == null || !agent.IsInitialized) return;
            var time = Time.time;
            var position = transform.position;
            var yaw = transform.eulerAngles.y;
            var displacement = Vector3.ProjectOnPlane(position - previousPosition, Vector3.up).magnitude;
            var turn = Mathf.Abs(Mathf.DeltaAngle(previousYaw, yaw)) / Mathf.Max(Time.deltaTime, 0.001f);
            previousPosition = position;
            previousYaw = yaw;
            if (displacement > 3f)
            {
                appearanceUntil = time + 0.55f;
                speed = 0f;
            }
            else
                speed = Mathf.Lerp(speed, displacement / Mathf.Max(Time.deltaTime, 0.001f), 1f - Mathf.Exp(-12f * Time.deltaTime));

            var state = agent.State;
            var ghoul = (agent.Type.Behavior & GhostBehavior.Crawls) != 0;
            if (state != previousState)
            {
                if (ghoul && state == GhostState.Hunting) riseUntil = time + 0.55f;
                if (state == GhostState.Resting) recoveryUntil = time + 0.65f;
                previousState = state;
            }

            var progress = agent.AttackProgress;
            if (progress > 0f)
            {
                animator.Play(Attack, 0, progress);
                playing = Attack;
                return;
            }

            var profile = agent.Type.SoundProfile;
            int restingPose = profile switch
            {
                UltimaCinta.Data.GhostSoundProfile.Wraith => Veil,
                UltimaCinta.Data.GhostSoundProfile.Vampire => Watch,
                UltimaCinta.Data.GhostSoundProfile.Poltergeist => Watch,
                _ => Crawl
            };
            var next = time < appearanceUntil ? (profile == UltimaCinta.Data.GhostSoundProfile.Poltergeist ? Startle : Appear) :
                time < riseUntil && state == GhostState.Hunting ? Rise :
                time < recoveryUntil ? Recover :
                agent.IsSearching ? Search :
                speed > 0.14f ? (state == GhostState.Hunting ? Run : ghoul ? Crawl : speed > 1.25f ? Walk : Stalk) :
                turn > 55f ? Turn : state != GhostState.Hunting ? restingPose : Idle;
            var stationaryCrawl = next == Crawl && speed <= 0.14f;
            animator.speed = stationaryCrawl ? 0.4f : 1f;
            if (next == playing) return;
            animator.CrossFadeInFixedTime(next, playing == Attack ? 0.08f : 0.14f, 0);
            playing = next;
        }
    }
}
