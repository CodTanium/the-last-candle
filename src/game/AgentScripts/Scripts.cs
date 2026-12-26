using UnityEditor; using UnityEngine; using System.Linq;
/// <summary>Finds game scripts that Unity has lost (file without its class) and reads them in again.</summary>
public static class Scripts{
  static string[] Lost()=>AssetDatabase.FindAssets("t:MonoScript",new[]{"Assets/Game"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>{ var s=AssetDatabase.LoadAssetAtPath<MonoScript>(p); var n=System.IO.Path.GetFileNameWithoutExtension(p); return s!=null&&s.GetClass()==null&&System.Text.RegularExpressions.Regex.IsMatch(s.text,@"class\s+"+n+@"\s*:\s*(MonoBehaviour|ScriptableObject)"); }).ToArray();
  public static string Go(){ var l=Lost(); foreach(var p in l) AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceUpdate); return l.Length+" lost: "+string.Join(" ",l.Select(System.IO.Path.GetFileName))+" | after: "+Lost().Length; } }
