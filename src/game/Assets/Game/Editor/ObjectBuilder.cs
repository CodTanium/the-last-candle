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
        public static string Build(int max = 20, bool all = false)
        {
            AssetDatabase.Refresh(); Directory.CreateDirectory(Out); string log = ""; int made = 0;
            foreach (var dir in AssetDatabase.GetSubFolders(Root))
            {
                string n = Path.GetFileName(dir), fbx = $"{dir}/{n}.fbx", done = $"{Out}/{n}.prefab"; if (!File.Exists(fbx) || !File.Exists($"{dir}/{n}_Color.png") || !all && File.Exists(done) && File.GetLastWriteTimeUtc(done) > File.GetLastWriteTimeUtc(fbx)) continue; if (made++ >= max) { log += "MORE\n"; break; }
                ForgeBuilder.Pictures(dir, n); var mi = (ModelImporter)AssetImporter.GetAtPath(fbx); mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab; mi.importAnimation = mi.importCameras = mi.importLights = false; mi.animationType = ModelImporterAnimationType.None; mi.isReadable = true; mi.SaveAndReimport();
                var go = new GameObject(n); var m = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx)); PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); m.transform.SetParent(go.transform, true); var skin = ForgeBuilder.Skin(dir, n); Color glow = Color.black; Vector3 at = Vector3.zero;
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                {
                    var mf = r.GetComponent<MeshFilter>(); r.sharedMaterials = r.sharedMaterials.Select((x, i) => { if (x == null || !x.name.StartsWith("Glow")) return skin; var g = ForgeBuilder.Glow(dir, x); if (glow == Color.black) { glow = g.GetColor("_BaseColor"); at = r.transform.TransformPoint(mf.sharedMesh.GetSubMesh(i).bounds.center); } return g; }).ToArray();
                    r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                }
                if (glow != Color.black) { var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(go.transform); l.transform.position = at; l.type = LightType.Point; l.color = glow / Mathf.Max(0.01f, glow.maxColorComponent); l.range = 5.5f; l.intensity = 4f; l.shadows = LightShadows.None; }
                var b = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((p, q) => { p.Encapsulate(q); return p; }); PrefabUtility.SaveAsPrefabAsset(go, done); Object.DestroyImmediate(go); log += $"{n} {b.size.x:F1}x{b.size.y:F1}x{b.size.z:F1} floor {b.min.y:F2}\n";
            }
            AssetDatabase.SaveAssets(); EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); return log;
        }
    }
}
