using UnityEngine; using System.Linq;
public static class Bones { public static string Go(){ string o=""; foreach(var n in new[]{"monster09","monster10","watcher","mutant"}){ var g=Resources.Load<GameObject>("Characters/"+n); var smr=g.GetComponentInChildren<SkinnedMeshRenderer>(); o+=n+": "+string.Join(" ",smr.bones.Where(b=>b!=null).Select(b=>b.name).Take(70))+"\n"; } return o; } }
