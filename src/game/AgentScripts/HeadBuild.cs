using System.Linq; using System.Text; using System.Collections.Generic; using UnityEngine; using UnityEditor;
public static class HeadBuild {
 public static string Run(){
  const string F="Assets/ThirdParty/quaternius-universal-base-characters/Superhero_Male_FullBody.fbx";
  var imp=(ModelImporter)AssetImporter.GetAtPath(F); if(!imp.isReadable){imp.isReadable=true; imp.SaveAndReimport();}
  var src=AssetDatabase.LoadAssetAtPath<GameObject>(F); var sb=new StringBuilder();
  const string dir="Assets/Game/Generated/Crypt"; const string P="Assets/Game/Resources/Characters/husk.prefab";
  var root=PrefabUtility.LoadPrefabContents(P);
  try{
   var bones=new Dictionary<string,Transform>(); foreach(var t in root.GetComponentsInChildren<Transform>(true)) if(!bones.ContainsKey(t.name)) bones[t.name]=t;
   var like=root.GetComponentInChildren<SkinnedMeshRenderer>(true);
   foreach(var part in new[]{"SuperHero_Male","Eyes"}){
    var old=root.transform.Find("Husk_"+part); if(old) Object.DestroyImmediate(old.gameObject);
    var r=src.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x=>x.name==part); var m=Object.Instantiate(r.sharedMesh); m.name="Husk_"+part;
    var bw=m.boneWeights; var keep=new HashSet<int>(); for(int i=0;i<r.bones.Length;i++){ var n=r.bones[i].name; if(n=="Head"||n=="neck_01"||n.ToLower().StartsWith("head")) keep.Add(i);}    
    System.Func<int,float> w=i=>{var b=bw[i]; float k=0; if(keep.Contains(b.boneIndex0))k+=b.weight0; if(keep.Contains(b.boneIndex1))k+=b.weight1; if(keep.Contains(b.boneIndex2))k+=b.weight2; if(keep.Contains(b.boneIndex3))k+=b.weight3; return k;};
    var tr=m.triangles; var o=new List<int>(); for(int i=0;i<tr.Length;i+=3) if(w(tr[i])+w(tr[i+1])+w(tr[i+2])>0.9f){o.Add(tr[i]);o.Add(tr[i+1]);o.Add(tr[i+2]);}
    m.triangles=o.ToArray(); m.Optimize(); var mp=dir+"/Husk_"+part+".asset"; AssetDatabase.DeleteAsset(mp); AssetDatabase.CreateAsset(m,mp);
    var mat=new Material(r.sharedMaterial){name="Husk_"+part}; if(part=="Eyes"){ mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor",new Color(2.2f,0.5f,0.1f)); mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive; } else { mat.SetColor("_BaseColor",new Color(0.62f,0.66f,0.56f)); }
    var ap=dir+"/M_Husk_"+part+".mat"; AssetDatabase.DeleteAsset(ap); AssetDatabase.CreateAsset(mat,ap);
    var go=new GameObject("Husk_"+part); go.transform.SetParent(root.transform,false); go.layer=like.gameObject.layer; var s=go.AddComponent<SkinnedMeshRenderer>();
    int miss=0; s.bones=r.bones.Select(b=>{ if(bones.TryGetValue(b.name,out var t))return t; miss++; return bones["Head"]; }).ToArray(); s.rootBone=bones["Head"]; s.sharedMesh=m; s.sharedMaterial=mat; s.localBounds=new Bounds(Vector3.zero,Vector3.one*1f*(1f/Mathf.Max(0.0001f,bones["Head"].lossyScale.x)));
    sb.AppendLine(part+" tris="+o.Count/3+" missingBones="+miss);
   }
   PrefabUtility.SaveAsPrefabAsset(root,P);
  } finally { PrefabUtility.UnloadPrefabContents(root); }
  AssetDatabase.SaveAssets(); return sb+Shots(); }
 public static string Shots(){
  System.IO.Directory.CreateDirectory("Temp/shots"); var pr=new PreviewRenderUtility(); pr.camera.fieldOfView=30; pr.camera.farClipPlane=50; pr.camera.nearClipPlane=0.1f; pr.camera.transform.position=new Vector3(0,1.6f,7.5f); pr.camera.transform.LookAt(new Vector3(0,0.95f,0)); pr.camera.clearFlags=CameraClearFlags.Color; pr.camera.backgroundColor=new Color(.18f,.18f,.2f); pr.lights[0].intensity=1.6f; pr.lights[0].transform.rotation=Quaternion.Euler(35,200,0); pr.lights[1].intensity=.6f; pr.ambientColor=new Color(.35f,.35f,.4f);
  int i=0; var ids=new[]{"Warden","husk","archer","brute","thrall"}; foreach(var id in ids){ var g=pr.InstantiatePrefabInScene(Resources.Load<GameObject>("Characters/"+id)); var b=new Bounds(); bool f=true; foreach(var r in g.GetComponentsInChildren<Renderer>()){ if(r.name.StartsWith("Husk_"))continue; if(f){b=r.bounds;f=false;}else b.Encapsulate(r.bounds);} g.transform.localScale*=1.8f/b.size.y; g.transform.position=new Vector3((i++-2)*1.35f,0,0); }
  pr.BeginPreview(new Rect(0,0,1500,800),GUIStyle.none); pr.Render(true); var rt=(RenderTexture)pr.EndPreview(); var a=RenderTexture.active; RenderTexture.active=rt; var t2=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false); t2.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); RenderTexture.active=a; System.IO.File.WriteAllBytes("Temp/shots/chars.png",t2.EncodeToPNG()); pr.Cleanup(); return "shot ok"; }
}