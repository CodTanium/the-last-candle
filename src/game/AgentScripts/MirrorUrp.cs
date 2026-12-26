using System; using System.Reflection; using System.Linq; using UnityEditor; using UnityEngine;
public static class MirrorUrp { public static string Run(){
  var t=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Mirror.Examples.Editor.MirrorRenderPipelineConverter")).First(x=>x!=null);
  var f=BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Public;
  object pipe=t.GetMethod("DetectRenderPipeline",f).Invoke(null,null); object path=t.GetMethod("GetExamplesFolderPath",f).Invoke(null,null);
  t.GetMethod("ConvertMaterials",f).Invoke(null,new[]{pipe,path}); t.GetMethod("SetConvertedFlag",f).Invoke(null,null); AssetDatabase.SaveAssets();
  var bad=AssetDatabase.FindAssets("t:Material",new[]{(string)path}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".mat")).Select(p=>AssetDatabase.LoadAssetAtPath<Material>(p)).Count(m=>m!=null && (m.shader.name=="Standard"||m.shader.name.StartsWith("Legacy")));
  return pipe+" "+path+" flag="+t.GetMethod("HasConvertedFlag",f).Invoke(null,null)+" oldShadersLeft="+bad; } }
