using System.Linq; using UnityEngine; using TypeO;
/// <summary>Which lights stand outside in the open village (not in houses).</summary>
public static class Lamps { public static string Go(){ var a=Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(l=>l.enabled&&l.type!=LightType.Directional&&(l.GetComponentInParent<House>()==null)).ToList(); return a.Count+" outside: "+string.Join(", ",a.GroupBy(l=>l.name).OrderByDescending(g=>g.Count()).Select(g=>g.Key+" x"+g.Count()+" ("+g.First().intensity+")")); } }
