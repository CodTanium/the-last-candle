using UnityEditor; using UnityEngine; using System.Linq;
/// <summary>Names of all animation clips in the packs.  run Clips Clips.Go 200</summary>
public static class Clips { public static string Go()=>string.Join("\n",AssetDatabase.FindAssets("t:Model",new[]{"Assets/ThirdParty/quaternius-animation-library-1","Assets/ThirdParty/quaternius-animation-library-2"}).Select(AssetDatabase.GUIDToAssetPath).Select(p=>p.Split('/').Last()+" : "+string.Join(" ",AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).Select(c=>c.name+(c.isHumanMotion?"":"!"))))); }
