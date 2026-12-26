using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using TypeO;
/// <summary>Which way every character model looks, measured from its feet and toes (or nose of the mesh); prints the ones that do not look forward.</summary>
public static class Face{
  public static string Go(){ var o=new StringBuilder(); int n=0,none=0; foreach(var p in Resources.LoadAll<GameObject>("Characters")){ var a0=p.GetComponentInChildren<Animator>(); if(a0==null) continue;
      var h=new GameObject("~face"); var v=CharacterVisual.Attach(h.transform,p.name,1f,default,false); if(v==null){ Object.DestroyImmediate(h); continue; } var an=v.Animator; if(an!=null){ an.cullingMode=AnimatorCullingMode.AlwaysAnimate; an.Rebind(); for(int q=0;q<5;q++) an.Update(0.05f); } var ts=h.GetComponentsInChildren<Transform>(); Vector3 d=default; int k=0;
      foreach(var t in ts){ var s=t.name.ToLower(); if(!s.Contains("toe")&&!s.Contains("ball")) continue; var f=t.parent; if(f==null) continue; var e=t.position-f.position; e.y=0; if(e.magnitude<0.01f) continue; d+=e.normalized; k++; }
      n++; if(k==0){ none++; o.AppendLine("no toes  "+p.name); } else if(Vector3.Dot(d.normalized,Vector3.forward)<0.5f) o.AppendLine($"WRONG    {p.name} {d.normalized}"); Object.DestroyImmediate(h); } return $"{n} models, {none} without toes\n"+o; } }
