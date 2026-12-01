//------------------------------------
// StorySceneBuilder.cs
//
// Copyright © 2026 MEECreate All right reserved.
//------------------------------------
using CustomEventScript;
using StoryYear.Game;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace StoryYear.EditorTools
{
    //------------------------------------
    // TitleScene と GameScene を作り直す（試作用）
    // 見た目を調整したら、このスクリプトの値を直して作り直す
    //------------------------------------
    public static class StorySceneBuilder
    {
        private const string TitleScenePath = "Assets/Scenes/TitleScene.unity";
        private const string GameScenePath = "Assets/Scenes/GameScene.unity";
        private const string FontPath = "Assets/Project/Common/Font/Asset/BIZUDMincho-Bold SDF.asset";
        private const string DatabasePath = "Assets/Project/StoryYear/Data/StoryDatabase.asset";

        private static readonly Color Ink = new Color(0.17f, 0.16f, 0.15f);
        private static readonly Color InkLight = new Color(0.17f, 0.16f, 0.15f, 0.55f);
        private static readonly Color Paper = new Color(0.97f, 0.96f, 0.93f);
        private static readonly Color ButtonColor = new Color(1f, 1f, 1f, 0.9f);

        private static TMP_FontAsset font;
        private static Sprite uiSprite;

        [MenuItem("Tools/ことしの物語/タイトルとゲームのシーンを作り直す")]
        public static void BuildFromMenu()
        {
            if(!EditorUtility.DisplayDialog("シーンを作り直す", "TitleScene と GameScene を上書きします。よろしいですか？", "作り直す", "やめる")) return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAll();
        }

        // コマンドラインから： -executeMethod StoryYear.EditorTools.StorySceneBuilder.BuildFromCommandLine
        public static void BuildFromCommandLine()
        {
            bool ok = BuildAll();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool BuildAll()
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            if(font == null) { Debug.LogError("フォントが見つかりません：" + FontPath); return false; }
            var database = AssetDatabase.LoadAssetAtPath<StoryDatabase>(DatabasePath);
            if(database == null) { Debug.LogError("StoryDatabase がありません。先に物語データを取り込んでください：" + DatabasePath); return false; }

            BuildTitle();
            BuildGame();
            AssetDatabase.SaveAssets();
            Debug.Log("[ことしの物語] TitleScene と GameScene を作り直しました");
            return true;
        }

        //------------------------------------
        // タイトル
        //------------------------------------
        private static void BuildTitle()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            CreateCamera();
            var canvas = CreateCanvas();

            Stretch(Img(canvas, "Paper", Paper));
            var title = Text(canvas, "Title", "ことしの物語", 150, Ink, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(1400, 220));
            title.characterSpacing = 20;
            var sub = Text(canvas, "Subtitle", "あの年は、この字だった。", 52, InkLight, TextAlignmentOptions.Center);
            Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(1400, 90));
            var start = Btn(canvas, "StartButton", "はじめる", new Vector2(420, 110), 48);
            Place((RectTransform)start.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -240), new Vector2(420, 110));

            var controller = new GameObject("StoryTitle").AddComponent<StoryTitleController>();
            Set(controller, "startButton", start);

            EditorSceneManager.SaveScene(scene, TitleScenePath);
        }

        //------------------------------------
        // ゲーム
        //------------------------------------
        private static void BuildGame()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // 新しいシーンを作ると読み込み済みのアセットが破棄されることがあるので、ここで読み込む
            var database = AssetDatabase.LoadAssetAtPath<StoryDatabase>(DatabasePath);
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var camera = CreateCamera();
            var canvas = CreateCanvas();

            var paper = Img(canvas, "Paper", Paper);
            Stretch(paper.rectTransform);

            // --- 選ぶ
            var selectGo = UI("SelectView", canvas);
            Stretch((RectTransform)selectGo.transform);
            var selectGroup = selectGo.AddComponent<CanvasGroup>();
            selectGroup.alpha = 0f;
            var select = selectGo.AddComponent<KanjiSelectView>();

            var heading = Text(selectGo.transform, "Heading", "あなたの今年の字を、思い出の大きい順に5つ", 46, Ink, TextAlignmentOptions.Center);
            Place(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(1600, 80));

            var slots = UI("RankSlots", selectGo.transform);
            Place((RectTransform)slots.transform, new Vector2(0.5f, 1f), new Vector2(0, -250), new Vector2(1000, 180));
            var slotLayout = slots.AddComponent<HorizontalLayoutGroup>();
            slotLayout.spacing = 30;
            slotLayout.childAlignment = TextAnchor.MiddleCenter;
            slotLayout.childControlWidth = slotLayout.childControlHeight = false;
            slotLayout.childForceExpandWidth = slotLayout.childForceExpandHeight = false;
            var slotButtons = new Object[5];
            var slotTexts = new Object[5];
            for(int i = 0; i < 5; i++)
            {
                var slot = Btn(slots.transform, $"Slot{i + 1}", "", new Vector2(160, 180), 10);
                Object.DestroyImmediate(slot.GetComponentInChildren<TMP_Text>().gameObject);
                var rank = Text(slot.transform, "Rank", $"{i + 1}位", 26, InkLight, TextAlignmentOptions.Top);
                Place(rank.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -22), new Vector2(160, 40));
                var kanji = Text(slot.transform, "Kanji", "", 100, Ink, TextAlignmentOptions.Center);
                Place(kanji.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -15), new Vector2(160, 130));
                slotButtons[i] = slot;
                slotTexts[i] = kanji;
            }

            var grid = UI("Grid", selectGo.transform);
            Place((RectTransform)grid.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(1500, 420));
            var gridLayout = grid.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(120, 120);
            gridLayout.spacing = new Vector2(18, 18);
            gridLayout.childAlignment = TextAnchor.UpperCenter;
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 10;
            var template = Btn(grid.transform, "KanjiButtonTemplate", "字", new Vector2(120, 120), 72);

            var startButton = Btn(selectGo.transform, "StartButton", "この5字で、1年をはじめる", new Vector2(700, 110), 44);
            Place((RectTransform)startButton.transform, new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(700, 110));

            Set(select, "group", selectGroup);
            Set(select, "gridParent", grid.transform);
            Set(select, "kanjiButtonTemplate", template);
            SetArray(select, "rankSlots", slotButtons);
            SetArray(select, "rankSlotTexts", slotTexts);
            Set(select, "startButton", startButton);

            // --- あなたについて
            var aboutGo = UI("AboutView", canvas);
            Stretch((RectTransform)aboutGo.transform);
            var aboutGroup = aboutGo.AddComponent<CanvasGroup>();
            aboutGroup.alpha = 0f;
            var about = aboutGo.AddComponent<AboutYouView>();
            var question = Text(aboutGo.transform, "Question", "あなたの年代は？", 60, Ink, TextAlignmentOptions.Center);
            Place(question.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(1400, 100));
            var options = UI("Options", aboutGo.transform);
            Place((RectTransform)options.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1600, 120));
            var optionsLayout = options.AddComponent<HorizontalLayoutGroup>();
            optionsLayout.spacing = 30;
            optionsLayout.childAlignment = TextAnchor.MiddleCenter;
            optionsLayout.childControlWidth = optionsLayout.childControlHeight = false;
            optionsLayout.childForceExpandWidth = optionsLayout.childForceExpandHeight = false;
            var optionTemplate = Btn(options.transform, "OptionTemplate", "選択肢", new Vector2(260, 110), 44);
            Set(about, "group", aboutGroup);
            Set(about, "questionText", question);
            Set(about, "optionParent", options.transform);
            Set(about, "optionTemplate", optionTemplate);
            aboutGo.SetActive(false);

            // --- 季節の名前
            var seasonGroup = Group(canvas, "SeasonGroup");
            var seasonText = Text(seasonGroup.transform, "Season", "春", 220, Ink, TextAlignmentOptions.Center);
            Place(seasonText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(600, 300));
            var seasonSub = Text(seasonGroup.transform, "Months", "", 40, InkLight, TextAlignmentOptions.Center);
            Place(seasonSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(800, 70));

            // --- 墨の字
            var revealGroup = Group(canvas, "RevealGroup");
            var revealText = Text(revealGroup.transform, "Kanji", "字", 420, new Color(Ink.r, Ink.g, Ink.b, 0.92f), TextAlignmentOptions.Center);
            Place(revealText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(700, 600));

            // --- 文章
            var windowGo = UI("TextWindow", canvas);
            Place((RectTransform)windowGo.transform, new Vector2(0.5f, 0f), new Vector2(0, 230), new Vector2(1500, 320));
            var windowGroup = windowGo.AddComponent<CanvasGroup>();
            var line = Img(windowGo.transform, "Line", InkLight);
            Place(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, 0), new Vector2(1500, 2));
            var message = Text(windowGo.transform, "Message", "", 46, Ink, TextAlignmentOptions.TopLeft);
            Stretch(message.rectTransform, 40, 50, 40, 40);
            message.lineSpacing = 30;
            var indicator = Text(windowGo.transform, "Indicator", "▼", 28, InkLight, TextAlignmentOptions.Center);
            Place(indicator.rectTransform, new Vector2(1f, 0f), new Vector2(-40, 30), new Vector2(50, 50));
            var window = windowGo.AddComponent<EventTextWindow>();
            Set(window, "canvasGroup", windowGroup);
            Set(window, "messageText", message);
            Set(window, "continueIndicator", indicator.gameObject);
            SetFloat(window, "charactersPerSecond", 28f);

            // --- 画面のどこでもクリック
            var advance = Img(canvas, "AdvanceArea", new Color(0, 0, 0, 0));
            Stretch(advance.rectTransform);
            var advanceButton = advance.gameObject.AddComponent<Button>();
            advanceButton.transition = Selectable.Transition.None;

            // --- 結果カード
            var cardGroup = Group(canvas, "CardGroup");
            var frame = Img(cardGroup.transform, "Card", new Color(1f, 1f, 1f, 0.96f));
            frame.sprite = uiSprite;
            frame.type = Image.Type.Sliced;
            Place(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1280, 860));
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.12f);
            shadow.effectDistance = new Vector2(6, -6);
            var cardHeadline = Text(frame.transform, "Headline", "── 見出し ──", 48, Ink, TextAlignmentOptions.Center);
            Place(cardHeadline.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -90), new Vector2(1180, 80));
            var cardTitle = Text(frame.transform, "Title", "今年のあなたは「」", 36, InkLight, TextAlignmentOptions.Center);
            Place(cardTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -165), new Vector2(1180, 60));
            var rule = Img(frame.transform, "Rule", new Color(Ink.r, Ink.g, Ink.b, 0.25f));
            Place(rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -215), new Vector2(1060, 2));
            var lines = UI("Lines", frame.transform);
            Place((RectTransform)lines.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(1080, 480));
            var linesLayout = lines.AddComponent<VerticalLayoutGroup>();
            linesLayout.spacing = 18;
            linesLayout.childAlignment = TextAnchor.MiddleLeft;
            linesLayout.childControlWidth = true;
            linesLayout.childControlHeight = true;
            linesLayout.childForceExpandWidth = true;
            linesLayout.childForceExpandHeight = false;
            var cardLine = Text(lines.transform, "LineTemplate", "「字」　文", 38, Ink, TextAlignmentOptions.Left);
            var hashtag = Text(frame.transform, "Hashtag", "#ことしの物語", 26, InkLight, TextAlignmentOptions.Right);
            Place(hashtag.rectTransform, new Vector2(1f, 0f), new Vector2(-170, 40), new Vector2(300, 40));
            var buttons = UI("Buttons", cardGroup.transform);
            Place((RectTransform)buttons.transform, new Vector2(0.5f, 0f), new Vector2(0, 55), new Vector2(1500, 80));
            var buttonsLayout = buttons.AddComponent<HorizontalLayoutGroup>();
            buttonsLayout.spacing = 40;
            buttonsLayout.childAlignment = TextAnchor.MiddleCenter;
            buttonsLayout.childControlWidth = buttonsLayout.childControlHeight = false;
            buttonsLayout.childForceExpandWidth = buttonsLayout.childForceExpandHeight = false;
            var again = Btn(buttons.transform, "AgainButton", "同じ字でもう一度", new Vector2(380, 76), 34);
            var reselect = Btn(buttons.transform, "ReselectButton", "字を選び直す", new Vector2(380, 76), 34);
            var toTitle = Btn(buttons.transform, "TitleButton", "タイトルへ", new Vector2(380, 76), 34);

            // --- 章の切り替えの幕（いちばん手前）
            var veil = Img(canvas, "Veil", Paper);
            Stretch(veil.rectTransform);
            veil.raycastTarget = false;
            var veilGroup = veil.gameObject.AddComponent<CanvasGroup>();
            veilGroup.alpha = 0f;
            veilGroup.blocksRaycasts = false;

            // --- 流れ
            var controller = new GameObject("StoryGame").AddComponent<StoryGameController>();
            Set(controller, "database", database);
            Set(controller, "mainCamera", camera);
            Set(controller, "paper", paper);
            Set(controller, "veil", veilGroup);
            Set(controller, "advanceArea", advanceButton);
            Set(controller, "aboutView", about);
            Set(controller, "selectView", select);
            Set(controller, "seasonGroup", seasonGroup);
            Set(controller, "seasonText", seasonText);
            Set(controller, "seasonSubText", seasonSub);
            Set(controller, "textWindow", window);
            Set(controller, "revealGroup", revealGroup);
            Set(controller, "revealText", revealText);
            Set(controller, "cardGroup", cardGroup);
            Set(controller, "cardHeadline", cardHeadline);
            Set(controller, "cardTitle", cardTitle);
            Set(controller, "cardLineParent", lines.transform);
            Set(controller, "cardLineTemplate", cardLine);
            Set(controller, "againButton", again);
            Set(controller, "reselectButton", reselect);
            Set(controller, "titleButton", toTitle);
            if(new SerializedObject(controller).FindProperty("database").objectReferenceValue == null)
            {
                throw new System.InvalidOperationException("GameScene に StoryDatabase を設定できませんでした");
            }

            EditorSceneManager.SaveScene(scene, GameScenePath);
        }

        //------------------------------------
        // 部品
        //------------------------------------
        private static Camera CreateCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Paper;
            camera.orthographic = true;
            go.AddComponent<AudioListener>();
            return camera;
        }

        private static Transform CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go.transform;
        }

        private static GameObject UI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static CanvasGroup Group(Transform parent, string name)
        {
            var go = UI(name, parent);
            Stretch((RectTransform)go.transform);
            var group = go.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            go.SetActive(false);
            return group;
        }

        private static void Stretch(Graphic graphic) => Stretch(graphic.rectTransform);

        private static void Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        private static Image Img(Transform parent, string name, Color color)
        {
            var image = UI(name, parent).AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text Text(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align)
        {
            var tmp = UI(name, parent).AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static Button Btn(Transform parent, string name, string label, Vector2 size, float fontSize)
        {
            var image = Img(parent, name, ButtonColor);
            image.sprite = uiSprite;
            image.type = Image.Type.Sliced;
            image.rectTransform.sizeDelta = size;
            var button = image.gameObject.AddComponent<Button>();
            var text = Text(image.transform, "Label", label, fontSize, Ink, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            return button;
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if(prop == null) { Debug.LogError($"{target.GetType().Name}.{field} がありません"); return; }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if(prop == null) { Debug.LogError($"{target.GetType().Name}.{field} がありません"); return; }
            prop.arraySize = values.Length;
            for(int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if(prop == null) { Debug.LogError($"{target.GetType().Name}.{field} がありません"); return; }
            prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
