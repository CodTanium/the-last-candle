using UnityEngine; using UnityEditor; using System.IO; using System.Linq; using System.Collections.Generic; using TypeO; using TypeO.Core;
/// Pictures of the health and mana globes in every state, and a check that they answer to loss and gain. Called every 2 s by ng.sh orbs. ~20 s.
public static class OrbTest {
  static List<(float w,System.Action a)> _q; static float _next; static int _n,_err; static string _o="",_first=""; static PlayerController P=>PlayerController.Instance;
  static void Do(float w,System.Action a)=>_q.Add((w,a)); static void T(string n,bool ok,string x="")=>_o+=(ok?"ok ":"FAIL ")+n+" "+x+"\n";
  static void Log(string m,string s,LogType t){ if(t==LogType.Error||t==LogType.Exception) if(_err++==0) _first=m; }
  static void Life(float f){ var h=P.Actor.Health; if(f>h.Fraction) h.Heal((f-h.Fraction)*h.Max); else h.Apply(new DamageResult{Amount=(h.Fraction-f)*h.Max}); }
  static void Mana(float f)=>P.Power.GainMana(P.Power.MaxMana*f-P.Power.Mana);
  static void Snap(float w,string n)=>Do(w,()=>{ int W=384; var t=new Texture2D(W*2,W,TextureFormat.RGB24,false); var bg=new RenderTexture(W*2,W,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); var was=RenderTexture.active; RenderTexture.active=bg; GL.Clear(true,true,new Color(.05f,.09f,.03f)); GL.PushMatrix(); GL.LoadPixelMatrix(0,W*2,W,0); Graphics.DrawTexture(new Rect(0,0,W,W),Orb.Life.Picture); Graphics.DrawTexture(new Rect(W,0,W,W),Orb.Mana.Picture); GL.PopMatrix(); t.ReadPixels(new Rect(0,0,W*2,W),0,0); RenderTexture.active=was; File.WriteAllBytes($"Temp/shots/o_{_n++:00}_{n}.png",t.EncodeToPNG()); Object.DestroyImmediate(t); bg.Release(); });
  static void Screen1(float w,string n)=>Do(w,()=>ScreenCapture.CaptureScreenshot($"Temp/shots/w_{n}.png",2));
  public static string Start(){ if(!Application.isPlaying||P==null||Village.Current==null||Time.timeSinceLevelLoad<2.5f) return "wait"; if(GameObject.Find("~OrbTest")!=null) return "orbs on"; new GameObject("~OrbTest"); Session.NoFiles=true; Directory.CreateDirectory("Temp/shots"); _q=new List<(float,System.Action)>(); _n=_err=0; _o=_first=""; Application.logMessageReceived+=Log; int h=0,g=0; Hud.Help(false);
    Snap(1f,"full"); Screen1(.1f,"1_full"); Do(.3f,()=>{ h=Orb.Hurts; Life(.62f); Mana(.55f); }); Snap(.09f,"hit"); Screen1(.03f,"2_hit"); Snap(.3f,"ghost"); Do(.1f,()=>T("answers to a loss",Orb.Hurts>=h+2,(Orb.Hurts-h)+""));
    Snap(1.6f,"calm"); Do(.1f,()=>{ Life(.14f); Mana(.12f); }); Snap(1.5f,"low"); Screen1(.1f,"3_low"); Snap(.3f,"low2"); Do(.1f,()=>{ g=Orb.Gains; Life(.8f); Mana(.8f); }); Snap(.14f,"heal"); Screen1(.03f,"4_heal"); Do(.2f,()=>T("answers to a gain",Orb.Gains>=g+2,(Orb.Gains-g)+"")); Snap(1.2f,"high");
    Do(.1f,()=>{ Life(1f); Mana(1f); T("no errors",_err==0,_first); SessionState.SetString("orbs","done\n"+_o); Application.logMessageReceived-=Log; });
    SessionState.SetString("orbs","running"); _next=Time.unscaledTime; EditorApplication.update+=Tick; return "orbs on"; }
  static void Tick(){ if(!Application.isPlaying||_q.Count==0){ EditorApplication.update-=Tick; return; } if(Time.unscaledTime<_next+_q[0].w) return; _next=Time.unscaledTime; var a=_q[0].a; _q.RemoveAt(0); try{ a(); }catch(System.Exception x){ if(_err++==0) _first=x.Message+" "+x.StackTrace.Split('\n')[0]; } }
  public static string Result()=>SessionState.GetString("orbs","none");
}
