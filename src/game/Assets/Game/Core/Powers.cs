using System.Collections.Generic;

namespace TypeO.Core
{
    /// <summary>The unique powers of legendary things and full sets: name and words. What they do is in Runtime/SetPowers.cs.</summary>
    public static class Powers
    {
        public static readonly Dictionary<string, (string name, string text)> All = new Dictionary<string, (string, string)>
        {
            ["leech"] = ("Blood of the pack", "blows give back 4% of their damage as health"),
            ["steam"] = ("Boiler breath", "a dodge leaves a cloud of steam that burns whoever stands in it"),
            ["thorns"] = ("Turned key", "whoever hits you takes 60% of it back"),
            ["frost"] = ("Winter's answer", "an enemy that dies bursts into frost and chills the others"),
            ["lantern"] = ("The ninth light", "every 5th blow calls a pillar of light down"),
            ["echo"] = ("Sung twice", "every spell comes a second time, half as strong"),
            ["wildfire"] = ("First flame", "a burning enemy hands its fire on when it dies"),
            ["pull"] = ("Empty throne", "heavy blows drag enemies to you"),
            ["orbit"] = ("Three embers", "three embers circle you and burn what they touch"),
            ["second"] = ("Second dawn", "once in 90 seconds a deadly blow leaves you standing with half your health"),
            ["greed"] = ("Toll of ash", "the dead leave twice the ashes"),
            ["execute"] = ("Last word", "a blow ends any common enemy below 20% health"),
            ["storm"] = ("Broken sky", "critical blows leap as lightning to three more"),
            // the full sets of helmet, armour, ring and weapon (two each; Runtime/SetAura.cs)
            ["trail"] = ("Burning steps", "your steps leave fire that burns enemies"),
            ["feast"] = ("Warm heart", "every kill gives back 5% of your health"),
            ["skyfall"] = ("Skyfall", "lightning strikes the nearest enemy every 2.5 seconds"),
            ["windstep"] = ("Windstep", "a dodge gives stamina back and makes you 35% faster for 3 seconds"),
            ["moonshield"] = ("Moon shield", "two moons take one whole blow every 8 seconds"),
            ["renew"] = ("Tide", "1.5% of your health and mana come back every second"),
            ["ravens"] = ("Three ravens", "three ravens attack whoever comes near"),
            ["shade"] = ("Shade", "after a dodge nothing can hurt you for 1 second and your blows are critical for 2"),
            ["sunfire"] = ("Sunfire", "the air round you burns every enemy within 4 metres"),
            ["fortune"] = ("King's fortune", "60% more ashes, and the dead leave more gear"),
            ["guardian"] = ("Guardian", "once a minute a deadly blow gives you full health instead"),
            ["verdict"] = ("Verdict", "every 10 seconds pillars of light strike up to five enemies"),
            ["haste"] = ("Running wolf", "a kill makes you 20% faster for 4 seconds"),
        };
        public static string Text(string id) => id != null && All.TryGetValue(id, out var p) ? p.text : null;
        public static string Name(string id) => id != null && All.TryGetValue(id, out var p) ? p.name : "";
    }
}
