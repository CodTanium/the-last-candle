using UnityEngine; using UnityEditor; using System.IO; using System.Collections.Generic; using TypeO; using S=TypeO.Ambience.Sky;
/// Pictures of the village at different hours and weathers, and checks of the neon and the weather. Called every 2 s by ng.sh air. ~35 s.
public static class AirTest {
  static List<(float w,System.Action a)> _q; static float _next; static int _n,_err; static string _o="",_first=""; static PlayerController P=>PlayerController.Instance;
  static void Do(float w,System.Action a)=>_q.Add((w,a)); static void T(string n,bool ok,string x="")=>_o+=(ok?"ok ":"FAIL ")+n+" "+x+"\n";
  static void Log(string m,string s,LogType t){ if(t==LogType.Error||t==LogType.Exception) if(_err++==0) _first=m+" "+s.Split('\n')[0]; }
  static void At(string n,float hour,S sky,float x,float z,System.Action more=null,float wait=2.4f){ Do(.15f,()=>{ Ambience.Set(hour,sky,true); P.Teleport(new Vector3(x,0,z)); }); Do(wait,()=>{ more?.Invoke(); ScreenCapture.CaptureScreenshot($"Temp/shots/a_{_n++:00}_{n}.png",2); }); }
  public static string Start(){ if(!Application.isPlaying||P==null||Ambience.Current==null||Time.timeSinceLevelLoad<2.5f) return "wait"; if(GameObject.Find("~AirTest")!=null) return "air on"; new GameObject("~AirTest"); Session.NoFiles=true; Directory.CreateDirectory("Temp/shots"); _q=new List<(float,System.Action)>(); _n=_err=0; _o=_first=""; Application.logMessageReceived+=Log; Hud.Help(false); var A=Ambience.Current;
    At("day",12,S.Clear,-5.5f,-8); At("sunset",18.5f,S.Clear,10,-7.5f); At("night_square",22,S.Clear,-5.5f,-8,()=>{ T("night is dark",A.Night>.99f,A.Night.ToString("F2")); T("signs",Ambience.Signs==7,Ambience.Signs+""); T("fire bowls",Ambience.Crystals>10,Ambience.Crystals+""); }); At("night_market",22.5f,S.Clear,10,-7.5f); At("night_gates",23,S.Clear,27,6); At("aurora",23.5f,S.Clear,28,28,null,3.5f);
    At("rain_night",22,S.Rain,3,-9,()=>T("rain falls",Weather.Current==Weather.Kind.Rain&&Weather.LiveParticles>100,Weather.LiveParticles+""),8f); At("storm_day",15,S.Storm,-9,15,null,3f); At("mist",7,S.Mist,-19,-6,null,4f); At("snow",11,S.Snow,4,-23,()=>T("snow falls",Weather.Current==Weather.Kind.Snow&&Weather.LiveParticles>100,Weather.LiveParticles+""),8f); At("snow_night",21.5f,S.Snow,12,3,null,3f);
    Do(.6f,()=>{ Ambience.Set(18.1f,S.Clear,false); T("no errors",_err==0,_first); SessionState.SetString("air","done\n"+_o); Application.logMessageReceived-=Log; });
    SessionState.SetString("air","running"); _next=Time.unscaledTime; EditorApplication.update+=Tick; return "air on"; }
  static void Tick(){ if(!Application.isPlaying||_q.Count==0){ EditorApplication.update-=Tick; return; } if(Time.unscaledTime<_next+_q[0].w) return; _next=Time.unscaledTime; var a=_q[0].a; _q.RemoveAt(0); try{ a(); }catch(System.Exception x){ if(_err++==0) _first=x.Message+" "+x.StackTrace.Split('\n')[0]; } }
  public static string Result()=>SessionState.GetString("air","none");
}
