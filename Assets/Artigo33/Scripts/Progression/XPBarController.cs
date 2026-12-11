using UnityEngine;

namespace Artigo33
{
    public static class XPBarController
    {
        public static void Draw(ProgressionData state)
        {
            var area = GUILayoutUtility.GetRect(240, 24);
            GUI.Box(area, GUIContent.none);
            var filled = new Rect(area.x, area.y, area.width * LevelSystem.Fill(state), area.height);
            var previous = GUI.color;
            GUI.color = new Color(0.4f, 0.8f, 1f);
            GUI.DrawTexture(filled, Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(area, $"  XP {state.currentXp:N0} / {state.xpToNextLevel:N0}");
        }
    }
}
