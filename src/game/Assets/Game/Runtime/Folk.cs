using System.Globalization;
using System.Linq;
using UnityEngine;

namespace TypeO
{
    /// <summary>How a villager looks. Text: body | cloth colour | size | 2 = the other cloth. Hair, hair colour and skin tone follow from the text, so everyone keeps their own face.</summary>
    public static class Folk
    {
        static readonly string[] Men = { "Hair_Buzzed", "Hair_SimpleParted", "Hair_Buzzed", "Hair_SimpleParted", "" }, Women = { "Hair_Buns", "Hair_SimpleParted", "Hair_BuzzedFemale", "Hair_SimpleParted", "Hair_Buns" };
        static readonly Color[] Hair = { new Color(0.16f, 0.1f, 0.07f), new Color(0.42f, 0.24f, 0.1f), new Color(0.72f, 0.5f, 0.2f), new Color(0.6f, 0.2f, 0.08f), new Color(0.75f, 0.74f, 0.72f), new Color(0.07f, 0.06f, 0.07f) }, Skin = { new Color(1f, 0.95f, 0.9f), new Color(0.95f, 0.8f, 0.68f), new Color(0.72f, 0.53f, 0.42f), new Color(0.48f, 0.34f, 0.27f) };
        public static CharacterVisual Wear(Transform body, string look)
        {
            var p = look.Split('|'); float size = p.Length > 2 ? float.Parse(p[2], CultureInfo.InvariantCulture) : 1f; string who = Resources.Load<GameObject>("Characters/" + p[0] + "_Classic") != null ? p[0] + "_Classic" : p[0];   /* a remodelled hero keeps his old clothes for the villagers: they need the dyeable cloth */ var v = CharacterVisual.Attach(body, who, size, new Color(1, 1, 1, 0), false); if (v == null || p.Length < 2) return v;
            ColorUtility.TryParseHtmlString("#" + p[1], out var c); int h = 7; foreach (var ch in look) h = (h * 31 + ch) & 0xffffff; bool woman = p[0] == "villager_f" || p[0] == "archer", vill = p[0].StartsWith("vill"); var tex = Resources.Load<Texture2D>("Folk/" + (vill ? "peasant" : "ranger") + (p.Length > 3 && p[3] == "2" ? "2" : "")); var set = woman ? Women : Men; string hair = "Folk " + set[h % set.Length]; bool beard = !woman && size > 0.8f && h / 7 % 2 == 0; var hc = Hair[h / 11 % Hair.Length]; var sc = Skin[h / 5 % Skin.Length]; var b = new MaterialPropertyBlock();
            foreach (var r in v.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("Folk Hair_")) { r.gameObject.SetActive(r.name == hair || beard && r.name == "Folk Hair_Beard"); r.renderingLayerMask |= 2u; } if (r.name.StartsWith("Folk Hair_") || r.name == "Folk Brows") { b.Clear(); b.SetColor("_BaseColor", hc); r.SetPropertyBlock(b); continue; } if (r.name == "Folk Head") { b.Clear(); b.SetColor("_BaseColor", sc); r.SetPropertyBlock(b); continue; } if (r.name.StartsWith("Folk")) continue;
                for (int i = 0; i < r.sharedMaterials.Length; i++) { var m = r.sharedMaterials[i]; if (m == null) continue; b.Clear(); if (m.name.Contains("Regular")) b.SetColor("_BaseColor", sc); else { b.SetColor("_BaseColor", Color.Lerp(Color.white, c, 0.8f) * 1.15f); if (tex != null) b.SetTexture("_BaseMap", tex); } r.SetPropertyBlock(b, i); }
            }
            return v;
        }
    }
}
