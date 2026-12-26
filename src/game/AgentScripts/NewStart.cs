using UnityEngine; using TypeO; using System.Reflection;
public static class NewStart { public static string Go(){ Session.NoFiles=true; var t=Object.FindFirstObjectByType<Title>(); if(t==null) return "no title"; typeof(Title).GetMethod("Begin",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(t,new object[]{2}); return "begun"; }
 public static string See(){ var p=PlayerController.Instance; return $"title {Title.Open} weapon {p.Bag.Weapon?.Name} spell {p.Bag.Skill(0)?.id} depth {CryptRoom.Depth} hard {HardRun.On}"; } }
