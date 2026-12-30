using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>One bed of the farmland. Shows what the state says: rows after the plough, dark soil when wet, weeds, plants that grow from a sprout to the harvest. Click = window of the bed, E = the next step at once.</summary>
    public sealed class FarmBed : Place
    {
        public int Index; public Transform Frame; public GameObject Rows, Weeds, Sign; readonly List<Transform> _plants = new List<Transform>(); readonly List<Vector3> _size = new List<Vector3>(); GameObject _root; string _seed = ""; bool _giant, _small; float _next, _glint, _wet = -1f; static MaterialPropertyBlock _m; Renderer[] _soil; static readonly int Tint = Shader.PropertyToID("_Tint"), Tint2 = Shader.PropertyToID("_Tint2");
        public Bed B => FarmBook.S.Beds[Index]; public BedStep Step => FarmBook.S.Next(Index); public static readonly List<FarmBed> Beds = new List<FarmBed>(); public int Plants => _plants.Count;
        protected override void OnEnable() { base.OnEnable(); Beds.Add(this); Reach = 1.3f; } protected override void OnDisable() { base.OnDisable(); Beds.Remove(this); }
        void Start() { _soil = Rows != null ? Rows.GetComponentsInChildren<Renderer>().Concat(Frame.GetComponentsInChildren<Renderer>()).ToArray() : new Renderer[0]; Show(true); }
        public static string Verb(BedStep s) => s switch { BedStep.Plough => "plough", BedStep.Feed => "spread compost", BedStep.Sow => "sow", BedStep.Water => "water", BedStep.Weed => "pull the weeds", BedStep.Harvest => "harvest", BedStep.Wait => "look at the bed", _ => "to let" };
        public override string Prompt => Step == BedStep.Wait ? $"{B.Def.Name}, {B.Grown * 100f:0}% grown" : Step == BedStep.Harvest ? $"harvest: {B.Def.Name}" : Step == BedStep.Shut ? FarmBook.S.Shut(Index) : Verb(Step) + (Step == BedStep.Sow ? "" : B.Def != null ? $" ({B.Def.Name})" : " this bed");
        public override void Clicked() => FarmUi.Bed(this);
        public override void Use() { var s = Step; if (s is BedStep.Shut or BedStep.Wait or BedStep.Sow) FarmUi.Bed(this); else Work(s, "", false); }
        float Seconds(BedStep s) => (s switch { BedStep.Plough => 4.2f, BedStep.Feed => 2.6f, BedStep.Sow => 3.2f, BedStep.Water => 2.4f, BedStep.Weed => 3f, _ => 3.4f }) / (1f + FarmBook.S.Of("f_hands"));

        /// <summary>The hero does this step; chain = goes on with the next one until there is nothing to do but wait.</summary>
        public void Work(BedStep s, string seed, bool chain)
        {
            var S = FarmBook.S; if (s is BedStep.Wait or BedStep.Shut) return; if (s == BedStep.Sow) { var d = Farming.Seed(seed); if (d == null) { FarmUi.Bed(this); return; } if (!S.CanSow(Index, d, out var why)) { Hud.Toast($"{d.Name}: {why}"); return; } if (FarmBook.Have(d.SeedItem) < 1) { Hud.Toast($"No {d.Name} seed. The seed chest in the great barn sells it."); return; } }
            var pc = PlayerController.Instance; var mate = FarmBook.Mate(transform.position); var l = transform.InverseTransformPoint(pc.transform.position); var look = transform.TransformPoint(new Vector3(Mathf.Clamp(l.x, -1.6f, 1.6f) * 0.6f, 0, 0)); float sec = Seconds(s) * (mate != null ? 0.85f : 1f); var (clip, tool, fx, sound) = s switch { BedStep.Plough => ("TreeChopping_Loop", "pick", WorkSpot.Fx.Dust, "stone"), BedStep.Feed => ("Farm_PlantSeed", "", WorkSpot.Fx.Dust, ""), BedStep.Sow => ("Farm_PlantSeed", "", WorkSpot.Fx.Dust, ""), BedStep.Water => ("Farm_Watering", "bucket", WorkSpot.Fx.Water, "coin_water"), BedStep.Weed => ("Farm_Harvest", "", WorkSpot.Fx.Dust, ""), _ => ("Farm_Harvest", "", WorkSpot.Fx.Dust, "") };
            string name = char.ToUpper(Verb(s)[0]) + Verb(s).Substring(1); FarmWork.Start(name, look, clip, tool, fx, sound, sec, () =>
            {
                var def = s == BedStep.Harvest ? B.Def : Farming.Seed(seed); bool giant = B.Giant; int q = S.Quality(B); var got = new List<(string, int)>(); if (s == BedStep.Sow && !pc.Bag.Pay(def.SeedItem, 1)) return; if (!S.Do(Index, s, seed, mate != null, got, out float xp)) return; Show(true); var at = transform.position;
                foreach (var (item, n) in got) { FarmBook.Give(item, n); FloatingText.Say(at + Vector3.up * (1.1f + 0.4f * got.IndexOf((item, n))), $"+{n} {ItemDb.Get(item)?.name}", BackpackUi.Rar[ItemDb.Get(item)?.rarity ?? 0], 18); }
                if (s == BedStep.Harvest) { var c = BackpackUi.Rar[def.Rarity]; Juice.Rise(at, q == 3 ? new Color(1f, 0.82f, 0.35f) : c, 20 + 10 * q, 1.8f, 2.2f); Sfx.Play("loot", at, 0.8f, 0.9f + 0.08f * q); if (giant || def.Rarity >= 3) { Juice.Pillar(at, new Color(c.r, c.g, c.b, 0.8f), 1.8f, 7f, 1.5f); Hud.Toast(giant ? $"A giant {def.Name}! Three times the harvest" : $"{def.Name}: {FarmState.Qualities[q]} quality"); } FarmBook.First(def.CropItem, def.Name); QuestBook.Event(ObjectiveKind.Reach, "farm_harvest"); }
                if (s == BedStep.Sow) QuestBook.Event(ObjectiveKind.Reach, "farm_sow"); if (mate != null && Random.value < 0.5f) FloatingText.Say(mate.transform.position + Vector3.up * 2.1f, new[] { "Good row!", "Straight as a road.", "We make a fine pair.", "Leave some for the hens.", "You have done this before." }[Random.Range(0, 5)], new Color(0.95f, 0.88f, 0.7f)); FarmBook.Learned(xp, at);
                if (!chain) return; var n2 = Step; if (n2 == BedStep.Sow) { var next = seed != "" ? seed : S.LastSeed; if (Farming.Seed(next) is { } sd && FarmBook.Have(sd.SeedItem) > 0 && s != BedStep.Harvest) Work(n2, next, true); else FarmUi.Bed(this); } else if (s != BedStep.Harvest && n2 is not (BedStep.Wait or BedStep.Shut)) Work(n2, seed, true);
            }, s == BedStep.Plough ? 1.25f : 1f);
        }

        protected override void Update() { base.Update(); if (Time.time < _next) return; _next = Time.time + 0.3f; Show(false); }
        /// <summary>The bed as it is now.</summary>
        void Show(bool force)
        {
            var b = B; if (Rows != null && Rows.activeSelf != b.Ploughed) Rows.SetActive(b.Ploughed); if (Weeds != null) { bool w = b.Seed != "" && b.Weeds > 0.2f; if (Weeds.activeSelf != w) Weeds.SetActive(w); if (w) Weeds.transform.localScale = new Vector3(1f, Mathf.Lerp(0.3f, 1.5f, b.Weeds), 1f); }
            bool small = b.Seed != "" && b.Grown < 0.12f; if (force || b.Seed != _seed || b.Giant != _giant || small != _small) Plant(small); float g = Mathf.InverseLerp(small ? 0f : 0.06f, small ? 0.12f : 1f, b.Grown); for (int i = 0; i < _plants.Count; i++) if (_plants[i] != null) _plants[i].localScale = _size[i] * Mathf.Lerp(small ? 0.5f : 0.22f, small ? 1.9f : 1f, Mathf.Clamp01(g + 0.06f * Mathf.Sin(i * 1.7f) * (1f - g)));
            float wet = b.Ploughed ? Mathf.Lerp(1f, 0.55f, b.Water) : 1f; if (Mathf.Abs(wet - _wet) > 0.03f || force) { _wet = wet; _m ??= new MaterialPropertyBlock(); foreach (var r in _soil) for (int k = 0; k < r.sharedMaterials.Length; k++) { var mat = r.sharedMaterials[k]; if (mat == null || !mat.name.Contains("Soil")) continue; _m.Clear(); float f = b.Fed ? 0.8f : 1f; _m.SetColor(Tint, mat.GetColor(Tint) * wet * f); _m.SetColor(Tint2, mat.GetColor(Tint2) * wet * f); r.SetPropertyBlock(_m, k); } }
            var pc = PlayerController.Instance; if (pc != null && b.Def != null && Time.time > _glint && (pc.transform.position - transform.position).sqrMagnitude < 700f) { _glint = Time.time + Random.Range(1.2f, 2.8f); var p = transform.TransformPoint(new Vector3(Random.Range(-1.7f, 1.7f), 0.5f, Random.Range(-1.2f, 1.2f))); if (b.Ripe) Juice.Rise(p, b.Def.Rarity > 0 ? BackpackUi.Rar[b.Def.Rarity] : new Color(1f, 0.85f, 0.4f), 3, 0.5f, 1.2f); else if (FarmBook.Dark && FarmBook.S.Rank("m_lights") > 0) Juice.Rise(p + Vector3.up * 0.5f, new Color(0.55f, 0.85f, 1f), 4, 0.9f, 0.7f); else if (b.Def.Moon) Juice.Rise(p, new Color(0.6f, 0.75f, 1f), 2, 0.8f, 0.9f); }
        }
        void Plant(bool small)
        {
            _seed = B.Seed; _giant = B.Giant; _small = small; if (_root != null) Destroy(_root); _plants.Clear(); _size.Clear(); var d = B.Def; if (d == null) return; var pf = Resources.Load<GameObject>("Farm/" + (small ? "crop_sprout" : d.CropItem)); if (pf == null) return; _root = new GameObject("Plants"); _root.transform.SetParent(transform, false); int nx = d.Across, nz = d.Rows; if (_giant) { nx = Mathf.Max(1, nx / 2); nz = Mathf.Max(1, nz / 2); }
            for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++) { float h = Mathf.Repeat(Mathf.Sin((x * 7 + z * 31 + Index * 13) * 12.9898f) * 43758.55f, 1f); var t = Instantiate(pf, _root.transform).transform; t.localPosition = new Vector3((x + 0.5f - nx / 2f) * 3.7f / nx + (h - 0.5f) * 0.14f, 0.13f, (z + 0.5f - nz / 2f) * 2.8f / nz + (Mathf.Repeat(h * 7f, 1f) - 0.5f) * 0.12f); t.localRotation = Quaternion.Euler(0, h * 360f, 0); _plants.Add(t); _size.Add(Vector3.one * (0.88f + 0.24f * h) * (_giant ? 2.1f : 1f) * (d.Id is "carrot" or "berry" ? 1.35f : 1f)); }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear2() => Beds.Clear();
    }

}
