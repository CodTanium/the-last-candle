using UnityEditor; using UnityEngine; using System.Linq; using TypeO; using TypeO.Core;
/// Village -> dungeon -> village through the real gates, with a quest carried along. Called every 2 s by ng.sh trip.
public static class Trip {
  public static string Open(){ SessionState.SetInt("trip",0); SessionState.SetString("tripo",""); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Game/Generated/Village.unity"); return "open"; }
  static void T(string n,bool ok,string x=""){ SessionState.SetString("tripo",SessionState.GetString("tripo","")+(ok?"ok ":"FAIL ")+n+" "+x+"\n"); }
  static bool Into(string key){ var g=WorldGate.All.FirstOrDefault(x=>x.Key==key); if(g==null) return false; PlayerController.Instance.Teleport(g.transform.position+g.transform.forward*.9f); return true; }
  public static string Go(){ var P=PlayerController.Instance; if(!Application.isPlaying||P==null||Time.timeSinceLevelLoad<2f) return "wait"; Session.NoFiles=true; int s=SessionState.GetInt("trip",0); var L=QuestBook.Log; string sc=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
    if(s==0){ T("start village",sc=="Village",sc); L.Start("way_down"); L.Start("thin_pack"); P.Bag.Ashes=777; T("crypt door",Into("crypt")); }
    else if(s==1){ if(sc!="Dungeon") return "wait"; T("in the dungeon",sc=="Dungeon",sc); T("ashes kept",P.Bag.Ashes==777); T("quests kept",L.Get("way_down")!=QuestState.Available&&L.Get("thin_pack")==QuestState.Active,L.Get("way_down")+""); Npc.All.First(n=>n.Id=="ilse").Talk(); T("ilse takes the quest",L.TurnInAt("ilse")!=null); if(L.TurnInAt("ilse")!=null) QuestBook.TurnIn(L.TurnInAt("ilse").Id); Npc.Close(); T("first gate near start?",WorldGate.All.All(g=>(g.transform.position-P.transform.position).magnitude>3)); }
    else if(s==2){ T("gate home",Into("home")); }
    else if(s==3){ if(sc!="Village") return "wait"; T("back in the village",sc=="Village",sc); T("quest stays done",L.Get("way_down")==QuestState.Done,L.Get("way_down")+""); T("not at once down again",WorldGate.All.All(g=>(g.transform.position-P.transform.position).magnitude>3)); return "done\n"+SessionState.GetString("tripo",""); }
    SessionState.SetInt("trip",s+1); return "step "+s; }
}
