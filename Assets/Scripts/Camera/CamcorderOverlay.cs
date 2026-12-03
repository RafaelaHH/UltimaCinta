using UnityEngine;
namespace UltimaCinta.CameraSystem
{
    [DisallowMultipleComponent]
    public sealed class CamcorderOverlay : MonoBehaviour
    {
        [SerializeField] private CameraResourceController resources;
        private void Awake() { if (resources == null) resources = GetComponent<CameraResourceController>(); }
        private void OnGUI()
        {
            if (resources != null && resources.IsPowered && resources.NightVisionEnabled)
            {
                GUI.color = new Color(0.2f, 1f, 0.3f, 0.22f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            if (resources == null) return;
            if (!resources.IsPowered)
            {
                GUI.color = new Color(1f, .73f, .44f);
                GUI.Label(new Rect(24, 39, 420, 27), resources.BatteryDepleted ? "SIN PILA · Equipa una batería y pulsa Q" :
                    resources.TapeNormalized <= 0 ? "SIN CINTA · Equipa una cinta y pulsa Q" : "CÁMARA APAGADA");
                GUI.color = Color.white;
                GUI.Label(new Rect(24, 67, 260, 24), $"BATERÍA {resources.BatteryNormalized:P0}   /   CINTA {resources.TapeNormalized:P0}");
                return;
            }
            GUI.color = Color.white;
            if (resources.IsRecording)
            {
                GUI.color = new Color(1f, 0.15f, 0.12f);
                GUI.Label(new Rect(24, 20, 180, 28), "● REC  [R] Detener");
            }
            else GUI.Label(new Rect(24, 20, 180, 28), "[R] Grabar");
            GUI.color = Color.white;
            GUI.Label(new Rect(24, 52, 280, 24), RecordingTime());
            GUI.Label(new Rect(24, 78, 220, 24), $"BATTERY {resources.BatteryNormalized * 100f:0}%");
            GUI.Label(new Rect(24, 102, 220, 24), $"TAPE {resources.TapeNormalized * 100f:0}%");
            GUI.Label(new Rect(24, 126, 220, 24), resources.NightVisionEnabled ? "NIGHT VISION ON" : "NIGHT VISION OFF [N]");
            if (resources.BatteryNormalized < resources.WarningThreshold || resources.TapeNormalized < resources.WarningThreshold) GUI.Label(new Rect(24, 154, 300, 24), "LOW RESOURCE");
        }
        private string RecordingTime() { var elapsed = System.TimeSpan.FromSeconds(resources.RecordedTime); return $"TAPE {elapsed:hh\\:mm\\:ss}"; }
    }
}
