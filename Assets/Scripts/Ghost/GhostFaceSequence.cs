using UnityEngine;

namespace UltimaCinta.Ghost
{
    internal static class GhostFaceSequence
    {
        internal static void Draw(GhostType ghost, float progress, bool nightVision)
        {
            if (!ghost) return;
            var sheet = ghost.FaceSheet;
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            var color = GUI.color;
            var depth = GUI.depth;
            GUI.depth = -200;
            GUI.color = nightVision ? new Color(.74f, 1f, .68f) : Color.white;
            if (sheet)
            {
                const int cols = 4, rows = 2;
                int index = Mathf.Clamp(Mathf.FloorToInt(progress * cols * rows), 0, cols * rows - 1);
                var frame = new Rect((index % cols) / (float)cols, (rows - 1 - index / cols) / (float)rows,
                    1f / cols, 1f / rows);
                float aspect = sheet.width * frame.width / (sheet.height * frame.height);
                float screenAspect = screen.width / screen.height;
                var size = new Vector2(frame.width * Mathf.Min(1f, screenAspect / aspect),
                    frame.height * Mathf.Min(1f, aspect / screenAspect));
                var uv = new Rect(frame.center - size * .5f, size);
                GUI.DrawTextureWithTexCoords(screen, sheet, uv, true);
            }
            else if (ghost.Portrait) GUI.DrawTexture(screen, ghost.Portrait, ScaleMode.ScaleAndCrop);
            GUI.color = color;
            GUI.depth = depth;
        }
    }
}
