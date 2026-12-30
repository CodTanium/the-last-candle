using UnityEditor;
using UnityEditor.Build.Reporting;

namespace TypeO.EditorTools
{
    /// <summary>Makes the playable Windows game in dist (ignored by git, safe to rebuild).</summary>
    public static class Builder
    {
        public static string Result = "";
        [MenuItem("NewGame/Build Windows game")]
        public static void Windows()
        {
            // the project may be open through a junction: ng.sh writes the real folder here
            string to = System.IO.File.Exists("Temp/distpath.txt") ? System.IO.File.ReadAllText("Temp/distpath.txt").Trim() : "../../dist"; System.IO.Directory.CreateDirectory(to + "/TheLastCandle");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Game/Generated/Village.unity", "Assets/Game/Generated/Dungeon.unity", "Assets/Game/Generated/Dungeon2.unity", "Assets/Game/Generated/Fortress.unity", "Assets/Game/Generated/Jungle.unity", "Assets/Game/Generated/Submarine.unity" }, locationPathName = to + "/TheLastCandle/TheLastCandle.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.CompressWithLz4HC }); Result = $"{r.summary.result} {r.summary.totalSize / 1048576} MB errors {r.summary.totalErrors} in {r.summary.totalTime.TotalSeconds:F0}s"; UnityEngine.Debug.Log("BUILD " + Result);
        }
    }
}
