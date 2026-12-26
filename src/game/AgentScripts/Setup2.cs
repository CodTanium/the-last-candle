using UnityEditor; using UnityEngine; using System.Linq;
public static class Setup2 {
  public static string Yarn(){ const string p="Assets/Game/Dialogue/Game.yarnproject";
    global::Yarn.Unity.Editor.YarnEditorUtility.CreateYarnProject(p, new global::Yarn.Compiler.Project());
    AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
    var y=AssetDatabase.LoadAssetAtPath<global::Yarn.Unity.YarnProject>(p);
    return y==null ? "NO PROJECT" : "nodes="+string.Join(",", y.NodeNames); }
  public static string HostStart(){ if(!Application.isPlaying) return "NOT PLAYING";
    var g=new GameObject("MirrorTest"); g.SetActive(false);
    var t=g.AddComponent<kcp2k.KcpTransport>(); t.port=17777;
    var m=g.AddComponent<Mirror.NetworkManager>(); m.transport=t; m.autoCreatePlayer=false; m.offlineScene=""; m.onlineScene="";
    g.SetActive(true); m.StartHost(); return "host asked, playing="+Application.isPlaying; }
  public static string HostCheck(){ var r="server="+Mirror.NetworkServer.active+" client="+Mirror.NetworkClient.isConnected+" ready="+Mirror.NetworkClient.ready+" frame="+Time.frameCount;
    Mirror.NetworkManager.singleton.StopHost(); return r+" afterStop="+Mirror.NetworkServer.active; }
}
