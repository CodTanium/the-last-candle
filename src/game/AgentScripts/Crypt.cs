using UnityEditor; using UnityEngine; using System.IO; using System.Linq;
public static class Crypt {
  public static string Build(){ TypeO.EditorTools.CryptBuilder.Build(); return Info(); }
  public static string Info(){ var lv=GameObject.Find("Level"); return "renderers="+lv.GetComponentsInChildren<Renderer>().Length+" navTris="+(UnityEngine.AI.NavMesh.CalculateTriangulation().indices.Length/3)+" props: "+string.Join("; ", lv.transform.Cast<Transform>().Where(t=>t.childCount>0).Select(t=>{var b=t.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((x,y)=>{x.Encapsulate(y);return x;}); return t.name+" "+b.size.ToString("F1");}).Distinct()); }
  // renders the main camera to a file; free view when a position is given
  public static string Shot(string file, float x, float z, float dist){ var cam=Camera.main; var p0=cam.transform.position; bool move=dist>0;
    if(move) cam.transform.position=new Vector3(x,1f,z)-cam.transform.forward*dist;
    var d=UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); d.renderPostProcessing=true;
    var rt=new RenderTexture(1600,900,24,RenderTextureFormat.DefaultHDR); var old=cam.targetTexture; cam.targetTexture=rt; cam.Render(); cam.Render(); cam.targetTexture=old;
    var ldr=RenderTexture.GetTemporary(1600,900,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB); Graphics.Blit(rt,ldr); RenderTexture.active=ldr; var t=new Texture2D(1600,900,TextureFormat.RGB24,false); t.ReadPixels(new Rect(0,0,1600,900),0,0); t.Apply(); RenderTexture.active=null; RenderTexture.ReleaseTemporary(ldr);
    if(move) cam.transform.position=p0; Directory.CreateDirectory("Temp/shots"); File.WriteAllBytes("Temp/shots/"+file+".png",t.EncodeToPNG()); return "ok"; }
}
