using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using TypeO; using TypeO.Core;
/// Village quests that can be started "too late": chests opened first, gates visited first, and the goal line. Called every 2 s by ng.sh quests.
public static class QuestTest {
  static void T(string n,bool ok,string x=""){ SessionState.SetString("questo",SessionState.GetString("questo","")+(ok?"ok ":"FAIL ")+n+" "+x+"\n"); }
  public static string Open(){ SessionState.SetInt("quests",0); SessionState.SetString("questo",""); UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Game/Generated/Village.unity"); return "open"; }
  static void At(string gate,float d){ var g=WorldGate.All.First(x=>x.Key==gate); PlayerController.Instance.Teleport(g.transform.position+g.transform.forward*d); }
  public static string Go(){ var P=PlayerController.Instance; if(!Application.isPlaying||P==null||Village.Current==null||Time.timeSinceLevelLoad<2f) return "wait"; Session.NoFiles=true; var L=QuestBook.Log; var V=Village.Current; int s=SessionState.GetInt("quests",0);
    if(s==0){ LootChest.Taken.Clear(); T("goal: first Maren",V.Objective.Contains("Maren"),V.Objective); foreach(var k in new[]{"peak_-15_35","peak_24_33","peak_-32_-3"}) LootChest.Taken.Add(k);
      T("old way stays stuck (proof)",L.Start("old_places")&&L.Get("old_places")==QuestState.Active); QuestBook.CountChests(); T("chests before the quest count",L.Get("old_places")==QuestState.ReadyToTurnIn,L.Get("old_places")+""); L.State["old_places"]=QuestState.Available; L.Defs["old_places"].Objectives[0].Have=0; T("same through Accept",QuestBook.Accept("old_places")&&L.Get("old_places")==QuestState.ReadyToTurnIn);
      var d=P.ToSave("Village"); d.Quests["old_places"]="1:0"; P.ApplySave(d); T("stuck save is repaired",L.Get("old_places")==QuestState.ReadyToTurnIn,L.Get("old_places")+"");
      L.Start("way_down"); T("goal: reward waits",V.Objective.Contains("Sela"),V.Objective); QuestBook.TurnIn("old_places"); T("goal: way down",V.Objective.Contains("door"),V.Objective); At("frost",2.5f); }
    else if(s==1){ T("gate told its name",WorldGate.All.First(x=>x.Key=="frost").Near); QuestBook.Accept("four_doors"); T("gate not yet counted",L.Defs["four_doors"].Objectives[1].Have==0); At("frost",8f); }
    else if(s==2){ At("frost",2.5f); }
    else { T("quick second visit counts",L.Defs["four_doors"].Objectives[1].Have==1); L.State["way_down"]=QuestState.Done; T("goal: something in the village",V.Objective.Contains("Ember"),V.Objective); return "done\n"+SessionState.GetString("questo",""); }
    SessionState.SetInt("quests",s+1); return "step "+s; }
}
