using UltimaCinta.Data;
using UltimaCinta.CameraSystem;
using System.IO;
using UltimaCinta.Ghost;
using UltimaCinta.Player;
using UltimaCinta.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UltimaCinta.Interaction
{
    internal sealed class TapeReview : MonoBehaviour
    {
        private GhostWorldController world;
        private GameObject viewer;
        private FirstPersonMovementController movement;
        private FirstPersonLookController look;
        private PlayerInteractionController interaction;
        private PauseMenuController pauseMenu;
        private AudioSource audioSource;
        private RenderTexture frame;
        private Texture2D playback;
        private string[] frames;
        private int frameIndex;
        private float nextFrame;
        private bool rewound;
        private bool redraw;
        private bool moveEnabled, lookEnabled, interactionEnabled, pauseEnabled;

        internal bool Open(GhostWorldController match, GameObject player)
        {
            if (viewer || match.TapeStage < 1) return false;
            world = match;
            viewer = player;
            movement = viewer.GetComponent<FirstPersonMovementController>();
            look = viewer.GetComponent<FirstPersonLookController>();
            interaction = viewer.GetComponent<PlayerInteractionController>();
            pauseMenu = viewer.GetComponent<PauseMenuController>();
            if (movement) { moveEnabled = movement.enabled; movement.enabled = false; }
            if (look) { lookEnabled = look.enabled; look.enabled = false; }
            if (interaction) { interactionEnabled = interaction.enabled; interaction.enabled = false; }
            if (pauseMenu) { pauseEnabled = pauseMenu.enabled; pauseMenu.enabled = false; }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            rewound = false;
            RenderFrame();
            return true;
        }

        private void Update()
        {
            if (redraw) { redraw = false; RenderFrame(); }
            if (viewer && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
            if (!viewer || frames == null || frames.Length == 0 || Time.unscaledTime < nextFrame) return;
            nextFrame = Time.unscaledTime + 1f / world.Config.Atmosphere.RecordingFramesPerSecond;
            if (!playback) playback = new Texture2D(2, 2);
            try { playback.LoadImage(File.ReadAllBytes(frames[frameIndex++ % frames.Length])); }
            catch (IOException) { frames = null; }
        }

        private void OnGUI()
        {
            if (!viewer || !world || !world.CurrentType) return;
            GUI.depth = -150;
            GUI.color = Color.white;
            var panel = new Rect(Screen.width * .09f, Screen.height * .07f, Screen.width * .82f, Screen.height * .86f);
            GameMenuStyles.DrawPanel(panel);
            var profile = world.CurrentType.SoundProfile;
            GameMenuStyles.DrawSubtitle(new Rect(panel.x + 20, panel.y + 12, panel.width - 40, 30),
                rewound ? "CINTA DE CAMPO    ·    FOTOGRAMA RECUPERADO" : "CINTA DE CAMPO    ·    PAUSA");
            Texture image = frame;
            if (!rewound && viewer.TryGetComponent<CamcorderRecording>(out var recording) && recording.TraceFrame)
                image = recording.TraceFrame;
            if (frames != null && playback) image = playback;
            if (image) GUI.DrawTexture(new Rect(panel.x + 20, panel.y + 47, panel.width - 40, panel.height * .59f), image, ScaleMode.ScaleToFit);
            string caption = frames != null ? "Grabación local de tu camcorder." : rewound ? TapeTrace.Reveal(profile, world.TraceDestination) :
                "Hay un fotograma fuera de secuencia. Rebobina para verlo.";
            GameMenuStyles.DrawBody(new Rect(panel.x + 24, panel.y + panel.height * .69f, panel.width - 48, panel.height * .14f), caption);
            float button = (panel.width - 56) / 3;
            if (!rewound && GameMenuStyles.Button(new Rect(panel.x + 20, panel.yMax - 48, button, 32), "◀◀  REBOBINAR"))
                Rewind();
            if (GameMenuStyles.Button(new Rect(panel.x + 28 + button, panel.yMax - 48, button, 32), frames != null ? "VOLVER A LA PISTA" : "VER MIS TOMAS"))
                ToggleRawFootage();
            if (GameMenuStyles.Button(new Rect(panel.xMax - 20 - button, panel.yMax - 48, button, 32), "CERRAR"))
                Close();
        }

        private void ToggleRawFootage()
        {
            if (frames != null) { frames = null; return; }
            if (!viewer.TryGetComponent<CamcorderRecording>(out var recording) || !Directory.Exists(recording.Folder)) return;
            var files = Directory.GetFiles(recording.Folder, "*.jpg");
            if (files.Length == 0)
            {
                viewer.GetComponent<PlayerInventory>()?.ShowMessage("Aún no hay tomas de tu cámara.");
                return;
            }
            System.Array.Sort(files);
            frames = files;
            frameIndex = Mathf.Max(0, files.Length - Mathf.CeilToInt(8 * world.Config.Atmosphere.RecordingFramesPerSecond));
        }

        internal void Rewind()
        {
            frames = null;
            rewound = true;
            var cue = Resources.Load<AudioClip>("ArchiveAudio/" + TapeTrace.Sound(world.CurrentType.SoundProfile));
            if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
            if (cue) audioSource.PlayOneShot(cue);
            redraw = true;
            world.RequestTapeAction(2, viewer);
            if (world.ReadyToLeave) world.RequestTapeAction(5, viewer);
        }

        private void RenderFrame()
        {
            var profile = world.CurrentType.SoundProfile;
            var site = world.FindTapeSite(TapeTrace.Source(profile));
            if (!site) return;

            Vector3 focus = site.transform.position;
            var direction = focus - world.TapeView;
            if (direction.sqrMagnitude < .01f) direction = Vector3.forward;
            var camera = new GameObject("Fotograma de cinta").AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.SetPositionAndRotation(world.TapeView, Quaternion.LookRotation(direction));
            camera.fieldOfView = world.Config.CameraFieldOfView;
            camera.cullingMask &= ~LayerMask.GetMask("Ghost");
            var light = camera.gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.intensity = 2f;
            light.range = 7f;
            light.spotAngle = 67f;
            GameObject apparition = rewound ? TapeReplaySet.Create(profile, focus, direction) : null;
            if (!frame) frame = new RenderTexture(640, 360, 24);
            try
            {
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = frame });
            }
            finally
            {
                camera.gameObject.SetActive(false);
                Destroy(camera.gameObject);
                if (apparition)
                {
                    apparition.SetActive(false);
                    Destroy(apparition);
                }
            }
        }

        private void Close()
        {
            if (!viewer) return;
            var sanity = viewer.GetComponent<SanityController>();
            bool alive = sanity && !sanity.IsDead;
            if (movement) movement.enabled = alive && moveEnabled;
            if (look) look.enabled = alive && lookEnabled;
            if (interaction) interaction.enabled = alive && interactionEnabled;
            if (pauseMenu) pauseMenu.enabled = pauseEnabled;
            if (alive) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            if (audioSource) audioSource.Stop();
            frames = null;
            viewer = null;
        }

        private void OnDisable() => Close();
        private void OnDestroy()
        {
            if (playback) Destroy(playback);
            if (!frame) return;
            frame.Release();
            Destroy(frame);
        }
    }
}
