using TypeO; using UnityEditor; using UnityEngine;
/// <summary>Walks (no teleport) from the road up the ten temple steps to the door and down again.  run StepTest StepTest.Start, then StepTest.Read</summary>
public static class StepTest {
  static int _s; static float _at; static readonly Vector3[] To={new Vector3(-10,1.85f,36),new Vector3(-10,0,26)};
  public static string Start(){ var p=PlayerController.Instance; if(!Application.isPlaying||p==null||Village.Current==null||Time.timeSinceLevelLoad<2.5f) return "wait"; Session.NoFiles=true; Hud.Help(false); p.Teleport(To[1]); _s=-1; _at=Time.time+1f; SessionState.SetString("steps","running"); EditorApplication.update+=Tick; return "steps on"; }
  static void Tick(){ if(!Application.isPlaying){ EditorApplication.update-=Tick; return; } if(Time.time<_at) return; var p=PlayerController.Instance; if(_s<0){ _s=0; p.SetMoveTarget(To[0]); _at=Time.time+.1f; _end=Time.time+12; return; }
    if((p.transform.position-To[_s]).magnitude<1.1f){ _o+=(_s==0?"up ok ":"down ok ")+p.transform.position+" "; if(++_s>=2){ Done("ok"); return; } p.SetMoveTarget(To[_s]); _end=Time.time+12; } else if(Time.time>_end) Done("FAIL at "+p.transform.position+(_s==0?" going up":" going down")); }
  static float _end; static string _o=""; static void Done(string r){ EditorApplication.update-=Tick; SessionState.SetString("steps",r+" | "+_o); _o=""; }
  public static string Read()=>SessionState.GetString("steps","none");
}
