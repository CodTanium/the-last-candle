using UnityEngine; using UnityEditor; using System.IO; using System.Linq; using System.Collections.Generic; using TypeO; using TypeO.Core;
/// Pictures of the spell and skill slots in every state, and a check that they answer to a cast, a cooldown and empty mana. Started by ng.sh slots. ~20 s.
public static class SocketTest {
  static List<(float w,System.Action a)> _q; static float _next; static int _n,_err; static string _o="",_first=""; static PlayerController P=>PlayerController.Instance;
  static void Do(float w,System.Action a)=>_q.Add((w,a)); static void T(string n,bool ok,string x="")=>_o+=(ok?"ok ":"FAIL ")+n+" "+x+"\n";
  static void Log(string m,string s,LogType t){ if(t==LogType.Error||t==LogType.Exception) if(_err++==0) _first=m; }
  static void Wear(params string[] k){ for(int i=0;i<3;i++) P.Bag.Worn["skill"+(i+1)]=k[i]==null?null:new ItemStack(ItemDb.Items.Values.First(d=>d.type=="skill"&&d.kind==k[i])); }
  static Vector3 Aim=>P.transform.position+P.transform.forward*5f;
  static void Snap(float w,string n)=>Do(w,()=>{ const int S=192; int c=Socket.All.Count; var t=new Texture2D(S*c,S,TextureFormat.RGB24,false); var bg=new RenderTexture(S*c,S,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); var was=RenderTexture.active; RenderTexture.active=bg; GL.Clear(true,true,new Color(.09f,.07f,.055f)); GL.PushMatrix(); GL.LoadPixelMatrix(0,S*c,S,0); for(int i=0;i<c;i++) if(Socket.All[i].Picture!=null) Graphics.DrawTexture(new Rect(S*i,0,S,S),Socket.All[i].Picture); GL.PopMatrix(); t.ReadPixels(new Rect(0,0,S*c,S),0,0); RenderTexture.active=was; File.WriteAllBytes($"Temp/shots/k_{_n++:00}_{n}.png",t.EncodeToPNG()); Object.DestroyImmediate(t); bg.Release(); });
  static void Screen1(float w,string n)=>Do(w,()=>ScreenCapture.CaptureScreenshot($"Temp/shots/l_{n}.png",2));
  public static string Start(){ if(!Application.isPlaying||P==null||Village.Current==null||Time.timeSinceLevelLoad<2.5f) return "wait"; if(GameObject.Find("~SocketTest")!=null) return "slots on"; new GameObject("~SocketTest"); Session.NoFiles=true; Directory.CreateDirectory("Temp/shots"); _q=new List<(float,System.Action)>(); _n=_err=0; _o=_first=""; Application.logMessageReceived+=Log; int c=0,r=0; Hud.Help(false);
    Do(.1f,()=>{ var bad=ItemDb.Items.Values.Where(d=>d.type=="skill"&&!Socket.Knows(d.kind)).Select(d=>d.kind).Concat(P.Bar.Where(a=>!Socket.Knows(a.Id)).Select(a=>a.Id)).ToArray(); T("every spell and skill has its own scene",bad.Length==0,string.Join(",",bad)); Wear("fireball","nova","dash"); P.Fury.Gain(100); P.Power.GainMana(999); });
    Snap(1f,"ready_a"); Screen1(.1f,"1_ready"); Do(.3f,()=>Wear("spikes","pulse","shadowdash")); Snap(.8f,"ready_b"); Screen1(.1f,"2_ready");
    Do(.3f,()=>{ Wear("fireball","nova",null); c=Socket.Casts; r=Socket.Readies; }); Do(.4f,()=>{ P.Power.Cast(1,Aim); P.TryAbility(P.Cleave,Aim); }); Snap(.08f,"cast"); Screen1(.02f,"3_cast"); Do(.1f,()=>T("answers to a cast and a swing",Socket.Casts>=c+2,(Socket.Casts-c)+""));
    Do(.6f,()=>P.TryAbility(P.Leap,Aim)); Do(1.2f,()=>P.TryAbility(P.Shout,Aim)); Snap(.4f,"cooling"); Screen1(.05f,"4_cooling"); Do(2.2f,()=>T("bursts when ready again",Socket.Readies>r,(Socket.Readies-r)+""));
    Do(.2f,()=>{ P.Power.GainMana(-P.Power.Mana); P.Fury.TrySpend(P.Fury.Value); P.Potions.Charges=1; }); Snap(.5f,"no_mana"); Screen1(.05f,"5_no_mana");
    Do(.3f,()=>{ P.Power.GainMana(999); P.Potions.Charges=P.Potions.Max; T("no errors",_err==0,_first); SessionState.SetString("slots","done\n"+_o); Application.logMessageReceived-=Log; });
    SessionState.SetString("slots","running"); _next=Time.unscaledTime; EditorApplication.update+=Tick; return "slots on"; }
  static void Tick(){ if(!Application.isPlaying||_q.Count==0){ EditorApplication.update-=Tick; return; } if(Time.unscaledTime<_next+_q[0].w) return; _next=Time.unscaledTime; var a=_q[0].a; _q.RemoveAt(0); try{ a(); }catch(System.Exception x){ if(_err++==0) _first=x.Message+" "+x.StackTrace.Split('\n')[0]; } }
  public static string Result()=>SessionState.GetString("slots","none");
}
