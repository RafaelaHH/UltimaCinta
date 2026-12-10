using UltimaCinta.Interaction;
using UltimaCinta.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UltimaCinta.UI
{
    [DisallowMultipleComponent]
    public sealed class VanTutorialGuide : MonoBehaviour
    {
        private bool dismissed;
        private NetworkPlayerAvatar _networkAvatar;
        private VanSupplyInteractable _van;
        private bool _isLocalPlayer;
        private bool _visible;

        private void Awake()
        {
            _networkAvatar = GetComponent<NetworkPlayerAvatar>();
        }

        private void Start()
        {
            if (_networkAvatar == null || !_networkAvatar.IsNetworkStarted) ConfigureRole(true);
            else ConfigureRole(_networkAvatar.IsLocalPlayer);
            if (_van == null) _van = FindAnyObjectByType<VanSupplyInteractable>();
        }

        private void Update()
        {
            if (!_isLocalPlayer || dismissed)
            {
                _visible = false;
                return;
            }
            if (_van == null) _van = FindAnyObjectByType<VanSupplyInteractable>();
            _visible = _van != null && _van.IsOccupant(gameObject);
            if (_visible && Keyboard.current?.enterKey.wasPressedThisFrame == true) Dismiss();
        }

        public void ConfigureRole(bool isLocalPlayer) => _isLocalPlayer = isLocalPlayer;

        private void OnGUI()
        {
            if (!_visible || !_isLocalPlayer) return;
            var scale = GameMenuStyles.Scale;
            var width = Mathf.Min(Screen.width - 32f, 760f * scale);
            var height = 458f * scale;
            var panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            GameMenuStyles.DrawPanel(panel);
            GameMenuStyles.DrawSubtitle(new Rect(panel.x + 32f * scale, panel.y + 22f * scale, panel.width - 64f * scale, 28f * scale), "GUÍA DE CAMPO · CAMIONETA");
            GameMenuStyles.DrawTitle(new Rect(panel.x + 30f * scale, panel.y + 50f * scale, panel.width - 60f * scale, 58f * scale), "ANTES DE ENTRAR");
            GameMenuStyles.DrawRule(panel.x + 38f * scale, panel.y + 116f * scale, panel.width - 76f * scale);

            var text = VanSupplyInteractable.FlashlightHint + "\n" +
                       "Después, apunta al monitor de la camioneta y pulsa E para leer el informe.\n\n" +
                       "WASD · Moverte    RATÓN · Mirar    SHIFT · Correr    C · Agacharte\n" +
                       "E · Interactuar    J · Diario    G · Soltar    1/2/3 · Elegir    Q · Usar\n" +
                       "N · Visión nocturna    RUEDA · Zoom    R · Grabar";
            GameMenuStyles.DrawBody(new Rect(panel.x + 50f * scale, panel.y + 136f * scale, panel.width - 100f * scale, 226f * scale), text);
            var buttonWidth = Mathf.Min(panel.width - 100f * scale, 300f * scale);
            if (GameMenuStyles.Button(new Rect(panel.center.x - buttonWidth * 0.5f, panel.yMax - 72f * scale,
                    buttonWidth, 44f * scale), "ENTENDIDO · ENTER")) Dismiss();
        }

        private void Dismiss()
        {
            dismissed = true;
            _visible = false;
        }
    }
}
