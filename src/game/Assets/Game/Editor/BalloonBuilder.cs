using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TypeO.EditorTools
{
    /// <summary>
    /// Behind the train: a stair up from the court of the caravans, a long wooden bridge over the rails and the abyss, a round landing at its end, and the royal airship. More landing places on the farmland and in the castle ward.
    /// Models: tools/blender/balloon.py (after the balloon of Versailles, 1783). The flight itself: Runtime/Flight.cs. docs/BALLOON.md.
    /// </summary>
    public static partial class CryptBuilder
    {
        const float SkyX = 50f, SkyY = 5.2f, SkyZ0 = 52f, SkyZ1 = 112f, SkyR = 6.5f;
        static FlightStop Landing(string id, float x, float z, float y, Vector3 box, Vector3 berth, float yaw, Vector3 land, float landYaw) { var s = PlaceAt<FlightStop>("Landing place " + id, x, z, 180, box, y); s.Id = id; Transform T(string n, Vector3 p, float a) { var t = new GameObject(n).transform; t.SetParent(s.transform); t.SetPositionAndRotation(W3(p.x, p.z, p.y), Quaternion.Euler(0, a + 45, 0)); return t; } s.Berth = T("Berth", berth, yaw); s.Land = T("Land", land, landYaw); s.Reach = 2f; return s; }

        static void SkyBridge()
        {
            _castling = true; var warm = new Color(1f, 0.68f, 0.36f);
            // ------------------------------------------------ the stair, the bridge, its towers
            Rw("balloon_stairs", SkyX, SkyZ0, 180, SkyY); FBox("Sky stair", SkyX, SkyZ0 - 4.5f, SkyY / 2 - 0.24f, 3f, 0.4f, 10.5f, 0, -30f); FBox("Sky floor", SkyX, (SkyZ0 + SkyZ1) / 2, SkyY - 0.25f, 3f, 0.5f, SkyZ1 - SkyZ0 + 1f); foreach (var s in new[] { -1, 1 }) FBox("Sky rail", SkyX + s * 1.55f, (43f + SkyZ1) / 2, 5f, 0.3f, 14f, SkyZ1 - 43f);
            for (float z = SkyZ0 + 2f; z < SkyZ1; z += 4f) Rw("balloon_bridge", SkyX, z, 180, SkyY, 1, z < 90f); Rw("balloon_gate", SkyX, SkyZ0 + 0.4f, 180, SkyY);
            foreach (float z in new[] { 53.6f, 64.6f, 74f, 84f, 94f, 104f }) { var p = W3(SkyX, z); float ground = Land(p.x, p.z); int n = Mathf.Clamp(Mathf.CeilToInt((SkyY - 0.3f - ground) / 4f), 1, 9); for (int i = 0; i < n; i++) Rw("balloon_trestle", SkyX, z, 180, SkyY - 0.3f - i * 4f, 1, i < 3); }
            for (int i = 0; i < 5; i++) FLight("Sky lamp", SkyX + (i % 2 == 0 ? -1.2f : 1.2f), 56f + i * 12f, SkyY + 2f, warm, 7f, 8f);
            // ------------------------------------------------ the round landing
            float cz = SkyZ1 + SkyR - 0.3f; Rw("balloon_landing", SkyX, cz, 180, SkyY); for (int i = 0; i < 6; i++) FBox("Sky landing", SkyX, cz, SkyY - 0.25f, SkyR * 2, 0.5f, 3.55f, i * 30f);
            for (int i = 0; i < 20; i++) { float a = i * 18f + 9f, q = a * Mathf.Deg2Rad; if (Mathf.Abs(Mathf.DeltaAngle(a, 270f)) < 15f) continue; FBox("Sky edge", SkyX + Mathf.Cos(q) * (SkyR - 0.2f), cz + Mathf.Sin(q) * (SkyR - 0.2f), SkyY + 2f, 2.1f, 5f, 0.4f, 90f - a); } for (int i = 0; i < 12; i++) { float a = i * 30f, q = a * Mathf.Deg2Rad; if (Mathf.Abs(Mathf.DeltaAngle(a, 270f)) < 20f || Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < 20f) continue; Rw("balloon_rail", SkyX + Mathf.Cos(q) * (SkyR - 0.25f), cz + Mathf.Sin(q) * (SkyR - 0.25f), 270f - a, SkyY, 1.06f); }
            { var p = W3(SkyX, cz); int n = Mathf.Clamp(Mathf.CeilToInt((SkyY - 0.4f - Land(p.x, p.z)) / 4f), 1, 9); foreach (var (ox, oz) in new[] { (-3f, 0f), (3f, 0f) }) for (int i = 0; i < n; i++) Rw("balloon_trestle", SkyX + ox, cz + oz, 180, SkyY - 0.4f - i * 4f, 1, i < 2); }
            Rw("balloon_booth", SkyX - 4f, cz + 0.6f, 140, SkyY); FBox("booth", SkyX - 4f, cz + 0.6f, SkyY + 1f, 2f, 2f, 2f, 140); FLight("Booth", SkyX - 3f, cz - 0.6f, SkyY + 2.2f, warm, 9f, 9f); foreach (var s in new[] { -1, 1 }) FLight("Landing lamp", SkyX + s * 4.6f, cz + 3.4f, SkyY + 1.8f, new Color(0.5f, 0.78f, 1f), 6f, 8f);
            var who = SWho("aurelie", "Aurelie the Sky Captain", "archer|3A5EA8|1.02|2", SkyX - 2.1f, cz - 0.9f, 200, "A sheep, a duck and a rooster flew before any of us did. The rooster complained the whole way. I named the ship after the duck."); who.transform.position = W3(SkyX - 2.1f, cz - 0.9f, SkyY);
            float bz = cz + SkyR + 4.1f; Landing("bridge", SkyX + 1.2f, cz + 4.4f, SkyY, new Vector3(5f, 2f, 2.4f), new Vector3(SkyX, SkyY + 0.1f, bz), 0f, new Vector3(SkyX, SkyY + 0.05f, cz + 1.6f), 180f);
            // ------------------------------------------------ the other landing places
            Rw("balloon_mast", 104.8f, -5.4f, 180); FBox("mast", 104.8f, -5.4f, 1.5f, 0.8f, 3, 0.8f); Landing("farm", 105.4f, -6.6f, 0, new Vector3(3.4f, 2f, 2.4f), new Vector3(109.6f, 0.95f, -11.5f), 0f, new Vector3(104.6f, 0.05f, -7.8f), 200f);
            var (cx, cs) = (CastleU + 17f, 64.5f); Rw("balloon_mast", cx - 1.8f, -cs, 180); FBox("mast", cx - 1.8f, -cs, 1.5f, 0.8f, 3, 0.8f); Landing("castle", cx - 1.8f, -cs - 1.2f, 0, new Vector3(3.4f, 2f, 2.4f), new Vector3(cx + 2.4f, 0.95f, -cs), 0f, new Vector3(cx - 2.4f, 0.05f, -cs - 2.4f), 200f);
            // ------------------------------------------------ the ship
            var root = new GameObject("Royal airship"); root.transform.SetParent(_lv.transform); root.transform.SetPositionAndRotation(W3(SkyX, bz, SkyY + 0.1f), Turn45); var ship = root.AddComponent<AirShip>(); Part("balloon_boat", root.transform, Vector3.zero, 0); ship.Envelope = Part("balloon_envelope", root.transform, Vector3.zero, 0); ship.WingR = Part("balloon_wing", root.transform, new Vector3(1.1f, 0.9f, 0.2f), 0); ship.WingL = Part("balloon_wing", root.transform, new Vector3(-1.1f, 0.9f, 0.2f), 180); ship.Flame = Lamp2(root.transform, new Vector3(0, 2.7f, 0), new Color(1f, 0.55f, 0.2f), 6f, 12f); Lamp2(root.transform, new Vector3(0, 1.6f, 2.6f), warm, 5f, 6f);
            _castling = false;
        }
    }
}
