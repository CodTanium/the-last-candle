using System.Collections.Generic;
using System.IO;
using System.Linq;
using TypeO.Core;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>Turns what tools/blender/forge.py made (Models/Forge/name) into a character the game can use: humanoid rig, one material from the baked pictures, glowing eyes, prefab in Resources/Characters. After it: Gait.Measure + Gait.Contact.</summary>
    public static class ForgeBuilder
    {
        const string Root = "Assets/Game/Models/Forge"; public const string Rich = "Assets/Game/Models/Remodel";
        static readonly string[] Bones = { "Hips", "Spine", "Chest", "Neck", "Head" }, Sided = { "Shoulder", "UpperArm", "LowerArm", "Hand", "UpperLeg", "LowerLeg", "Foot", "Toes" };

        public static string Build(int max = 12, bool all = false)
        {
            AssetDatabase.Refresh(); var log = ""; int made = 0; var stiff = new HashSet<string>(File.ReadAllLines("Assets/Game/Resources/Data/bestiary.txt").Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('|')).Where(p => p[2] != "X" && (p[6] is "ghoul" or "skull" or "sack" or "candle" or "stone" or "cage" or "mushroom" || p[4] == "fat")).Select(p => p[0])) { "bone_thrall", "treant", "puglin", "hollow_husk", "vine_brute", "spore_toad", "drowned_sailor", "lamp_diver" };
            foreach (var first in AssetDatabase.GetSubFolders(Root).Concat(new[] { "hollow_husk", "gloam_archer", "mire_stalker", "thorn_shaman", "vine_brute", "spore_toad", "canopy_hunter", "needle_wasp", "drowned_sailor", "brine_crawler", "pipe_eel", "lamp_diver", "torpedo_haunt", "rootking", "iron_leviathan" }.Select(x => $"{Rich}/{x}")))   // the last two were never made by forge.py
            {
                string n = Path.GetFileName(first), dir = Best(first, n), fbx = $"{dir}/{n}.fbx"; if (!File.Exists(fbx) || !HasPicture(dir, n)) continue; string done = $"Assets/Game/Resources/Characters/{n}.prefab"; if (!all && File.Exists(done) && File.GetLastWriteTimeUtc(done) > File.GetLastWriteTimeUtc(fbx)) continue; if (made >= max) { log += "MORE\n"; break; } made++;
                Pictures(dir, n);
                var mi = (ModelImporter)AssetImporter.GetAtPath(fbx); mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab; mi.importAnimation = false; mi.importCameras = mi.importLights = false; mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mi.optimizeGameObjects = false; mi.humanDescription = Human(fbx); mi.SaveAndReimport();
                var skin = Skin(dir, n); var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx); var avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault(); if (avatar == null || !avatar.isHuman) { log += $"{n}: NOT HUMAN\n"; continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src); PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); go.name = n;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.name.StartsWith("Glow") ? Glow(dir, m) : skin).ToArray(); if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = false; var b = s.localBounds; b.Expand(b.size * 0.4f); s.localBounds = b; } }
                var a = go.GetComponent<Animator>(); if (a == null) a = go.AddComponent<Animator>(); a.avatar = avatar; a.applyRootMotion = false; a.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"Assets/Game/Generated/Anim/{(stiff.Contains(n) ? "Husk" : "Soldier")}.controller");
                var info = go.AddComponent<ModelInfo>(); info.TintStrength = 0.15f; info.YawFix = 180f; info.Source = dir == first ? "tools/blender/forge.py" : "tools/remodel/rich.py"; string path = $"Assets/Game/Resources/Characters/{n}.prefab";
                var old = AssetDatabase.LoadAssetAtPath<GameObject>(path); var was = old != null ? old.GetComponent<ModelInfo>() : null; if (was != null) { info.Walk = was.Walk; info.Run = was.Run; info.WalkAt = was.WalkAt; info.RunAt = was.RunAt; info.Steps = was.Steps; info.Pin = was.Pin; info.OwnArmour = was.OwnArmour; info.TintStrength = was.TintStrength; info.YawFix = was.YawFix; }
                var wore = old != null ? old.GetComponent<Animator>() : null; if (wore != null && wore.runtimeAnimatorController != null) a.runtimeAnimatorController = wore.runtimeAnimatorController;   // a new body never changes how a monster moves
                PrefabUtility.SaveAsPrefabAsset(go, path); Object.DestroyImmediate(go); log += $"{n}: human, height {CharacterVisual.Height(src):F2}\n";
            }
            AssetDatabase.SaveAssets(); EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); return log;
        }

        /// <summary>The folder a model comes from: the improved one (Models/Remodel, made by tools/remodel/rich.sh) when it is there and not switched off, else the first version.</summary>
        public static string Best(string first, string n) { string r = $"{Rich}/{n}"; return File.Exists($"{r}/{n}.fbx") && HasPicture(r, n) && !File.Exists($"{r}/OFF.txt") ? r : first; }
        public static bool HasPicture(string dir, string n) => File.Exists($"{dir}/{n}_Color.png") || File.Exists($"{dir}/{n}_Color.jpg");
        static string Pic(string dir, string n, string tag) => File.Exists($"{dir}/{n}_{tag}.jpg") ? $"{dir}/{n}_{tag}.jpg" : $"{dir}/{n}_{tag}.png";
        public static void Pictures(string dir, string n) { Picture(Pic(dir, n, "Color"), true, false); Picture(Pic(dir, n, "Normal"), false, true); Picture(Pic(dir, n, "Mask"), false, false); }
        static void Picture(string path, bool colour, bool normal)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(path); t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = colour; t.alphaSource = colour || normal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput; bool rich = path.StartsWith(Rich); bool boss = Bestiary.Bosses.Any(b => path.Contains("/" + b.Model + "/")) || path.Contains("/rootking/") || path.Contains("/iron_leviathan/"); t.maxTextureSize = path.Contains("/iron_leviathan/") ? 4096 : rich && boss ? 2048 : 1024;   // seen from above 1024 is enough; the grain below fills in the rest up close
            t.mipmapEnabled = true; if (rich) { t.anisoLevel = 4; t.textureCompression = colour || normal ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed; } t.SaveAndReimport();
        }

        static HumanDescription Human(string fbx)
        {
            var h = new HumanDescription { upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f, armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0f, hasTranslationDoF = false }; var list = new List<HumanBone>();
            void Add(string bone, string human) => list.Add(new HumanBone { boneName = bone, humanName = human, limit = new HumanLimit { useDefaultValues = true } });
            foreach (var b in Bones) Add(b, b); foreach (var b in Sided) foreach (var d in "LR") Add($"{b}.{d}", (d == 'L' ? "Left" : "Right") + b);
            h.human = list.ToArray(); h.skeleton = AssetDatabase.LoadAssetAtPath<GameObject>(fbx).GetComponentsInChildren<Transform>().Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray(); return h;
        }

        static Material Keep(string path, Material m) { var old = AssetDatabase.LoadAssetAtPath<Material>(path); if (old == null) { AssetDatabase.CreateAsset(m, path); return m; } EditorUtility.CopySerialized(m, old); return old; }
        public static Material Skin(string dir, string n)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = n + "_Skin" }; m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Pic(dir, n, "Color"))); m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Pic(dir, n, "Normal"))); m.EnableKeyword("_NORMALMAP");
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{n}_Mask.png"); m.SetTexture("_MetallicGlossMap", mask); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 0.85f); m.SetTexture("_OcclusionMap", mask); m.EnableKeyword("_OCCLUSIONMAP"); m.SetColor("_BaseColor", Color.white); m.enableInstancing = true; Detail(m, dir.StartsWith(Rich) ? 1f : 0f); return Keep($"{dir}/{n}_Skin.mat", m);
        }
        /// <summary>A second, finely tiled relief on top of the baked one (pores, pitting, scratches): sharp from very near without larger pictures.</summary>
        public static void Detail(Material m, float power, float tiles = 9f)
        {
            if (power <= 0f) return; const string P = "Assets/Game/Resources/Materials/DetailGrain.png"; var ti = AssetImporter.GetAtPath(P) as TextureImporter; if (ti == null) return; if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.wrapMode = TextureWrapMode.Repeat; ti.anisoLevel = 4; ti.mipmapEnabled = true; ti.SaveAndReimport(); }
            m.SetTexture("_DetailNormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(P)); m.SetTextureScale("_DetailAlbedoMap", Vector2.one * tiles); m.SetFloat("_DetailNormalMapScale", power); m.SetFloat("_DetailAlbedoMapScale", 1f); m.EnableKeyword("_DETAIL_MULX2");
        }
        /// <summary>Gives every finished model the grain and the picture sizes above, without importing the meshes again.</summary>
        public static string Grain()
        {
            int n = 0, pics = 0; foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Rich })) { var p = AssetDatabase.GUIDToAssetPath(guid); if (!p.EndsWith("_Skin.mat")) continue; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m.GetTexture("_DetailNormalMap") == null) { Detail(m, 1f); EditorUtility.SetDirty(m); n++; } string dir = Path.GetDirectoryName(p).Replace('\\', '/'), id = Path.GetFileName(dir); bool boss = Bestiary.Bosses.Any(b => b.Model == id) || id is "rootking" or "iron_leviathan"; int want = boss ? 2048 : 1024; foreach (var tag in new[] { "Color", "Normal" }) if (AssetImporter.GetAtPath(Pic(dir, id, tag)) is TextureImporter t && t.maxTextureSize != want) { t.maxTextureSize = want; t.SaveAndReimport(); pics++; } if (pics > 40) { AssetDatabase.SaveAssets(); return $"MORE grain {n} pictures {pics}"; } }
            AssetDatabase.SaveAssets(); return $"done grain {n} pictures {pics}";
        }
        public static Material Glow(string dir, Material from)
        {
            var c = from.HasProperty("_BaseColor") ? from.GetColor("_BaseColor") : from.color; var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = from.name.Replace('.', '_') }; m.SetColor("_BaseColor", c); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", c * (dir.StartsWith(Rich) ? 2.4f : 3.2f)); return Keep($"{dir}/{m.name}.mat", m);
        }
    }
}
