using System.Collections.Generic;
using System.Linq;
using TypeO;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>
    /// The Ninth Lantern: forty years ago a company from Candlepeak came to kill the dragon. What is left of them tells it, from the landing to the cave, in the order it happened:
    /// 1 the camp and the first graves (they still had time to bury) | 2 the bridge, where the fire caught them | 3 the ram that opened the gate | 4 the shield wall in the ward | 5 the pens, where the beasts dragged the rest
    /// | 6 the captain's last barricade | 7 the swords laid down before the dragon (these went home) | 8 the lantern at the edge. Each scene has one page to read (Remnant).
    /// </summary>
    public static partial class CryptBuilder
    {
        static int _dead;
        static void Fallen(string id, float x, float z, float yaw, float y = 0, float size = 1f) { var p = FallenBuilder.Get(id); if (p == null) return; var g = (GameObject)PrefabUtility.InstantiatePrefab(p); g.name = "Fallen " + id; g.transform.SetParent(_lv.transform); g.transform.SetPositionAndRotation(W3(x, z, y + 0.015f), Quaternion.Euler(0, yaw + 45f, 0)); g.transform.localScale = Vector3.one * size; _dead++; }
        static GameObject Relic(string id, float x, float z, float yaw, float y, float size, bool solid) { var g = Thing(id, W3(x, z, y), yaw + 45f, size, solid); if (g == null) return null; if (!solid) foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); foreach (var r in g.GetComponentsInChildren<Renderer>()) r.renderingLayerMask |= 2u; foreach (var l in g.GetComponentsInChildren<Light>()) { l.color = new Color(1f, 0.62f, 0.3f); l.intensity = 5f; l.range = 7f; } return g; }
        static void Page(string key, string title, float x, float z, float y, string text) { var g = new GameObject("Page " + key); g.transform.SetParent(_lv.transform); g.transform.position = W3(x, z, y); var r = g.AddComponent<Remnant>(); r.Key = "nine_" + key; r.Title = title; r.Text = text; }
        /// <summary>Burnt ground: a dark mark that lies on the stones.</summary>
        static void Scorch(float x, float z, float y, float w, float d, float yaw) { var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = "Scorch"; g.transform.SetParent(_lv.transform); g.transform.SetPositionAndRotation(W3(x, z, y + 0.05f + 0.004f * (_dead % 5)), Quaternion.Euler(90, yaw + 45f, 0)); g.transform.localScale = new Vector3(w, d, 1); var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = Resources.Load<Material>("Materials/ScorchMark"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _dead += 0; }

        static void Story(float up)
        {
            _dead = 0; void Row(float y, params (string id, float x, float z, float yaw)[] all) { foreach (var (id, x, z, yaw) in all) Fallen(id, x, z, yaw + R(-9, 9), y, R(0.97f, 1.06f)); }
            // 1: the landing. A tidy camp, four proper graves: at first there was time
            Relic("hall_nine_camp", 8.6f, -2.6f, 215, 0, 1.15f, true); Relic("hall_nine_graves", -6.6f, -6.3f, 180, 0, 1.05f, true); Relic("hall_nine_standard", 3.9f, 5.6f, 200, 0, 1.15f, true); Row(0, ("side", 5.2f, 0.6f, 130f));
            Page("camp", "Orders of the day", 6.2f, -4.4f, 0, "Ninth Lantern, sixty-one names. We have buried four, properly, with their swords. The rest of us cross at first light.\n\nThe bridge is narrow. Keep the shields up and keep walking. He is old, and he sleeps.\n\nSoup is on the fire. Eat before you are brave.\n                                        Captain Edda Vane");
            // 2: the bridge. They ran the wrong way too late: heads toward home, shadows burnt where they stood
            foreach (var (x, z, w, d) in new[] { (0.2f, 26.5f, 4.6f, 7f), (-0.5f, 20.5f, 5f, 8f), (0.7f, 14.6f, 4.4f, 6.5f) }) Scorch(x, z, 0, w, d, R(-8, 8));
            Row(0, ("face", -1.3f, 11.2f, 185f), ("crawl", 1.2f, 12.9f, 176f), ("back", -0.4f, 14.6f, 200f), ("human", 1.6f, 16.6f, 160f), ("face", -1.6f, 17.4f, 170f), ("back_knight", 0.5f, 19.2f, 190f), ("side", -1.0f, 21.2f, 40f), ("back", 1.5f, 22.4f, 150f), ("face", -1.7f, 24.1f, 195f), ("back_knight", 0.9f, 25.6f, 20f), ("crawl", -0.5f, 27.2f, 180f), ("human", 1.6f, 28.6f, 215f), ("cinder", -1.9f, 15.4f, 0f), ("cinder", 2.0f, 20.3f, -8f), ("cinder_run", -1.0f, 18.9f, 178f), ("cinder_run", 1.9f, 13.9f, 186f), ("cinder", -1.95f, 26.0f, 6f));
            Relic("hall_nine_arrows", -0.6f, 23.0f, 180, 0, 1f, false); Relic("hall_nine_arrows", 0.8f, 17.6f, 150, 0, 0.9f, false); Relic("hall_nine_melted", -1.1f, 29.2f, 200, 0, 0.95f, false); Relic("hall_nine_standard", 2.25f, 29.6f, 186, 0, 1.1f, false); Relic("hall_weapons", 0.6f, 21.0f, 60, 0, 1.2f, false); Relic("hall_weapons", -0.9f, 12.6f, 20, 0, 1.2f, false);
            Page("bridge", "A page under the standard", 1.6f, 27.4f, 0, "He was not asleep.\n\nThe light came from above the gate and it had no sound at first. The first row put their shields up. The shields are still standing there. So are they.\n\nThose at the back ran. It is a long bridge.");
            // 3: the gate. The ram did its work
            Relic("hall_nine_ram", -10.6f, 39.4f, 152, 0, 1.25f, true); Row(0, ("back", -8.0f, 41.6f, 70f), ("face", -12.8f, 41.9f, 250f), ("sit", -13.2f, 37.6f, 40f), ("human", -6.8f, 38.0f, 120f)); Relic("hall_nine_arrows", -8.8f, 43.6f, 200, 0, 1.1f, false);
            Page("ram", "Chalk on the ram", -8.4f, 40.0f, 0, "OLD MARGIT. Made by Joss and his brother, Candlepeak.\nBridge: 1. Gate: 1.\n\nJoss pushed on the left. If you find the ram and not Joss, he is under it. He would think that is funny.");
            // 4: the ward. A ring of shields against the hounds, and it held for a while
            Relic("hall_nine_shields", 3.6f, 48.4f, 180, 0, 1.2f, true); Relic("hall_nine_shields", 8.6f, 46.2f, 118, 0, 1.15f, true); Relic("hall_nine_barricade", -4.6f, 58.4f, 190, 0, 1.2f, true); Scorch(4.5f, 52.5f, 0, 9f, 7f, 20f); Scorch(-3f, 47f, 0, 6f, 6f, 70f);
            Row(0, ("kneel", 3.2f, 45.6f, 5f), ("back", 5.6f, 44.6f, 200f), ("back_knight", 1.2f, 46.6f, 130f), ("face", 6.4f, 50.4f, 10f), ("crawl", -1.8f, 51.8f, 330f), ("human", -6.0f, 55.6f, 80f), ("back", -3.0f, 61.2f, 260f), ("face", 10.6f, 57.6f, 210f), ("cinder", 0.6f, 53.6f, 0f), ("side", 15.6f, 50.2f, 300f), ("cinder_run", -9.4f, 48.4f, 200f)); Relic("hall_nine_arrows", 6.8f, 53.4f, 0, 0, 1.2f, false); Relic("hall_nine_arrows", -2.4f, 44.6f, 90, 0, 1.1f, false); Relic("hall_nine_melted", 11.6f, 50.6f, 30, 0, 1.2f, false);
            Page("wall", "A shield with names on it", 3.8f, 46.0f, 0, "Scratched on the inside, where only the bearer sees it:\n\nBrina. Oskar. Little Tam. Ragna. Me.\nBrina. Oskar. Ragna. Me.\nOskar. Me.\n\nThe last line has no names. Only a small lantern.");
            // 5: the pens. What the beasts carried away
            Row(0, ("crawl", 27.6f, 52.4f, 95f), ("back", 32.4f, 61.6f, 40f), ("back_knight", 44.6f, 57.4f, 160f), ("side", 41.6f, 48.0f, 250f)); Relic("hall_bones", 33.6f, 60.2f, 30, 0, 1.4f, false); Relic("hall_bones", 43.2f, 52.4f, 110, 0, 1.4f, false); Relic("hall_nine_melted", 39.4f, 57.8f, 80, 0, 0.9f, false);
            Page("pens", "The feeder's tally", 30.0f, 59.8f, 0, "Not the hand of a soldier. Neat, patient strokes in the wall:\n\nHounds, fed. Hounds, fed. Hounds, fed.\nBlue cloth is bad for them. Take it off first.\n\nLord says: no more after today. He does not like the noise they make at night. The hounds, not the soldiers.");
            // 6: the hall of scales. The last who could still stand, and their captain
            Relic("hall_nine_barricade", -5.2f, 82.4f, 176, up, 1.25f, true); Relic("hall_nine_barricade", 5.4f, 81.6f, 188, up, 1.2f, true); Relic("hall_nine_standard", 10.6f, 85.4f, 200, up, 1.2f, true); Row(up, ("sit", 8.4f, 87.4f, 250f), ("sit", -8.6f, 81.0f, 100f), ("back", -3.4f, 85.4f, 30f), ("face", 2.6f, 84.8f, 190f), ("back_knight", 6.2f, 91.4f, 330f), ("human", -6.4f, 90.6f, 140f), ("crawl", 1.0f, 97.6f, 4f), ("kneel", -2.6f, 100.2f, 0f), ("cinder", -12.6f, 92.6f, 20f), ("cinder", 13.0f, 93.8f, -20f)); Scorch(0, 93f, up, 9f, 9f, 40f); Relic("hall_nine_arrows", -1.6f, 88.6f, 40, up, 1.2f, false); Relic("hall_weapons", 3.6f, 88.2f, 100, up, 1.25f, false);
            Page("captain", "The captain's letter", 7.2f, 86.4f, up, "To whoever holds the door at Candlepeak.\n\nEleven of us. He has not come out. He only watches, and he is not even angry. I think we could have asked him.\n\nRurik, you were right to stay. Somebody has to be the one who tells them to stop coming.\n\nKeep the candle.                                 E. Vane");
            // 7: the court. Swords in a half circle, a lantern still burning: these lived
            Relic("hall_nine_offering", -6.2f, 111.2f, 180, up, 1.4f, false); Row(up, ("kneel_human", -3.0f, 108.8f, 4f), ("kneel", 5.8f, 109.4f, -10f), ("cinder", 9.0f, 116.2f, -14f), ("cinder_run", 6.6f, 113.4f, 0f)); Scorch(8f, 115f, up, 8f, 6f, 15f);
            Page("swords", "Nine swords, one lantern", -6.0f, 109.2f, up, "Nine swords, laid down in a half circle. No blood on them, no bones beside them.\n\nOn the stone, in the captain's blue chalk:\n\nWE ASKED. HE LET US GO.\nHe wants the candle to burn too. Ask him why.");
            // 8: the edge of the landing: the one who came back this far
            Relic("hall_nine_lantern", -11.6f, -3.6f, 200, 0, 1f, false); Fallen("side", -12.2f, -2.6f, 60f); Page("lantern", "The ninth lantern", -11.0f, -4.0f, 0, "The glass is broken from the inside, as if the light wanted to go home by itself.\n\nA strip of cloth is tied to the ring: sixty-one knots. Nine of them are untied.");
            Debug.Log($"[fortress] story: {_dead} fallen, {Object.FindObjectsByType<Remnant>(FindObjectsSortMode.None).Length} pages");
        }
    }
}
