using System.IO;
using TypeO.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TypeO
{
    /// <summary>
    /// Save / load (F6 / F9) and carrying the character between scenes (arena -> dungeon -> back).
    /// File: persistentDataPath/save.txt (+ .bak). Format, checksum and backup fallback live in Core (SaveData).
    /// </summary>
    public static class Session
    {
        /// <summary>Character snapshot waiting for the next scene's player (null = fresh character).</summary>
        public static SaveData Carry;
        public static int DungeonSeed = 1;
        /// <summary>The hero's own floor while a portal of the candle leads to another one (0 = no detour). Back in the village it counts again.</summary>
        public static int Detour;
        static int Number(SaveData d, string key, int none) { foreach (var l in d.Pack) if (l.StartsWith(key) && int.TryParse(l.Substring(2), out var n)) return n; return none; }
        public static int DetourOf(SaveData d) => Number(d, "r|", 0);
        public static string ReturnScene = "World";
        public static string SavePath => Path.Combine(Application.persistentDataPath, "save.txt");

        /// <summary>Tests set this, so they never write over the owner's save.</summary>
        public static bool NoFiles;
        public static int DepthOf(SaveData d) { foreach (var l in d.Pack) if (l.StartsWith("d|") && int.TryParse(l.Substring(2), out var n)) return Mathf.Max(1, n); return 1; }
        public static bool Save()
        {
            if (NoFiles) return false;
            var pc = PlayerController.Instance; if (pc == null) return false;
            try { SaveData.WriteFile(SavePath, pc.ToSave(SceneManager.GetActiveScene().name)); Hud.Toast("Game saved."); return true; }
            catch (System.Exception e) { Debug.LogWarning("[game] save failed: " + e.Message); Hud.Toast("Save failed!"); return false; }
        }

        public static bool Load()
        {
            var pc = PlayerController.Instance; if (pc == null) return false;
            var d = SaveData.ReadFile(SavePath, out var src, out var err);
            if (d == null) { Hud.Toast("No valid save" + (err != "" ? $" ({err})" : "")); return false; }
            if (DungeonRun.Current != null || Village.Current != null || Fortress.Current != null || Outland.Current != null) { Carry = d; SceneManager.LoadScene(d.Map is "Village" or "Fortress" or "Jungle" or "Submarine" ? d.Map : "Dungeon"); return true; }   // the saved floor may be another one
            pc.ApplySave(d);
            Hud.Toast(src == "backup" ? "Save was damaged: loaded the backup." : "Game loaded.");
            return true;
        }

        /// <summary>Change scene and keep the character.</summary>
        public static void Travel(string scene)
        {
            var pc = PlayerController.Instance;
            if (pc != null) Carry = pc.ToSave(scene);
            if (scene == "Dungeon") ReturnScene = SceneManager.GetActiveScene().name;   // the exit portal brings you back here
            if (pc != null && !NoFiles) try { SaveData.WriteFile(SavePath, Carry); } catch (System.Exception e) { Debug.LogWarning("[game] autosave failed: " + e.Message); }
            SceneManager.LoadScene(scene.StartsWith("Dungeon") ? Realm.Scene : scene);
        }
    }
}
