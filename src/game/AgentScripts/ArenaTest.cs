using UnityEngine; using UnityEditor; using TypeO; using TypeO.Core; using System.Linq; using System.Collections.Generic; using UnityEngine.SceneManagement;
/// The arena: all six coats with a picture, eleven waves (swept), a boss, pay, best, falling, trader, way home.  ct.sh ArenaTest 60 Arena
public static class ArenaTest {
  static string _o=""; static int _err,_wave,_coat,_step; static string _first=""; static float _t,_since; static PlayerController P=>PlayerController.Instance; static Arena A=>Arena.Current; static List<string> _seen=new();
  static void T(string n,bool ok,string x=""){ _o+=(ok?"ok ":"FAIL ")+n+" "+x+"\n"; }
  static void Log(string a,string s,LogType t){ if(t==LogType.Error||t==LogType.Exception){ if(_err++==0) _first=a+" "+s.Split('\n')[0]; } }
  public static string Go(){ if(!Application.isPlaying||P==null||A==null||Time.timeSinceLevelLoad<2.5f) return "wait"; Session.NoFiles=true; _o="";_err=0;_step=0;_coat=0;_seen.Clear(); Application.logMessageReceived+=Log; Hud.Help(false); for(int i=0;i<60;i++) P.Progress.AddXp(700); QuestBook.Accept("saga_ninth_shield"); EditorApplication.update+=Tick; SessionState.SetString("ar","running"); _t=0; return "arena on"; }
  static void End(){ EditorApplication.update-=Tick; Application.logMessageReceived-=Log; Arena.Pick=-1; Arena.Sky=-1; SessionState.SetString("ar",_o+$"errors {_err} {_first}"); }
  static void Tick(){ if(Time.realtimeSinceStartup<_t) return; _t=Time.realtimeSinceStartup+.25f; try{ Step(); } catch(System.Exception e){ _o+="EX "+_step+" "+e.Message+e.StackTrace.Split('\n')[0]+"\n"; End(); } }
  static void Step(){ if(!Application.isPlaying){ End(); return; } if(P==null||Time.timeSinceLevelLoad<1f) return; P.Actor.Health.Heal(9999f);
    switch(_step){
      case 0: T("trader waits",A.Tolla!=null&&A.Tolla.gameObject.activeSelf&&A.Resting); T("rest line",A.Objective.Contains("Tolla")); A.Next(); _since=Time.time; _step=1; break;
      case 1: if(A.Resting) return; if(A.Alive.Count<3&&Time.time-_since<4f) return; _step=2; _t=Time.realtimeSinceStartup+.8f; break;
      case 2: ScreenCapture.CaptureScreenshot($"Temp/shots/ar_{_coat}.png",1); _seen.Add($"{A.Now.Name}/{Weather.Current}/{A.Left}"); T("guide points at them",Guide.Map=="Arena"); _step=3; _since=Time.time; break;
      case 3: A.Sweep(); if(!A.Resting){ if(Time.time-_since>25f){ T("wave ends",false,A.Left+" left"); End(); } return; } if(_coat<5){ _coat++; Arena.Pick=_coat; Arena.Sky=0; _step=0; SceneManager.LoadScene("Arena"); _t=Time.realtimeSinceStartup+2f; return; } T("six coats",_seen.Select(s=>s.Split('/')[0]).Distinct().Count()==6,string.Join(", ",_seen)); _wave=A.Wave; _step=4; Time.timeScale=3f; break;
      case 4: { if(A.Resting){ if(A.Wave>=11){ Time.timeScale=1f; T("eleven waves",Arena.Best>=11,"best "+Arena.Best+" ashes "+P.Bag.Ashes); _step=5; return; } A.Next(); _t=Time.realtimeSinceStartup+.6f; _since=Time.realtimeSinceStartup; return; } if(A.Alive.Count>0&&!_seen.Contains("w"+A.Wave)){ _seen.Add("w"+A.Wave); _o+=$"  wave {A.Wave} {A.Twist} {A.Left}\n"; if(A.Wave==5||A.Wave==10) { T("boss in wave "+A.Wave,Hud.Boss!=null,Hud.Boss?.Def.Name); if(A.Wave==10) { ScreenCapture.CaptureScreenshot("Temp/shots/ar_boss.png",1); _t=Time.realtimeSinceStartup+.6f; return; } } } A.Sweep(); if(Time.realtimeSinceStartup-_since>20f){ T("stuck",false,$"wave {A.Wave} {A.Left}"); End(); } break; }
      case 5: P.Teleport(A.Tolla.transform.position+A.Tolla.transform.forward*2f); A.Tolla.Talk(); _step=6; _t=Time.realtimeSinceStartup+.8f; break;
      case 6: ScreenCapture.CaptureScreenshot("Temp/shots/ar_tolla.png",1); _step=7; _t=Time.realtimeSinceStartup+.4f; break;
      case 7: Npc.Close(); BackpackUi.Show(BackpackUi.Mode.Shop,"Tolla of the Ring"); _step=8; _t=Time.realtimeSinceStartup+.6f; break;
      case 8: ScreenCapture.CaptureScreenshot("Temp/shots/ar_shop.png",1); _step=9; _t=Time.realtimeSinceStartup+.4f; break;
      case 9: BackpackUi.Hide(); A.Next(); _step=10; _since=Time.time; _t=Time.realtimeSinceStartup+2f; break;
      case 10: P.Actor.TakeHit(new HitSpec{BaseDamage=1e7f},null,P.transform.position); _step=11; _t=Time.realtimeSinceStartup+1f; break;
      case 11: T("fell",!P.Actor.Alive); P.Actor.Health.Revive(1f); _step=12; _t=Time.realtimeSinceStartup+1.5f; break;
      case 12: T("falling starts again",A.Resting&&A.Wave==0&&A.Alive.Count==0); var q=QuestBook.Log.Active.FirstOrDefault(d=>d.Id=="saga_ninth_shield"); _o+="  quest "+(q!=null?string.Join(" ",q.Objectives.Select(x=>x.Have)):"not open")+"\n"; Arena.Leave(); _step=13; _t=Time.realtimeSinceStartup+4f; break;
      case 13: if(Village.Current==null) return; if(Time.timeSinceLevelLoad<2f) return; var k=Npc.All.Find(n=>n.Id=="corvo"); T("home, beside Corvo",(k.transform.position-P.transform.position).magnitude<4f); T("best is kept",Arena.Best>=11); ScreenCapture.CaptureScreenshot("Temp/shots/ar_home.png",1); _step=14; _t=Time.realtimeSinceStartup+.6f; break;
      case 14: End(); break; } }
  public static string Read()=>SessionState.GetString("ar","none"); }
