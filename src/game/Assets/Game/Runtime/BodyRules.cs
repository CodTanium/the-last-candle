using UnityEngine;

namespace TypeO
{
    /// <summary>
    /// How a human body moves, in numbers. One table for the gaits and one for the joints; everything that moves a body reads them here.
    /// Where each number comes from, and which ones are our own choice: docs/MOVEMENT.md.
    /// </summary>
    public static class BodyRules
    {
        /// <summary>False: only the old motion, for a test before / after.</summary>
        public static bool On = true;

        /// <summary>One speed on level ground. Steps per minute, part of a stride a foot stands (0..1), whole turn of pelvis and chest from side to side, forward lean of the trunk, most bend of the knee in the swing (degrees).</summary>
        public struct Gait { public float Speed, Cadence, Stance, Pelvis, Chest, Lean, Knee; public float Stride => Speed * 120f / Cadence; }
        static Gait G(float v, float cadence, float stance, float pelvis, float chest, float lean, float knee) => new Gait { Speed = v, Cadence = cadence, Stance = stance, Pelvis = pelvis, Chest = chest, Lean = lean, Knee = knee };
        public static readonly Gait[] Forward =
        {
            G(0.40f,  70f, 0.72f, 11f, 12f,  1f,  55f),   // slow walk
            G(0.93f, 104f, 0.65f, 15f,  9f,  2f,  58f),   // walk
            G(1.47f, 126f, 0.62f, 19f,  6f,  3f,  60f),   // brisk walk
            G(3.50f, 165f, 0.38f, 14f, 20f,  5f,  90f),   // jog
            G(6.00f, 186f, 0.32f, 16f, 26f,  7f, 105f),   // run: the hero's normal speed
            G(9.42f, 264f, 0.24f, 20f, 30f,  9f, 120f),   // sprint
        };
        public static Gait At(float speed)
        {
            var t = Forward; if (speed <= t[0].Speed) return t[0]; for (int i = 1; i < t.Length; i++) if (speed <= t[i].Speed)
            { var a = t[i - 1]; var b = t[i]; float k = (speed - a.Speed) / (b.Speed - a.Speed); return G(speed, Mathf.Lerp(a.Cadence, b.Cadence, k), Mathf.Lerp(a.Stance, b.Stance, k), Mathf.Lerp(a.Pelvis, b.Pelvis, k), Mathf.Lerp(a.Chest, b.Chest, k), Mathf.Lerp(a.Lean, b.Lean, k), Mathf.Lerp(a.Knee, b.Knee, k)); } return t[t.Length - 1];
        }
        /// <summary>Extra lean for each m/s2 of speeding up (forwards) or braking (backwards), and its limits.</summary>
        public const float LeanPush = 0.35f, LeanStart = 10f, LeanStop = -9f;

        /// <summary>What a joint can do, in degrees.</summary>
        public const float ElbowMax = 145f, KneeMax = 140f, WristFlex = 70f, WristExtend = 60f, WristThumb = 20f, WristLittle = 30f, FootTilt = 25f, TrunkTurn = 35f;

        /// <summary>Bend of a hinge: 0 = straight.</summary>
        public static float Bend(Vector3 a, Vector3 b, Vector3 c) => Vector3.Angle(b - a, c - b);
        /// <summary>Wrist angles from the forearm and the hand (world directions): x = towards the palm, y = towards the thumb.</summary>
        public static Vector2 Wrist(Vector3 fore, Vector3 fwd, Vector3 palm, Vector3 thumb) { float f = Vector3.Dot(fore, fwd); return new Vector2(Mathf.Atan2(-Vector3.Dot(fore, palm), f), Mathf.Atan2(-Vector3.Dot(fore, thumb), f)) * Mathf.Rad2Deg; }
        /// <summary>How many degrees a wrist is past its limit.</summary>
        public static float Past(Vector2 w) => Mathf.Max(0f, Mathf.Max(Mathf.Max(w.x - WristFlex, -WristExtend - w.x), Mathf.Max(w.y - WristThumb, -WristLittle - w.y)));
    }
}
