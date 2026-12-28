using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TypeO.EditorTools
{
    /// <summary>
    /// Puts a reworked model (made in Blender, folder Models/Remodel/id) on an existing character prefab. The prefab keeps its own
    /// skeleton, Animator and ModelInfo, so every animation still fits; only the drawn parts change. The first run saves the old
    /// prefab in id/Backup and, for the villagers, as Resources/Characters/Prefab_Classic. Restore(id) puts the old one back.
    /// </summary>
    public static class RemodelBuilder
    {
        const string Root = "Assets/Game/Models/Remodel", Chars = "Assets/Game/Resources/Characters", Holder = "Remodel";
        [Serializable] public class Part { public string name, set; public bool doubleSided; public string[] replaces = new string[0]; public float[] emission; }
        [Serializable] public class Plan { public string id, prefab; public bool ownArmour, noClassic; public Part[] meshes; }
        static Plan Read(string id) => JsonUtility.FromJson<Plan>(File.ReadAllText($"{Root}/{id}/{id}.json"));

        public static string Build(string id)
        {
            AssetDatabase.Refresh(); string dir = $"{Root}/{id}", fbx = $"{dir}/{id}.fbx"; var plan = Read(id); string path = $"{Chars}/{plan.prefab}.prefab", back = $"{dir}/Backup/{plan.prefab}_before.prefab", log = "";
            if (!File.Exists(path)) return "ERROR: no prefab " + path; if (!File.Exists(fbx)) return "ERROR: no " + fbx;
            Directory.CreateDirectory($"{dir}/Backup"); Directory.CreateDirectory($"{dir}/Mesh");
            if (!File.Exists(back)) { File.Copy(path, back); log += "backup made; "; }
            string classic = $"{Chars}/{plan.prefab}_Classic.prefab"; if (!plan.noClassic && !File.Exists(classic)) { File.Copy(back, classic); log += "classic made for villagers; "; }
            AssetDatabase.Refresh();

            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx); mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = mi.importCameras = mi.importLights = false; mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar; mi.optimizeGameObjects = false;
            mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.skinWeights = ModelImporterSkinWeights.Standard; mi.indexFormat = ModelImporterIndexFormat.Auto; mi.meshCompression = ModelImporterMeshCompression.Off; mi.importBlendShapes = false; mi.SaveAndReimport();
            var mats = new Dictionary<string, Material>(); foreach (var p in plan.meshes) if (!mats.ContainsKey(Key(p))) mats[Key(p)] = Skin(dir, p);

            var was = AssetDatabase.LoadAssetAtPath<GameObject>(back); float before = CharacterVisual.Height(was); var on = was.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First().gameObject.activeSelf);
            var root = PrefabUtility.LoadPrefabContents(path); var src = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            try
            {
                var old = root.transform.Find(Holder); if (old != null) Object.DestroyImmediate(old.gameObject);   // only what an earlier run of this builder made
                src.transform.position = Vector3.zero; var bones = new Dictionary<string, Transform>(); foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (!bones.ContainsKey(t.name)) bones[t.name] = t;
                var used = src.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(s => s.bones).Where(b => b != null).Distinct().ToArray();
                float Off() { float m = 0; foreach (var b in used) if (bones.TryGetValue(b.name, out var q)) m = Mathf.Max(m, Vector3.Distance(b.position, q.position)); return m; }
                float off = Off(); if (off > 0.02f) { var r0 = src.transform.rotation; src.transform.rotation = Quaternion.Euler(0, 180, 0) * r0; float o2 = Off(); if (o2 < off) { off = o2; log += "turned 180; "; } else src.transform.rotation = r0; }
                if (off > 0.02f) return $"ERROR: skeletons do not match, worst bone is {off:F3} m away (size or rest pose differs)"; log += $"bones fit within {off * 1000:F1} mm; ";

                var gone = new HashSet<string>(plan.meshes.SelectMany(p => p.replaces ?? new string[0])); foreach (var n in gone) if (!bones.ContainsKey(n)) return "ERROR: 'replaces' names an unknown part: " + n;
                foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.gameObject.SetActive(!gone.Contains(r.name) && (!on.TryGetValue(r.name, out var a) || a));
                var like = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => gone.Contains(r.name)); var holder = new GameObject(Holder).transform; holder.SetParent(root.transform, false); int tris = 0;
                foreach (var p in plan.meshes)
                {
                    var s = src.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(x => x.name == p.name || x.sharedMesh.name == p.name); if (s == null) return "ERROR: the FBX has no skinned mesh " + p.name;
                    var m = Object.Instantiate(s.sharedMesh); m.name = p.name; var bp = m.bindposes; var to = new Transform[s.bones.Length]; string lost = "";
                    for (int i = 0; i < to.Length; i++) { var b = s.bones[i]; var q = b; while (q != null && !bones.ContainsKey(q.name)) q = q.parent; if (q == null) return $"ERROR: bone {b.name} has no partner"; if (q != b) lost += b.name + " "; to[i] = bones[q.name]; bp[i] = to[i].worldToLocalMatrix * (b.localToWorldMatrix * bp[i]); }
                    if (lost != "") log += $"{p.name}: bones moved to their parent: {lost}; "; m.bindposes = bp;
                    int loose = m.boneWeights.Count(w => w.weight0 + w.weight1 + w.weight2 + w.weight3 < 0.99f); if (loose > 0) return $"ERROR: {p.name} has {loose} points without full bone weights"; if (m.uv.Length == 0) return $"ERROR: {p.name} has no UV";
                    m.UploadMeshData(false); m = Keep(m, $"{dir}/Mesh/{p.name}.asset"); var g = new GameObject(p.name); g.transform.SetParent(holder, false); g.layer = root.layer; var r = g.AddComponent<SkinnedMeshRenderer>();
                    r.sharedMesh = m; r.bones = to; r.rootBone = like != null && like.rootBone != null ? like.rootBone : to[0]; r.sharedMaterials = Enumerable.Repeat(mats[Key(p)], m.subMeshCount).ToArray(); r.quality = SkinQuality.Bone4; r.updateWhenOffscreen = true; r.localBounds = Around(m, r.rootBone, to, bp);
                    if (p.name.StartsWith("Folk Extra")) g.SetActive(false);   // worn by some villagers: Runtime/Folk.cs decides
                    for (int i = 0; i < m.subMeshCount; i++) tris += (int)m.GetIndexCount(i) / 3;
                }
                var info = root.GetComponent<ModelInfo>(); if (info == null) info = root.AddComponent<ModelInfo>(); info.OwnArmour = plan.ownArmour; PrefabUtility.SaveAsPrefabAsset(root, path);
                float after = CharacterVisual.Height(AssetDatabase.LoadAssetAtPath<GameObject>(path)); log += $"{plan.meshes.Length} meshes, {tris} triangles, height {before:F3} -> {after:F3}" + (Mathf.Abs(after / before - 1) > 0.03f ? " WARNING: the game scales by height, so the body changes size" : "");
            }
            finally { Object.DestroyImmediate(src); PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets(); return "REMODEL OK " + id + ": " + log;
        }

        /// <summary>The old prefab, byte for byte. New files stay on disk.</summary>
        public static string Restore(string id)
        {
            var plan = Read(id); string back = $"{Root}/{id}/Backup/{plan.prefab}_before.prefab", path = $"{Chars}/{plan.prefab}.prefab"; if (!File.Exists(back)) return "ERROR: no backup " + back;
            File.Copy(back, path, true); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); return "RESTORED " + path;
        }

        static string Key(Part p) => p.set + (p.doubleSided ? "_2s" : "") + (p.emission != null && p.emission.Length == 3 ? "_glow_" + string.Join("_", p.emission) : "");
        /// <summary>The rest-pose box of the mesh, seen from the root bone.</summary>
        static Bounds Around(Mesh m, Transform rootBone, Transform[] to, Matrix4x4[] bp)
        {
            var v = m.vertices; var w = m.boneWeights; var b = new Bounds(); for (int i = 0; i < v.Length; i++) { var p = rootBone.InverseTransformPoint((to[w[i].boneIndex0].localToWorldMatrix * bp[w[i].boneIndex0]).MultiplyPoint3x4(v[i])); if (i == 0) b = new Bounds(p, Vector3.zero); else b.Encapsulate(p); } return b;
        }
        static T Keep<T>(T a, string path) where T : Object { var old = AssetDatabase.LoadAssetAtPath<T>(path); if (old == null) { AssetDatabase.CreateAsset(a, path); return a; } EditorUtility.CopySerialized(a, old); EditorUtility.SetDirty(old); Object.DestroyImmediate(a); return old; }
        static Texture2D Picture(string path, bool colour, bool normal)
        {
            if (File.Exists(Path.ChangeExtension(path, ".jpg"))) path = Path.ChangeExtension(path, ".jpg");
            if (!File.Exists(path)) return null; var t = (TextureImporter)AssetImporter.GetAtPath(path); t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = colour; t.alphaSource = colour || normal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false;
            t.mipmapEnabled = true; t.streamingMipmaps = false; t.anisoLevel = 8; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear; t.maxTextureSize = 4096; t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 4096, format = normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7, compressionQuality = 50 }); t.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Material Skin(string dir, Part p)
        {
            var c = Picture($"{dir}/{p.set}_Color.png", true, false); var n = Picture($"{dir}/{p.set}_Normal.png", false, true); var k = Picture($"{dir}/{p.set}_Mask.png", false, false); var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", c); m.SetColor("_BaseColor", Color.white); if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            if (k != null) { m.SetTexture("_MetallicGlossMap", k); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); m.SetTexture("_OcclusionMap", k); m.SetFloat("_OcclusionStrength", 1f); m.EnableKeyword("_OCCLUSIONMAP"); }
            if (p.doubleSided) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
            if (p.emission != null && p.emission.Length == 3) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", new Color(p.emission[0], p.emission[1], p.emission[2])); }
            m.name = Key(p); return Keep(m, $"{dir}/{Key(p)}.mat");
        }
    }
}
