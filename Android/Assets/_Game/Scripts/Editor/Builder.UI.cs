using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace BoneClan.EditorTools
{
    /// The whole interface is built here: HUD, dot, health bars, floating numbers and the three menus.
    public static partial class Builder
    {
        static readonly Color Amber = new Color(1f, 0.72f, 0.25f), Paper = new Color(0.95f, 0.94f, 0.90f), Dim = new Color(0.62f, 0.68f, 0.77f), RedUi = new Color(1f, 0.28f, 0.2f);
        static TMP_FontAsset light, medium;

        static TMP_FontAsset UiFont(string n)
        {
            string p = Root + "/Art/Fonts/" + n + " SDF.asset"; var f = Load<TMP_FontAsset>(p); if (f && f.characterTable.Count > 90) return f; AssetDatabase.DeleteAsset(p);
            f = TMP_FontAsset.CreateFontAsset(Load<Font>(Root + "/Art/Fonts/" + n + ".ttf"), 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false); f.name = n + " SDF"; string chars = new string(Enumerable.Range(32, 95).Select(c => (char)c).ToArray()) + "·×–"; f.TryAddCharacters(chars, out string missing); if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[BoneClan] font misses " + missing);
            f.material.name = n + " Material"; f.material.EnableKeyword("UNDERLAY_ON"); f.material.SetColor("_UnderlayColor", new Color(0, 0, 0, 0.62f)); f.material.SetFloat("_UnderlayOffsetX", 0.25f); f.material.SetFloat("_UnderlayOffsetY", -0.25f); f.material.SetFloat("_UnderlaySoftness", 0.35f); f.material.SetFloat("_UnderlayDilate", 0.15f);
            AssetDatabase.CreateAsset(f, p); f.atlasTexture.name = n + " Atlas"; AssetDatabase.AddObjectToAsset(f.atlasTexture, f); AssetDatabase.AddObjectToAsset(f.material, f); f.atlasPopulationMode = AtlasPopulationMode.Static; EditorUtility.SetDirty(f); AssetDatabase.SaveAssets(); return f;
        }

        static RectTransform Rect(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size) { var r = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>(); r.gameObject.layer = 5; r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        static RectTransform Full(string n, Transform parent) { var r = Rect(n, parent, Vector2.zero, Vector2.zero, Vector2.zero); r.anchorMax = Vector2.one; r.pivot = Vector2.one * 0.5f; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
        static Image Img(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c, string sprite = null) { var i = Rect(n, parent, anchor, pos, size).gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false; if (sprite != null) i.sprite = Load<Sprite>(Gen + "/" + sprite + ".png"); return i; }
        static TMP_Text Txt(string n, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string s, float px, Color c, TextAlignmentOptions al, float spacing = 0f, bool bold = false)
        { var t = Rect(n, parent, anchor, pos, size).gameObject.AddComponent<TextMeshProUGUI>(); t.font = bold ? medium : light; t.text = s; t.fontSize = px; t.color = c; t.alignment = al; t.characterSpacing = spacing; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow; return t; }
        static Canvas Screen(string n, int order, bool clicks, float w = 1280f, float hgt = 720f)
        { var g = new GameObject(n) { layer = 5 }; var c = g.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order; c.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent; var s = g.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(w, hgt); s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; if (clicks) g.AddComponent<GraphicRaycaster>(); return c; }

        static void BuildUI()
        {
            light = UiFont("Roboto-Light"); medium = UiFont("Roboto-Medium"); Vector2 TL = new Vector2(0, 1), TC = new Vector2(0.5f, 1), TR = Vector2.one, BL = Vector2.zero, BC = new Vector2(0.5f, 0), BR = new Vector2(1, 0), C = Vector2.one * 0.5f;

            // ---- world labels: bars and numbers
            var wc = Screen("World Labels", 5, false); var area = Full("Area", wc.transform); var bars = wc.gameObject.AddComponent<EnemyBars>(); bars.area = area; var bt = Img("Bar", area, C, Vector2.zero, new Vector2(50, 6), new Color(0.02f, 0.03f, 0.05f, 0.6f)); var bf = Full("Fill", bt.transform); bf.offsetMin = new Vector2(1, 1); bf.offsetMax = new Vector2(-1, -1); var bfi = bf.gameObject.AddComponent<Image>(); bfi.raycastTarget = false; bars.template = bt.rectTransform;
            var ft = wc.gameObject.AddComponent<FloatingText>(); ft.area = area; ft.template = Txt("Number", area, C, Vector2.zero, new Vector2(200, 30), "0", 19, Color.white, TextAlignmentOptions.Center, 2f, true);

            // ---- HUD
            var hc = Screen("HUD", 10, false); var hud = hc.gameObject.AddComponent<Hud>(); var hurt = Full("Hurt edges", hc.transform).gameObject.AddComponent<Image>(); hurt.sprite = Load<Sprite>(Gen + "/UI_Edge.png"); hurt.raycastTarget = false; hurt.color = Color.clear; hud.hurt = hurt; var h = Full("Panel", hc.transform); h.gameObject.AddComponent<SafeArea>(); hud.group = h.gameObject.AddComponent<CanvasGroup>(); hud.group.blocksRaycasts = false;
            Txt("Name", h, TL, new Vector2(48, -26), new Vector2(500, 24), "BONECLAN  //  NIGHT OPS", 16, Amber, TextAlignmentOptions.Left, 14f, true);
            var bar = Rect("Health", h, TL, new Vector2(48, -58), new Vector2(320, 14)); const int seg = 20; var tr = Full("Trail", bar); var ti = tr.gameObject.AddComponent<Image>(); ti.raycastTarget = false; ti.color = new Color(0.96f, 0.95f, 0.92f, 0.62f); hud.segments = new Image[seg];
            // dark plate behind everything, then the trail, then the segments
            var plate = Full("Plate", bar); plate.SetAsFirstSibling(); var pi = plate.gameObject.AddComponent<Image>(); pi.raycastTarget = false; pi.color = new Color(0.02f, 0.03f, 0.06f, 0.55f); hud.trail = tr; for (int k = 0; k < seg; k++) { hud.segments[k] = Img("S" + k, bar, new Vector2(0, 0.5f), new Vector2(k * 16f + 1.5f, 0), new Vector2(13, 11), hud.green); }
            hud.hp = Txt("HP", h, TL, new Vector2(384, -50), new Vector2(90, 30), "100", 25, Paper, TextAlignmentOptions.Left, 4f, true);
            hud.wave = Txt("Wave", h, TC, new Vector2(0, -20), new Vector2(600, 44), "WAVE 01", 36, Paper, TextAlignmentOptions.Center, 20f); hud.sub = Txt("Sub", h, TC, new Vector2(0, -64), new Vector2(600, 24), "", 16, Dim, TextAlignmentOptions.Center, 12f, true);
            Txt("Score label", h, TR, new Vector2(-140, -24), new Vector2(300, 22), "SCORE", 15, Dim, TextAlignmentOptions.Right, 14f, true); hud.score = Txt("Score", h, TR, new Vector2(-140, -42), new Vector2(400, 40), "000000", 32, Paper, TextAlignmentOptions.Right, 8f); hud.combo = Txt("Combo", h, TR, new Vector2(-140, -82), new Vector2(400, 24), "", 17, Amber, TextAlignmentOptions.Right, 10f, true);
            Thumbs(h, hc, hud);
            var bn = Rect("Banner", h, C, new Vector2(0, 150), new Vector2(1200, 130)); hud.banner = bn.gameObject.AddComponent<CanvasGroup>(); hud.bannerTitle = Txt("Title", bn, TC, Vector2.zero, new Vector2(1200, 76), "WAVE 01", 64, Paper, TextAlignmentOptions.Center, 24f); Img("Line", bn, TC, new Vector2(0, -80), new Vector2(170, 2), Amber); hud.bannerLine = Txt("Text", bn, TC, new Vector2(0, -92), new Vector2(1200, 28), "", 19, Dim, TextAlignmentOptions.Center, 8f, true);

            // ---- the dot
            var cc = Screen("Cursor", 20, false); var dot = cc.gameObject.AddComponent<CursorDot>(); dot.area = Full("Area", cc.transform); dot.root = Rect("Dot", dot.area, C, Vector2.zero, new Vector2(10, 10)); dot.outline = Img("Outline", dot.root, C, Vector2.zero, new Vector2(13, 13), new Color(0, 0, 0, 0.55f), "UI_Disc"); dot.dot = Img("Point", dot.root, C, Vector2.zero, new Vector2(7.5f, 7.5f), Color.white, "UI_Disc"); dot.ticks = new RectTransform[4]; dot.tickImages = new Image[4]; for (int k = 0; k < 4; k++) { var t = Img("Tick " + k, dot.root, C, Vector2.zero, new Vector2(6.5f, 1.6f), Color.white); t.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f + 90f * k); t.enabled = false; dot.ticks[k] = t.rectTransform; dot.tickImages[k] = t; } dot.status = Txt("Status", dot.root, C, new Vector2(0, -30), new Vector2(200, 20), "", 13, Amber, TextAlignmentOptions.Center, 10f, true);

            // ---- menus
            var mc = Screen("Menus", 30, true, 1400f, 780f); var mn = mc.gameObject.AddComponent<Menus>(); CanvasGroup Page(string n, float dark, out RectTransform r) { r = Full(n, mc.transform); var bg = r.gameObject.AddComponent<Image>(); bg.color = new Color(0.012f, 0.020f, 0.042f, dark); var g = r.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; g.blocksRaycasts = g.interactable = false; return g; }
            mn.title = Page("Title", 0.42f, out var t1); Txt("Logo", t1, C, new Vector2(0, 120), new Vector2(1700, 170), "BONECLAN", 148, Paper, TextAlignmentOptions.Center, 38f); Txt("Under", t1, C, new Vector2(0, 14), new Vector2(1200, 60), "NIGHT OPS", 40, Amber, TextAlignmentOptions.Center, 62f); Img("Line", t1, C, new Vector2(0, -36), new Vector2(420, 2), Amber); mn.clickText = Txt("Click", t1, C, new Vector2(0, -124), new Vector2(900, 34), "TAP TO DEPLOY", 24, Paper, TextAlignmentOptions.Center, 26f, true);
            Txt("Help 1", t1, C, new Vector2(0, -268), new Vector2(1600, 26), "LEFT THUMB  WALK, PUSH FULLY TO RUN      ·      RIGHT THUMB  PULL TO AIM AND FIRE", 18, Dim, TextAlignmentOptions.Center, 8f, true); Txt("Help 2", t1, C, new Vector2(0, -298), new Vector2(1600, 26), "GRENADE  DRAG TO THE PLACE AND LET GO", 18, Dim, TextAlignmentOptions.Center, 8f, true); mn.titleBest = Txt("Best", t1, BC, new Vector2(0, 36), new Vector2(900, 28), "", 18, Amber, TextAlignmentOptions.Center, 12f, true);
            mn.pause = Page("Pause", 0.66f, out var p1); Txt("Head", p1, C, new Vector2(0, 236), new Vector2(1200, 90), "PAUSED", 72, Paper, TextAlignmentOptions.Center, 34f); Img("Line", p1, C, new Vector2(0, 182), new Vector2(220, 2), Amber); (mn.volume, mn.volumeText) = Slide(p1, "SOUND VOLUME", 100, 0f, 1f); (mn.sensitivity, mn.sensText) = Slide(p1, "AIM HELP", 26, 0f, 2f); mn.resume = Btn(p1, "RESUME", new Vector2(0, -70), true); mn.restart = Btn(p1, "RESTART", new Vector2(0, -150), false); mn.quit = Btn(p1, "QUIT", new Vector2(0, -230), false);
            mn.over = Page("Game Over", 0.66f, out var o1); Txt("Head", o1, C, new Vector2(0, 262), new Vector2(1600, 100), "MISSION FAILED", 78, RedUi, TextAlignmentOptions.Center, 26f); Img("Line", o1, C, new Vector2(0, 202), new Vector2(260, 2), RedUi); Txt("Score label", o1, C, new Vector2(0, 162), new Vector2(600, 26), "SCORE", 17, Dim, TextAlignmentOptions.Center, 18f, true); mn.overScore = Txt("Score", o1, C, new Vector2(0, 102), new Vector2(900, 90), "000000", 82, Paper, TextAlignmentOptions.Center, 12f); mn.bestLine = Txt("Best", o1, C, new Vector2(0, 46), new Vector2(900, 28), "", 19, Amber, TextAlignmentOptions.Center, 14f, true); mn.overStats = Txt("Stats", o1, C, new Vector2(0, -12), new Vector2(1500, 30), "", 21, Dim, TextAlignmentOptions.Center, 9f, true); mn.overKills = Txt("Kills", o1, C, new Vector2(0, -52), new Vector2(1500, 30), "", 19, Dim, TextAlignmentOptions.Center, 9f, true); mn.redeploy = Btn(o1, "REDEPLOY", new Vector2(0, -136), true); mn.quit2 = Btn(o1, "QUIT", new Vector2(0, -218), false);
            var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();
        }
        /// Two sticks and five buttons, all inside the reach of the thumbs.
        static void Thumbs(RectTransform h, Canvas hc, Hud hud)
        {
            Vector2 BL = Vector2.zero, BR = new Vector2(1, 0), TR = Vector2.one, C = Vector2.one * 0.5f; Color night = new Color(0.03f, 0.05f, 0.09f, 0.55f), line = new Color(0.87f, 0.91f, 0.97f, 0.42f);
            var root = Full("Touch", h); var tc = hc.gameObject.AddComponent<TouchControls>(); tc.canvas = hc; tc.area = root; tc.group = root.gameObject.AddComponent<CanvasGroup>(); tc.group.blocksRaycasts = false; tc.buttons = new RectTransform[5]; tc.plates = new Image[5];
            RectTransform At(string n, Vector2 corner, float x, float y, float size) { var r = Rect(n, root, corner, new Vector2(corner.x > 0.5f ? -x : x, corner.y > 0.5f ? -y : y), Vector2.one * size); r.pivot = C; return r; }
            Image Disc(Transform p, string sprite, float size, Color c) => Img(sprite, p, C, Vector2.zero, Vector2.one * size, c, sprite);
            void Stick(string n, Vector2 corner, float x, float y, float size, float knob, Color ring, Color cap, out RectTransform b, out RectTransform k) { b = At(n, corner, x, y, size); Disc(b, "UI_Disc", size, new Color(night.r, night.g, night.b, 0.30f)); Disc(b, "UI_Thin", size, ring); var d = Disc(b, "UI_Disc", knob, cap); d.name = "Knob"; k = d.rectTransform; }
            Stick("Move stick", BL, 211, 171, 224, 100, line, new Color(0.91f, 0.93f, 0.97f, 0.62f), out tc.moveBase, out tc.moveKnob);
            Stick("Aim stick", BR, 205, 173, 234, 108, new Color(1f, 0.72f, 0.25f, 0.75f), new Color(1f, 0.72f, 0.25f, 0.82f), out tc.aimBase, out tc.aimKnob); Disc(tc.aimKnob, "UI_Aim", 56, new Color(0.10f, 0.08f, 0.04f, 0.9f));
            RectTransform Key(int i, string n, Vector2 corner, float x, float y, float size) { var r = At(n, corner, x, y, size); tc.buttons[i] = r; tc.plates[i] = Disc(r, "UI_Disc", size, night); var o = Disc(r, "UI_Thin", size, line); o.name = "Edge"; return r; }
            var roll = Key(0, "Roll", BR, 416, 92, 104); Disc(roll, "UI_Roll", 52, Paper);
            var load = Key(1, "Reload", BR, 416, 214, 104); var ring = Disc(load, "UI_Circle", 110, Amber); ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = 2; ring.fillAmount = 0f; hud.reload = ring; hud.ammo = Txt("Ammo", load, C, new Vector2(0, 9), new Vector2(100, 44), "30", 38, Paper, TextAlignmentOptions.Center, 0f, true); hud.reserve = Txt("Reserve", load, C, new Vector2(0, -23), new Vector2(100, 24), "/ 120", 17, Dim, TextAlignmentOptions.Center, 0f, true);
            var gren = Key(2, "Grenade", BR, 330, 332, 104); hud.grenadeIcon = Disc(gren, "UI_Grenade", 54, Color.white); hud.grenadeRing = Disc(gren, "UI_Thin", 105, Amber); hud.grenadeRing.type = Image.Type.Filled; hud.grenadeRing.fillMethod = Image.FillMethod.Radial360; hud.grenadeRing.fillOrigin = 2; hud.grenadeText = Txt("Seconds", gren, C, Vector2.zero, new Vector2(80, 40), "", 30, Paper, TextAlignmentOptions.Center, 0f, true);
            var lamp = Key(3, "Light", BR, 156, 356, 86); tc.lightIcon = Disc(lamp, "UI_Light", 48, Amber);
            var pause = Key(4, "Pause", TR, 84, 58, 72); Disc(pause, "UI_Pause", 40, Paper);
            var q = hc.gameObject.AddComponent<MobileQuality>(); q.label = Txt("Speed", h, TR, new Vector2(-48, -108), new Vector2(200, 20), "", 13, new Color(0.62f, 0.68f, 0.77f, 0.7f), TextAlignmentOptions.Right, 4f, true);
        }
        static Sprite Pixel()
        {
            string p = Gen + "/UI_Pixel.png"; if (!File.Exists(p)) { var t = new Texture2D(4, 4); t.SetPixels32(Enumerable.Repeat(new Color32(255, 255, 255, 255), 16).ToArray()); File.WriteAllBytes(p, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(p); SetupTexture(p); } return Load<Sprite>(p);
        }
        static Button Btn(Transform parent, string s, Vector2 pos, bool main)
        {
            var i = Img(s, parent, Vector2.one * 0.5f, pos, new Vector2(360, 66), Color.white); i.raycastTarget = true; var b = i.gameObject.AddComponent<Button>(); var c = b.colors; c.normalColor = main ? new Color(1f, 0.72f, 0.25f, 0.92f) : new Color(0.55f, 0.65f, 0.80f, 0.16f); c.highlightedColor = main ? new Color(1f, 0.82f, 0.45f, 1f) : new Color(0.65f, 0.75f, 0.9f, 0.32f); c.pressedColor = main ? new Color(0.85f, 0.58f, 0.18f, 1f) : new Color(0.55f, 0.65f, 0.8f, 0.5f); c.selectedColor = c.normalColor; c.fadeDuration = 0.08f; b.colors = c; b.navigation = new Navigation { mode = Navigation.Mode.None };
            var t = Txt("Label", i.transform, Vector2.one * 0.5f, Vector2.zero, new Vector2(320, 40), s, 20, main ? new Color(0.06f, 0.07f, 0.10f) : Paper, TextAlignmentOptions.Center, 18f, true); if (main) t.fontMaterial.DisableKeyword("UNDERLAY_ON"); return b;
        }
        static (Slider, TMP_Text) Slide(Transform parent, string label, float y, float min, float max)
        {
            var C = Vector2.one * 0.5f; Txt(label, parent, C, new Vector2(-230, y), new Vector2(260, 26), label, 16, Dim, TextAlignmentOptions.Left, 10f, true); var v = Txt(label + " value", parent, C, new Vector2(320, y), new Vector2(100, 26), "", 18, Paper, TextAlignmentOptions.Left, 4f, true); var r = Rect("Slider " + label, parent, C, new Vector2(90, y), new Vector2(340, 62)); var hit = r.gameObject.AddComponent<Image>(); hit.color = Color.clear; var s = r.gameObject.AddComponent<Slider>();
            Img("Back", r, C, Vector2.zero, new Vector2(340, 4), new Color(0.5f, 0.6f, 0.75f, 0.35f)); var fa = Rect("Fill area", r, C, Vector2.zero, new Vector2(340, 4)); var f = Full("Fill", fa).gameObject.AddComponent<Image>(); f.color = Amber; f.raycastTarget = false; var ha = Rect("Handle area", r, C, Vector2.zero, new Vector2(310, 40)); var h = Img("Handle", ha, C, Vector2.zero, new Vector2(34, 0), Paper, "UI_Disc"); h.preserveAspect = true; h.raycastTarget = true; s.fillRect = f.rectTransform; s.handleRect = h.rectTransform; s.targetGraphic = h; s.minValue = min; s.maxValue = max; s.navigation = new Navigation { mode = Navigation.Mode.None }; return (s, v);
        }
    }
}
