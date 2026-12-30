using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine; using UnityEngine.Rendering.Universal;
namespace TypeO.EditorTools
{
    /// <summary>Puts the finer light on what is already built: roughness maps (tools/textures/rough.py) on stone and ground, the shader Flesh on bodies, clothes and weapons, and a small renderer without extras for the mirror camera. Dress() runs at the end of every map build.</summary>
    public static class Craft
    {
        const string Rough = "Assets/Game/Textures/Rough"; static readonly (string from, string nrm, string to)[] Slots = { ("_Map", "_Nrm", "_Rgh"), ("_Pave", "_PaveN", "_PaveR"), ("_Dirt", "", "_DirtR") };
        static IEnumerable<Material> All(params string[] shaders) => AssetDatabase.FindAssets("t:Material", new[] { "Assets/Game" }).Select(AssetDatabase.GUIDToAssetPath).Distinct().Select(AssetDatabase.LoadAssetAtPath<Material>).Where(m => m != null && m.shader != null && shaders.Contains(m.shader.name));
        static string Near(string colour) { var f = Path.GetFileNameWithoutExtension(colour); int i = f.LastIndexOf("_Color", System.StringComparison.OrdinalIgnoreCase); if (i < 0) i = f.LastIndexOf("_diff", System.StringComparison.OrdinalIgnoreCase); string stem = i < 0 ? f : f.Substring(0, i); return Directory.GetFiles(Path.GetDirectoryName(colour)).Where(x => !x.EndsWith(".meta") && Path.GetFileName(x).StartsWith(stem)).FirstOrDefault(x => Path.GetFileNameWithoutExtension(x).ToLowerInvariant() is var l && (l.Contains("normalgl") || l.Contains("nor_gl") || l.EndsWith("_normal")))?.Replace('\\', '/'); }
        /// <summary>Writes Temp/rough.txt: name | colour | normal, for every photo that stone and ground use.</summary>
        public static string List()
        {
            var d = new SortedDictionary<string, string>(); var no = new List<string>(); foreach (var m in All("NewGame/Carved", "NewGame/Land")) foreach (var (from, nrm, to) in Slots) { if (!m.HasProperty(from) || m.GetTexture(from) is not Texture2D t) continue; var p = AssetDatabase.GetAssetPath(t); var n = nrm != "" && m.GetTexture(nrm) is Texture2D nt ? AssetDatabase.GetAssetPath(nt) : Near(p); if (string.IsNullOrEmpty(p) || string.IsNullOrEmpty(n)) { no.Add(m.name + from); continue; } d[t.name] = $"{t.name}|{Path.GetFullPath(p)}|{Path.GetFullPath(n)}"; }
            File.WriteAllLines("Temp/rough.txt", d.Values); return $"photos {d.Count}, without relief: {string.Join(", ", no.Distinct().Take(12))}";
        }
        public static int Dress()
        {
            int n = 0; if (Directory.Exists(Rough)) foreach (var f in Directory.GetFiles(Rough, "*.jpg")) if (AssetImporter.GetAtPath(f.Replace('\\', '/')) is TextureImporter ti && (ti.sRGBTexture || ti.maxTextureSize != 1024)) { ti.sRGBTexture = false; ti.maxTextureSize = 1024; ti.anisoLevel = 4; ti.SaveAndReimport(); }
            foreach (var m in All("NewGame/Carved", "NewGame/Land")) { bool c = false; foreach (var (from, _, to) in Slots) { if (!m.HasProperty(from) || m.GetTexture(from) is not Texture2D t) continue; var r = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Rough}/{t.name}_Rough.jpg"); if (r != null && m.GetTexture(to) != r) { m.SetTexture(to, r); c = true; } } if (c) { EditorUtility.SetDirty(m); n++; } }
            return n;
        }
        /// <summary>How much light goes through this body.</summary>
        static float Soft(string path)
        {
            var id = Path.GetFileName(Path.GetDirectoryName(path)).ToLowerInvariant(); var n = Path.GetFileNameWithoutExtension(path).ToLowerInvariant(); if (n is "skin" or "face" or "head") return 0.9f; if (n is "dye" or "wool" or "winter_2s" or "cloak" or "outfit") return 0.3f; if (n is "gear" or "glow") return 0f; if (!n.EndsWith("_skin")) return 0f;
            foreach (var hard in new[] { "golem", "statue", "stone", "skeleton", "bone", "iron", "clock", "brass", "steel", "sword", "axe", "mace", "hammer", "chest", "barrel", "rock" }) if (id.Contains(hard)) return 0f; return Resources.Load<GameObject>("Characters/" + id) != null ? 0.65f : 0.1f;
        }
        public static string Bodies()
        {
            var sh = Shader.Find("NewGame/Flesh"); if (sh == null || !sh.isSupported) return "no shader"; int n = 0, soft = 0; foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Game/Models/Remodel" })) { var p = AssetDatabase.GUIDToAssetPath(g); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null || m.shader.name is not ("Universal Render Pipeline/Lit" or "NewGame/Flesh") || m.IsKeywordEnabled("_PARALLAXMAP")) continue; float k = Soft(p); int q = m.renderQueue; m.shader = sh; m.renderQueue = q; m.SetFloat("_ClearCoatMask", k); EditorUtility.SetDirty(m); n++; if (k > 0.2f) soft++; } AssetDatabase.SaveAssets(); return $"bodies {n}, light goes through {soft}";
        }
        public static string MirrorRenderer()
        {
            const string from = "Assets/Settings/PC_Renderer.asset", to = "Assets/Settings/Mirror_Renderer.asset"; if (AssetDatabase.LoadAssetAtPath<UniversalRendererData>(to) == null) { AssetDatabase.CopyAsset(from, to); var r = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(to); foreach (var o in AssetDatabase.LoadAllAssetsAtPath(to)) if (o is ScriptableRendererFeature) Object.DestroyImmediate(o, true); var so = new SerializedObject(r); so.FindProperty("m_RendererFeatures").ClearArray(); so.FindProperty("m_RendererFeatureMap").ClearArray(); so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(r); }
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); var s = new SerializedObject(a); var l = s.FindProperty("m_RendererDataList"); if (l.arraySize < 2) { l.arraySize = 2; l.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(to); s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a); } AssetDatabase.SaveAssets(); return "renderers " + a.rendererDataList.Length;
        }
        public static string Go() => $"{MirrorRenderer()}; {Bodies()}; stone and ground {Dress()}";
    }
}
