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
