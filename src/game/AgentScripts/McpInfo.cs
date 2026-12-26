using UnityEditor;
public static class McpInfo { public static string Run(){ string r="";
 foreach(var k in new[]{"MCPForUnity.UseHttpTransport","MCPForUnity.TelemetryDisabled","MCPForUnity.AutoStartOnLoad","MCPForUnity.ResumeStdioAfterReload","MCPForUnity.SetupCompleted"}) r+=k+" has="+EditorPrefs.HasKey(k)+" val="+EditorPrefs.GetBool(k,false)+"\n";
 return r + "windows: " + string.Join(", ", System.Linq.Enumerable.Select(UnityEngine.Resources.FindObjectsOfTypeAll<EditorWindow>(), w=>w.titleContent.text)); } }
