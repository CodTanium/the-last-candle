using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TypeO
{
    /// <summary>"TheLastCandle.exe -selftest FOLDER": the built game takes pictures of the title, a Hard Run and world 2, then quits. Never touches the save.</summary>
    public sealed class SelfTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot() { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-selftest"); if (i < 0 || i + 1 >= a.Length || Application.isEditor) return; Session.NoFiles = true; var go = new GameObject("SelfTest"); DontDestroyOnLoad(go); go.AddComponent<SelfTest>()._to = a[i + 1]; }
        string _to; int _errors; string _first = "";
        void OnEnable() => Application.logMessageReceived += Log; void OnDisable() => Application.logMessageReceived -= Log;
        void Log(string m, string st, LogType t) { if (t is LogType.Error or LogType.Exception && _errors++ == 0) _first = m; }
        void Snap(string n) => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(_to, n + ".png"));
        IEnumerator Start()
        {
            Application.runInBackground = true; yield return new WaitForSecondsRealtime(9f); Snap("x_1_title"); yield return new WaitForSecondsRealtime(1f);
            Title.Skip(); SceneManager.LoadScene("Village"); yield return new WaitForSecondsRealtime(7f); int vf = Time.frameCount; float vt = Time.realtimeSinceStartup; Snap("x_2_village"); yield return new WaitForSecondsRealtime(3f); float vfps = (Time.frameCount - vf) / (Time.realtimeSinceStartup - vt); Ambience.Set(22f, Ambience.Sky.Storm, true); yield return new WaitForSecondsRealtime(5f); Snap("x_2a_neon_rain"); yield return new WaitForSecondsRealtime(0.5f); int nf = Time.frameCount; float nt = Time.realtimeSinceStartup; yield return new WaitForSecondsRealtime(3f); float nfps = (Time.frameCount - nf) / (Time.realtimeSinceStartup - nt); Ambience.Set(18.1f, Ambience.Sky.Clear, false); foreach (var (floor, name) in new[] { (0, "x_2c_house"), (-1, "x_2d_basement"), (2, "x_2e_third_floor") }) { if (House.All.Count > 0) PlayerController.Instance.Teleport(House.All[0].Spot(floor, 0.6f, 1.4f)); yield return new WaitForSecondsRealtime(2.5f); Snap(name); yield return new WaitForSecondsRealtime(0.5f); } BackpackUi.Show(BackpackUi.Mode.Bag); yield return new WaitForSecondsRealtime(1f); Snap("x_2b_backpack"); yield return new WaitForSecondsRealtime(0.5f); BackpackUi.Hide(); HardRun.On = true; SceneManager.LoadScene("Dungeon"); yield return new WaitForSecondsRealtime(6f); var pc = PlayerController.Instance; float until = Time.time + 14f; bool shot = false; int frames = Time.frameCount; float t0 = Time.realtimeSinceStartup;
            while (Time.time < until && pc != null && pc.Actor.Alive) { EnemyBrain near = null; float best = 1e9f; foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None)) { float d = (e.transform.position - pc.transform.position).sqrMagnitude; if (e.Actor.Alive && d < best) { best = d; near = e; } } if (near == null) pc.SetMoveTarget(CryptRoom.Current.Circle.position); else if (best < 5f) { if (!pc.TryAbility(pc.Sunder, near.transform.position)) pc.TryAbility(pc.Cleave, near.transform.position); } else pc.SetMoveTarget(near.transform.position); if (!shot && Time.time > until - 8f) { shot = true; Snap("x_2_hardrun"); } yield return new WaitForSeconds(0.2f); }
            if (pc != null) Rubble.Throw(pc.transform.position + Vector3.right * 2f, Vector3.one, pc.GetComponentInChildren<Renderer>().sharedMaterial, 12, 4f); yield return new WaitForSeconds(1f); int chips = Rubble.Chips; float fps = (Time.frameCount - frames) / (Time.realtimeSinceStartup - t0); HardRun.On = false; CryptRoom.Depth = 2; SceneManager.LoadScene("Dungeon"); yield return new WaitForSecondsRealtime(7f); Snap("x_3_frost"); yield return new WaitForSecondsRealtime(1f); string wild = ""; foreach (var land in new[] { "Fortress", "Jungle", "Submarine" }) { SceneManager.LoadScene(land); yield return new WaitForSecondsRealtime(7f); int lf = Time.frameCount; float lt = Time.realtimeSinceStartup; yield return new WaitForSecondsRealtime(2f); wild += $", {land} fps {(Time.frameCount - lf) / (Time.realtimeSinceStartup - lt):F0}"; Snap("x_4_" + land.ToLowerInvariant()); yield return new WaitForSecondsRealtime(1f); }
            System.IO.File.WriteAllText(System.IO.Path.Combine(_to, "selftest.txt"), $"selftest done, wave {HardRun.Wave}, fps {fps:F0}, village fps {vfps:F0}, neon storm fps {nfps:F0}, jolt chips {chips}, effekseer effects {Efk.Played}{wild}, errors {_errors} {_first}"); Application.Quit();
        }
    }
}
