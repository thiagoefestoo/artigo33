using UnityEngine;

namespace Artigo33
{
    public static class LevelSystem
    {
        public static float Fill(ProgressionData state) =>
            state.xpToNextLevel > 0 ? Mathf.Clamp01((float)state.currentXp / state.xpToNextLevel) : 0f;
    }
}
