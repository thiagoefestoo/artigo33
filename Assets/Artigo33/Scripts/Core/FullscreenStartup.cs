using UnityEngine;

namespace Artigo33
{
    /// <summary>Applies the project-wide native borderless fullscreen default before the first scene.</summary>
    internal static class FullscreenStartup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void ApplyNativeFullscreen()
        {
            // ProjectSettings uses native resolution. Ignore old windowed preferences here;
            // the in-session Video settings remain free to change display mode afterwards.
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            Screen.fullScreen = true;
        }
    }
}
