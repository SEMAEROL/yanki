using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Yanki.EditorTools
{
    /// <summary>HUD, menüler, altyazı ve mektup ekranını kurar.</summary>
    public static class UiGen
    {
        static TMP_FontAsset serif, sans;
        static readonly Color Cream = new(0.96f, 0.91f, 0.82f), Amber = new(0.95f, 0.66f, 0.32f), Soft = new(1f, 1f, 1f, 0.62f);

        public class Ui { public GameObject root; public JournalView journal; public EndingView ending; public MenuController menu; public SettingsView settings; }

        // ------------------------------------------------------------------ yazı tipi ve ikon

        const string Chars = " !\"#%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]_abcdefghijklmnopqrstuvwxyzÇçĞğİıÖöŞşÜüÂâÎîÛû–—…“”‘’•·";

        static TMP_FontAsset Font(string file, string name)
        {
            string path = Mats.Art + "Fonts/" + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (old) return old;
            var src = AssetDatabase.LoadAssetAtPath<Font>(Mats.Art + "Fonts/" + file);
            var fa = TMP_FontAsset.CreateFontAsset(src, 72, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 1024);
            AssetDatabase.CreateAsset(fa, path);
            fa.TryAddCharacters(Chars, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning(name + " eksik harf: " + missing);
            fa.material.name = name + " Mat"; fa.atlasTexture.name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        static Sprite Icon(string name)
        {
            string p = Mats.Art + "Ui/" + name + ".png";
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            if (ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.mipmapEnabled = true; ti.alphaIsTransparency = true; ti.sRGBTexture = true;
                if (name == "ui_round") ti.spriteBorder = new Vector4(28, 28, 28, 28);
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(p);
        }

        // ------------------------------------------------------------------ yapı taşları

        static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
            return r;
        }

        static RectTransform Stretch(Transform parent, string name)
        {
            var r = Rect(parent, name, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        static Image Img(RectTransform r, string icon, Color c, bool filled = false, Image.FillMethod method = Image.FillMethod.Horizontal)
        {
            var i = r.gameObject.AddComponent<Image>();
            if (icon != null) i.sprite = Icon(icon);
            i.color = c; i.raycastTarget = false;
            if (icon == "ui_round") i.type = Image.Type.Sliced;
            if (filled) { i.type = Image.Type.Filled; i.fillMethod = method; if (method == Image.FillMethod.Radial360) i.fillOrigin = (int)Image.Origin360.Top; if (method == Image.FillMethod.Vertical) i.fillOrigin = 0; }
            return i;
        }

        static TMP_Text Text(RectTransform r, string text, TMP_FontAsset font, float size, Color c, TextAlignmentOptions align, float spacing = 0)
        {
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font; t.text = text; t.fontSize = size; t.color = c; t.alignment = align; t.characterSpacing = spacing; t.raycastTarget = false;
            return t;
        }

        static UiFade Fade(RectTransform r, bool visible = false, float seconds = 0.35f)
        {
            r.gameObject.AddComponent<CanvasGroup>().alpha = visible ? 1 : 0;
            return Wire.Set(r.gameObject.AddComponent<UiFade>(), ("seconds", seconds), ("startVisible", visible));
        }

        static Button Btn(Transform parent, string label, Vector2 pos, Vector2 anchor, float width = 420, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var r = Rect(parent, label, anchor, new Vector2(align == TextAlignmentOptions.Center ? 0.5f : 0f, 0.5f), pos, new Vector2(width, 56));
            var bg = Img(r, "ui_fade", new Color(1, 1, 1, 1)); bg.raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            b.colors = new ColorBlock { normalColor = new Color(0.95f, 0.66f, 0.32f, 0f), highlightedColor = new Color(0.95f, 0.66f, 0.32f, 0.38f), selectedColor = new Color(0.95f, 0.66f, 0.32f, 0.22f), pressedColor = new Color(0.95f, 0.66f, 0.32f, 0.6f), disabledColor = Color.clear, colorMultiplier = 1, fadeDuration = 0.12f };
            var tr = Stretch(r, "Yazi"); tr.offsetMin = new Vector2(align == TextAlignmentOptions.Center ? 0 : 18, 0);
            Text(tr, label, sans, 31, Cream, align == TextAlignmentOptions.Center ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft, 2);
            return b;
        }

        static Slider Slide(Transform parent, string label, float y)
        {
            Text(Rect(parent, label + " yazi", new(0.5f, 0.5f), new(0, 0.5f), new(-420, y), new(360, 50)), label, sans, 28, Cream, TextAlignmentOptions.MidlineLeft, 1);
            var r = Rect(parent, label, new(0.5f, 0.5f), new(0, 0.5f), new(-20, y), new(440, 30));
            var s = r.gameObject.AddComponent<Slider>();
            var back = Stretch(r, "Zemin"); back.offsetMin = new(0, 12); back.offsetMax = new(0, -12);
            Img(back, null, new Color(1, 1, 1, 0.18f)).raycastTarget = true;
            var area = Stretch(r, "Alan"); area.offsetMin = new(0, 12); area.offsetMax = new(0, -12);
            var fill = Stretch(area, "Dolu"); Img(fill, null, Amber);
            var harea = Stretch(r, "Tutamac alani");
            var h = Rect(harea, "Tutamac", new(0, 0.5f), new(0.5f, 0.5f), Vector2.zero, new(26, 0)); var hi = Img(h, "ic_disc", Cream); hi.raycastTarget = true; hi.preserveAspect = true;
            s.fillRect = fill; s.handleRect = h; s.targetGraphic = hi; s.minValue = 0; s.maxValue = 1; s.value = 0.8f;
            return s;
        }

        static RectTransform Shade(Transform parent, string name, float alpha)
        {
            var r = Stretch(parent, name);
            var i = Img(r, null, new Color(0.012f, 0.018f, 0.022f, alpha));
            i.raycastTarget = true;
            return r;
        }

        static void Heading(Transform p, string text, float y) => Text(Rect(p, "Baslik", new(0.5f, 0.5f), new(0.5f, 0.5f), new(0, y), new(1200, 110)), text, serif, 72, Cream, TextAlignmentOptions.Center, 6);

        // ------------------------------------------------------------------ kurulum

        public static Ui Build(Transform parent, PlayerInputReader input, PlayerInteractor interactor, QualityController quality, ObjectiveDirector objectives)
        {
            if (!Directory.Exists("Assets/TextMesh Pro")) throw new System.Exception("TMP Essentials eksik");
            Fonts();
            var ui = new Ui();
            var go = ui.root = new GameObject("Arayuz") { layer = 5 };
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new(1920, 1080); scaler.matchWidthOrHeight = 0.6f;
            go.AddComponent<GraphicRaycaster>();
            var audio = go.AddComponent<AudioSource>(); audio.playOnAwake = false; audio.spatialBlend = 0; audio.ignoreListenerPause = true;
            var es = new GameObject("EventSystem"); es.transform.SetParent(parent, false); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();

            Hud(go.transform);
            Subtitles(go.transform);
            Toast(go.transform);
            Journal(go.transform, ui, input, audio);
            Ending(go.transform, ui);
            Menus(go.transform, ui, input, audio, quality);
            Prompt(parent, interactor);
            Marker(go.transform, objectives);
            return ui;
        }

        static void Hud(Transform root)
        {
            var hud = Stretch(root, "HUD"); var fade = Fade(hud, false, 0.6f);
            var hearts = new Image[3];
            for (int i = 0; i < 3; i++) hearts[i] = Img(Rect(hud, "Can" + i, Vector2.zero, new(0.5f, 0), new(84 + i * 46, 58), new(48, 58)), "ic_flame", Amber);
            Img(Rect(hud, "Yag simge", Vector2.zero, new(0.5f, 0.5f), new(252, 86), new(34, 34)), "ic_drop", Soft);
            var oilBack = Rect(hud, "Yag", Vector2.zero, new(0, 0.5f), new(278, 86), new(150, 6)); Img(oilBack, null, new Color(1, 1, 1, 0.16f));
            var oil = Img(Stretch(oilBack, "Dolu"), "ui_round", Amber, true); oil.type = Image.Type.Filled;
            Img(Rect(hud, "Tas simge", Vector2.zero, new(0.5f, 0.5f), new(478, 86), new(38, 38)), "ic_stone", Soft);
            var stones = Text(Rect(hud, "Tas", Vector2.zero, new(0, 0.5f), new(506, 86), new(60, 44)), "0", sans, 34, Cream, TextAlignmentOptions.MidlineLeft);
            var echoBack = Rect(hud, "Seslenme", new(1, 0), new(0.5f, 0.5f), new(-104, 92), new(76, 76)); Img(echoBack, "ic_ring", new Color(1, 1, 1, 0.14f));
            var echo = Img(Stretch(echoBack, "Dolu"), "ic_ring", Amber, true, Image.FillMethod.Radial360); echo.fillAmount = 1;
            Img(Rect(echoBack, "Simge", new(0.5f, 0.5f), new(0.5f, 0.5f), Vector2.zero, new(38, 38)), "ic_echo", Cream);
            Text(Rect(echoBack, "Tus", new(0.5f, 0), new(0.5f, 1), new(0, -4), new(60, 28)), "Q", sans, 22, Soft, TextAlignmentOptions.Center);
            var st = Rect(hud, "Dayaniklilik", new(0.5f, 0), new(0.5f, 0.5f), new(0, 46), new(300, 4)); var sg = st.gameObject.AddComponent<CanvasGroup>(); sg.alpha = 0; Img(st, null, new Color(1, 1, 1, 0.14f));
            var stamina = Img(Stretch(st, "Dolu"), "ui_round", Cream, true); stamina.type = Image.Type.Filled;
            var obj = Rect(hud, "Hedef", new(0, 1), new(0, 1), new(64, -52), new(900, 78)); var of = Fade(obj, false, 0.8f);
            Img(Rect(obj, "Cizgi", new(0, 0.5f), new(0, 0.5f), new(0, 0), new(3, 70)), null, Amber);
            var objective = Text(Rect(obj, "Yazi", new(0, 0.5f), new(0, 0.5f), new(20, 0), new(880, 78)), "", sans, 31, Cream, TextAlignmentOptions.MidlineLeft, 1);
            foreach (var t in hud.GetComponentsInChildren<TMP_Text>()) t.fontMaterial.EnableKeyword("UNDERLAY_ON");
            Wire.Set(hud.gameObject.AddComponent<HudView>(), ("root", fade), ("hearts", hearts), ("oilFill", oil), ("staminaFill", stamina), ("echoFill", echo), ("staminaGroup", sg), ("stones", stones), ("objective", objective), ("objectiveFade", of));
        }

        static void Subtitles(Transform root)
        {
            var r = Rect(root, "Altyazi", new(0.5f, 0), new(0.5f, 0), new(0, 118), new(1250, 150)); var f = Fade(r, false, 0.25f);
            Img(Rect(r, "Golge", new(0.5f, 0.5f), new(0.5f, 0.5f), new(0, 26), new(1500, 330)), "fx_soft", new Color(0, 0, 0, 0.8f));
            var who = Text(Rect(r, "Kim", new(0.5f, 1), new(0.5f, 1), Vector2.zero, new(1250, 36)), "", sans, 25, Amber, TextAlignmentOptions.Center, 9);
            var line = Text(Rect(r, "Soz", new(0.5f, 1), new(0.5f, 1), new(0, -38), new(1250, 112)), "", serif, 37, Cream, TextAlignmentOptions.Top);
            Wire.Set(r.gameObject.AddComponent<SubtitleView>(), ("fade", f), ("speaker", who), ("line", line));
        }

        static void Toast(Transform root)
        {
            var r = Rect(root, "Bildirim", new(0.5f, 1), new(0.5f, 1), new(0, -150), new(1000, 60)); var f = Fade(r, false, 0.3f);
            var t = Text(Stretch(r, "Yazi"), "", serif, 40, Cream, TextAlignmentOptions.Center, 2);
            Wire.Set(r.gameObject.AddComponent<ToastView>(), ("fade", f), ("label", t));
        }

        static void Journal(Transform root, Ui ui, PlayerInputReader input, AudioSource audio)
        {
            var r = Rect(root, "Mektup", new(1, 0.5f), new(1, 0.5f), new(-96, 76), new(560, 740)); var f = Fade(r, false, 0.3f);
            var paper = Img(r, "ui_paper", new Color(0.93f, 0.9f, 0.84f)); paper.preserveAspect = false;
            Color ink = new(0.14f, 0.10f, 0.07f);
            var title = Text(Rect(r, "Baslik", new(0.5f, 1), new(0.5f, 1), new(0, -52), new(440, 60)), "", serif, 40, ink, TextAlignmentOptions.TopLeft);
            var origin = Text(Rect(r, "Yer", new(0.5f, 1), new(0.5f, 1), new(0, -104), new(440, 34)), "", sans, 23, new Color(0.45f, 0.27f, 0.12f), TextAlignmentOptions.TopLeft, 2);
            var body = Text(Rect(r, "Metin", new(0.5f, 1), new(0.5f, 1), new(0, -156), new(440, 510)), "", serif, 26, ink, TextAlignmentOptions.TopLeft); body.enableAutoSizing = true; body.fontSizeMin = 20; body.fontSizeMax = 27;
            var count = Text(Rect(r, "Sayac", new(0.5f, 0), new(0.5f, 0), new(0, 42), new(440, 30)), "", sans, 21, new Color(0.35f, 0.26f, 0.18f), TextAlignmentOptions.BottomLeft, 1);
            ui.journal = Wire.Set(r.gameObject.AddComponent<JournalView>(), ("input", input), ("fade", f), ("title", title), ("origin", origin), ("body", body), ("counter", count), ("audioSource", audio), ("paper", StoryGen.Clip("Sfx/paper")),
                ("reader", ActorGen.Source(r, "Okuyan ses", Vector3.zero, 0.95f, 1, 500, false, null, 0)));
        }

        static void Ending(Transform root, Ui ui)
        {
            var r = Stretch(root, "Son"); var f = Fade(r, false, 2.2f);
            // Ana menüyle aynı yerleşim: yazı solda, kule ve yaklaşan sandal sağda açık kalır.
            Vector2 L = new(0, 0.5f);
            Img(Rect(r, "Golge", L, L, Vector2.zero, new(1250, 1500)), "ui_fade", new Color(0.01f, 0.016f, 0.02f, 0.86f));
            Text(Rect(r, "Ad", L, L, new(120, 210), new(1000, 190)), "YANKI", serif, 168, Cream, TextAlignmentOptions.MidlineLeft, 20);
            Text(Rect(r, "Alt", L, L, new(130, 108), new(1000, 50)), "Seslenen olursa, köy cevap verir.", serif, 38, Cream, TextAlignmentOptions.MidlineLeft);
            var stats = Text(Rect(r, "Sonuc", L, L, new(130, 44), new(1000, 44)), "", sans, 29, Amber, TextAlignmentOptions.MidlineLeft, 2);
            ui.ending = Wire.Set(r.gameObject.AddComponent<EndingView>(), ("fade", f), ("stats", stats), ("journal", ui.journal));
        }

        static void Menus(Transform root, Ui ui, PlayerInputReader input, AudioSource audio, QualityController quality)
        {
            // Ana menü: sol tarafta yazı, arkada canlı sahne
            var main = Stretch(root, "Ana Menu"); var mainF = Fade(main, true, 0.8f);
            var g = Rect(main, "Golge", new(0, 0.5f), new(0, 0.5f), Vector2.zero, new(1150, 1500)); Img(g, "ui_fade", new Color(0.01f, 0.016f, 0.02f, 0.88f));
            Text(Rect(main, "Ad", new(0, 0.5f), new(0, 0.5f), new(120, 210), new(1000, 190)), "YANKI", serif, 168, Cream, TextAlignmentOptions.MidlineLeft, 20);
            Text(Rect(main, "Alt", new(0, 0.5f), new(0, 0.5f), new(130, 108), new(900, 50)), "Su bir geceliğine çekildi.", serif, 38, Amber, TextAlignmentOptions.MidlineLeft);
            Vector2 L = new(0, 0.5f);
            var start = Btn(main, "Köye in", new(112, 6), L); var set1 = Btn(main, "Ayarlar", new(112, -56), L); var con1 = Btn(main, "Kontroller", new(112, -118), L); var quit1 = Btn(main, "Çıkış", new(112, -180), L);
            Text(Rect(main, "Not", new(0, 0), new(0, 0), new(132, 54), new(900, 34)), "Kulaklıkla oynaman önerilir.", sans, 24, Soft, TextAlignmentOptions.BottomLeft, 1);

            Vector2 C = new(0.5f, 0.5f); const TextAlignmentOptions Mid = TextAlignmentOptions.Center;
            var pause = Shade(root, "Duraklatma", 0.72f); var pauseF = Fade(pause, false, 0.2f); Heading(pause, "Duraklatıldı", 250);
            var resume = Btn(pause, "Devam et", new(0, 110), C, 420, Mid); var set2 = Btn(pause, "Ayarlar", new(0, 46), C, 420, Mid); var con2 = Btn(pause, "Kontroller", new(0, -18), C, 420, Mid);
            var re1 = Btn(pause, "Ana menüye dön", new(0, -82), C, 420, Mid); var quit2 = Btn(pause, "Oyundan çık", new(0, -146), C, 420, Mid);

            var over = Shade(root, "Oyun Bitti", 0.86f); var overF = Fade(over, false, 1.2f); Heading(over, "Köy seni de sakladı", 170);
            Text(Rect(over, "Alt", C, C, new(0, 84), new(1200, 50)), "Yaktığın lambalar hâlâ yanıyor.", serif, 34, Amber, Mid);
            var cont = Btn(over, "Son lambadan devam et", new(0, -30), C, 480, Mid); var re2 = Btn(over, "Baştan başla", new(0, -94), C, 480, Mid); var quit3 = Btn(over, "Oyundan çık", new(0, -158), C, 480, Mid);

            var set = Shade(root, "Ayarlar", 0.9f); var setF = Fade(set, false, 0.2f); Heading(set, "Ayarlar", 300);
            var master = Slide(set, "Ses", 150); var music = Slide(set, "Müzik", 80); var sens = Slide(set, "Fare hassasiyeti", 10);
            var qb = Btn(set, "Görüntü: Dengeli", new(0, -80), C, 520, Mid); var back1 = Btn(set, "Geri", new(0, -190), C, 300, Mid);
            ui.settings = Wire.Set(set.gameObject.AddComponent<SettingsView>(), ("master", master), ("music", music), ("sensitivity", sens), ("quality", qb), ("qualityLabel", qb.GetComponentInChildren<TMP_Text>()), ("qualityController", quality));

            var con = Shade(root, "Kontroller", 0.9f); var conF = Fade(con, false, 0.2f); Heading(con, "Kontroller", 330);
            string[,] keys = { { "W A S D", "Yürü" }, { "Fare", "Bak" }, { "Shift", "Koş (gürültülüdür)" }, { "Ctrl / C", "Eğil (sessizdir)" }, { "Boşluk", "Zıpla" }, { "E (basılı tut)", "Etkileşim, lamba yak" }, { "F", "Feneri aç / kapat" }, { "Q", "Elif'e seslen: 1971'i gösterir, herkes duyar" }, { "Sağ tuş (bırakınca atar)", "Taş at, dikkat dağıt" }, { "Tab", "Mektuplar" }, { "Esc", "Duraklat" } };
            for (int i = 0; i < keys.GetLength(0); i++)
            {
                Text(Rect(con, "k" + i, C, new(1, 0.5f), new(-40, 226 - i * 44), new(520, 42)), keys[i, 0], sans, 28, Amber, TextAlignmentOptions.MidlineRight, 1);
                Text(Rect(con, "a" + i, C, new(0, 0.5f), new(0, 226 - i * 44), new(760, 42)), keys[i, 1], sans, 28, Cream, TextAlignmentOptions.MidlineLeft, 1);
            }
            var back2 = Btn(con, "Geri", new(0, -330), C, 300, Mid);

            // Son ekranın düğmeleri
            var endRoot = ui.ending.transform; var re3 = Btn(endRoot, "Ana menüye dön", new(112, -44), L); var quit4 = Btn(endRoot, "Oyundan çık", new(112, -106), L);
            ui.ending.transform.SetAsLastSibling();

            ui.menu = Wire.Set(root.gameObject.AddComponent<MenuController>(), ("input", input), ("main", mainF), ("pause", pauseF), ("settings", setF), ("controls", conF), ("gameOver", overF),
                ("startButton", start), ("resumeButton", resume), ("continueButton", cont), ("settingsButtons", new[] { set1, set2 }), ("controlsButtons", new[] { con1, con2 }),
                ("restartButtons", new[] { re1, re2, re3 }), ("quitButtons", new[] { quit1, quit2, quit3, quit4 }), ("backButtons", new[] { back1, back2 }), ("audioSource", audio), ("click", StoryGen.Clip("Sfx/ui_click")));
        }

        static RectTransform WorldCanvas(Transform parent, string name, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            go.transform.SetParent(parent, false);
            go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var r = (RectTransform)go.transform; r.sizeDelta = size; r.localScale = Vector3.one * 0.0016f;
            return r;
        }

        static void Prompt(Transform parent, PlayerInteractor interactor)
        {
            var r = WorldCanvas(parent, "Etkilesim Ipucu", new(600, 120)); var g = r.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0;
            var key = Rect(r, "Tus", new(0.5f, 0.5f), new(0.5f, 0.5f), new(0, 26), new(62, 62)); Img(key, "ic_disc", new Color(0.02f, 0.025f, 0.03f, 0.82f));
            Img(Stretch(key, "Halka zemin"), "ic_ring", new Color(1, 1, 1, 0.25f)); var ring = Img(Stretch(key, "Halka"), "ic_ring", Amber, true, Image.FillMethod.Radial360); ring.fillAmount = 0;
            Text(Stretch(key, "E"), "E", sans, 34, Cream, TextAlignmentOptions.Center);
            var label = Text(Rect(r, "Yazi", new(0.5f, 0.5f), new(0.5f, 0.5f), new(0, -32), new(600, 44)), "", sans, 32, Cream, TextAlignmentOptions.Center, 1);
            Wire.Set(r.gameObject.AddComponent<PromptView>(), ("interactor", interactor), ("group", g), ("label", label), ("ring", ring));
        }

        static void Fonts() { serif = Font("alegreya_Alegreya.ttf", "Alegreya SDF"); sans = Font("barlowcondensed_BarlowCondensed-Medium.ttf", "Barlow SDF"); }

        /// <summary>NPC'nin başının üstündeki söz.</summary>
        public static SpeechBubble Bubble(Transform npc, Transform head)
        {
            if (!serif) Fonts();
            var go = new GameObject("Soz balonu", typeof(RectTransform)) { layer = 5 }; go.transform.SetParent(npc, false);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = -5; c.enabled = false;
            var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            var r = Rect(go.transform, "Balon", Vector2.zero, new(0.5f, 0), Vector2.zero, new(460, 120)); var g = r.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; g.blocksRaycasts = false;
            Img(Rect(r, "Golge", new(0.5f, 0), new(0.5f, 0.5f), new(0, 30), new(560, 190)), "fx_soft", new Color(0, 0, 0, 0.62f));
            var line = Text(Stretch(r, "Soz"), "", serif, 30, Cream, TextAlignmentOptions.Bottom);
            return Wire.Set(go.AddComponent<SpeechBubble>(), ("canvas", c), ("panel", r), ("group", g), ("line", line), ("head", head));
        }

        /// <summary>Hedef işareti: ekranda hedefin üstünde, dışarıdaysa kenarda ok.</summary>
        static void Marker(Transform root, ObjectiveDirector objectives)
        {
            var r = Rect(root, "Hedef isareti", new(0.5f, 0.5f), new(0.5f, 0.5f), Vector2.zero, new(64, 64)); r.SetAsFirstSibling();
            var g = r.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0; g.blocksRaycasts = false;
            Img(Stretch(r, "Zemin"), "ic_disc", new Color(0.02f, 0.025f, 0.03f, 0.6f)); Img(Stretch(r, "Halka"), "ic_ring", new Color(0.95f, 0.66f, 0.32f, 0.85f));
            Img(Rect(r, "Alev", new(0.5f, 0.5f), new(0.5f, 0.5f), Vector2.zero, new(34, 40)), "ic_flame", Amber);
            var pivot = Rect(r, "Ok", new(0.5f, 0.5f), new(0.5f, 0.5f), Vector2.zero, new(1, 1)); Img(Rect(pivot, "Uc", new(0.5f, 0.5f), new(0.5f, 0.5f), new(50, 0), new(34, 34)), "ic_arrow", Amber);
            var d = Text(Rect(r, "Uzaklik", new(0.5f, 0), new(0.5f, 1), new(0, -4), new(140, 30)), "", sans, 25, Cream, TextAlignmentOptions.Center); d.fontMaterial.EnableKeyword("UNDERLAY_ON");
            Wire.Set(r.gameObject.AddComponent<TargetMarkerView>(), ("objectives", objectives), ("group", g), ("canvas", (RectTransform)root), ("arrow", pivot), ("distance", d));
        }

        public static void Indicator(NpcBrain brain, bool blind)
        {
            var r = WorldCanvas(brain.transform, "Farkindalik", new(100, 100)); var g = r.gameObject.AddComponent<CanvasGroup>(); g.alpha = 0;
            Img(Stretch(r, "Zemin"), blind ? "ic_echo" : "ic_eye", new Color(0, 0, 0, 0.55f));
            var fill = Img(Stretch(r, "Dolu"), blind ? "ic_echo" : "ic_eye", Color.yellow, true, Image.FillMethod.Vertical);
            Wire.Set(r.gameObject.AddComponent<NpcIndicator>(), ("brain", brain), ("group", g), ("fill", fill));
        }
    }
}
