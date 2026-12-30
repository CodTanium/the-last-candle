using UnityEditor;
using UnityEditor.Build.Reporting;

namespace TypeO.EditorTools
{
    /// <summary>Makes the playable Windows game in dist (ignored by git, safe to rebuild).</summary>
    public static class Builder
    {
        public static string Result = "";
        /// <summary>Every map of the project: the list of the project itself plus every scene in Generated, so a new map can never be forgotten.</summary>
        public static string[] Scenes()
        {
            var l = new System.Collections.Generic.List<string>(); foreach (var e in EditorBuildSettings.scenes) if (e.enabled && System.IO.File.Exists(e.path)) l.Add(e.path);
            foreach (var m in Guide.Maps) { var p = "Assets/Game/Generated/" + m + ".unity"; if (!System.IO.File.Exists(p)) throw new System.Exception("map without a scene: " + m); if (!l.Contains(p)) l.Add(p); } return l.ToArray();
        }
        /// <summary>A development build in dist/Trace, only to write the list of graphics states: TheLastCandle.exe -trace FILE (Runtime/Ready.cs, docs/SPEED.md).</summary>
        public static void Trace()
        {
            string to = System.IO.File.Exists("Temp/distpath.txt") ? System.IO.File.ReadAllText("Temp/distpath.txt").Trim() : "../../dist"; to += "/Trace"; System.IO.Directory.CreateDirectory(to);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes(), locationPathName = to + "/TheLastCandle.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.CompressWithLz4 | BuildOptions.Development }); Result = $"{r.summary.result} trace MB {r.summary.totalSize / 1048576} errors {r.summary.totalErrors}";
        }
        [MenuItem("NewGame/Build Windows game")]
        public static void Windows()
        {
            // the project may be open through a junction: ng.sh writes the real folder here
            string to = System.IO.File.Exists("Temp/distpath.txt") ? System.IO.File.ReadAllText("Temp/distpath.txt").Trim() : "../../dist"; System.IO.Directory.CreateDirectory(to + "/TheLastCandle");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes(), locationPathName = to + "/TheLastCandle/TheLastCandle.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.CompressWithLz4HC }); Result = $"{r.summary.result} {r.summary.totalSize / 1048576} MB errors {r.summary.totalErrors} in {r.summary.totalTime.TotalSeconds:F0}s"; UnityEngine.Debug.Log("BUILD " + Result);
        }
    }
}
