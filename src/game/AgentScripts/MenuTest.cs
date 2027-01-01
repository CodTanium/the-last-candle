using UnityEditor; using UnityEngine; using System.Collections.Generic; using System.Linq; using TypeO;
/// The Escape menu: opens, stops time, every page is drawn, signs exist, no errors. Pictures me_*.png. t.sh MenuTest 30
public static class MenuTest {
  static IEnumerator<float> _r; static float _next; static string _o=""; static int _err; static string _first="";
  static void T(string n,bool ok,string x="")=>_o+=$"{(ok?"ok ":"FAIL ")}{n} {x}\n"; static void Shot(string n)=>ScreenCapture.CaptureScreenshot($"Temp/shots/me_{n}.png",1);
  static void Log(string m,string s,LogType t){ if(t==LogType.Error||t==LogType.Exception) if(_err++==0) _first=m+" "+string.Join(" ",s.Split('\n').Take(3)); }
  public static string Go(){ if(!Application.isPlaying||PlayerController.Instance==null) return "wait"; if(GameObject.Find("~Menu")!=null) return " on"; new GameObject("~Menu"); Session.NoFiles=true; _o="";_err=0;_first=""; Application.logMessageReceived+=Log; _r=Run(); _next=Time.unscaledTime+1; EditorApplication.update+=Tick; SessionState.SetString("menu","running"); return " on"; }
  static void Tick(){ if(!Application.isPlaying){ EditorApplication.update-=Tick; return; } if(Time.unscaledTime<_next) return; try{ if(_r.MoveNext()){ _next=Time.unscaledTime+_r.Current; return; } }catch(System.Exception x){ _o+="FAIL "+x+"\n"; } EditorApplication.update-=Tick; Application.logMessageReceived-=Log; SessionState.SetString("menu",$"done errors {_err} {_first}\n"+_o); }
  static void Set(string f,object v){ var p=Object.FindFirstObjectByType<PauseMenu>(); typeof(PauseMenu).GetField(f,(System.Reflection.BindingFlags)60).SetValue(p,v); }
  static Vector2 At(float x,float y){ float s=Mathf.Min(Screen.width/1600f,Screen.height/900f); return new Vector2((Screen.width-1600*s)/2+x*s,(Screen.height-900*s)/2+y*s); }
  static IEnumerator<float> Run(){ PlayerController.Instance.Bag.Ashes+=1234; PlayerController.Instance.Progress.AddXp(900);
    PauseMenu.Flip(); T("time stops",Time.timeScale==0&&PauseMenu.Open); T("hero page",PauseMenu.Hero); yield return .08f; Shot("in"); yield return .8f; Pad.Fake=At(250,395); yield return .6f; Shot("front"); yield return .4f; Pad.Fake=null;
    float t=Time.realtimeSinceStartup; int f=Time.frameCount; yield return 1f; T("fps",(Time.frameCount-f)/(Time.realtimeSinceStartup-t)>50,((Time.frameCount-f)/(Time.realtimeSinceStartup-t)).ToString("0"));
    Set("_settings",true); Set("_pageAt",Time.unscaledTime); yield return .7f; Shot("settings"); yield return .4f; Set("_settings",false); Set("_friends",true); yield return .5f; Shot("friends"); yield return .3f; Set("_friends",false); PauseMenu.Sizes(); yield return .4f; T("sizes",PauseMenu.Sizing); PauseMenu.Flip(); T("time runs",Time.timeScale==1&&!PauseMenu.Open); }
  public static string Read()=>SessionState.GetString("menu","none");
}
