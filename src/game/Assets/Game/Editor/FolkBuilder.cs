using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>The outfits came without heads. This cuts head, eyes and brows from the pack's full bodies, adds every hair style, and makes light cloth textures that take a colour. Run once: NewGame > Build the folk.</summary>
    public static class FolkBuilder
    {
        const string Src = "Assets/ThirdParty/quaternius-universal-base-characters/", Out = "Assets/Game/Generated/Folk", Cloths = "Assets/Game/Resources/Folk/";
        [MenuItem("NewGame/Build the folk")]
        public static string Build()
        {
            Directory.CreateDirectory(Out); string log = ""; foreach (var (from, to) in new[] { ("T_Peasant_BaseColor.png", "peasant"), ("T_Ranger_BaseColor.png", "ranger") }) Cloth("Assets/ThirdParty/quaternius-outfits-fantasy/" + from, to); foreach (var n in new[] { "peasant2", "ranger2" }) if (new FileInfo(Cloths + n + ".png").Length > 4000000) Cloth(Cloths + n + ".png", n);
            foreach (var p in Directory.GetFiles(Src, "*.png")) if (AssetImporter.GetAtPath(p) is TextureImporter ti && ti.maxTextureSize > 1024) { ti.maxTextureSize = 1024; ti.SaveAndReimport(); }
            var skinM = Mat("Skin m", "T_Superhero_Male_Ligh", Color.white, 0.32f); var skinF = Mat("Skin f", "T_Superhero_Female_Light_BaseColor", Color.white, 0.32f); var eyes = Mat("Eyes", "T_Eye_Brown", Color.white, 0.8f); var hair = Mat("Hair", null, Color.white, 0.25f); var dead = Mat("Dead skin", "T_Superhero_Male_Ligh", new Color(0.5f, 0.62f, 0.5f), 0.2f); var deadEye = Mat("Dead eyes", null, new Color(0.9f, 0.95f, 0.6f), 0.6f); deadEye.EnableKeyword("_EMISSION"); deadEye.SetColor("_EmissionColor", new Color(0.8f, 1f, 0.3f) * 1.6f);
            foreach (var id in new[] { "villager_m", "villager_f", "archer", "Warden", "husk" })
            {
                bool woman = id == "villager_f" || id == "archer", hood = id == "archer" || id == "Warden"; var path = $"Assets/Game/Resources/Characters/{id}.prefab"; var root = PrefabUtility.LoadPrefabContents(path); foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t != null && t.name.StartsWith("Folk ")).ToArray()) Object.DestroyImmediate(t.gameObject);
                var bones = new Dictionary<string, Transform>(); foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (!bones.ContainsKey(t.name)) bones[t.name] = t; var holder = root.GetComponentInChildren<SkinnedMeshRenderer>().transform.parent; var full = AssetDatabase.LoadAssetAtPath<GameObject>(Src + (woman ? "Superhero_Female_FullBody.fbx" : "Superhero_Male_FullBody.fbx"));
                foreach (var s in full.GetComponentsInChildren<SkinnedMeshRenderer>()) { string n = s.name.ToLower(); if (n.Contains("brow")) Add(s, "Folk Brows", s.sharedMesh, hair, holder, bones, true); else if (n.Contains("eye")) Add(s, "Folk Eyes", s.sharedMesh, id == "husk" ? deadEye : eyes, holder, bones, true); else Add(s, "Folk Head", Cut(s, woman), id == "husk" ? dead : woman ? skinF : skinM, holder, bones, true); }
                if (!hood && id != "husk") foreach (var f in Directory.GetFiles(Src, "Hair_*.fbx")) { var h = AssetDatabase.LoadAssetAtPath<GameObject>(f.Replace('\\', '/')); foreach (var r in h.GetComponentsInChildren<Renderer>()) { string hn = "Folk " + Path.GetFileNameWithoutExtension(f); if (r is SkinnedMeshRenderer sk) Add(sk, hn, sk.sharedMesh, hair, holder, bones, false); else if (bones.TryGetValue("Head", out var hb)) { var g = new GameObject(hn); bool man = hn.EndsWith("Buzzed") || hn.EndsWith("SimpleParted") || hn.EndsWith("Beard"); var turn = Quaternion.Euler(0f, 180f, 0f); /* the hair files look forwards, the bodies backwards; cut for a man's head at 1.60 m or a woman's at 1.55 m */ g.transform.SetPositionAndRotation(turn * r.transform.position + Vector3.up * (hb.position.y - (man ? 1.6f : 1.55f)), turn * r.transform.rotation); g.transform.localScale = r.transform.lossyScale; g.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh; g.AddComponent<MeshRenderer>().sharedMaterials = Enumerable.Repeat(hair, r.sharedMaterials.Length).ToArray(); UnityEditor.SceneManagement.EditorSceneManager.MoveGameObjectToScene(g, root.scene); g.transform.SetParent(hb, true); g.SetActive(false); } } }
                PrefabUtility.SaveAsPrefabAsset(root, path); log += $"{id} {root.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Folk "))}; "; PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets(); return log;
        }
        static void Add(SkinnedMeshRenderer s, string name, Mesh m, Material mat, Transform holder, Dictionary<string, Transform> bones, bool on)
        {
            var g = new GameObject(name); g.transform.SetParent(holder, false); var r = g.AddComponent<SkinnedMeshRenderer>(); bones.TryGetValue("Head", out var head); r.bones = s.bones.Select(b => b != null && bones.TryGetValue(b.name, out var t) ? t : head).ToArray(); r.rootBone = head; r.sharedMesh = m; r.sharedMaterials = Enumerable.Repeat(mat, m.subMeshCount).ToArray(); r.localBounds = new Bounds(Vector3.zero, Vector3.one * 0.5f); r.updateWhenOffscreen = true; g.SetActive(on);
        }
        static Mesh Cut(SkinnedMeshRenderer s, bool woman)
        {
            var src = s.sharedMesh; var keep = new HashSet<int>(); for (int i = 0; i < s.bones.Length; i++) if (s.bones[i] != null && (s.bones[i].name == "Head" || s.bones[i].name == "neck_01")) keep.Add(i); var w = src.boneWeights; bool In(int v) { var b = w[v]; float k = 0; if (keep.Contains(b.boneIndex0)) k += b.weight0; if (keep.Contains(b.boneIndex1)) k += b.weight1; if (keep.Contains(b.boneIndex2)) k += b.weight2; if (keep.Contains(b.boneIndex3)) k += b.weight3; return k > 0.45f; }
            var m = Object.Instantiate(src); var t = src.triangles; var o = new List<int>(); for (int i = 0; i < t.Length; i += 3) if (In(t[i]) && In(t[i + 1]) && In(t[i + 2])) { o.Add(t[i]); o.Add(t[i + 1]); o.Add(t[i + 2]); } m.subMeshCount = 1; m.SetTriangles(o, 0); m.Optimize(); return Keep(m, $"{Out}/Head {(woman ? "f" : "m")}.asset");
        }
        static T Keep<T>(T a, string path) where T : Object { var old = AssetDatabase.LoadAssetAtPath<T>(path); if (old == null) { AssetDatabase.CreateAsset(a, path); return a; } EditorUtility.CopySerialized(a, old); EditorUtility.SetDirty(old); return old; }
        static Material Mat(string name, string tex, Color c, float smooth) { var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); if (tex != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Src + tex + ".png")); return Keep(m, $"{Out}/{name}.mat"); }
        /// <summary>Folds and seams stay, the dark dye goes: a pale cloth that shows any colour given to it.</summary>
        static void Cloth(string from, string name)
        {
            var s = new Texture2D(2, 2); s.LoadImage(File.ReadAllBytes(from)); const int N = 1024; var p = new Color[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { var c = s.GetPixelBilinear((x + 0.5f) / N, (y + 0.5f) / N); float l = c.grayscale; float up = Mathf.Pow(Mathf.Clamp01(l), 0.55f) * 1.35f / Mathf.Max(l, 0.02f); var g = new Color(c.r * up, c.g * up, c.b * up, 1); p[y * N + x] = Color.Lerp(g, Color.white * g.grayscale, 0.45f); p[y * N + x].a = 1; }
            var d = new Texture2D(N, N, TextureFormat.RGBA32, false); d.SetPixels(p); File.WriteAllBytes(Cloths + name + ".png", d.EncodeToPNG()); AssetDatabase.ImportAsset(Cloths + name + ".png"); Object.DestroyImmediate(s); Object.DestroyImmediate(d);
        }
    }
}
