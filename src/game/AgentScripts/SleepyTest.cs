using UnityEditor; using UnityEngine; using System.Collections.Generic; using System.Linq; using TypeO;
/// Log in at a server that sleeps like a free host (503, then no answer for 20 s): the game waits, says so, and gets in. Going away in the middle leaves nothing behind. Started by tools/test-sleepy.sh
public static class SleepyTest {
  static IEnumerator<float> _r; static float _next; static string _o=""; static int _err; static string _first="";
  static void T(string n,bool ok,string x="")=>_o+=$"{(ok?"ok ":"FAIL ")}{n} {x}\n";
  static void Log(string m,string s,LogType t){ if(t==LogType.Error||t==LogType.Exception) if(_err++==0) _first=m; }
  public static string Go(){ if(!Application.isPlaying||PlayerController.Instance==null) return "wait"; if(GameObject.Find("~Sl")!=null) return " on"; new GameObject("~Sl"); Session.NoFiles=true; _o="";_err=0;_first=""; Application.logMessageReceived+=Log; _r=Run(); _next=Time.unscaledTime+1; EditorApplication.update+=Tick; SessionState.SetString("sleepy","running"); return " on"; }
  static void Tick(){ if(!Application.isPlaying){ EditorApplication.update-=Tick; return; } if(Time.unscaledTime<_next) return; try{ if(_r.MoveNext()){ _next=Time.unscaledTime+_r.Current; return; } }catch(System.Exception x){ _o+="FAIL "+x+"\n"; } EditorApplication.update-=Tick; Application.logMessageReceived-=Log; Online.Leave(); SessionState.SetString("sleepy",$"done errors {_err} {_first}\n"+_o); }
  static IEnumerator<float> Run(){ var name0=PlayerPrefs.GetString("online_name",""); var srv0=PlayerPrefs.GetString("online_server","");
    float t=Time.unscaledTime; Online.Server="http://localhost:8097"; Online.Enter("TestRuna","a long sentence"); yield return 4f; T("4 s: still quiet",Online.Busy,Online.Word); Online.Leave(); yield return .3f; T("went away: free again",!Online.Busy&&Online.Word=="",Online.Word);
    Online.Enter("TestRuna","a long sentence"); yield return 7.5f; T("the player is told",Online.Busy&&Online.Word.Contains("waking up"),Online.Word); while(Online.Busy&&Time.unscaledTime-t<70) yield return .2f; float s=Time.unscaledTime-t; T("in after the sleep",Online.In_&&s>19f,$"{s:0.0} s: {Online.Word}");
    yield return 2f; T("only one login is left",Online.In_&&Online.Account=="TestRuna"); PlayerPrefs.SetString("online_name",name0); if(srv0=="") PlayerPrefs.DeleteKey("online_server"); else PlayerPrefs.SetString("online_server",srv0); }
  public static string Read(int n=0)=>SessionState.GetString("sleepy","none");
}
