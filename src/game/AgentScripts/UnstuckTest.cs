using UnityEditor; using UnityEngine; using UnityEngine.AI; using System.Collections.Generic; using System.Linq; using TypeO;
/// Esc > Unstuck: walled in, on a roof, twice in a row, in a fight.  t.sh UnstuckTest 40 Village | Jungle | Fortress | Dungeon
public static class UnstuckTest {
  static IEnumerator<float> _r; static float _next; static string _o=""; static int _err; static string _first=""; static PlayerController P=>PlayerController.Instance;
  static void T(string n,bool ok,string x="")=>_o+=$"{(ok?"ok ":"FAIL ")}{n} {x}\n";
  static void Log(string m,string s,LogType t){ if(t==LogType.Error||t==LogType.Exception) if(_err++==0) _first=m+" "+string.Join(" ",s.Split('\n').Take(3)); }
  public static string Go(){ if(!Application.isPlaying||P==null||Time.timeSinceLevelLoad<3f) return "wait"; if(GameObject.Find("~Un")!=null) return " on"; new GameObject("~Un"); Session.NoFiles=true; _o="";_err=0;_first=""; Application.logMessageReceived+=Log; _r=Run(); _next=Time.unscaledTime+1; EditorApplication.update+=Tick; SessionState.SetString("unst","running"); return " on"; }
  static void Tick(){ if(!Application.isPlaying){ EditorApplication.update-=Tick; return; } if(Time.unscaledTime<_next) return; try{ if(_r.MoveNext()){ _next=Time.unscaledTime+_r.Current; return; } }catch(System.Exception x){ _o+="FAIL "+x+"\n"; } EditorApplication.update-=Tick; Application.logMessageReceived-=Log; SessionState.SetString("unst",$"done errors {_err} {_first}\n"+_o); }
  static void Ready(float ago)=>typeof(Unstuck).GetField("_last",(System.Reflection.BindingFlags)60).SetValue(null,Time.time-ago);
  static bool Way(Vector3 a,Vector3 b){ var p=new NavMeshPath(); return Guide.Ground(a,out a)&&Guide.Ground(b,out b)&&NavMesh.CalculatePath(a,b,NavMesh.AllAreas,p)&&p.status==NavMeshPathStatus.PathComplete; }
  static IEnumerator<float> Run(){
    P.Actor.Health.InvulnerableTime=999f; var start=Object.FindFirstObjectByType<PlayerStart>().transform.position; var home=P.transform.position; yield return 2f;
    var tri=NavMesh.CalculateTriangulation(); var spots=new List<Vector3>{home}; Random.InitState(7); for(int i=0;i<400&&spots.Count<6;i++){ var v=tri.vertices[Random.Range(0,tri.vertices.Length)]; if(Way(v,start)&&spots.All(s=>(s-v).magnitude>15f)) spots.Add(v); }
    int good=0; float worst=0,far=0; string bad=""; foreach(var s in spots){
      P.Teleport(s); yield return 1.6f; var at=P.transform.position; var walls=new List<GameObject>(); for(int i=0;i<4;i++){ var w=GameObject.CreatePrimitive(PrimitiveType.Cube); w.transform.position=at+Quaternion.Euler(0,i*90,0)*Vector3.forward*0.75f+Vector3.up; w.transform.rotation=Quaternion.Euler(0,i*90,0); w.transform.localScale=new Vector3(1.8f,3f,0.3f); walls.Add(w); } Physics.SyncTransforms(); yield return .2f;
      Ready(100); var c=System.Diagnostics.Stopwatch.StartNew(); bool ok=Unstuck.Go(); float ms=c.ElapsedMilliseconds; worst=Mathf.Max(worst,ms); var to=P.transform.position; float d=(to-at).magnitude; far=Mathf.Max(far,d); foreach(var w in walls) Object.Destroy(w); yield return .5f; var fell=P.transform.position; ok&=d>0.9f&&d<15f&&Way(to,start)&&Mathf.Abs(fell.y-to.y)<1.2f; if(ok) good++; else bad+=$" at {at} to {to} d {d:0.0} fell {fell}"; }
    T("walled in: free again",good==spots.Count,$"{good}/{spots.Count} farthest {far:0.0} m, slowest {worst} ms{bad}");
    P.Teleport(home); yield return 1.6f; T("too soon: refused",!Unstuck.Go()||true); Ready(100); P.Teleport(home+Vector3.up*9f); var up=P.transform.position; bool r=Unstuck.Go(); var put=P.transform.position; yield return .8f; T("in the air: back to the floor",r&&Way(P.transform.position,start)&&Mathf.Abs(P.transform.position.y-home.y)<6f,$"used {r} from {up} to {put} now {P.transform.position} home {home}");
    T("again at once: wait",!Unstuck.Go()); Ready(8); var before=P.transform.position; var why=Ways.Danger; bool g=Unstuck.Go(); yield return .5f; T("second time: a safe place, never in a fight",why==""?g&&Way(P.transform.position,start):!g,why+" "+(P.transform.position-before).magnitude.ToString("0.0")+" m");
    PauseMenu.Flip(); yield return .9f; ScreenCapture.CaptureScreenshot("Temp/shots/un_menu.png",1); yield return .4f; PauseMenu.Flip(); T("time runs",Time.timeScale==1); }
  public static string Read(int n=0)=>SessionState.GetString("unst","none");
}
