using System.Collections.Generic;
using System.IO;
using System.Linq;
using TypeO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>
    /// Fallen soldiers: a living character is put into a pose (a death clip, then single muscles bent), frozen into one plain mesh, darkened by soot. No bones, no scripts: a hundred of them cost nothing.
    /// Saved in Generated/Fallen; Get(name) gives a prefab. Change a pose here and delete nothing: Make(true) writes them again.
    /// </summary>
    public static class FallenBuilder
    {
        const string Dir = "Assets/Game/Generated/Fallen"; sealed class Pose { public string Id, Body, Clip = "Death01"; public float At = 1f, Roll, Pitch; public Color Soot = new Color(0.92f, 0.88f, 0.86f); public (string m, float v)[] Bend = new (string, float)[0]; }
        static readonly (string, float)[] Limp = { ("Head Nod Down-Up", -0.5f), ("Head Turn Left-Right", 0.5f) };
        static readonly Pose[] All =
        {
            new Pose { Id = "back", Body = "tomb_guard" }, new Pose { Id = "back_knight", Body = "grave_knight", Bend = new[] { ("Left Upper Leg Front-Back", 0.5f), ("Left Lower Leg Stretch", -0.3f), ("Right Arm Down-Up", 0.55f), ("Head Turn Left-Right", -0.7f) } },
            new Pose { Id = "face", Body = "tomb_guard", Roll = 180f, Bend = new[] { ("Left Arm Down-Up", 0.9f), ("Left Forearm Stretch", 0.7f), ("Right Upper Leg Front-Back", 0.45f), ("Right Lower Leg Stretch", -0.4f), ("Head Turn Left-Right", 0.8f) } },
            new Pose { Id = "crawl", Body = "grave_knight", Roll = 180f, Bend = new[] { ("Right Arm Down-Up", 1f), ("Right Arm Front-Back", 0.1f), ("Right Forearm Stretch", 0.95f), ("Left Arm Down-Up", -0.1f), ("Left Forearm Stretch", -0.6f), ("Left Upper Leg In-Out", 0.7f), ("Left Lower Leg Stretch", -0.5f) } },
            new Pose { Id = "side", Body = "Warden_Classic", Roll = 95f, Soot = new Color(0.75f, 0.73f, 0.76f), Bend = new[] { ("Left Upper Leg Front-Back", -0.3f), ("Left Lower Leg Stretch", -0.5f), ("Right Upper Leg Front-Back", 0.1f), ("Right Lower Leg Stretch", -0.2f), ("Spine Front-Back", 0.7f), ("Chest Front-Back", 0.5f), ("Left Arm Front-Back", 0.5f) } },
            new Pose { Id = "human", Body = "Warden_Classic", Soot = new Color(0.75f, 0.73f, 0.76f), Bend = new[] { ("Right Arm Down-Up", 0.4f), ("Left Lower Leg Stretch", -0.35f), ("Left Upper Leg Front-Back", 0.35f) } },
            new Pose { Id = "kneel", Body = "tomb_guard", Clip = "Fixing_Kneeling", At = 0.35f, Bend = new[] { ("Spine Front-Back", -0.75f), ("Chest Front-Back", -0.7f), ("Head Nod Down-Up", -0.95f), ("Neck Nod Down-Up", -0.8f), ("Left Arm Down-Up", -0.75f), ("Right Arm Down-Up", -0.75f), ("Left Forearm Stretch", 0.6f), ("Right Forearm Stretch", 0.6f) } },
            new Pose { Id = "kneel_human", Body = "Warden_Classic", Clip = "Fixing_Kneeling", At = 0.35f, Soot = new Color(0.6f, 0.58f, 0.62f), Bend = new[] { ("Spine Front-Back", -0.6f), ("Chest Front-Back", -0.6f), ("Head Nod Down-Up", -0.9f), ("Neck Nod Down-Up", -0.7f) } },
            new Pose { Id = "sit", Body = "grave_knight", Clip = "Sitting_Idle_Loop", Pitch = -12f, Bend = new[] { ("Left Lower Leg Stretch", 0.95f), ("Right Lower Leg Stretch", 0.55f), ("Left Upper Leg In-Out", -0.2f), ("Spine Front-Back", -0.35f), ("Head Nod Down-Up", -0.8f), ("Head Left-Right", 0.4f), ("Left Arm Down-Up", -0.6f), ("Right Arm Down-Up", -0.6f), ("Left Forearm Stretch", 0.75f), ("Right Forearm Stretch", 0.5f) } },
            new Pose { Id = "cinder", Body = "tomb_guard", Clip = "Sword_Block", At = 0.4f, Soot = new Color(0.045f, 0.042f, 0.045f), Bend = new[] { ("Spine Front-Back", -0.3f), ("Head Turn Left-Right", 0.4f) } },
            new Pose { Id = "cinder_run", Body = "Warden_Classic", Clip = "Sprint_Loop", At = 0.3f, Soot = new Color(0.045f, 0.042f, 0.045f) },
        };
        public static readonly string[] Names = All.Select(p => p.Id).ToArray();
        public static GameObject Get(string id) { string p = $"{Dir}/{id}.prefab"; if (!File.Exists(p)) Make(false); return AssetDatabase.LoadAssetAtPath<GameObject>(p); }

        public static string Make(bool again)
        {
            Directory.CreateDirectory(Dir); var clips = new[] { "1", "2" }.SelectMany(n => AssetDatabase.FindAssets("t:Model", new[] { "Assets/ThirdParty/quaternius-animation-library-" + n })).Select(AssetDatabase.GUIDToAssetPath).SelectMany(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>()).Where(c => !c.name.StartsWith("__")).GroupBy(c => c.name.Split('|').Last()).ToDictionary(g => g.Key, g => g.First()); string log = "";
            foreach (var p in All)
            {
                string path = $"{Dir}/{p.Id}.prefab"; if (!again && File.Exists(path)) continue; var src = Object.Instantiate(Resources.Load<GameObject>("Characters/" + p.Body)); try
                {
                    var a = src.GetComponentInChildren<Animator>(); a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; var g = UnityEngine.Playables.PlayableGraph.Create(); var o = UnityEngine.Animations.AnimationPlayableOutput.Create(g, "o", a); var cp = UnityEngine.Animations.AnimationClipPlayable.Create(g, clips[p.Clip]); UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(o, cp); g.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual); UnityEngine.Playables.PlayableExtensions.SetTime(cp, clips[p.Clip].length * Mathf.Min(p.At, 0.995f)); g.Evaluate(0); g.Destroy();
                    var h = new HumanPoseHandler(a.avatar, a.transform); var pose = new HumanPose(); h.GetHumanPose(ref pose); foreach (var (m, v) in p.Bend.Length == 0 ? Limp : p.Bend) { int i = System.Array.IndexOf(HumanTrait.MuscleName, m); if (i < 0) { log += "no muscle " + m + "\n"; continue; } pose.muscles[i] = v; } 
                    if (p.Roll != 0) { var up = pose.bodyRotation * Vector3.up; up.y = 0; pose.bodyRotation = Quaternion.AngleAxis(p.Roll, up.normalized) * pose.bodyRotation; } if (p.Pitch != 0) pose.bodyRotation = Quaternion.AngleAxis(p.Pitch, pose.bodyRotation * Vector3.right) * pose.bodyRotation; h.SetHumanPose(ref pose);
                    var parts = new List<(Mesh m, Matrix4x4 at, Material[] mats)>(); foreach (var s in src.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (!s.enabled) continue; var m = new Mesh(); s.BakeMesh(m, true); parts.Add((m, s.transform.localToWorldMatrix, s.sharedMaterials)); } foreach (var r in src.GetComponentsInChildren<MeshRenderer>()) { var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null && r.enabled) parts.Add((mf.sharedMesh, r.localToWorldMatrix, r.sharedMaterials)); }
                    var by = new Dictionary<Material, List<CombineInstance>>(); foreach (var (m, at, mats) in parts) for (int i = 0; i < m.subMeshCount; i++) { var mat = mats[Mathf.Min(i, mats.Length - 1)]; if (mat == null || mat.renderQueue > 2600) continue; if (!by.TryGetValue(mat, out var l)) by[mat] = l = new List<CombineInstance>(); l.Add(new CombineInstance { mesh = m, subMeshIndex = i, transform = at }); }
                    var subs = by.Values.Select(l => { var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(l.ToArray(), true, true); return m; }).ToArray(); var full = new Mesh { name = "Fallen " + p.Id, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; full.CombineMeshes(subs.Select(m => new CombineInstance { mesh = m, transform = Matrix4x4.identity }).ToArray(), false, true); full.uv2 = null;
                    // down on the ground, in the middle; the lowest parts sink a little into the dust
                    var vs = full.vertices; var sorted = vs.Select(v => v.y).OrderBy(y => y).ToArray(); float low = sorted[sorted.Length / 50]; var b = full.bounds; for (int i = 0; i < vs.Length; i++) vs[i] -= new Vector3(b.center.x, low + 0.01f, b.center.z); full.vertices = vs; full.RecalculateBounds(); MeshUtility.SetMeshCompression(full, ModelImporterMeshCompression.Medium); MeshUtility.Optimize(full);
                    string mp = $"{Dir}/{p.Id}.asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(mp); if (old != null) { EditorUtility.CopySerialized(full, old); full = old; } else AssetDatabase.CreateAsset(full, mp);
                    int k = 0; var soot = by.Keys.Select(m => { string tp = $"{Dir}/{p.Id}_{k++}.mat"; var c = new Material(m); if (c.HasProperty("_BaseColor")) c.SetColor("_BaseColor", m.GetColor("_BaseColor") * p.Soot); if (c.HasProperty("_Smoothness")) c.SetFloat("_Smoothness", c.GetFloat("_Smoothness") * 0.6f); if (p.Soot.r < 0.1f && c.HasProperty("_EmissionColor")) c.SetColor("_EmissionColor", Color.black); c.enableInstancing = true; var om = AssetDatabase.LoadAssetAtPath<Material>(tp); if (om != null) { EditorUtility.CopySerialized(c, om); return om; } AssetDatabase.CreateAsset(c, tp); return c; }).ToArray();
                    var go = new GameObject("Fallen " + p.Id); go.AddComponent<MeshFilter>().sharedMesh = full; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = soot; if (p.Soot.r > 0.1f) mr.renderingLayerMask |= 2u; var lod = go.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(0.02f, new Renderer[] { mr }) }); lod.RecalculateBounds(); PrefabUtility.SaveAsPrefabAsset(go, path); Object.DestroyImmediate(go); log += $"{p.Id} {full.triangles.Length / 3000}k {full.bounds.size:F1}\n";
                }
                finally { Object.DestroyImmediate(src); }
            }
            AssetDatabase.SaveAssets(); return log;
        }

        /// <summary>A picture of all of them side by side: Temp/shots/fallen.png</summary>
        public static string Picture()
        {
            var root = new GameObject("row"); var o = new Vector3(0, 500, 0); int i = 0; foreach (var n in Names) { var g = (GameObject)Object.Instantiate(Get(n), root.transform); g.transform.position = o + new Vector3((i % 6) * 2.4f, 0, -(i / 6) * 2.8f); i++; } var fl = GameObject.CreatePrimitive(PrimitiveType.Cube); fl.transform.SetParent(root.transform); fl.transform.position = o + new Vector3(6, -0.5f, -1.4f); fl.transform.localScale = new Vector3(20, 1, 9); var sun = new GameObject("s").AddComponent<Light>(); sun.transform.SetParent(root.transform); sun.type = LightType.Directional; sun.intensity = 2.5f; sun.transform.rotation = Quaternion.Euler(45, 40, 0); sun.shadows = LightShadows.Soft;
            var c = new GameObject("c").AddComponent<Camera>(); c.transform.SetParent(root.transform); c.fieldOfView = 30; c.transform.position = o + new Vector3(6, 11, -14); c.transform.LookAt(o + new Vector3(6, 0.3f, -1.2f)); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.gray; var rt = new RenderTexture(1600, 800, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt; var t = new Texture2D(1600, 800); t.ReadPixels(new Rect(0, 0, 1600, 800), 0, 0); Directory.CreateDirectory("Temp/shots"); File.WriteAllBytes("Temp/shots/fallen.png", t.EncodeToPNG()); RenderTexture.active = null; Object.DestroyImmediate(root); return "ok";
        }
    }
}
