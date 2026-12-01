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
        private void Start()
        {
            view = GetComponentInChildren<Camera>();
            avatar = GetComponent<NetworkPlayerAvatar>();
            world = FindAnyObjectByType<GhostWorldController>();
        }
        private void LateUpdate()
        {
            if (!view || !world || (avatar && avatar.IsNetworkStarted && !avatar.IsLocalPlayer)) return;
            if (shot)
            {
                float t = (Time.unscaledTime - started) / 2.5f;
                if (t >= 1 || Keyboard.current?.escapeKey.wasPressedThisFrame == true || PlayerDeathSequence.IsPlaying ||
                    (world.Agent && world.Agent.State == GhostState.Hunting)) { End(); return; }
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
                    StartShot(focusPoint + Vector3.right * 2 + Vector3.up * .45f, focusPoint, "INTERLUDIO   /   La tecla que nadie tocó");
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
            Destroy(shot.gameObject);
            shot=null;
            if(view) view.enabled=true;
        }
        private void OnDisable() => End();
        private void OnGUI()
        {
            if (!shot) return;
            var saved=GUI.color;
            GUI.color=Color.black;
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height*.1f),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0,Screen.height*.88f,Screen.width,Screen.height*.12f),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(new Rect(24,Screen.height*.90f,400,32),caption+"     [Esc] omitir");
            GUI.color=saved;
        }
    }
}
