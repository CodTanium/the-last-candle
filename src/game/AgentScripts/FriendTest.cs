using UnityEngine; using UnityEditor; using System.Linq; using TypeO; using TypeO.Core;
/// LAN play, Yarn talks, Jolt rubble and Effekseer in the running village: ng.sh friends. The other player is a second small Mirror/KCP client in the same editor, speaking the real protocol.
public static class FriendTest {
  static int _step,_err; static float _next; static string _o=""; static kcp2k.KcpClient _kcp; static byte[] _buf; static void Ok(bool b,string t)=>_o+=(b?"ok   ":"FAIL ")+t+"\n";
  static void Log(string m,string s,LogType t){ if(t==LogType.Error||t==LogType.Exception){ _err++; _o+="ERR "+m.Split('\n')[0]+"\n"; } }
  public static string Start(){ if(!Application.isPlaying||PlayerController.Instance==null||Time.timeSinceLevelLoad<2.5f) return "wait"; if(SessionState.GetString("friends","")=="running") return "friends on"; SessionState.SetString("friends","running"); _step=_err=0; _o=""; _next=Time.unscaledTime+.3f; Application.logMessageReceived+=Log; EditorApplication.update+=Tick; return "friends on"; }
  public static string Result()=>SessionState.GetString("friends","none");
  static void End(){ EditorApplication.update-=Tick; Application.logMessageReceived-=Log; Together.Stop(); SessionState.SetString("friends",$"done errors {_err}\n{_o}"); }
  static int _efk,_chips,_lines; static StepNote _note; static Npc _npc;
  static void Tick(){ if(!Application.isPlaying){ End(); return; } _kcp?.Tick(); if(Time.unscaledTime<_next) return; _next=Time.unscaledTime+.7f; var pc=PlayerController.Instance; try{ switch(_step++){
    case 0: _efk=Efk.Played; Efk.Level(pc.transform.position); Efk.Arrive(pc.transform.position+Vector3.right*5); break;
    case 1: Ok(Efk.Played>=_efk+4&&Effekseer.EffekseerSystem.IsValid&&Effekseer.EffekseerSystem.restInstanceCount>0,$"Effekseer plays: {Efk.Played-_efk} effects, system valid"); ScreenCapture.CaptureScreenshot("Temp/shots/f_1efk.png"); _chips=Rubble.Chips; Ok(Rubble.Throw(pc.transform.position+pc.transform.forward*2.2f,Vector3.one*1.1f,Resources.FindObjectsOfTypeAll<Material>().First(m=>m.name=="Wood"),60,6f),"Jolt throws"); break;
    case 2: { var r=GameObject.Find("Rubble (Jolt)"); var c=r==null?new Transform[0]:r.GetComponentsInChildren<Transform>().Skip(1).ToArray(); Ok(Rubble.Chips-_chips==60&&c.Length==60,$"Jolt chips {c.Length}"); _min=c.Length>0?c.Average(t=>t.position.y):0; ScreenCapture.CaptureScreenshot("Temp/shots/f_2jolt.png"); _next+=1.6f; break; }
    case 3: { var c=GameObject.Find("Rubble (Jolt)").GetComponentsInChildren<Transform>().Skip(1).ToArray(); float lo=c.Min(t=>t.position.y),hi=c.Max(t=>t.position.y); Ok(lo>pc.transform.position.y-.3f&&hi<pc.transform.position.y+1.2f&&c.Max(t=>(t.position-pc.transform.position).WithY(0).magnitude)<14f,$"chips lie on the ground, {c.Max(t=>(t.position-pc.transform.position).WithY(0).magnitude):F1} m away, y {lo-pc.transform.position.y:F2}..{hi-pc.transform.position.y:F2}"); break; }
    case 4: _npc=Npc.All.First(n=>n.Id=="maren"); var far=Object.FindObjectsByType<Npc>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(n=>Chat.Knows(n.Id)).Select(n=>n.Id).ToArray(); Ok(far.Length>=18,$"{far.Length} villagers have a longer talk"); pc.Teleport(_npc.transform.position+_npc.transform.forward*1.6f); CameraRig.Snap(); break;
    case 5: _npc.Talk(); Chat.Begin("maren"); break;
    case 6: Ok(Chat.On&&Chat.Text.StartsWith("You carry the light"),"Yarn line: "+Chat.Text); Ok(Chat.Waiting,"waits for go on"); Chat.Next(); break;
    case 7: Ok(Chat.Choices.Count==4,"choices "+Chat.Choices.Count); ScreenCapture.CaptureScreenshot("Temp/shots/f_3chat.png"); break;
    case 8: Chat.Pick(0); break;
    case 9: if(Chat.Choices.Count==0) Chat.Next(); _again=!_again; if(_again) _step--; break;
    case 10: Ok(Chat.Choices.Count==2,"nested choices "+Chat.Choices.Count); Chat.Pick(1); break;
    case 11: Ok(Chat.Text.StartsWith("Nobody remembers"),"answer: "+Chat.Text); Chat.Next(); break;
    case 12: Chat.Begin("maren"); break;
    case 13: Chat.Next(); break;
    case 14: _gold=pc.Bag.Ashes; Chat.Pick(2); break;
    case 15: Chat.Next(); break;
    case 16: Ok(pc.Bag.Ashes==_gold+40&&!Chat.On,$"the gift: +{pc.Bag.Ashes-_gold} gold, talk over"); Npc.Close(); break;
    case 17: Ok(!Chat.On&&Npc.Talking==null,"leave ends the talk"); Together.MyName="Host"; Together.Host(); Ok(Together.Hosting,"LAN game open: "+Together.Word); break;
    case 18: _kcp=new kcp2k.KcpClient(()=>_o+="ok   second player connected\n",(d,ch)=>_got++,()=>{},(e,s)=>_o+="ERR kcp "+s+"\n",new kcp2k.KcpConfig(DualMode:true)); _kcp.Connect("127.0.0.1",Together.Port); break;
    case 19: Send(new StepNote{Name="Friend",Place="Village",Weapon="axe",At=pc.transform.position+pc.transform.right*2,Yaw=90,Life=1}); break;
    case 20: Send(new StepNote{Name="Friend",Place="Village",Weapon="axe",At=pc.transform.position+pc.transform.right*2.6f,Yaw=120,Life=1,Blows=1}); break;
    case 21: Ok(Together.Others==1&&GameObject.Find("Friend Friend")!=null&&GameObject.Find("Friend Friend").GetComponentInChildren<Animator>()!=null,$"the other player stands here ({Together.Others})"); Ok(_got>5,$"the other player gets my steps ({_got} packets)"); ScreenCapture.CaptureScreenshot("Temp/shots/f_4friend.png"); Send(new StepNote{Name=new string('x',300),Place="Village",Weapon="../../evil",At=new Vector3(float.NaN,0,0)}); break;
    case 22: Ok(Together.Others==1&&!GameObject.Find("Friend Friend").transform.position.x.Equals(float.NaN),"a broken message is thrown away"); _kcp.Disconnect(); break;
    case 23: Ok(Together.Others==0&&GameObject.Find("Friend Friend")==null,"leaving takes the body away"); Together.Stop(); Ok(!Together.On,"closed"); Ok(Efk.Alive<=1&&Effekseer.EffekseerSystem.restInstanceCount>1000,$"effects are over ({Efk.Alive} left)"); _kcp=null; PauseMenu.Flip(); break;
    case 24: PauseMenu.Flip(); End(); break; } }catch(System.Exception x){ _o+="FAIL step "+(_step-1)+" "+x.Message+"\n"; End(); } }
  static float _min,_gold; static bool _again; static int _got;
  static void Send(StepNote n){ var w=new Mirror.NetworkWriter(); Mirror.NetworkWriterExtensions.WriteDouble(w,Time.timeAsDouble); var m=new Mirror.NetworkWriter(); Mirror.NetworkMessages.Pack(n,m); Mirror.Compression.CompressVarUInt(w,(ulong)m.Position); var seg=m.ToArraySegment(); w.WriteBytes(seg.Array,seg.Offset,seg.Count); _kcp.Send(w.ToArraySegment(),kcp2k.KcpChannel.Reliable); }
}
