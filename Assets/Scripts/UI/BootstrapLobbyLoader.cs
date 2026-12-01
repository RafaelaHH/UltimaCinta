using UltimaCinta.Audio;
using UltimaCinta.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UltimaCinta.UI
{
    [DisallowMultipleComponent]
    public sealed class BootstrapLobbyLoader : MonoBehaviour
    {
        [SerializeField] private GameConfig gameConfig;
        [SerializeField] private string lobbySceneName = "Lobby";
        private bool _showOptions;
        private AudioSource _uiAudio;
        [SerializeField, Min(1)] private float secondsPerShot = 4f;
        private readonly Texture2D[] shots = new Texture2D[3];
        private readonly string[] captions = {
            "San Telmo, 03:17. La camioneta de los primeros investigadores seguía afuera.",
            "Dejaron cinco lugares señalados en el diario. En cada uno habían usado un instrumento distinto.",
            "La última voz venía del piso de arriba. Alguien seguía meciendo la cuna."
        };
        private float introStart = -1;
        private int lastShot = -1;
        private bool intro = true;

        private void Awake()
        {
            var menuCamera = gameObject.AddComponent<Camera>();
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = Color.black;
            menuCamera.cullingMask = 0;
            gameObject.AddComponent<AudioListener>();
            if (gameConfig == null) gameConfig = Resources.Load<GameConfig>("GameConfig");
            GameSettingsStore.Apply(gameConfig);
            _uiAudio = gameObject.AddComponent<AudioSource>();
            _uiAudio.playOnAwake = false;
            _uiAudio.spatialBlend = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Start()
        {
            for (int i = 0; i < shots.Length; i++) shots[i] = Resources.Load<Texture2D>("Prologo/" + i);
            var arguments = System.Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length - 1; index++)
            {
                var create = string.Equals(arguments[index], "-ucCreateRoom", System.StringComparison.OrdinalIgnoreCase);
                var join = string.Equals(arguments[index], "-ucJoinRoom", System.StringComparison.OrdinalIgnoreCase);
                if ((!create && !join) || string.IsNullOrWhiteSpace(arguments[index + 1])) continue;
                SceneManager.LoadScene(lobbySceneName, LoadSceneMode.Single);
                return;
            }
        }

        private void OnGUI()
        {
            if (intro)
            {
                if (introStart < 0 && Event.current.type == EventType.Repaint) introStart = Time.unscaledTime;
                float elapsed = introStart < 0 ? 0 : Time.unscaledTime - introStart;
                int index = Mathf.FloorToInt(elapsed / secondsPerShot);
                if (index < shots.Length && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame != true)
                {
                    if (Event.current.type == EventType.Repaint && shots[index] && index != lastShot)
                    {
                        lastShot = index;
                        Debug.Log("[Prólogo] Plano " + (index+1) + " / " + shots.Length);
                    }
                    float zoom = 1f + .045f * Mathf.Repeat(elapsed / secondsPerShot, 1);
                    float w = Screen.width * zoom, h = Screen.height * .76f * zoom;
                    if (shots[index]) GUI.DrawTexture(new Rect((Screen.width-w)/2, (Screen.height-h)/2,w,h), shots[index], ScaleMode.ScaleAndCrop);
                    GameMenuStyles.DrawSubtitle(new Rect(28,12,Screen.width-56,40),"ARCHIVO SAN TELMO    /    CINTA 00" + (index+1));
                    GameMenuStyles.DrawBody(new Rect(28,Screen.height*.885f,Screen.width-195,Screen.height*.11f),captions[index]);
                    if (GUI.Button(new Rect(Screen.width-150,Screen.height-47,130,33),"Omitir [Esc]")) intro=false;
                    return;
                }
                intro = false;
            }
            GameMenuStyles.DrawBackdrop();
            var scale = GameMenuStyles.Scale;
            var width = Mathf.Min(Screen.width - 36f, 610f * scale);
            var height = Mathf.Min(Screen.height - 24f, 552f * scale);
            var panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GameMenuStyles.DrawPanel(panel);

            GameMenuStyles.DrawSubtitle(new Rect(panel.x + 32f * scale, panel.y + 26f * scale, panel.width - 64f * scale, 30f * scale), "ARCHIVO 01 · MANSIÓN SAN TELMO");
            GameMenuStyles.DrawTitle(new Rect(panel.x + 30f * scale, panel.y + 58f * scale, panel.width - 60f * scale, 70f * scale), "ÚLTIMA CINTA");
            GameMenuStyles.DrawBody(new Rect(panel.x + 46f * scale, panel.y + 128f * scale, panel.width - 92f * scale, 46f * scale),
                "La cinta sigue grabando después de que el equipo deja de responder.");
            GameMenuStyles.DrawRule(panel.x + 56f * scale, panel.y + 184f * scale, panel.width - 112f * scale);

            var buttonWidth = Mathf.Min(panel.width - 120f, 360f * scale);
            var buttonHeight = 48f * scale;
            var x = panel.center.x - buttonWidth * 0.5f;
            var y = panel.y + 214f * scale;
            if (_showOptions)
            {
                GameSettingsView.Draw(gameConfig, new Rect(panel.x + 54f * scale, y, panel.width - 108f * scale, 184f * scale));
                if (GameMenuStyles.Button(new Rect(x, panel.yMax - 72f * scale, buttonWidth, buttonHeight), "VOLVER"))
                {
                    PlayClick();
                    GameSettingsStore.Save();
                    _showOptions = false;
                }
                return;
            }

            if (GameMenuStyles.Button(new Rect(x, y, buttonWidth, buttonHeight), "JUGAR SOLO"))
            {
                PlayClick();
                GameSettingsStore.Save();
                SceneManager.LoadScene("Mansion_Generated", LoadSceneMode.Single);
            }
            y += buttonHeight + 12f * scale;
            if (GameMenuStyles.Button(new Rect(x, y, buttonWidth, buttonHeight), "JUGAR ONLINE"))
            {
                PlayClick();
                GameSettingsStore.Save();
                SceneManager.LoadScene(lobbySceneName, LoadSceneMode.Single);
            }
            y += buttonHeight + 12f * scale;
            if (GameMenuStyles.Button(new Rect(x, y, buttonWidth, buttonHeight), "OPCIONES"))
            {
                PlayClick();
                _showOptions = true;
            }
            y += buttonHeight + 12f * scale;
            if (GameMenuStyles.Button(new Rect(x, y, buttonWidth, buttonHeight), "SALIR"))
            {
                PlayClick();
                GameSettingsStore.Save();
                Application.Quit();
            }
            if (!string.IsNullOrEmpty(NetworkLobbyController.LastDisconnectMessage))
                GameMenuStyles.DrawBody(new Rect(panel.x + 46f * scale, panel.yMax - 81f * scale, panel.width - 92f * scale, 42f * scale),
                    NetworkLobbyController.LastDisconnectMessage);
            GameMenuStyles.DrawSubtitle(new Rect(panel.x + 36f * scale, panel.yMax - 38f * scale, panel.width - 72f * scale, 24f * scale),
                "UNA NOCHE PARA SOBREVIVIR");
        }

        private void PlayClick()
        {
            if (_uiAudio != null) _uiAudio.PlayOneShot(AudioCueLibrary.UiClick(), gameConfig != null ? gameConfig.Audio.UiVolume : 0.5f);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) GameSettingsStore.Save();
        }

        private void OnApplicationQuit() => GameSettingsStore.Save();
    }
}
