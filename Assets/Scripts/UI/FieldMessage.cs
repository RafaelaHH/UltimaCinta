using UnityEngine;

namespace UltimaCinta.UI
{
    internal static class FieldMessage
    {
        internal static void Draw(string text, float bottom)
        {
            if (string.IsNullOrEmpty(text)) return;
            var width = Mathf.Min(Screen.width * .9f, 680f);
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter,
                wordWrap = true, fontSize = Mathf.Clamp(Screen.height / 42, 15, 23), richText = false };
            style.normal.textColor = Color.white;
            var height = style.CalcHeight(new GUIContent(text), width - 24f) + 14f;
            var rect = new Rect((Screen.width - width) / 2f, bottom * Screen.height - height, width, height);
            var tint = GUI.color;
            var content = GUI.contentColor;
            GUI.color = new Color(.035f, .025f, .04f, .94f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = GUI.contentColor = Color.white;
            GUI.Label(new Rect(rect.x + 12, rect.y, width - 24, height), text, style);
            GUI.color = tint;
            GUI.contentColor = content;
        }
    }
}
