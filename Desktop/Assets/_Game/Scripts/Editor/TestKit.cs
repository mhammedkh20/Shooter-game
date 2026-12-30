using System.IO;
using UnityEditor;
using UnityEngine;

namespace BoneClan.EditorTools
{
    /// Automatic play tests: steps the game frame by frame (also with Unity in the background) and feeds it input from code.
    public static class TestKit
    {
        public static InputFrame Hand;
        public static Camera Cam => Camera.main;

        public static void Begin(bool deploy = true)
        {
            EditorApplication.isPaused = true; Hand = new InputFrame { cursor = new Vector2(Screen.width * 0.5f, Screen.height * 0.6f) };
            GameInput.Override = () => { var h = Hand; Hand.reload = Hand.light = Hand.wide = Hand.pause = Hand.restart = Hand.click = Hand.roll = false; return h; };
            Step(2); if (deploy && GameManager.I.State == GameState.Title) GameManager.I.Deploy(); Step(2);
        }
        public static void End() { GameInput.Override = null; }
        public static void Step(int n) { for (int i = 0; i < n; i++) EditorApplication.Step(); }
        /// Advance at least this much game time.
        public static void Run(float seconds, System.Action each = null) { float end = Time.time + seconds; int guard = 0; while (Time.time < end && guard++ < 4000) { each?.Invoke(); EditorApplication.Step(); } }
        public static void Point(Vector3 world) => Hand.cursor = Cam.WorldToScreenPoint(world);
        public static void NoWaves() { GameManager.I.waves.StopSpawning(); }

        /// Picture of the game camera, with or without the interface.
        public static void Shot(string file, bool ui = true, int w = 1920, int h = 1080)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)); var cam = Cam; var all = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create(); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            if (ui)
            {
                // the interface is drawn by its own camera, so post-processing does not touch it (same as on the real screen)
                var g = new GameObject("ui shot"); var c = g.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.clear; c.cullingMask = 1 << 5; c.orthographic = true; c.allowHDR = false; g.transform.position = new Vector3(0, -500, 0); var urt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); c.targetTexture = urt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); var back = tex.GetPixels32();
                foreach (var a in all) if (a.isRootCanvas) { a.renderMode = RenderMode.ScreenSpaceCamera; a.worldCamera = c; a.planeDistance = 5; } Canvas.ForceUpdateCanvases(); c.Render(); RenderTexture.active = urt; var u = new Texture2D(w, h, TextureFormat.RGBA32, false); u.ReadPixels(new Rect(0, 0, w, h), 0, 0); var top = u.GetPixels32();
                for (int i = 0; i < back.Length; i++) { float k = top[i].a / 255f; if (k <= 0f) continue; back[i] = new Color32((byte)Mathf.Min(255, top[i].r + back[i].r * (1 - k)), (byte)Mathf.Min(255, top[i].g + back[i].g * (1 - k)), (byte)Mathf.Min(255, top[i].b + back[i].b * (1 - k)), 255); }
                tex.SetPixels32(back); foreach (var a in all) if (a.isRootCanvas) a.renderMode = RenderMode.ScreenSpaceOverlay; Object.DestroyImmediate(u); c.targetTexture = null; Object.DestroyImmediate(g); RenderTexture.active = null; urt.Release(); Object.DestroyImmediate(urt);
            }
            else tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            cam.targetTexture = old; RenderTexture.active = null; File.WriteAllBytes(file, tex.EncodeToPNG()); Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
        }
    }
}
