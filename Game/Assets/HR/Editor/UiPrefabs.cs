using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chowrastha.UI;
using HR.Game;
using HR.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace HR.EditorTools
{
    /// Builds the screens as prefabs from the design kit: Assets/HR/UI/Resources/UI. Part of ProjectSetup.Run; change a number here and run setup again.
    /// Positions are those of the kit's 1920 x 1080 drawings (mockups/svg); the anchors are the ones in its layout.json, and Check compares the two.
    public static class UiPrefabs
    {
        const string Home = "Assets/HR/UI/", Out = Home + "Resources/UI/", Kits = "Assets/ChowrasthaUI/";
        static readonly Color Night = Palette.Night, Ivory = Palette.Ivory, Granite = Palette.Granite, Amber = Palette.Amber;
        const string Credit = "Map data © OpenStreetMap contributors";

        public static void Run()
        {
            Directory.CreateDirectory(Out); AssetDatabase.Refresh(); Import(); MakeKit();
            Loading(); Menu(); Hud(); Map(); Pause(); SettingsScreen(); KeysButton(); PhotoMode(); Backdrop(); Check(); Icons();
            AssetDatabase.SaveAssets(); Debug.Log("HR SETUP interface done");
        }

        /// The screens and then the game, in one start of Unity: bash tools/unity.sh ui
        public static void RunAndBuild() { Run(); ProjectSetup.Build(); }

        // ------------------------------------------------------------ fonts, pictures, icon

        static void Import()
        {
            foreach (var f in Directory.GetFiles(Home + "Brand", "*.png")) Picture(f, f.Contains("loading"), 2048);
            var t = (TextureImporter)AssetImporter.GetAtPath(Out + "telugu-names.png"); t.textureType = TextureImporterType.Default; t.alphaIsTransparency = true; t.mipmapEnabled = true; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = TextureWrapMode.Clamp; t.textureCompression = TextureImporterCompression.CompressedHQ; t.maxTextureSize = 2048; t.SaveAndReimport();
        }
        static void Picture(string path, bool solid, int size)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/')); t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.mipmapEnabled = !solid; t.alphaIsTransparency = !solid; t.npotScale = TextureImporterNPOTScale.None; t.maxTextureSize = size; t.textureCompression = TextureImporterCompression.CompressedHQ;
            var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.spriteMeshType = SpriteMeshType.FullRect; t.SetTextureSettings(s); t.SaveAndReimport();
        }

        static TMP_FontAsset Font(string file)
        {
            string path = Home + "Fonts/" + file + ".asset"; var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path); if (f) return f;
            f = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(Home + "Fonts/" + file + ".ttf"), 80, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            f.name = file; AssetDatabase.CreateAsset(f, path); f.atlasTexture.name = file + " atlas"; f.material.name = file + " material"; AssetDatabase.AddObjectToAsset(f.atlasTexture, f); AssetDatabase.AddObjectToAsset(f.material, f);
            string common = ""; for (char c = ' '; c < 127; c++) common += c; common += "©–—’‘“”…·é"; f.TryAddCharacters(common, out string missing); if (!string.IsNullOrEmpty(missing)) Debug.Log("HR SETUP " + file + " has no " + missing);
            EditorUtility.SetDirty(f); AssetDatabase.SaveAssets(); return f;
        }

        static void MakeKit()
        {
            var k = AssetDatabase.LoadAssetAtPath<Kit>(Out + "Kit.asset"); if (!k) { k = ScriptableObject.CreateInstance<Kit>(); AssetDatabase.CreateAsset(k, Out + "Kit.asset"); }
            k.headline = Font("AnekTelugu-SemiCondensedExtraBold"); k.menu = Font("AnekTelugu-CondensedBold"); k.body = Font("HindGuntur-Medium"); k.button = Font("HindGuntur-SemiBold");
            const string mat = Home + "MapLine.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(mat); if (!m) { m = new Material(Shader.Find("HR/MapLine")); AssetDatabase.CreateAsset(m, mat); } m.shader = Shader.Find("HR/MapLine"); k.mapLine = m; k.shade = AssetDatabase.LoadAssetAtPath<Material>(Home + "Shade.mat"); if (!k.shade) { k.shade = new Material(Shader.Find("HR/Shade")); AssetDatabase.CreateAsset(k.shade, Home + "Shade.mat"); }
            var names = new List<string>(); var sprites = new List<Sprite>();
            foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { Kits + "Sprites", Home + "Brand" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g); if (p.Contains("Telugu-names/") || p.Contains("fuel")) continue;
                names.Add(p.Replace(Kits + "Sprites/", "").Replace(Home, "").Replace(".png", "")); sprites.Add(AssetDatabase.LoadAssetAtPath<Sprite>(p));
            }
            k.names = names.ToArray(); k.sprites = sprites.ToArray(); EditorUtility.SetDirty(k); Kit.Use(k); Debug.Log($"HR SETUP interface kit: {names.Count} pictures, {sprites.Count(s => s.border.sqrMagnitude > 0)} that stretch");
            var tmp = TMP_Settings.instance; if (tmp) { var so = new SerializedObject(tmp); so.FindProperty("m_defaultFontAsset").objectReferenceValue = k.body; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static void Icons()
        {
            var kinds = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any); var made = Directory.GetFiles(Home + "Icon", "*.png").Select(f => f.Replace('\\', '/')).ToArray();
            foreach (var f in made) { var t = (TextureImporter)AssetImporter.GetAtPath(f); if (t.textureCompression == TextureImporterCompression.Uncompressed && t.isReadable) continue; t.textureType = TextureImporterType.Default; t.alphaIsTransparency = true; t.mipmapEnabled = false; t.isReadable = true; t.npotScale = TextureImporterNPOTScale.None; t.textureCompression = TextureImporterCompression.Uncompressed; t.SaveAndReimport(); }
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, kinds.Select(s => AssetDatabase.LoadAssetAtPath<Texture2D>(made.OrderBy(f => { int n = int.Parse(Path.GetFileNameWithoutExtension(f).Split('_').Last()); return n >= s ? n : 10000 - n; }).First())).ToArray(), IconKind.Any);
        }

        // ------------------------------------------------------------ building blocks

        /// A canvas with one full-screen root that fades and carries the view.
        static T Screen<T>(string name, int order, out RectTransform root, bool clicks = true) where T : View
        {
            var c = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); var canvas = c.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order; canvas.additionalShaderChannels = (AdditionalCanvasShaderChannels)~0;
            var s = c.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; if (clicks) c.AddComponent<GraphicRaycaster>();
            root = Make.Fill(c.transform, "Root"); root.gameObject.AddComponent<CanvasGroup>(); var v = root.gameObject.AddComponent<T>(); v.fade = root.gameObject.AddComponent<Fade>(); return v;
        }
        static void Save(Component any)
        {
            var top = any.transform.root.gameObject; var saved = PrefabUtility.SaveAsPrefabAsset(top, Out + top.name + ".prefab", out bool ok); foreach (var t in saved.GetComponentsInChildren<Transform>(true)) if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) ok = false; if (!ok) Debug.LogError("HR SETUP could not save " + top.name); UnityEngine.Object.DestroyImmediate(top);
        }
        static Fade Fading(RectTransform r, float dx, float dy) { r.gameObject.AddComponent<CanvasGroup>(); var f = r.gameObject.AddComponent<Fade>(); f.slide = new Vector2(dx, dy); return f; }

        static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, float ax, float ay, bool solid = false)
        {
            var p = Make.Picture(parent, solid ? "Panels/panel-solid" : "Panels/panel", x, y, w, h, Color.white).rectTransform; p.name = name; return Make.Pin(p, ax, ay);
        }
        static HintRow Hints(Transform parent, float x, float y, float ax = 0, float ay = 0, string name = "Hints") { var r = Make.Pin(Make.Node(parent, name, x, y, 400, 40), ax, ay); return r.gameObject.AddComponent<HintRow>(); }
        static Sprite S(string n) => Kit.Main.Sprite(n);
        static Sprite[] Turns() => new[] { "straight", "left", "right", "keep-left", "keep-right", "u-turn", "arrive" }.Select(n => S("Navigation/turn-" + n)).ToArray();

        static void Scrims(RectTransform root, float left)
        {
            var l = Make.Picture(root, "Panels/scrim-left", 0, 0, left, 0, Color.white).rectTransform; l.anchorMin = new Vector2(0, 0); l.anchorMax = new Vector2(0, 1); l.pivot = new Vector2(0, .5f); l.anchoredPosition = Vector2.zero; l.sizeDelta = new Vector2(left, 0);
        }
        static void BottomScrim(RectTransform root) { var b = Make.Picture(root, "Panels/scrim-bottom", 0, 0, 0, 180, Color.white).rectTransform; b.anchorMin = Vector2.zero; b.anchorMax = new Vector2(1, 0); b.pivot = new Vector2(.5f, 0); b.anchoredPosition = Vector2.zero; b.sizeDelta = new Vector2(0, 180); }

        /// Words of 48 with 76 between them. The bar runs off the left edge.
        static MenuList Words(RectTransform root, string name, float y, int count, float width = 528, float ay = .5f, float x = 96)
        {
            var box = Make.Pin(Make.Node(root, name, 0, y, width, count * 76), 0, ay); var list = box.gameObject.AddComponent<MenuList>(); list.pitch = 76;
            list.bar = Make.Picture(box, "Menu/selected-bar", -20, 0, width + 20, 80, Color.white).rectTransform; list.items = new TextMeshProUGUI[count]; list.areas = new Press[count];
            for (int i = 0; i < count; i++) { var item = Make.Node(box, "Item " + (i + 1), 0, i * 76, width, 76); list.items[i] = Make.Text(item, "", x, 51, 48, Face.Menu, Ivory, width - x - 20); list.areas[i] = Make.Area(item); }
            return list;
        }

        static Stepper Step(Transform parent, float x, float y, float valueAt, float nextAt, float size)
        {
            var box = Make.Node(parent, "Stepper", x, y, nextAt + 20, 36); var s = box.gameObject.AddComponent<Stepper>();
            s.previous = Make.Picture(box, "Settings/previous", -2, -2, 24, 40, Color.white); s.next = Make.Picture(box, "Settings/next", nextAt - 2, -2, 24, 40, Color.white); s.value = Make.Text(box, "", valueAt, 27, size, Face.Button, Ivory, nextAt - 34, .5f);
            Press Hit(string n, float at) => Make.Area(Make.Node(box, n, at - 14, -10, 50, 56)); s.back = Hit("Back", 0); s.forward = Hit("Forward", nextAt); return s;
        }

        static KitButton Button(Transform parent, string name, string text, float x, float y, float w, float h, float size, string look, float ax, float ay, float capAt, bool wide = false)
        {
            // the pictures have 10 dots of empty edge for the shade and the ring
            var r = Make.Node(parent, name, x - 10, y - 10, w + 20, h + 20); if (parent.parent && parent.parent.GetComponent<Canvas>()) Make.Pin(r, ax, ay); var face = r.gameObject.AddComponent<Image>(); face.sprite = S("Buttons/" + look + "-default"); face.type = Image.Type.Sliced;
            var b = r.gameObject.AddComponent<KitButton>(); b.face = face; b.look = look; b.area = Make.Area(r); b.cap = Make.Key(r, 10 + capAt, 10 + (h - 40) / 2);
            b.label = Make.Text(r, text, 10 + (capAt + 40 + w) / 2, 10 + h / 2 + size * .33f, size, Face.Button, look == "quiet" ? Ivory : (Color)Palette.Asphalt, w - capAt - 60, .5f); return b;
        }

        // ------------------------------------------------------------ screens

        static void Loading()
        {
            var v = Screen<LoadingView>("Loading", 100, out var root, false); var night = Make.Fill(root, "Night").gameObject.AddComponent<Image>(); night.color = new Color32(22, 21, 20, 255);
            // brand: the logo alone
            var brand = Make.Fill(root, "Brand"); v.brand = brand.gameObject.AddComponent<CanvasGroup>(); var logo = Make.Node(brand, "Logo", 0, 0, 900, 258); Make.Middle(logo, 0, 20); Logo(logo, 900, out v.shade, out v.latin, out v.telugu);
            foreach (var i in new[] { v.latin, v.telugu }) { i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; }
            // road: the drawing of the kit with where the ride begins
            var road = Make.Fill(root, "Road"); v.road = road.gameObject.AddComponent<CanvasGroup>(); var bg = Make.Picture(road, "Brand/loading-background", 0, 0, 1920, 1080, Color.white); Make.Middle(bg.rectTransform, 0, 0); var fit = bg.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 1920f / 1080;
            BottomScrim(road); var foot = Make.Pin(Make.Node(road, "Foot", 96, 780, 1728, 220), 0, 0);
            v.placeTelugu = Make.Telugu(foot, 0, 78, 48, Amber); v.place = Make.Text(foot, "", 0, 148, 64, Face.Headline, Ivory, 1100); v.tip = Make.Text(foot, "", 1728, 148, 28, Face.Body, Ivory, 1000, 1);
            v.kerb = new Image[36]; for (int i = 0; i < 36; i++) v.kerb[i] = Make.Block(foot, "Kerb", i * 48, 186, 44, 20, Palette.Off); Save(v);
        }
        static void Logo(RectTransform box, float width, out Image shade, out Image latin, out Image telugu)
        {
            float h = width * 466 / 1624; shade = Make.Picture(box, "Brand/logo-shade", 0, 0, width, h, Color.white); latin = Make.Picture(box, "Brand/logo-latin", 0, 0, width, h, Color.white); telugu = Make.Picture(box, "Brand/logo-telugu", 0, 0, width, h, Color.white);
        }

        static void Menu()
        {
            var v = Screen<MenuView>("MainMenu", 20, out var root); Scrims(root, 1150); BottomScrim(root);
            var logo = Make.Pin(Make.Node(root, "Logo", 96, 84, 560, 161), 0, 1); Logo(logo, 560, out _, out _, out _);
            v.list = Words(root, "Menu", 368, 4); v.about = Make.Text(Make.Pin(Make.Node(root, "Description", 96, 737, 900, 53), 0, 0), "", 0, 31, 28, Face.Body, Ivory, 900);
            var set = Make.Pin(Make.Node(root, "Ride setup", 96, 828, 1240, 100), 0, 0);
            void Row(string name, float y, out Stepper step, out HintRow keys, float x = 0) { var r = Make.Node(set, name, x, y, 560, 42); Make.Text(r, name, 0, 28, 24, Face.Body, Granite); step = Step(r, 104, 1, 145, 270, 28); var k = Make.Node(r, "Keys", 424, -1, 100, 40); keys = k.gameObject.AddComponent<HintRow>(); }
            Row("Start", 0, out v.start, out v.startKeys); Row("Vehicle", 58, out v.vehicle, out v.vehicleKeys); Row("Time", 0, out v.hour, out v.hourKeys, 600); Row("Weather", 58, out v.weather, out v.weatherKeys, 600);
            v.hints = Hints(root, 96, 988); Make.Text(Make.Pin(Make.Node(root, "Credit", 1224, 988, 600, 40), 1, 0), Credit, 600, 28, 20, Face.Body, Granite, 600, 1); Save(v);
        }

        static void Hud()
        {
            var v = Screen<HudView>("RidingHud", 10, out var root, false); v.scaler = root.GetComponentInParent<CanvasScaler>(true); v.turns = Turns();
            // the next turn
            var way = Panel(root, "Navigation", 48, 48, 520, 146, 0, 1); v.way = Fading(way, -30, 0); v.arrow = Make.Picture(way, "Navigation/turn-u-turn", 24, 25, 96, 96, Amber);
            v.turnDistance = Make.Text(way, "", 146, 62, 54, Face.Headline, Ivory); v.turnText = Make.Text(way, "", 146, 97, 26, Face.Button, Ivory, 356); v.turnMore = Make.Text(way, "", 146, 126, 21, Face.Body, Granite, 356);
            v.turnText.enableAutoSizing = true; v.turnText.fontSizeMin = 20; v.turnText.fontSizeMax = 26;
            // where and when
            var where = Panel(root, "Locality and time", 1442, 48, 430, 100, 1, 1); v.where = Fading(where, 30, 0); v.whereBox = where; v.area = Make.Text(where, "", 24, 46, 32, Face.Headline, Ivory); v.areaTelugu = Make.Telugu(where, 24, 46, 24, Amber); v.towards = Make.Text(where, "", 24, 79, 24, Face.Body, Palette.Ivory);
            var time = Make.Node(where, "Time", 0, 0, 150, 100); time.anchorMin = time.anchorMax = time.pivot = new Vector2(1, 1); time.anchoredPosition = Vector2.zero; v.clockLine = Make.Block(time, "Line", 0, 22, 2, 56, Make.Alpha(Ivory, .25f)).rectTransform; v.clock = Make.Text(time, "", 126, 62, 34, Face.Headline, Ivory, 0, 1);
            // the small map
            var map = Panel(root, "Minimap", 48, 688, 288, 344, 0, 0); v.map = Fading(map, -30, 0); var view = Make.Node(map, "Map", 0, 0, 288, 288); v.small = view.gameObject.AddComponent<RoadMap>(); v.small.small = true; v.small.radius = 12; v.small.content = Centre(view, "Content");
            // names of known buildings, under the rider's arrow and clear of it, of north and of the map credit
            var names = Make.Node(view, "Landmarks", 0, 0, 0, 0); Make.Middle(names, 0, 0); v.marks = names.gameObject.AddComponent<MapMarks>(); v.marks.map = v.small; v.marks.keepClear = new[] { new Rect(-22, -80, 44, 56), new Rect(88, 88, 56, 56), new Rect(20, -144, 124, 22) };
            v.player = Make.Picture(view, "Navigation/player", 0, 0, 52, 52, Color.white); Make.Middle(v.player.rectTransform, 0, -52);
            var disc = Make.Picture(map, "Navigation/north", 236, 12, 40, 40, Color.white); v.north = disc.rectTransform; Make.Middle(v.north, 112, 140); Make.Text(map, "© OpenStreetMap", 276, 280, 14, Face.Body, Make.Alpha(Granite, .9f), 0, 1);
            v.strip = Make.Text(map, "", 18, 325, 25, Face.Body, Ivory, 158); v.stripDistance = Make.Text(map, "", 272, 325, 25, Face.Button, Amber, 0, 1); v.strip.enableAutoSizing = true; v.strip.fontSizeMin = 19; v.strip.fontSizeMax = 25;
            // speed and gear. The game has no fuel, so its gauge is left out and the panel ends below the numbers.
            var dial = Panel(root, "Speed and gear", 1516, 896, 356, 136, 1, 0); v.dial = Fading(dial, 30, 0); v.speed = Make.Text(dial, "0", 180, 112, 120, Face.Headline, Ivory, 0, 1); Make.Text(dial, "km/h", 190, 112, 26, Face.Body, Granite);
            Make.Picture(dial, "HUD/gear-box", 274, 22, 58, 56, Color.white); v.gear = Make.Text(dial, "1", 303, 65, 42, Face.Headline, Ivory, 0, .5f); v.gearName = Make.Text(dial, "Gear", 303, 112, 24, Face.Body, Granite, 0, .5f);
            // one quiet hint
            var hint = Panel(root, "Contextual hint", 1680, 816, 192, 64, 1, 0); v.hint = Fading(hint, 0, -12); v.hintBox = hint; var row = Make.Node(hint, "Keys", 16, 12, 160, 40); v.hints = row.gameObject.AddComponent<HintRow>();
            // messages
            var note = Panel(root, "Message", 700, 164, 520, 96, .5f, 1, true); v.message = Fading(note, 0, 24); v.messageIcon = Make.Picture(note, "Icons/warning", 24, 24, 48, 48, Amber); v.messageTitle = Make.Text(note, "", 92, 47, 32, Face.Headline, Ivory, 400); v.messageText = Make.Text(note, "", 92, 77, 24, Face.Body, Granite, 400);
            Save(v);
        }
        static RectTransform Centre(RectTransform parent, string name) { var r = Make.Node(parent, name, 0, 0, 0, 0); Make.Middle(r, 0, 0); return r; }

        static void Map()
        {
            var v = Screen<MapView>("MapPlanner", 25, out var root); v.turns = Turns(); const float P = 580;
            var area = Make.Fill(root, "Map"); area.offsetMin = new Vector2(P, 0); var back = area.gameObject.AddComponent<Image>(); back.color = new Color32(27, 26, 24, 255); v.surface = Make.Area(area); v.road = area.gameObject.AddComponent<RoadMap>(); v.road.content = Centre(area, "Content");
            area.gameObject.AddComponent<RectMask2D>();
            v.labels = Centre(area, "Labels"); v.player = Make.Picture(area, "Navigation/player", 0, 0, 70, 70, Color.white); Make.Middle(v.player.rectTransform, 0, 0);
            v.pin = Make.Picture(area, "Navigation/destination", 0, 0, 60, 76, Color.white); v.pin.rectTransform.anchorMin = v.pin.rectTransform.anchorMax = new Vector2(.5f, .5f); v.pin.rectTransform.pivot = new Vector2(.5f, 0);
            v.tag = Make.Picture(v.pin.transform, "Navigation/name-tag", 64, 0, 170, 52, Color.white); v.tagText = Make.Text(v.tag.transform, "", 18, 37, 30, Face.Headline, Palette.Asphalt);
            // left side
            var side = Make.Node(root, "Planner", 0, 0, P, 1080); side.anchorMin = Vector2.zero; side.anchorMax = new Vector2(0, 1); side.pivot = new Vector2(0, .5f); side.anchoredPosition = Vector2.zero; side.sizeDelta = new Vector2(P, 0); var solid = side.gameObject.AddComponent<Image>(); solid.color = new Color32(22, 21, 20, 255); solid.raycastTarget = true;
            Make.Text(side, "Map", 56, 104, 64, Face.Headline, Ivory);
            var f = Make.Picture(side, "Fields/search-field", 56, 140, 476, 64, Color.white); f.raycastTarget = true; v.fieldFace = f; Make.Picture(f.transform, "Icons/search", 18, 16, 32, 32, Ivory);
            var port = Make.Node(f.transform, "Text area", 66, 8, 330, 48); port.gameObject.AddComponent<RectMask2D>(); TextMeshProUGUI Inside(string t, Color c) { var x = Make.Text(port, t, 0, 33, 26, Face.Body, c); Make.Stretch(x.rectTransform); x.alignment = TextAlignmentOptions.MidlineLeft; return x; }
            var hint = Inside("Search a place or road", Granite); var typed = Inside("", Ivory); v.field = f.gameObject.AddComponent<TMP_InputField>(); v.field.textViewport = port; v.field.textComponent = typed; v.field.placeholder = hint; v.field.fontAsset = Kit.Main.body; v.field.pointSize = 26; v.field.caretColor = Amber; v.field.customCaretColor = true; v.field.caretWidth = 3; v.field.selectionColor = new Color(.91f, .63f, .1f, .35f); v.field.targetGraphic = f; v.field.transition = Selectable.Transition.None; v.field.characterLimit = 40; v.field.restoreOriginalTextOnEscape = false;
            v.fieldKey = Make.Key(f.transform, 408, 12);
            // places to choose from
            v.list = Make.Node(side, "Places", 0, 236, P, 580); v.listTitle = Make.Text(v.list, "", 56, 22, 24, Face.Body, Granite); v.empty = Make.Text(v.list, "", 56, 72, 26, Face.Body, Ivory, 470); v.results = new ResultRow[8];
            for (int i = 0; i < 8; i++)
            {
                var r = Make.Node(v.list, "Place " + (i + 1), 40, 38 + i * 66, 508, 62); var row = r.gameObject.AddComponent<ResultRow>(); row.back = Make.Picture(r, "Navigation/name-tag", 0, 0, 508, 62, Color.white); row.back.sprite = S("Settings/block"); row.area = Make.Area(r); row.title = Make.Text(r, "", 16, 29, 27, Face.Button, Ivory, 380); row.note = Make.Text(r, "", 16, 53, 20, Face.Body, Granite, 380); row.distance = Make.Text(r, "", 492, 38, 24, Face.Body, Granite, 0, 1); v.results[i] = row;
            }
            // the route
            v.route = Make.Node(side, "Route", 0, 252, P, 580); var stops = v.route; for (int i = 0; i < 2; i++) Make.Block(stops, "Dash", 73.5f, 48 + i * 24, 5, 14, Ivory); Make.Picture(stops, "Navigation/player", 53, -3, 46, 46, Color.white); Make.Picture(stops, "Navigation/destination", 57, 91, 38, 48, Color.white);
            v.from = Make.Text(stops, "", 114, 20, 30, Face.Button, Ivory, 410); Make.Text(stops, "You are here", 114, 50, 24, Face.Body, Granite); v.to = Make.Text(stops, "", 114, 124, 30, Face.Button, Ivory, 400); v.toTelugu = Make.Telugu(stops, 260, 124, 24, Amber); v.toRoad = Make.Text(stops, "", 114, 154, 24, Face.Body, Granite, 410);
            v.arrival = Make.Text(stops, "", 56, 250, 68, Face.Headline, Ivory); Make.Text(stops, "Arrival", 56, 284, 24, Face.Body, Granite); v.minutes = Make.Text(stops, "", 356, 234, 34, Face.Button, Ivory); v.distance = Make.Text(stops, "", 356, 278, 34, Face.Button, Ivory);
            var all = Make.Node(stops, "Directions", 40, 318, 508, 250); v.steps = Make.Area(all); int n = 3; v.stepRows = new GameObject[n]; v.stepIcons = new Image[n]; v.stepTexts = new TextMeshProUGUI[n]; v.stepNotes = new TextMeshProUGUI[n]; v.stepDistances = new TextMeshProUGUI[n];
            for (int i = 0; i < n; i++) { var r = Make.Node(all, "Step " + (i + 1), 16, i * 72, 476, 72); v.stepRows[i] = r.gameObject; Make.Block(r, "Line", 0, 0, 476, 2, Make.Alpha(Ivory, .16f)); v.stepIcons[i] = Make.Picture(r, "Navigation/turn-left", 0, 13, 46, 46, Ivory); v.stepTexts[i] = Make.Text(r, "", 66, 33, 25, Face.Body, Ivory, 318); v.stepNotes[i] = Make.Text(r, "", 66, 60, 20, Face.Body, Granite, 318); v.stepDistances[i] = Make.Text(r, "", 476, 42, 25, Face.Body, Granite, 0, 1); v.stepTexts[i].enableAutoSizing = true; v.stepTexts[i].fontSizeMin = 20; v.stepTexts[i].fontSizeMax = 25; }
            v.more = Make.Text(all, "", 82, 238, 20, Face.Body, Granite);
            var foot = Make.Node(side, "Buttons", 0, 836, P, 200); foot.anchorMin = foot.anchorMax = foot.pivot = Vector2.zero; foot.anchoredPosition = new Vector2(0, 44);
            v.ride = Button(foot, "Ride this route", "Ride this route", 56, 10, 476, 72, 30, "primary", 0, 0, 20); v.clear = Button(foot, "Clear route", "Clear route", 56, 106, 230, 60, 26, "quiet", 0, 0, 12); v.back = Button(foot, "Back to ride", "Back to ride", 302, 106, 230, 60, 26, "quiet", 0, 0, 12);
            // right side
            Press Round(string icon, float y) { var b = Make.Picture(root, "Navigation/map-button", 1808, y, 64, 64, Color.white); Make.Pin(b.rectTransform, 1, 1); Make.Middle(Make.Picture(b.transform, "Icons/" + icon, 0, 0, 34, 34, Ivory).rectTransform, 0, 0); b.name = "Map " + icon; return Make.Area(b.rectTransform); }
            v.zoomIn = Round("plus", 48); v.zoomOut = Round("minus", 120); v.centre = Round("recentre", 192);
            var up = Make.Picture(root, "Navigation/north", 1744, 60, 40, 40, Color.white); Make.Pin(up.rectTransform, 1, 1);
            var bar = Make.Pin(Make.Node(root, "Scale", 620, 990, 420, 42), 0, 0); v.scaleBar = Make.Block(bar, "Bar", 0, 32, 200, 5, Ivory).rectTransform; v.scaleText = Make.Text(bar, "", 0, 22, 22, Face.Button, Ivory);
            Make.Text(Make.Pin(Make.Node(root, "Credit", 1272, 960, 600, 30), 1, 0), Credit, 600, 14, 20, Face.Body, Make.Label, 600, 1); v.hints = Hints(root, 1100, 1000, 1, 0); var hr = (RectTransform)v.hints.transform; hr.pivot = Vector2.zero; Save(v);
        }

        static void Pause()
        {
            var v = Screen<PauseView>("PauseMenu", 20, out var root); Scrims(root, 1500); v.title = Make.Text(Make.Pin(Make.Node(root, "Title", 96, 80, 1000, 120), 0, 1), "", 0, 96, 96, Face.Headline, Ivory);
            v.list = Words(root, "Menu", 252, 7); var card = Panel(root, "This ride", 1304, 252, 520, 356, 1, .5f); card.pivot = new Vector2(1, 1); card.anchoredPosition = new Vector2(-96, 540 - 252); v.card = card; v.cardFade = Fading(card, 40, 0); v.cardTitle = Make.Text(card, "", 36, 66, 40, Face.Headline, Ivory);
            const int rows = 6; v.names = new TextMeshProUGUI[rows]; v.values = new TextMeshProUGUI[rows]; v.lines = new GameObject[rows];
            for (int i = 0; i < rows; i++) { float y = 96 + 62 * i; v.lines[i] = Make.Block(card, "Line", 36, y, 448, 2, Make.Alpha(Ivory, .16f)).gameObject; v.names[i] = Make.Text(card, "", 36, y + 41, 26, Face.Body, Granite); v.values[i] = Make.Text(card, "", 484, y + 41, 26, Face.Button, Ivory, 290, 1); }
            var pick = Panel(root, "Change start", 1304, 172, 520, 736, 1, .5f); v.startsFade = Fading(pick, 40, 0); Make.Text(pick, "Start from", 36, 66, 40, Face.Headline, Ivory); v.starts = List(pick, 8);
            v.hints = Hints(root, 96, 988); Save(v);
        }
        /// The same list, smaller, inside a panel.
        static MenuList List(RectTransform panel, int count)
        {
            var box = Make.Node(panel, "Starts", 24, 100, 472, count * 76); var list = box.gameObject.AddComponent<MenuList>(); list.pitch = 76; list.bar = Make.Picture(box, "Settings/block", 0, 4, 472, 68, Amber).rectTransform; list.items = new TextMeshProUGUI[count]; list.areas = new Press[count];
            for (int i = 0; i < count; i++) { var item = Make.Node(box, "Start " + (i + 1), 0, i * 76, 472, 76); list.items[i] = Make.Text(item, "", 20, 51, 40, Face.Menu, Ivory, 430); list.areas[i] = Make.Area(item); }
            return list;
        }

        static void SettingsScreen()
        {
            var v = Screen<SettingsView>("Settings", 30, out var root); Scrims(root, 1500); var tabs = Make.Pin(Make.Node(root, "Tabs", 96, 72, 800, 80), 0, 1); v.left = Make.Key(tabs, 0, 6); v.right = Make.Key(tabs, 623, 6); v.tabs = new TextMeshProUGUI[4]; v.tabAreas = new Press[4]; float[] at = { 64, 164, 323.6f, 465.9f }; string[] words = { "City", "Display", "Sound", "Controls" };
            v.underline = Make.Picture(tabs, "Menu/tab-underline", 64, 60, 112, 7, Color.white).rectTransform; for (int i = 0; i < 4; i++) { v.tabs[i] = Make.Text(tabs, words[i], at[i], 44, 48, Face.Menu, Ivory); v.tabAreas[i] = Make.Area(Make.Node(tabs, "Tab " + words[i], at[i] - 8, -4, i == 0 ? 90 : i == 2 ? 112 : 142, 74)); }
            v.pages = new Fade[4]; RectTransform Page(int i, string n) { var p = Make.Pin(Make.Node(root, n, 0, 0, 1920, 1080), 0, .5f); v.pages[i] = Fading(p, 0, 0); return p; }
            var zero = Page(0, "City"); v.cityBar = Bar(zero); v.city = Rows(zero, HR.Game.Settings.Air); var one = Page(1, "Display"); v.bar = Bar(one); v.display = Rows(one, HR.Game.Settings.Display); var two = Page(2, "Sound"); v.soundBar = Bar(two); v.sound = Rows(two, HR.Game.Settings.Sound);
            var about = Make.Pin(Make.Node(root, "About", 1360, 200, 464, 400), 1, .5f); v.aboutBox = about.gameObject; v.aboutTitle = Make.Text(about, "", 0, 34, 38, Face.Headline, Ivory, 464); v.about = Make.Note(about, 0, 84, 440, 26, 38, Ivory); var three = Page(3, "Controls"); v.controls = Controls(three);
            v.hints = Hints(root, 96, 1000); Save(v);
        }
        /// Photo mode: thin corners round the picture, the keys below, and what is set on the right.
        static void PhotoMode()
        {
            var c = new GameObject("PhotoMode", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)); var canvas = c.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 45; canvas.additionalShaderChannels = (AdditionalCanvasShaderChannels)~0;
            var s = c.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; var v = c.AddComponent<PhotoView>();
            var root = Make.Fill(c.transform, "Around"); v.fade = Fading(root, 0, 0); BottomScrim(root); v.corners = new Image[8]; for (int i = 0; i < 4; i++) { float ax = i % 2, ay = i / 2; for (int k = 0; k < 2; k++) { var line = Make.Block(root, "Corner", 0, 0, k == 0 ? 56 : 3, k == 0 ? 3 : 56, Make.Alpha(Ivory, .7f)); var r = line.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay); r.anchoredPosition = new Vector2(ax == 0 ? 40 : -40, ay == 0 ? 40 : -40); v.corners[i * 2 + k] = line; } }
            var card = Panel(root, "Picture", 1512, 72, 336, 256, 1, 1); TextMeshProUGUI Line(string word, int i) { float y = 24 + i * 54; if (i > 0) Make.Block(card, "Line", 28, y - 3, 280, 2, Make.Alpha(Ivory, .16f)); Make.Text(card, word, 28, y + 34, 24, Face.Body, Granite); return Make.Text(card, "", 308, y + 34, 26, Face.Button, Ivory, 180, 1); }
            v.lens = Line("Lens", 0); v.hour = Line("Time", 1); v.weather = Line("Weather", 2); v.blur = Line("Soft background", 3); v.move = Hints(root, 72, 936, 0, 0, "Moving"); v.look = Hints(root, 72, 990, 0, 0, "Picture keys");
            var note = Panel(c.transform, "Saved", 700, 72, 520, 72, .5f, 1, true); v.saved = Fading(note, 0, 24); v.savedText = Make.Text(note, "", 260, 46, 28, Face.Button, Ivory, 480, .5f); Save(v);
        }
        /// The way to the list of keys, on top of every screen.
        static void KeysButton()
        {
            var c = new GameObject("ControlsKey", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); var canvas = c.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40; canvas.additionalShaderChannels = (AdditionalCanvasShaderChannels)~0;
            var s = c.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var box = Panel(c.transform, "Controls", 1622, 48, 250, 60, 1, 1); var v = box.gameObject.AddComponent<ControlsKey>(); v.scaler = s; v.fade = Fading(box, 0, 20); v.area = Make.Area(box); v.icon = Make.Picture(box, "Icons/keyboard", 16, 12, 36, 36, Ivory); v.label = Make.Text(box, "Controls", 64, 39, 26, Face.Button, Ivory); v.cap = Make.Key(box, 190, 10); Save(v);
        }
        static RectTransform Bar(RectTransform page) => Make.Picture(page, "Menu/selected-bar", -20, 176, 1228, 78, Color.white).rectTransform;
        static SettingRow[] Rows(RectTransform page, HR.Game.Settings.Entry[] entries)
        {
            var made = new SettingRow[entries.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                var e = entries[i]; var r = Make.Node(page, e.label, 0, 180 + i * 78, 1196, 74); var row = r.gameObject.AddComponent<SettingRow>(); row.area = Make.Area(r); row.line = Make.Block(r, "Line", 96, 73, 1080, 2, Make.Alpha(Ivory, .14f)).gameObject; row.label = Make.Text(r, e.label, 96, 47, 30, Face.Button, Ivory);
                if (e.kind == Kind.Choice) row.stepper = Step(r, 796, 19, 190, 360, 28);
                else if (e.kind == Kind.Slider)
                {
                    var box = Make.Node(r, "Slider", 796, 25, 384, 24); row.blocks = new Image[HR.Game.Settings.Steps]; for (int k = 0; k < row.blocks.Length; k++) row.blocks[k] = Make.Picture(box, "Settings/block", k * 19.2f, 0, 15.2f, 24, Ivory);
                    row.handle = Make.Picture(box, "Settings/slider-handle", 0, -7, 10, 38, Ivory).rectTransform; var hit = Make.Node(box, "Touch", 0, -20, 384, 64); row.slider = Make.Area(hit);
                }
                else { var sw = Make.Picture(r, "Settings/switch-on", 1096, 17, 80, 40, Color.white); row.toggle = sw; row.toggleArea = Make.Area(sw.rectTransform); }
                made[i] = row;
            }
            return made;
        }

        static ControlsView Controls(RectTransform page)
        {
            var v = page.gameObject.AddComponent<ControlsView>(); var acts = (Act[])Enum.GetValues(typeof(Act)); v.acts = acts; int n = acts.Length; v.caps = new KeyCap[n * 2]; v.areas = new Press[n * 2]; v.labels = new TextMeshProUGUI[n]; v.marks = new Image[n];
            for (int side = 0; side < 2; side++)
            {
                var col = Make.Node(page, side == 0 ? "Riding" : "View and menus", side == 0 ? 96 : 992, 232, 832, 700); Make.Text(col, col.name, 0, 0, 40, Face.Headline, Ivory); Make.Text(col, "Main", 582, 0, 24, Face.Body, Granite, 0, .5f); Make.Text(col, "Second", 754, 0, 24, Face.Body, Granite, 0, .5f);
                for (int i = side * 8; i < (side == 0 ? 8 : n); i++)
                {
                    var r = Make.Node(col, Keys.Label(acts[i]), 0, 24 + (i - side * 8) * 78, 832, 72); v.marks[i] = Make.Picture(r, "Settings/block", -20, 0, 868, 72, Color.clear); Make.Block(r, "Line", 0, 74, 832, 2, Make.Alpha(Ivory, .14f)); v.labels[i] = Make.Text(r, Keys.Label(acts[i]), 0, 46, 30, Face.Button, Ivory);
                    for (int s = 0; s < 2; s++)
                    {
                        if (Keys.Fixed(acts[i]) && s == 1) { Make.Text(r, "Fixed", 754, 46, 24, Face.Body, Granite, 0, .5f); v.areas[i * 2 + 1] = Make.Area(Make.Node(r, "Fixed", 0, 0, 1, 1)); continue; }
                        var cap = Make.Key(r, 506 + s * 172, 12, 48); cap.fixedWidth = 150; cap.frame.rectTransform.sizeDelta = new Vector2(150, 48); v.caps[i * 2 + s] = cap; v.areas[i * 2 + s] = Make.Area(cap.frame.rectTransform); if (Keys.Fixed(acts[i])) Make.Picture(cap.transform, "Icons/lock", 14, 12, 22, 22, Granite);
                    }
                }
            }
            var note = Make.Picture(page, "Panels/panel-solid", 992, 822, 832, 126, Color.white).rectTransform; v.note = Fading(note, 0, -16); v.noteTitle = Make.Text(note, "", 36, 54, 38, Face.Headline, Ivory); v.noteText = Make.Text(note, "", 36, 97, 26, Face.Body, Ivory, 770); return v;
        }

        static void Backdrop()
        {
            var c = new GameObject("Backdrop", typeof(RectTransform), typeof(Canvas)); c.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; c.GetComponent<Canvas>().sortingOrder = 5; var still = Make.Fill(c.transform, "Still").gameObject.AddComponent<RawImage>(); still.raycastTarget = false; var dim = Make.Fill(c.transform, "Dim").gameObject.AddComponent<Image>(); dim.raycastTarget = false; Save(still);
        }

        // ------------------------------------------------------------ against the kit

        [Serializable] sealed class Group { public string name; public float[] anchor; }
        /// Every group that both the kit's layout.json and the prefabs have must hang on the same edge of the screen.
        static void Check()
        {
            string json = File.ReadAllText(Kits + "layout.json"); int same = 0, other = 0;
            foreach (var (prefab, path, kit, screen) in new[] { ("MainMenu", "Root/Logo", "logo", "main-menu"), ("MainMenu", "Root/Menu", "menu", "main-menu"), ("MainMenu", "Root/Description", "description", "main-menu"), ("MainMenu", "Root/Ride setup", "ride-setup", "main-menu"), ("MainMenu", "Root/Hints", "hints", "main-menu"), ("RidingHud", "Root/Navigation", "navigation", "riding-hud"), ("RidingHud", "Root/Locality and time", "locality-and-time", "riding-hud"), ("RidingHud", "Root/Minimap", "minimap", "riding-hud"), ("RidingHud", "Root/Speed and gear", "speed-gear-fuel", "riding-hud"), ("RidingHud", "Root/Contextual hint", "contextual-hint", "riding-hud"), ("PauseMenu", "Root/Menu", "menu", "pause"), ("PauseMenu", "Root/This ride", "this-ride", "pause"), ("PauseMenu", "Root/Hints", "hints", "pause"), ("Settings", "Root/Tabs", "tabs", "settings"), ("Settings", "Root/Hints", "hints", "settings"), ("MapPlanner", "Root/Scale", "scale", "map-route-planner") })
            {
                var t = AssetDatabase.LoadAssetAtPath<GameObject>(Out + prefab + ".prefab").transform.Find(path) as RectTransform; int from = json.IndexOf("\"" + screen + "\""); from = json.IndexOf("\"name\"", from); while (from >= 0 && !Named(json, from, kit)) from = json.IndexOf("\"name\"", from + 6);
                var m = System.Text.RegularExpressions.Regex.Match(json.Substring(from, 400), "\"anchor\"\\s*:\\s*\\[\\s*([0-9.]+)\\s*,\\s*([0-9.]+)"); float F(int i) => float.Parse(m.Groups[i].Value, System.Globalization.CultureInfo.InvariantCulture); if (t && t.anchorMin == new Vector2(F(1), F(2))) same++; else { other++; Debug.Log($"HR SETUP interface {prefab}/{path} hangs on {(t ? t.anchorMin.ToString() : "nothing")}, the kit has {F(1)},{F(2)}"); }
            }
            Debug.Log($"HR SETUP interface anchors as in the kit: {same}, different: {other}");
        }
        static bool Named(string json, int at, string name) { int a = json.IndexOf('"', json.IndexOf(':', at)) + 1; return json.Substring(a, json.IndexOf('"', a) - a) == name; }
    }
}
