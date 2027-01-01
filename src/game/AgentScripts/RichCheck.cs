using UnityEngine; using UnityEditor; using System.Linq; using System.IO;
/// Compares every improved monster with its first version: height, bones, animation set. Use: ng.sh run RichCheck RichCheck.Go
public static class RichCheck {
  static float H(GameObject g){ var b=g.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((p,q)=>{p.Encapsulate(q);return p;}); return b.size.y; }
  public static string Go(){ string s=""; int n=0,bad=0; foreach(var d in AssetDatabase.GetSubFolders("Assets/Game/Models/Forge")){ string id=Path.GetFileName(d); var a=AssetDatabase.LoadAssetAtPath<GameObject>($"{d}/{id}.fbx"); var b=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Models/Remodel/{id}/{id}.fbx"); var p=Resources.Load<GameObject>("Characters/"+id); if(a==null||b==null||p==null) continue; n++;
      float x=H(a),y=H(b); int ba=a.GetComponentsInChildren<Transform>().Length,bb=b.GetComponentsInChildren<Transform>().Length; var mesh=AssetDatabase.GetAssetPath(p.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh); bool wired=mesh.Contains("/Remodel/"); if(Mathf.Abs(y/x-1)>.04f||ba!=bb||!wired||p.GetComponent<Animator>().runtimeAnimatorController==null){ bad++; s+=$"{id}: height {x:F2}->{y:F2} bones {ba}->{bb} {(wired?"":"OLD MESH")}\n"; } }
    return $"rich check: {n} compared, {bad} differ\n"+s; } }
