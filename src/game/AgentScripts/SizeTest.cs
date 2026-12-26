using UnityEngine; using UnityEditor; using System.IO; using System.Collections.Generic; using TypeO; using TypeO.Core;
/// Every part of the screen small, normal and big (Settings, "Size of the screen parts"): pictures, saving, limits, no errors. Started by ng.sh sizes. ~20 s.
public static class SizeTest {
  static List<(float w,System.Action a)> _q; static float _next; static int _err; static string _o="",_first=""; static int _n; static PlayerController P=>PlayerController.Instance;
  static void Do(float w,System.Action a)=>_q.Add((w,a)); static void T(string n,bool ok,string x="")=>_o+=(ok?"ok ":"FAIL ")+n+" "+x+"\n";
  static void Log(string m,string s,LogType t){ if(t==LogType.Error||t==LogType.Exception) if(_err++==0) _first=m; }
  static void Shot(float w,string n)=>Do(w,()=>ScreenCapture.CaptureScreenshot($"Temp/shots/i_{_n++:00}_{n}.png"));
  static void All(float k){ for(int i=0;i<UiSize.Titles.Length;i++) UiSize.Set((UiSize.Part)i,k); }
  public static string Start(){ if(!Application.isPlaying||P==null||Village.Current==null||Time.timeSinceLevelLoad<2.5f) return "wait"; if(GameObject.Find("~SizeTest")!=null) return "sizes on"; new GameObject("~SizeTest"); Session.NoFiles=true; Directory.CreateDirectory("Temp/shots"); _q=new List<(float,System.Action)>(); _err=_n=0; _o=_first=""; Application.logMessageReceived+=Log; float s0=Settings.UiScale; var old=new float[UiSize.Titles.Length]; for(int i=0;i<old.Length;i++) old[i]=UiSize.Get((UiSize.Part)i); Hud.Help(false);
    Do(.1f,()=>{ T("every part has a title",UiSize.Titles.Length==System.Enum.GetValues(typeof(UiSize.Part)).Length); UiSize.Reset(); }); Shot(.4f,"normal");
    Do(.3f,()=>All(.6f)); Shot(.3f,"small"); Do(.3f,()=>All(1.6f)); Shot(.3f,"big"); Do(.3f,()=>All(UiSize.Max)); Shot(.3f,"max");
    Do(.3f,()=>{ UiSize.Set(UiSize.Part.Map,9f); T("never over the limit",UiSize.Get(UiSize.Part.Map)==UiSize.Max); UiSize.Set(UiSize.Part.Map,1.25f); UiSize.Set(UiSize.Part.Globes,.7f); UiSize.Save(); UiSize.Reset(); T("reset",UiSize.Get(UiSize.Part.Map)==1f&&Mathf.Approximately(Settings.UiScale,UiSize.Normal)); UiSize.Load(); T("kept after a restart",Mathf.Approximately(UiSize.Get(UiSize.Part.Map),1.25f)&&Mathf.Approximately(UiSize.Get(UiSize.Part.Globes),.7f)); UiSize.Reset(); });
    foreach(var k in new[]{.6f,1.6f}){ Do(.2f,()=>{ UiSize.Set(UiSize.Part.Windows,k); BackpackUi.Show(BackpackUi.Mode.Bag,"test"); }); Shot(.5f,"bag_"+k); Do(.2f,()=>BackpackUi.Hide()); }
    Do(.2f,()=>{ UiSize.Reset(); PauseMenu.Sizes(); T("page opens",PauseMenu.Sizing); }); Shot(.5f,"page"); Do(.2f,()=>All(1.5f)); Shot(.4f,"page_big"); Do(.2f,()=>{ PauseMenu.Flip(); T("page closes, time runs",!PauseMenu.Open&&Time.timeScale==1f); });
    Do(.3f,()=>{ for(int i=0;i<old.Length;i++) UiSize.Set((UiSize.Part)i,old[i]); Settings.UiScale=s0; UiSize.Save(); T("no errors",_err==0,_first); SessionState.SetString("sizes","done\n"+_o); Application.logMessageReceived-=Log; });
    SessionState.SetString("sizes","running"); _next=Time.unscaledTime; EditorApplication.update+=Tick; return "sizes on"; }
  static void Tick(){ if(!Application.isPlaying||_q.Count==0){ EditorApplication.update-=Tick; return; } if(Time.unscaledTime<_next+_q[0].w) return; _next=Time.unscaledTime; var a=_q[0].a; _q.RemoveAt(0); try{ a(); }catch(System.Exception x){ if(_err++==0) _first=x.Message+" "+x.StackTrace.Split('\n')[0]; } }
  public static string Result()=>SessionState.GetString("sizes","none");
}
