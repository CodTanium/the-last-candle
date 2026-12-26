using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>Turns what tools/blender/forge.py made (Models/Forge/name) into a character the game can use: humanoid rig, one material from the baked pictures, glowing eyes, prefab in Resources/Characters. After it: Gait.Measure + Gait.Contact.</summary>
    public static class ForgeBuilder
    {
        const string Root = "Assets/Game/Models/Forge";
        static readonly string[] Bones = { "Hips", "Spine", "Chest", "Neck", "Head" }, Sided = { "Shoulder", "UpperArm", "LowerArm", "Hand", "UpperLeg", "LowerLeg", "Foot", "Toes" };

        public static string Build(int max = 12, bool all = false)
        {
            AssetDatabase.Refresh(); var log = ""; int made = 0; var stiff = new HashSet<string>(File.ReadAllLines("Assets/Game/Resources/Data/bestiary.txt").Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('|')).Where(p => p[2] != "X" && (p[6] is "ghoul" or "skull" or "sack" or "candle" or "stone" or "cage" or "mushroom" || p[4] == "fat")).Select(p => p[0])) { "bone_thrall", "treant", "puglin" };
            foreach (var dir in AssetDatabase.GetSubFolders(Root))
            {
                string n = Path.GetFileName(dir), fbx = $"{dir}/{n}.fbx"; if (!File.Exists(fbx) || !File.Exists($"{dir}/{n}_Color.png")) continue; string done = $"Assets/Game/Resources/Characters/{n}.prefab"; if (!all && File.Exists(done) && File.GetLastWriteTimeUtc(done) > File.GetLastWriteTimeUtc(fbx)) continue; if (made >= max) { log += "MORE\n"; break; } made++;
                Pictures(dir, n);
                var mi = (ModelImporter)AssetImporter.GetAtPath(fbx); mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard; mi.materialLocation = ModelImporterMaterialLocation.InPrefab; mi.importAnimation = false; mi.importCameras = mi.importLights = false; mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mi.optimizeGameObjects = false; mi.humanDescription = Human(fbx); mi.SaveAndReimport();
                var skin = Skin(dir, n); var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx); var avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault(); if (avatar == null || !avatar.isHuman) { log += $"{n}: NOT HUMAN\n"; continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src); PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); go.name = n;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.sharedMaterials = r.sharedMaterials.Select(m => m != null && m.name.StartsWith("Glow") ? Glow(dir, m) : skin).ToArray(); if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = false; var b = s.localBounds; b.Expand(b.size * 0.4f); s.localBounds = b; } }
                var a = go.GetComponent<Animator>(); if (a == null) a = go.AddComponent<Animator>(); a.avatar = avatar; a.applyRootMotion = false; a.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"Assets/Game/Generated/Anim/{(stiff.Contains(n) ? "Husk" : "Soldier")}.controller");
                var info = go.AddComponent<ModelInfo>(); info.TintStrength = 0.15f; info.YawFix = 180f; info.Source = "tools/blender/forge.py"; string path = $"Assets/Game/Resources/Characters/{n}.prefab";
                var old = AssetDatabase.LoadAssetAtPath<GameObject>(path); var was = old != null ? old.GetComponent<ModelInfo>() : null; if (was != null) { info.Walk = was.Walk; info.Run = was.Run; info.WalkAt = was.WalkAt; info.RunAt = was.RunAt; info.Steps = was.Steps; }
                PrefabUtility.SaveAsPrefabAsset(go, path); Object.DestroyImmediate(go); log += $"{n}: human, height {CharacterVisual.Height(src):F2}\n";
            }
            AssetDatabase.SaveAssets(); EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); return log;
        }

        public static void Pictures(string dir, string n) { Picture($"{dir}/{n}_Color.png", true, false); Picture($"{dir}/{n}_Normal.png", false, true); Picture($"{dir}/{n}_Mask.png", false, false); }
        static void Picture(string path, bool colour, bool normal)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(path); t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = colour; t.alphaSource = colour || normal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput; t.maxTextureSize = 1024; t.mipmapEnabled = true; t.SaveAndReimport();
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
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = n + "_Skin" }; m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{n}_Color.png")); m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{n}_Normal.png")); m.EnableKeyword("_NORMALMAP");
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{n}_Mask.png"); m.SetTexture("_MetallicGlossMap", mask); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 0.85f); m.SetTexture("_OcclusionMap", mask); m.EnableKeyword("_OCCLUSIONMAP"); m.SetColor("_BaseColor", Color.white); m.enableInstancing = true; return Keep($"{dir}/{n}_Skin.mat", m);
        }
        public static Material Glow(string dir, Material from)
        {
            var c = from.HasProperty("_BaseColor") ? from.GetColor("_BaseColor") : from.color; var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = from.name.Replace('.', '_') }; m.SetColor("_BaseColor", c); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", c * 3.2f); return Keep($"{dir}/{m.name}.mat", m);
        }
    }
}
