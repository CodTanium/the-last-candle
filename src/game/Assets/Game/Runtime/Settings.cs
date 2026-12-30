using UnityEngine;
using UnityEngine.InputSystem;

namespace TypeO
{
    /// <summary>Player settings (guide 26.2 + 27), stored in PlayerPrefs and applied at start and on every change.</summary>
    public static class Settings
    {
        public static bool Fullscreen, VSync = true, ScreenShake = true, DamageNumbers = true;
        /// <summary>Off (normal): things on the floor are picked up with a click. On: they fly to the hero.</summary>
        public static bool AutoLoot;
        public static int Hard = 1; public static readonly string[] HardNames = { "Pilgrim", "Warden", "Martyr", "Nightmare" };
        /// <summary>0 fast, 1 high, 2 ultra (Picture.cs), and how much the picture is sharpened.</summary>
        public static int Picture = 2; public static float Sharp = 0.6f, Blur = 0.5f;
        public static int FpsCap = 120;          // 0 = unlimited
        public static float Volume = 0.8f, Music = 0.8f, UiScale = 0.8f, WeatherAmount = 1f, Zoom = 1f;   // Zoom: camera distance factor (mouse wheel)   // weather 0 = off (slow PCs)
        static bool _loaded;

        public static void Load()
        {
            if (_loaded) return; _loaded = true;
            Fullscreen = PlayerPrefs.GetInt("fullscreen2", 1) == 1; Picture = Mathf.Clamp(PlayerPrefs.GetInt("picture", TypeO.Picture.Best), 0, 2); Sharp = Mathf.Clamp01(PlayerPrefs.GetFloat("sharp", 0.6f)); Blur = Mathf.Clamp01(PlayerPrefs.GetFloat("blur", 0.5f)); VSync = PlayerPrefs.GetInt("vsync", 1) == 1;
            ScreenShake = PlayerPrefs.GetInt("shake", 1) == 1; DamageNumbers = PlayerPrefs.GetInt("dmgnums", 1) == 1; AutoLoot = PlayerPrefs.GetInt("autoloot", 0) == 1;
            FpsCap = PlayerPrefs.GetInt("fpscap", 120); Hard = Mathf.Clamp(PlayerPrefs.GetInt("hard", 1), 0, 3); Volume = PlayerPrefs.GetFloat("volume", 0.8f); Music = PlayerPrefs.GetFloat("music", 0.8f); UiScale = PlayerPrefs.GetFloat("uiscale2", 0.8f); Zoom = PlayerPrefs.GetFloat("zoom", 1f); WeatherAmount = PlayerPrefs.GetFloat("weather", 1f); UiSize.Load();
            Apply();
        }

        public static void Apply()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FpsCap <= 0 ? -1 : FpsCap;
            Sfx.Volume = Volume; AudioListener.volume = 1f;
            Window(); TypeO.Picture.Set(Picture);
            PlayerPrefs.SetInt("fullscreen2", Fullscreen ? 1 : 0); PlayerPrefs.SetInt("picture", Picture); PlayerPrefs.SetFloat("sharp", Sharp); PlayerPrefs.SetFloat("blur", Blur); PlayerPrefs.SetInt("vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt("shake", ScreenShake ? 1 : 0); PlayerPrefs.SetInt("dmgnums", DamageNumbers ? 1 : 0);
            PlayerPrefs.SetInt("fpscap", FpsCap); if (!Session.NoFiles) PlayerPrefs.SetInt("autoloot", AutoLoot ? 1 : 0); PlayerPrefs.SetInt("hard", Hard); PlayerPrefs.SetFloat("volume", Volume); PlayerPrefs.SetFloat("music", Music); PlayerPrefs.SetFloat("uiscale2", UiScale); PlayerPrefs.SetFloat("zoom", Zoom); PlayerPrefs.SetFloat("weather", WeatherAmount); UiSize.Save();
            PlayerPrefs.Save();
        }

        static int _shown = -1;
        /// <summary>Full screen in the size of the monitor (1920 x 1080 or more), else a Full HD window, or a smaller one when the monitor is not larger than that.</summary>
        static void Window()
        {
            if (Application.isEditor || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-screen-width") >= 0) return; int now = Fullscreen ? 1 : 0; if (_shown == now) return; _shown = now;
            var m = Screen.mainWindowDisplayInfo; int w = Mathf.Max(1280, m.width), h = Mathf.Max(720, m.height); if (Fullscreen) Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow); else if (w > 1920 && h > 1080) Screen.SetResolution(1920, 1080, FullScreenMode.Windowed); else Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
        }
    }
}
