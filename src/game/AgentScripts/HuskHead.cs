using System.Linq; using System.Text; using System.Collections.Generic; using UnityEngine; using UnityEditor;
public static class HuskHead {
 const string O="Assets/ThirdParty/quaternius-outfits-fantasy/";
 public static string Import(){ AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
  foreach(var f in new[]{"Male_Peasant","Male_Ranger","Female_Ranger"}) AssetDatabase.ImportAsset(O+f+".fbx",ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
  return Dump(); }
 public static string Dump(){ var sb=new StringBuilder();
  foreach(var p in new[]{"Characters/husk","Characters/Warden","Characters/archer"}) foreach(var m in Resources.Load<GameObject>(p).GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Distinct()) sb.AppendLine(p+" "+m.name+" base="+(m.GetTexture("_BaseMap")?m.GetTexture("_BaseMap").name:"none")+" normal="+(m.GetTexture("_BumpMap")?m.GetTexture("_BumpMap").name:"none")+" color="+m.GetColor("_BaseColor")+" smooth="+m.GetFloat("_Smoothness")+" metal="+m.GetFloat("_Metallic"));
  var o=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/quaternius-universal-base-characters/Superhero_Male_FullBody.fbx");
  foreach(var r in o.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sb.AppendLine("body "+r.name+" v="+r.sharedMesh.vertexCount+" sub="+r.sharedMesh.subMeshCount+" mats="+string.Join(",",r.sharedMaterials.Select(m=>m.name))+" read="+r.sharedMesh.isReadable+" headBones="+string.Join(",",r.bones.Select(b=>b.name).Where(n=>n.ToLower().Contains("head")||n.ToLower().Contains("neck"))));
  var h=Resources.Load<GameObject>("Characters/husk"); var hr=h.GetComponentInChildren<SkinnedMeshRenderer>(true); sb.AppendLine("husk bones: "+string.Join(",",h.GetComponentsInChildren<Transform>(true).Select(t=>t.name).Take(40)));
  return sb.ToString(); } }