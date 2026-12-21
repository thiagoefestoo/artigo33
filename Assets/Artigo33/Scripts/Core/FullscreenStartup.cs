using UnityEngine;

namespace Artigo33
{
    /// <summary>Applies the project-wide native borderless fullscreen default before the first scene.</summary>
    internal static class FullscreenStartup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void ApplyNativeFullscreen()
        {
            // Explicitly request the active display's native pixel dimensions before the
            // first scene. FullScreenWindow alone can otherwise keep a stale player size.
            // Ignore old windowed preferences here; in-session Video settings may still
            // change display mode after startup.
            var display = Display.main;
            int width = display != null ? display.systemWidth : 0;
            int height = display != null ? display.systemHeight : 0;
            var nativeResolution = Screen.currentResolution;
            if (width <= 0 || height <= 0)
            {
                width = nativeResolution.width;
                height = nativeResolution.height;
            }

            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            if (width > 0 && height > 0)
                Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow,
                    nativeResolution.refreshRateRatio);
            else
                Screen.fullScreen = true;
        }
    }
}
