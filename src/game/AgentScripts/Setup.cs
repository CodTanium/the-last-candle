using UnityEditor; using UnityEngine; using System.Linq;
public static class Setup {
  public static string Mcp(){ const string k="MCPForUnity.UseHttpTransport";
    var old="had="+EditorPrefs.HasKey(k)+" old="+EditorPrefs.GetBool(k,true);
    MCPForUnity.Editor.Services.EditorConfigurationCache.Instance.SetUseHttpTransport(false);
    MCPForUnity.Editor.Services.Transport.Transports.StdioBridgeHost.StartAutoConnect();
    return old+" now="+EditorPrefs.GetBool(k,true)+" running="+MCPForUnity.Editor.Services.Transport.Transports.StdioBridgeHost.IsRunning+" port="+MCPForUnity.Editor.Services.Transport.Transports.StdioBridgeHost.GetCurrentPort()+" telemetryOff="+EditorPrefs.GetBool("MCPForUnity.TelemetryDisabled",false); }
  public static string Yarn(){ const string p="Assets/Game/Dialogue/Game.yarnproject";
    if(!System.IO.File.Exists(p)) global::Yarn.Unity.Editor.YarnEditorUtility.CreateYarnAsset(p);
    AssetDatabase.Refresh(); AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
    var y=AssetDatabase.LoadAssetAtPath<global::Yarn.Unity.YarnProject>(p);
    return y==null ? "NO PROJECT" : "nodes="+string.Join(",", y.NodeNames); }
}
