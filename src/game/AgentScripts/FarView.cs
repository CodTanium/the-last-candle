using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEngine; using TypeO;
/// <summary>What the player sees behind the train station: four places, day, dusk, night.  t.sh FarView 30 Village -> Temp/shots/far_*.png</summary>
public static class FarView { static IEnumerator<float> _r; static float _t; static string _l="";
  public static string Go(){ if(PlayerController.Instance==null||Time.timeSinceLevelLoad<2.5f) return "wait"; Session.NoFiles=true; Hud.Help(false); _l=""; _r=Run(); EditorApplication.update+=Tick; SessionState.SetString("far","running"); return "far on"; }
  static void Tick(){ if(Time.realtimeSinceStartup<_t) return; bool m=false; try{ m=Application.isPlaying&&_r.MoveNext(); }catch(System.Exception e){ _l+=e; } if(!m){ EditorApplication.update-=Tick; SessionState.SetString("far","done "+_l); return; } _t=Time.realtimeSinceStartup+_r.Current; }
  public static string Read(int n=0)=>SessionState.GetString("far",""); static Vector3 P(float x,float z)=>Quaternion.Euler(0,45,0)*new Vector3(x,0,z);
  static IEnumerator<float> Run(){ var pc=PlayerController.Instance; pc.Actor.Health.InvulnerableTime=999;
    foreach(var (n,x,z) in new[]{("platform",26f,54f),("court",44f,30f)}) { pc.Teleport(P(x,z)); yield return 2.2f; CameraRig.Snap(); foreach(var (w,h) in new[]{("day",14f),("dusk",18.7f),("night",23f)}){ Ambience.Set(h,Ambience.Sky.Clear,true); yield return .7f; ScreenCapture.CaptureScreenshot($"Temp/shots/far_{n}_{w}.png",1); yield return .35f; } var c=Camera.main; _l+=$"{n}: cam {c.transform.position} pitch {c.transform.eulerAngles.x:0} fov {c.fieldOfView:0}\n"; } }
}
