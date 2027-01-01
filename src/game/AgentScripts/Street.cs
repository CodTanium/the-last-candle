using System.IO; using UnityEngine; using TypeO;
/// <summary>(Do not save the scene after it.) Every house of the open village scene from the game camera's angle, without playing: Temp/shots/h_N.png. run Street Street.Go</summary>
public static class Street
{
    public static string Go()
    {
        Directory.CreateDirectory("Temp/shots"); var cam = new GameObject("shot").AddComponent<Camera>(); cam.fieldOfView = 34; cam.farClipPlane = 900; var rt = new RenderTexture(1100, 760, 24, RenderTextureFormat.DefaultHDR); var ldr = new RenderTexture(1100, 760, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = ldr; int n = 0;
        foreach (var h in Object.FindObjectsByType<House>(FindObjectsSortMode.InstanceID)) { foreach (var l in h.Levels) { l.In.SetActive(false); l.Folk.SetActive(false); } cam.transform.rotation = Quaternion.Euler(38, 45, 0); cam.transform.position = h.transform.position + Vector3.up * 5f - cam.transform.forward * 34f; cam.Render(); var t = new Texture2D(1100, 760, TextureFormat.RGB24, false); RenderTexture.active = ldr; t.ReadPixels(new Rect(0, 0, 1100, 760), 0, 0); File.WriteAllBytes($"Temp/shots/h_{n++}.png", t.EncodeToPNG()); }
        RenderTexture.active = null; Object.DestroyImmediate(cam.gameObject); return "houses " + n;
    }
}
