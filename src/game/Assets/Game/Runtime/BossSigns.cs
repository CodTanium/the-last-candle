using System.Collections;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>One signature attack for the boss of every world. All of them show where they will land first.</summary>
    public static class BossSigns
    {
        public static int Casts; static float _again; // one blow at a time: overlapping circles must not hit twice
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Casts = 0; _again = 0f; }
        public static void Cast(EnemyBrain b, HitSpec h, Color c, int phase) { Casts++; Sfx.Play("boss_phase", b.transform.position, 0.8f, 0.8f); b.StartCoroutine(Realm.Index switch { 1 => Cross(b, h, c, phase), 2 => Spiral(b, h, c, phase), 3 => Blink(b, h, c, phase), 4 => Rings(b, h, c, phase), _ => Lines(b, h, c, phase) }); }
        static Vector3 Hero => PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
        static bool Live(EnemyBrain b) => b != null && b.Actor.Alive;
        static void Burst(EnemyBrain b, HitSpec h, Vector3 at, float r, Color c) { GroundMark.Foe = true; Strike.Ground(at, r * 0.7f, c); GroundMark.Foe = false; FlashLight.At(at + Vector3.up, c, 14f, 7f, 0.25f); if (Time.time < _again) return; foreach (var t in Actor.Query(at, Vector3.forward, r, 360f, Team.Enemy)) if (t.Team == Team.Player) { _again = Time.time + 0.3f; t.TakeHit(h, b.Actor, at); } }

        /// <summary>Crypt: graves open in a line that runs to the hero.</summary>
        static IEnumerator Lines(EnemyBrain b, HitSpec h, Color c, int phase)
        {
            for (int k = 0; k < phase; k++) { var o = b.transform.position; var d = (Hero - o).WithY(0).normalized; for (int i = 1; i <= 7; i++) Telegraph.Show(o + d * i * 1.7f, d, 1.2f, 360f, 0.45f + i * 0.07f); yield return new WaitForSeconds(0.45f); for (int i = 1; i <= 7; i++) { yield return new WaitForSeconds(0.07f); if (!Live(b)) yield break; Burst(b, h, o + d * i * 1.7f, 1.3f, c); } }
        }
        /// <summary>Frost: a cross of ice through the hero, then the same cross turned.</summary>
        static IEnumerator Cross(EnemyBrain b, HitSpec h, Color c, int phase)
        {
            for (int k = 0; k < 1 + phase; k++) { var o = Hero; var q = Quaternion.Euler(0, k * 45f, 0); for (int s = 0; s < 4; s++) for (int i = 0; i < 3; i++) if (i > 0 || s == 0) Telegraph.Show(o + q * Quaternion.Euler(0, s * 90f, 0) * Vector3.forward * i * 2f, Vector3.forward, 1.1f, 360f, 0.75f); yield return new WaitForSeconds(0.75f); if (!Live(b)) yield break; for (int s = 0; s < 4; s++) for (int i = 0; i < 3; i++) if (i > 0 || s == 0) Burst(b, h, o + q * Quaternion.Euler(0, s * 90f, 0) * Vector3.forward * i * 2f, 1.2f, c); Sfx.Play("ice", o, 1f, 0.8f); }
        }
        /// <summary>Elder: a slow turning spiral of poison.</summary>
        static IEnumerator Spiral(EnemyBrain b, HitSpec h, Color c, int phase)
        {
            int arms = 1 + phase; for (int i = 0; i < 22; i++) { if (!Live(b)) yield break; for (int a = 0; a < arms; a++) Projectile.Fire(b.transform.position + Vector3.up * 1.2f, Quaternion.Euler(0, i * 17f + a * 360f / arms, 0) * Vector3.forward, 7f, h, b.Actor, c); yield return new WaitForSeconds(0.09f); }
        }
        /// <summary>Rift: gone, and back behind the hero.</summary>
        static IEnumerator Blink(EnemyBrain b, HitSpec h, Color c, int phase)
        {
            for (int k = 0; k < phase; k++) { var pc = PlayerController.Instance; if (pc == null || !Live(b)) yield break; var to = pc.transform.position - pc.transform.forward * 2.4f; if (!UnityEngine.AI.NavMesh.SamplePosition(to, out var nh, 2f, UnityEngine.AI.NavMesh.AllAreas)) yield break; Strike.Ghost(b.Visual != null ? b.Visual.gameObject : null, c, 0.7f); Strike.Shock(b.transform.position + Vector3.up, 3f, c, 0.07f, 0.4f); b.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(nh.position); Telegraph.Show(nh.position, Vector3.forward, 3.4f, 360f, 0.65f); yield return new WaitForSeconds(0.65f); if (!Live(b)) yield break; Burst(b, h, nh.position, 3.4f, c); yield return new WaitForSeconds(0.25f); }
        }
        /// <summary>Brass: rings that run outward; stand in the gap between them.</summary>
        static IEnumerator Rings(EnemyBrain b, HitSpec h, Color c, int phase)
        {
            var o = b.transform.position; for (int k = 0; k < 1 + phase; k++) { float r = 2.5f + k * 2.6f; int n = Mathf.RoundToInt(r * 2.6f); for (int i = 0; i < n; i++) Telegraph.Show(o + Quaternion.Euler(0, i * 360f / n, 0) * Vector3.forward * r, Vector3.forward, 1.05f, 360f, 0.8f); yield return new WaitForSeconds(0.8f); if (!Live(b)) yield break; for (int i = 0; i < n; i++) Burst(b, h, o + Quaternion.Euler(0, i * 360f / n, 0) * Vector3.forward * r, 1.05f, c); }
        }
    }
}
