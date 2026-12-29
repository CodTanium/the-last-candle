using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>
    /// Turns an animal of tools/blender/animals.py (Resources/Props/village_cow ...) into one that can walk: the still model gets bones
    /// (four legs with a knee, neck, tail) and every point follows the bones near it. The numbers are the same as in animals.py.
    /// </summary>
    public static class AnimalBuilder
    {
        const string Out = "Assets/Game/Generated/Animals";
        /// <summary>Leg: half width, front, back, hip height. Neck and tail: height, forward. Up: how steep the neck stands.</summary>
        struct Bones { public float X, Front, Back, Hip, NeckY, NeckZ, TailY, TailZ, Up; }
        static Bones Of(string kind) => kind switch
        {
            "sheep" => new Bones { X = .125f, Front = .24f, Back = -.27f, Hip = .40f, NeckY = .74f, NeckZ = .36f, TailY = .60f, TailZ = -.40f, Up = .5f },
            "goat" => new Bones { X = .10f, Front = .23f, Back = -.29f, Hip = .46f, NeckY = .66f, NeckZ = .28f, TailY = .68f, TailZ = -.40f, Up = .8f },
            "cow" => new Bones { X = .20f, Front = .42f, Back = -.58f, Hip = .82f, NeckY = 1.20f, NeckZ = .55f, TailY = 1.30f, TailZ = -.88f, Up = .35f },
            "camel" => new Bones { X = .20f, Front = .44f, Back = -.50f, Hip = 1.20f, NeckY = 1.46f, NeckZ = .60f, TailY = 1.50f, TailZ = -.84f, Up = .35f },
            "tapir" => new Bones { X = .15f, Front = .32f, Back = -.42f, Hip = .58f, NeckY = .86f, NeckZ = .42f, TailY = .84f, TailZ = -.72f, Up = .25f },
            "capybara" => new Bones { X = .10f, Front = .20f, Back = -.25f, Hip = .26f, NeckY = .43f, NeckZ = .31f, TailY = .40f, TailZ = -.44f, Up = .25f },
            "pig" => new Bones { X = .115f, Front = .24f, Back = -.29f, Hip = .33f, NeckY = .50f, NeckZ = .40f, TailY = .53f, TailZ = -.50f, Up = .1f },
            "dog" => new Bones { X = .075f, Front = .19f, Back = -.24f, Hip = .42f, NeckY = .57f, NeckZ = .25f, TailY = .55f, TailZ = -.33f, Up = .8f },
            "cat" => new Bones { X = .038f, Front = .11f, Back = -.145f, Hip = .205f, NeckY = .275f, NeckZ = .15f, TailY = .265f, TailZ = -.19f, Up = .6f },
            "rooster" => new Bones { X = .046f, Front = 0f, Back = 0f, Hip = .22f, NeckY = .33f, NeckZ = .07f, TailY = .34f, TailZ = -.12f, Up = 1.6f },
            _ => new Bones { X = .046f, Front = 0f, Back = 0f, Hip = .17f, NeckY = .28f, NeckZ = .07f, TailY = .28f, TailZ = -.12f, Up = 1.6f },
        };
        static float Soft(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

        public static GameObject Make(string kind, Vector3 at, float yaw, float size, Transform parent)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Resources/Props/village_{kind}.prefab"); if (pf == null) { Debug.LogWarning("[animals] no village_" + kind); return null; }
            var root = new GameObject(char.ToUpper(kind[0]) + kind.Substring(1)); root.transform.SetParent(parent); var from = pf.GetComponentInChildren<MeshFilter>(); var b = Of(kind); bool bird = b.Front == b.Back;
            Transform Bone(string n, Transform up, float x, float y, float z) { var t = new GameObject(n).transform; t.SetParent(up); t.position = new Vector3(x, y, z); return t; }
            var body = Bone("Body", root.transform, 0, b.Hip, 0); var legs = new Transform[bird ? 2 : 4]; var shins = new Transform[legs.Length]; for (int i = 0; i < legs.Length; i++) { float x = i % 2 == 0 ? -b.X : b.X, z = i < 2 ? b.Front : b.Back; legs[i] = Bone("Leg" + i, body, x, b.Hip, z); shins[i] = Bone("Shin" + i, legs[i], x, b.Hip * .5f, z); }
            var neck = Bone("Neck", body, 0, b.NeckY, b.NeckZ); var tail = Bone("Tail", body, 0, b.TailY, b.TailZ); var bones = new[] { body }.Concat(legs).Concat(shins).Append(neck).Append(tail).ToArray(); int L = legs.Length;
            Directory.CreateDirectory(Out); string path = $"{Out}/{kind}.asset"; var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (mesh == null || File.GetLastWriteTimeUtc(path) < File.GetLastWriteTimeUtc(AssetDatabase.GetAssetPath(pf)))
            {
                var to = from.transform.localToWorldMatrix; var m = Object.Instantiate(from.sharedMesh); m.name = kind; m.vertices = m.vertices.Select(v => to.MultiplyPoint3x4(v)).ToArray(); m.normals = m.normals.Select(v => to.MultiplyVector(v).normalized).ToArray(); m.tangents = m.tangents.Select(t => { var d = to.MultiplyVector(t).normalized; return new Vector4(d.x, d.y, d.z, t.w); }).ToArray();
                var up = new Vector3(0, b.Up, 1).normalized; float len = b.Hip * (bird ? .45f : .42f); m.boneWeights = m.vertices.Select(v =>
                {
                    int leg = v.x < 0 ? 0 : 1; if (!bird && v.z < (b.Front + b.Back) / 2) leg += 2; float lx = leg % 2 == 0 ? -b.X : b.X, lz = leg < 2 ? b.Front : b.Back; float off = new Vector2((v.x - lx) * .8f, v.z - lz).magnitude / b.Hip;
                    float w = Soft(b.Hip * (bird ? .92f : 1.02f), b.Hip * .72f, v.y) * (bird ? 1f : Soft(.46f, .26f, off)), shin = w * Soft(b.Hip * .58f, b.Hip * .42f, v.y); float head = Soft(0f, len, Vector3.Dot(v - neck.position, up)) * Soft(b.Hip * .7f, b.Hip * .95f, v.y), back = Soft(b.TailZ + .02f, b.TailZ - b.Hip * .10f, v.z) * (kind == "cow" ? Soft(.30f, .45f, v.y) : 1f);
                    float body0 = Mathf.Max(0f, 1f - w - head - back); var all = new[] { (0, body0), (1 + leg, w - shin), (1 + L + leg, shin), (1 + 2 * L, head), (2 + 2 * L, back) }.OrderByDescending(p => p.Item2).Take(4).ToArray(); float sum = all.Sum(p => p.Item2);
                    return new BoneWeight { boneIndex0 = all[0].Item1, weight0 = all[0].Item2 / sum, boneIndex1 = all[1].Item1, weight1 = all[1].Item2 / sum, boneIndex2 = all[2].Item1, weight2 = all[2].Item2 / sum, boneIndex3 = all[3].Item1, weight3 = all[3].Item2 / sum };
                }).ToArray(); m.bindposes = bones.Select(t => t.worldToLocalMatrix).ToArray(); m.RecalculateBounds(); if (mesh == null) AssetDatabase.CreateAsset(m, path); else { EditorUtility.CopySerialized(m, mesh); m = mesh; } mesh = m;
            }
            var skin = new GameObject("Skin").AddComponent<SkinnedMeshRenderer>(); skin.transform.SetParent(root.transform); skin.sharedMesh = mesh; skin.bones = bones; skin.rootBone = body; skin.sharedMaterials = from.GetComponent<MeshRenderer>().sharedMaterials; var box = mesh.bounds; box.center -= body.position; box.Expand(b.Hip * .5f); skin.localBounds = box; skin.renderingLayerMask |= 2u;
            var g = root.AddComponent<Grazer>(); g.Kind = kind; g.Hip = b.Hip * size; g.Body = body; g.Legs = legs; g.Shins = shins; g.Neck = neck; g.Tail = tail; root.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); root.transform.localScale = Vector3.one * size; return root;
        }
    }
}
