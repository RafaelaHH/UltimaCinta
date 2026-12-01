using UnityEngine;
using UltimaCinta.Data;
using UltimaCinta.Ghost;
using UnityEngine.SceneManagement;
namespace UltimaCinta.UI
{
    [DisallowMultipleComponent]
    public sealed class GameEndScreen : MonoBehaviour
    {
        [SerializeField] private NightClock nightClock;
        private string _message;
        private string _reason;
        private bool _visible;
        private bool _cursorReleased;
        public bool IsVisible => _visible;
        public void Configure(NightClock clock)
        {
            if (nightClock != null) nightClock.NightEnded -= OnNightEnded;
            nightClock = clock;
            if (isActiveAndEnabled && nightClock != null) nightClock.NightEnded += OnNightEnded;
        }
        private void OnEnable() { if (nightClock != null) nightClock.NightEnded += OnNightEnded; }
        private void OnDisable() { if (nightClock != null) nightClock.NightEnded -= OnNightEnded; }
        private void OnNightEnded(bool victory)
        {
            _visible = true;
            _message = victory ? "VICTORIA" : "DERROTA";
            _reason = victory ? "El fantasma fue expulsado." :
                (nightClock != null ? nightClock.IsEveryoneDead : AllPlayersDead())
                    ? "Todo el equipo ha muerto." : "Amaneció antes de completar el ritual.";
            var match = FindAnyObjectByType<GhostWorldController>();
            if (match && match.Possessed)
            {
                _message = victory != match.LocalHunter ? "VICTORIA" : "DERROTA";
                _reason = victory ? "El archivo salió de la mansión." : "El poseído se quedó con la cinta.";
                return;
            }
            if (victory && FindAnyObjectByType<GhostWorldController>() is GhostWorldController world && world.Seals == 3)
            {
                if (world.SaveCompletedChapter())
                    _reason += world.Chapter == 7 ? " Archivo completo: las ocho cintas están restauradas." :
                        $" Cinta {world.Chapter + 1}/8 restaurada. El próximo expediente queda guardado.";
                else _reason += $" Metraje guardado: {world.FootageLabel}. Puedes continuar esta cinta en otra partida.";
            }
            if (victory) UltimaCinta.Audio.PlayerAudioController.LocalInstance?.PlayMilestoneCue();

        }
        private static bool AllPlayersDead()
        {
            var players = FindObjectsByType<SanityController>();
            if (players.Length == 0) return false;
            foreach (var player in players) if (player != null && !player.IsDead) return false;
            return true;
        }
        private void OnGUI()
        {
            if (!_visible || PlayerDeathSequence.IsPlaying) return;
            if (!_cursorReleased)
            {
                _cursorReleased = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            GUI.color = new Color(GamePalette.Background.r, GamePalette.Background.g, GamePalette.Background.b, 0.94f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            var scale = GameMenuStyles.Scale;
            var width = Mathf.Min(Screen.width - 36f, 680f * scale);
            var height = Mathf.Min(Screen.height - 24f, 400f * scale);
            var panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GameMenuStyles.DrawPanel(panel);
            GameMenuStyles.DrawSubtitle(new Rect(panel.x + 28f * scale, panel.y + 30f * scale, panel.width - 56f * scale, 34f * scale), "REGISTRO DE INVESTIGACIÓN · CINTA CERRADA");
            GameMenuStyles.DrawTitle(new Rect(panel.x + 34f * scale, panel.y + 72f * scale, panel.width - 68f * scale, 76f * scale), _message);
            GameMenuStyles.DrawBody(new Rect(panel.x + 52f * scale, panel.y + 160f * scale, panel.width - 104f * scale, 68f * scale), _reason);
            GameMenuStyles.DrawBody(new Rect(panel.x + 52f * scale, panel.y + 236f * scale, panel.width - 104f * scale, 48f * scale),
                "La grabación termina aquí. El archivo se conserva para el siguiente equipo.");
            var buttonWidth = Mathf.Min(panel.width - 100f * scale, 360f * scale);
            if (GameMenuStyles.Button(new Rect(panel.center.x - buttonWidth * 0.5f, panel.yMax - 70f * scale,
                    buttonWidth, 46f * scale), "VOLVER AL MENÚ PRINCIPAL"))
            {
                var lobby = FindAnyObjectByType<NetworkLobbyController>();
                if (lobby != null) lobby.ReturnToTitle();
                else SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
            }
        }
    }
}
