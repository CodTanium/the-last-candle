using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.IO;
/// Where the megabytes of the game are: textures by model folder, size and format, beside how big the thing is in the world. Reads only.
public static class SizeReport {
  public static string Go(){ var rows=new List<(string f,int w,string fmt,float mb,bool read,string kind)>(); 
    foreach(var g in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Game/Models","Assets/ThirdParty"})){ var p=AssetDatabase.GUIDToAssetPath(g); var i=AssetImporter.GetAtPath(p) as TextureImporter; if(i==null) continue; var t=AssetDatabase.LoadAssetAtPath<Texture2D>(p); if(t==null) continue; float mb=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t)/2f/1048576f; var n=Path.GetFileNameWithoutExtension(p); rows.Add((p,t.width,t.format.ToString(),mb,i.isReadable,n.Contains("Normal")||n.Contains("nor_gl")?"normal":n.Contains("Mask")?"mask":n.Contains("Color")||n.Contains("diff")?"color":"other")); Resources.UnloadAsset(t); }
    File.WriteAllLines("Temp/textures.tsv",rows.Select(r=>$"{r.f}\t{r.w}\t{r.fmt}\t{r.mb:0.00}\t{r.read}\t{r.kind}")); return "textures "+rows.Count+" MB "+rows.Sum(r=>r.mb).ToString("0"); }
}
