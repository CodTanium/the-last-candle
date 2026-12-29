using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>Turns the things tools/blender/objects.py made (Models/Objects/name) into prefabs in Resources/Props: baked material, glow with a small light, real shape as collider. Call again while it says MORE.</summary>
    public static class ObjectBuilder
    {
        const string Root = "Assets/Game/Models/Objects", Out = "Assets/Game/Resources/Props";
        static readonly string[] Arms = { "weapon_axe", "weapon_club", "weapon_dagger", "weapon_spear", "weapon_sword", "weapon_greatsword", "weapon_flame", "weapon_curved", "weapon_katana", "weapon_hammer", "weapon_staff", "weapon_shield1", "weapon_shield2", "weapon_lg_wick", "weapon_lg_ninth", "weapon_lg_wyrm", "weapon_lg_eventide", "weapon_lg_anchor", "weapon_lg_bell", "weapon_lg_reed", "weapon_lg_crown", "weapon_lg_fang", "weapon_lg_fang_left", "weapon_lg_hatch" };   // tools/remodel/rich.py: they become the weapon in the hand, Characters/W_axe ...
        public static string Build(int max = 20, bool all = false)
        {
            AssetDatabase.Refresh(); Directory.CreateDirectory(Out); string log = ""; int made = 0;
            foreach (var first in AssetDatabase.GetSubFolders(Root).Concat(AssetDatabase.GetSubFolders(ForgeBuilder.Rich).Where(d => new[] { "crypt_", "frost_", "elder_", "rift_", "brass_", "village_", "hall_" }.Any(p => Path.GetFileName(d).StartsWith(p)) && !AssetDatabase.IsValidFolder(Root + "/" + Path.GetFileName(d)) && !File.Exists($"Assets/Game/Models/Forge/{Path.GetFileName(d)}/{Path.GetFileName(d)}.fbx"))).Concat(Arms.Select(a => $"{ForgeBuilder.Rich}/{a}")))
            {
                string n = Path.GetFileName(first), dir = ForgeBuilder.Best(first, n), fbx = $"{dir}/{n}.fbx", hand = System.Array.IndexOf(Arms, n) >= 0 ? "Assets/Game/Resources/Characters/W_" + n.Substring(7) + ".prefab" : null, done = hand ?? $"{Out}/{n}.prefab"; if (!File.Exists(fbx) || !ForgeBuilder.HasPicture(dir, n) || !all && File.Exists(done) && File.GetLastWriteTimeUtc(done) > File.GetLastWriteTimeUtc(fbx)) continue; if (made++ >= max) { log += "MORE\n"; break; }
                ForgeBuilder.Pictures(dir, n); var mi = (ModelImporter)AssetImporter.GetAtPath(fbx); mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab; mi.importAnimation = mi.importCameras = mi.importLights = false; mi.animationType = ModelImporterAnimationType.None; mi.isReadable = true; mi.SaveAndReimport();
                var go = new GameObject(n); var m = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx)); PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); m.transform.SetParent(go.transform, true); var skin = ForgeBuilder.Skin(dir, n); Color glow = Color.black; Vector3 at = Vector3.zero;
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = r.GetComponent<MeshFilter>(); r.sharedMaterials = r.sharedMaterials.Select((x, i) => { if (x == null || !x.name.StartsWith("Glow")) return skin; var g = ForgeBuilder.Glow(dir, x); if (glow == Color.black) { glow = g.GetColor("_BaseColor"); at = r.transform.TransformPoint(mf.sharedMesh.GetSubMesh(i).bounds.center); } return g; }).ToArray();
                    if (hand == null) r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                }
                if (glow != Color.black) { var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(go.transform); l.transform.position = at; l.type = LightType.Point; l.color = glow / Mathf.Max(0.01f, glow.maxColorComponent); l.range = 5.5f; l.intensity = 4f; l.shadows = LightShadows.None; if (n.StartsWith("hall_")) { l.color = new Color(1f, 0.62f, 0.3f); l.intensity = 1.4f; l.transform.position += Vector3.up * 0.5f; } if (n.StartsWith("weapon_")) { l.range = 2.4f; l.intensity = 1.6f; } }
                if (hand != null)
                {
                    var was = AssetDatabase.LoadAssetAtPath<GameObject>(done); string keep = $"{dir}/W_before.prefab"; if (was != null && !File.Exists(keep)) File.Copy(done, keep); float low = 0;
                    if (was != null) { var t = Object.Instantiate(was); low = t.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y); Object.DestroyImmediate(t); } go.name = "W_" + n.Substring(7); m.transform.localPosition += Vector3.up * low;
                }
                var b = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((p, q) => { p.Encapsulate(q); return p; }); PrefabUtility.SaveAsPrefabAsset(go, done); Object.DestroyImmediate(go); log += $"{n} {b.size.x:F1}x{b.size.y:F1}x{b.size.z:F1} floor {b.min.y:F2}\n";
            }
            AssetDatabase.SaveAssets(); EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); return log;
        }
    }
}
