using System.Linq;
using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// The year of Candlepeak: ten periods, each one day and night long (Ambience.DayMinutes), then it starts again. A period decides the weather, what lies on the ground,
    /// how high the crops stand, who does which work (Citizens.cs) and what people wear (Folk.cs). The period changes at midnight. docs/CITIZENS.md has the table and the sources.
    /// </summary>
    public static class Year
    {
        public sealed class Period
        {
            public string Name, Word, Clothes; /// <summary>How cold it is, 0..1.</summary>
            public float Cold; /// <summary>Shaders: leaves turned, grass dry, grass fresh, snow that lies.</summary>
            public float Fall, Dry, Fresh, Snow; /// <summary>How high the crops stand, 0..1.</summary>
            public float Crop; /// <summary>Chance of rain, storm, mist and snow when the weather turns.</summary>
            public float Rain, Storm, Mist, Flakes; public string[] Talk;
        }
        static Period P(string name, string word, string clothes, float cold, float fall, float dry, float fresh, float snow, float crop, float rain, float storm, float mist, float flakes, params string[] talk) => new Period { Name = name, Word = word, Clothes = clothes, Cold = cold, Fall = fall, Dry = dry, Fresh = fresh, Snow = snow, Crop = crop, Rain = rain, Storm = storm, Mist = mist, Flakes = flakes, Talk = talk };
        public static readonly Period[] All =
        {
            P("Thaw", "The snow lets go", "wool and scarves", .72f, .15f, .30f, 0, .30f, 0, .25f, 0, .50f, .15f, "The roof has been dripping all night.", "Half the fence came down in the snow. Again.", "Mud. Now comes the mud.", "Smell that? Earth. I had forgotten it."),
            P("Sowing", "Seed goes into the ground", "hoods and boots", .5f, 0, .10f, .25f, 0, .12f, .70f, .05f, .20f, 0, "One for the crow, one for the worm, two to grow.", "Good soft rain. Leave it on.", "My back knows what day it is.", "Do not walk on the rows. I am watching you."),
            P("Blossom", "Everything flowers", "light wool", .3f, 0, 0, .50f, 0, .35f, .30f, .05f, .35f, 0, "The bees are back. So is my sneezing.", "Look at it. You would never think anything bad lives below us.", "First day without the scarf!", "Weeds. They blossom too."),
            P("Early summer", "Hay weather", "linen and rolled sleeves", .1f, 0, .05f, .30f, 0, .60f, .30f, .15f, .15f, 0, "Hay first. Talk later.", "Turn it, dry it, carry it. Then sleep.", "Long light. Good. We need all of it.", "If it stays dry until evening, I will dance."),
            P("High summer", "Heat, and thunder behind it", "linen and straw hats", 0, 0, .35f, 0, 0, .85f, .05f, .60f, 0, 0, "Too hot to be angry.", "Work at dawn, sleep at noon. That is the law.", "Thunder by evening, I say.", "The goat has my hat."),
            P("Harvest", "All hands to the field", "linen, aprons and straw hats", .1f, .08f, .60f, 0, 0, 1f, .20f, .10f, .20f, 0, "Every hand to the field. Yours too, if you like.", "Bread for a year, if the rain waits.", "The children pick up what we drop. They miss nothing.", "Sharpen, cut, carry. Sharpen, cut, carry."),
            P("Harvest feast", "Tables on the square", "best clothes", .2f, .35f, .50f, 0, 0, 0, .05f, 0, .15f, 0, "Eat! There will never be this much again until next year.", "He asked me to dance. I said after the pie.", "Tonight nobody talks about the halls.", "Best shirt. Do not spill on it."),
            P("Leaf fall", "Stores fill, wood is cut", "cloaks and hats", .45f, 1f, .40f, 0, 0, 0, .55f, .15f, .25f, 0, "Chop now or freeze later.", "The wind took my washing to the bridge.", "Forty jars. It is never enough jars.", "Leaves in the soup. That is how you know."),
            P("First frost", "White grass in the morning", "coats and mittens", .75f, .60f, .55f, 0, .22f, 0, .05f, 0, .50f, .35f, "The bucket had a skin of ice this morning.", "Animals inside. All of them. Yes, the goat too.", "Mittens! Who took my left mitten?", "You can see what you say now."),
            P("Deep winter", "Stay by the fire", "fur collars and thick hoods", 1f, .30f, .60f, 0, .90f, 0, 0, 0, .15f, .75f, "Shut the door!", "We tell the same stories every winter. They get better.", "The candle looks warmer when it snows.", "Nobody goes out today who does not have to.")
        };

        public const int Start = 2; static int _day = Start;
        /// <summary>0..9. The night belongs to the day before it.</summary>
        public static int Day { get => _day; set { value = (value % All.Length + All.Length) % All.Length; if (value == _day) return; _day = value; Turned++; Keep(); } }
        /// <summary>Grows by one each time a new period starts, so that others notice it.</summary>
        public static int Turned { get; private set; }
        public static Period Now => All[_day]; public static bool Here => Village.Current != null;
        /// <summary>In the halls there is no season, only cold stone. Everybody there dresses as for leaf fall.</summary>
        public static Period Dress => Here ? Now : All[7];

        // it is saved with the chests and stones
        const string Tag = "year_"; static void Keep() { LootChest.Taken.RemoveWhere(k => k.StartsWith(Tag)); LootChest.Taken.Add(Tag + _day); }
        public static void Load() { var k = LootChest.Taken.FirstOrDefault(t => t.StartsWith(Tag)); int d = k != null && int.TryParse(k.Substring(Tag.Length), out var v) ? v % All.Length : Start; if (d != _day) { _day = d; Turned++; } }

        /// <summary>Midnight.</summary>
        public static void Pass() { Day = _day + 1; if (Here) Hud.Toast($"{Now.Name}. {Now.Word}. People wear {Now.Clothes}"); }

        // the look of the land moves slowly to the new period
        static readonly int Id = Shader.PropertyToID("_NGYear"); static Vector4 _look; public static float Snow { get; private set; }
        public static void Look(float dt) { if (!Here) { Clear(); return; } var p = Now; var to = new Vector4(p.Fall, p.Dry, p.Fresh, 0); float k = dt < 0f ? 1f : 1f - Mathf.Exp(-dt * 0.35f); _look = Vector4.Lerp(_look, to, k); Snow = Mathf.Lerp(Snow, p.Snow, k); Shader.SetGlobalVector(Id, _look); }
        public static void Clear() { _look = Vector4.zero; Snow = 0f; Shader.SetGlobalVector(Id, _look); }

        /// <summary>The next weather of this period.</summary>
        public static Ambience.Sky Next() { float r = Random.value; var p = Now; return r < p.Rain ? Ambience.Sky.Rain : (r -= p.Rain) < p.Storm ? Ambience.Sky.Storm : (r -= p.Storm) < p.Mist ? Ambience.Sky.Mist : r - p.Mist < p.Flakes ? Ambience.Sky.Snow : Ambience.Sky.Clear; }
    }
}
