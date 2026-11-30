using System.IO;
using System.Reflection;
using BelowTheFlame.Audio;
using BelowTheFlame.Core;
using BelowTheFlame.Puzzle;
using BelowTheFlame.Story;
using BelowTheFlame.World;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BelowTheFlame.EditorTools
{
    /// <summary>
    /// 타이틀 + 2D 스토리 컷 + 임시 사운드를 Main 씬에 붙인다 (프로토타입).
    /// 메뉴: BelowTheFlame/Build Story, Title and Audio. 여러 번 실행해도 된다(기존 것을 지우고 다시 만든다).
    /// - Art/Story/*.png → Sprite로 설정 (세계관 슬라이드를 잘라 둔 임시 그림)
    /// - Data/Story/*.asset → 스토리 시퀀스 S1~S3, H1~H4, E1 (자막은 Docs/Story2D.md)
    /// - StoryUI Canvas: StoryPlayer + 타이틀 화면
    /// - Audio: SfxPlayer (코드로 만든 임시 효과음)
    /// - 회상 H1~H3 → 재점화 지점, 엔딩 H4 → E1 → ClearGame
    /// 그래이박스 레벨을 다시 만들면 LevelGrayboxBuilder가 WireLevel을 다시 부른다.
    /// </summary>
    // 에디터를 열 때 자동으로 실행하던 기능은 없앴다 (씬·UI를 코드가 몰래 다시 만들지 않게).
    // StoryUI는 프리팹(Prefabs/UI/StoryUI.prefab), 컷 내용은 Data/Story/Story_*.asset을 에디터에서 직접 고친다.
    public static class StoryBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/UI/StoryUI.prefab";
        private const string MainScene = "Assets/_Project/Scenes/Dev-test/TestScene.unity";
        private const string ArtDir = "Assets/_Project/Art/Story";
        private const string DataDir = "Assets/_Project/Data/Story";
        private static readonly Color Ink = new Color(1f, 0.93f, 0.82f);
        private static readonly Color Ember = new Color(1f, 0.55f, 0.2f);

        /// <summary>
        /// 없는 것만 만든다: 컷 시퀀스 에셋, StoryUI 프리팹(없으면 기본 배치로 생성), 씬의 StoryUI·Audio, 회상·엔딩 연결.
        /// 이미 있는 시퀀스 에셋과 프리팹은 덮어쓰지 않는다.
        /// </summary>
        [MenuItem("BelowTheFlame/Build Story, Title and Audio")]
        public static void Build() => BuildInternal(overwritePrefab: false);

        [MenuItem("BelowTheFlame/Rebuild StoryUI Prefab (덮어쓰기)")]
        public static void Rebuild()
        {
            if (!EditorUtility.DisplayDialog("StoryUI 프리팹 덮어쓰기",
                    "타이틀·컷신 UI 프리팹을 기본 배치로 다시 만듭니다. 프리팹에서 손으로 고친 배치·그림이 사라집니다.\n(컷 시퀀스 에셋은 그대로 둡니다)", "덮어쓰기", "취소")) return;
            BuildInternal(overwritePrefab: true);
        }

        private static void BuildInternal(bool overwritePrefab)
        {
            if (Application.isPlaying) { Debug.LogError("플레이 모드에서는 실행할 수 없습니다."); return; }
            if (EditorSceneManager.GetActiveScene().path != MainScene)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(MainScene);
            }

            ImportSprites();
            var seq = BuildSequences();

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var existing = GameObject.Find("StoryUI");
            if (prefab == null || overwritePrefab)
            {
                if (existing != null) Object.DestroyImmediate(existing);
                var root = BuildStoryUI(seq);
                UiSprites.EnsureFolder(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));
                PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);
            }
            else if (existing == null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.name = "StoryUI";
            }

            if (GameObject.Find("Audio") == null) new GameObject("Audio", typeof(SfxPlayer));
            WireLevel();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("스토리·타이틀·임시 사운드 준비 완료 (TestScene.unity 저장됨)");
        }

        // ---------------------------------------------------------------- 그림

        private static void ImportSprites()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                if (imp.textureType == TextureImporterType.Sprite) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
        }

        private static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/{name}.png");

        // ---------------------------------------------------------------- 시퀀스

        private class Seqs { public StorySequence S1, S2, S3, H1, H2, H3, H4, E1; }

        private static Seqs BuildSequences()
        {
            if (!AssetDatabase.IsValidFolder(DataDir)) AssetDatabase.CreateFolder("Assets/_Project/Data", "Story");
            var s = new Seqs
            {
                S1 = Seq("S1", "프롤로그 ① 세계",
                    P("S1_1_surface", "오래전 인간들은 신들의 무차별적인 저주를 피해 지하세계로 내려왔다.", PanelMotion.PanDown),
                    P("S1_2_underworld", "하지만 지하에는 빛이 없었다.", PanelMotion.ZoomIn),
                    P("S1_3_first_flame", "그때 정체불명의 존재가 인간들에게 특별한 불을 건넸다.\n사람들은 그 불을 '최초의 불꽃'이라 부르며 고대 화로에 나누어 담았다. 화로의 불이 닿는 곳에서만 생명과 시설이 움직였다.", PanelMotion.ZoomIn, true)),
                S2 = Seq("S2", "프롤로그 ② 재앙",
                    P("S2_1_left_with_fire", "어느 날 한 인간이 근원의 불, 최초의 불꽃을 가지고 지상으로 떠났다.", PanelMotion.PanUp),
                    P("S2_2_fading_fire", "그 순간부터 고대 화로들의 불이 점점 약해지기 시작했다.", PanelMotion.ZoomOut, true),
                    P("S2_3_dead_brazier", "결국 화로가 모두 꺼졌고, 사람들은 죽지 않은 채 석상처럼 굳어버렸다.", PanelMotion.ZoomIn),
                    P("S2_4_frozen_time", "지하세계의 시간도 함께 멈췄다.", PanelMotion.None)),
                S3 = Seq("S3", "하강",
                    P("S3_descent", "꺼진 고대 화로에 불을 되돌려 놓기 위해,\n그는 작은 불꽃 하나를 들고 지하세계로 내려간다.", PanelMotion.ZoomIn, true)),
                H1 = Seq("H1", "회상 ①",
                    P("H1_wife", "아내는 신의 석화 저주로 죽어가고 있었다.", PanelMotion.ZoomIn)),
                H2 = Seq("H2", "회상 ②",
                    P("H2_going_down", "지하세계의 불이라면 저주를 되돌릴 수 있다는 이야기를 들었다.", PanelMotion.PanDown, true)),
                H3 = Seq("H3", "회상 ③",
                    P("H3_to_surface", "그리고 최초의 불꽃을 가지고 지상으로 돌아갔다.\n불을 가지고 떠난 인간은, 나였다. 내 손의 불꽃이 바로 그 불이었다.", PanelMotion.PanUp, true)),
                H4 = Seq("H4", "회상 ④",
                    P("H4_shattered", "하지만 아내는 이미 산산조각 나 있었다.\n불은 멈춘 것을 깨울 수는 있지만, 사라진 것을 되돌릴 수는 없었다.", PanelMotion.None)),
                // 엔딩은 슬라이드에 없는 초안 → 기존 그림을 임시로 재사용
                E1 = Seq("E1", "엔딩 (초안)",
                    P("S1_3_first_flame", "최초의 불꽃이 근원의 제단으로 돌아왔다.", PanelMotion.ZoomOut, true),
                    P("T0_title_bg", "불길이 고대 화로들을 따라 번지고, 멈춰 있던 사람들이 다시 움직이기 시작한다.", PanelMotion.PanUp, true),
                    P("S3_descent", "A LIGHT FOR ANOTHER TOMORROW", PanelMotion.None, true)),
            };
            AssetDatabase.SaveAssets();
            return s;
        }

        private static StoryPanel P(string art, string caption, PanelMotion motion, bool flicker = false) =>
            new StoryPanel { image = Art(art), caption = caption, motion = motion, motionTime = 6f, flameFlicker = flicker };

        private static StorySequence Seq(string id, string title, params StoryPanel[] panels)
        {
            // 이미 있으면 그대로 쓴다 — 자막·그림·모션은 에셋에서 고친 값이 우선 (코드가 덮어쓰지 않게)
            string path = $"{DataDir}/Story_{id}.asset";
            var a = AssetDatabase.LoadAssetAtPath<StorySequence>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<StorySequence>();
            a.id = id; a.title = title; a.panels = panels; a.fadeTime = 0.6f;
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        // ---------------------------------------------------------------- UI

        private static GameObject BuildStoryUI(Seqs seq)
        {
            var root = new GameObject("StoryUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 20; // HUD(10) 위
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            // --- 컷 재생기 ---
            var storyRoot = new GameObject("StoryRoot", typeof(RectTransform), typeof(CanvasGroup));
            storyRoot.transform.SetParent(root.transform, false);
            Stretch((RectTransform)storyRoot.transform);
            var bg = Img(storyRoot.transform, "Background", Color.black, null); Stretch(bg.rectTransform); bg.raycastTarget = true;
            var frame = new GameObject("Frame", typeof(RectTransform), typeof(RectMask2D));
            frame.transform.SetParent(storyRoot.transform, false);
            var frt = (RectTransform)frame.transform;
            frt.anchorMin = new Vector2(0.5f, 0.5f); frt.anchorMax = new Vector2(0.5f, 0.5f);
            frt.sizeDelta = new Vector2(1500, 840); frt.anchoredPosition = new Vector2(0, 70);
            var panel = Img(frame.transform, "PanelImage", Color.white, null); Stretch(panel.rectTransform);
            panel.preserveAspect = true;
            var flame = Img(frame.transform, "FlameOverlay", new Color(1f, 0.5f, 0.15f, 0.12f), null); Stretch(flame.rectTransform);
            var caption = Txt(storyRoot.transform, "Caption", "", 34, TextAlignmentOptions.Center);
            caption.textWrappingMode = TextWrappingModes.Normal;
            Place(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(1500, 140));
            var hint = Txt(storyRoot.transform, "Hint", "클릭하여 계속 · Esc 건너뛰기", 22, TextAlignmentOptions.Right);
            hint.color = new Color(Ink.r, Ink.g, Ink.b, 0.5f);
            Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(-40, 36), new Vector2(600, 30), new Vector2(1f, 0.5f));

            var player = root.AddComponent<StoryPlayer>();
            var so = new SerializedObject(player);
            so.FindProperty("root").objectReferenceValue = storyRoot.GetComponent<CanvasGroup>();
            so.FindProperty("panelRect").objectReferenceValue = panel.rectTransform;
            so.FindProperty("panelImage").objectReferenceValue = panel;
            so.FindProperty("caption").objectReferenceValue = caption;
            so.FindProperty("flameOverlay").objectReferenceValue = flame;
            so.ApplyModifiedPropertiesWithoutUndo();

            // --- 타이틀 ---
            var title = Img(root.transform, "TitlePanel", new Color(0.96f, 0.93f, 0.86f), null); // 슬라이드 배경색
            Stretch(title.rectTransform); title.raycastTarget = true;
            var titleArt = Img(title.transform, "TitleArt", Color.white, Art("T0_title_bg"));
            titleArt.preserveAspect = true;
            Place(titleArt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(330, 0), new Vector2(980, 1060));
            var glow = Img(title.transform, "FirstFlameGlow", new Color(1f, 0.55f, 0.2f, 0.6f), uiSprite);
            Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(330, -300), new Vector2(180, 180));
            var logo = Txt(title.transform, "Logo", "BELOW\nTHE FLAME", 120, TextAlignmentOptions.Left);
            logo.color = new Color(0.22f, 0.13f, 0.1f); logo.fontStyle = FontStyles.Bold;
            Place(logo.rectTransform, new Vector2(0f, 0.5f), new Vector2(120, 220), new Vector2(800, 300), new Vector2(0f, 0.5f));
            var sub = Txt(title.transform, "Subtitle", "불이 비추는 곳만이 세계다.", 34, TextAlignmentOptions.Left);
            sub.color = new Color(0.35f, 0.25f, 0.2f);
            Place(sub.rectTransform, new Vector2(0f, 0.5f), new Vector2(124, 40), new Vector2(800, 50), new Vector2(0f, 0.5f));

            var ts = root.AddComponent<TitleScreen>();
            MakeButton(title.transform, "Button_Start", "시작", new Vector2(124, -100), ts.OnClickStart, uiSprite);
            MakeButton(title.transform, "Button_Quit", "종료", new Vector2(124, -180), ts.OnClickQuit, uiSprite);

            var tso = new SerializedObject(ts);
            tso.FindProperty("titlePanel").objectReferenceValue = title.gameObject;
            tso.FindProperty("firstFlameGlow").objectReferenceValue = glow;
            var pro = tso.FindProperty("prologue"); pro.arraySize = 3;
            pro.GetArrayElementAtIndex(0).objectReferenceValue = seq.S1;
            pro.GetArrayElementAtIndex(1).objectReferenceValue = seq.S2;
            pro.GetArrayElementAtIndex(2).objectReferenceValue = seq.S3;
            tso.ApplyModifiedPropertiesWithoutUndo();

            // 엔딩용 트리거 묶음 (레벨과 분리해서 레벨을 다시 만들어도 남게)
            var ending = new GameObject("StoryEnding");
            ending.transform.SetParent(root.transform, false);
            var h4 = ending.AddComponent<StoryTrigger>(); SetTrigger(h4, seq.H4, false);
            var e1 = ending.AddComponent<StoryTrigger>(); SetTrigger(e1, seq.E1, false);
            UnityEventTools.AddPersistentListener(OnFinished(h4), e1.PlayNow);

            // 회상 시퀀스는 WireLevel에서 쓰도록 이름으로 찾는다
            return root;
        }

        // ---------------------------------------------------------------- 레벨 연결

        /// <summary>회상 H1~H3을 구역 입구(ZoneEntry)에, 엔딩(H4 → E1 → ClearGame)을 최종 제단 퍼즐에 연결한다.</summary>
        public static void WireLevel()
        {
            var ui = GameObject.Find("StoryUI");
            if (ui == null) return; // 스토리 UI를 아직 만들지 않았으면 건너뜀
            var gm = Object.FindFirstObjectByType<GameManager>();

            Flashback("ZoneEntry_Storage", "H1");
            Flashback("ZoneEntry_Corridor", "H2");
            Flashback("ZoneEntry_Altar", "H3");

            var triggers = ui.transform.Find("StoryEnding").GetComponents<StoryTrigger>();
            StoryTrigger h4 = triggers[0], e1 = triggers[1];

            // E1이 끝나면 클리어
            var e1Done = OnFinished(e1);
            Clean(e1Done);
            if (gm != null)
            {
                // 레벨을 다시 만들 때마다 WireLevel이 불리므로 이미 있는 연결은 지우고 하나만 둔다
                UnityEventTools.RemovePersistentListener(e1Done, gm.ClearGame);
                UnityEventTools.AddPersistentListener(e1Done, gm.ClearGame);
            }
            EditorUtility.SetDirty(e1);

            // 최종 제단 화로(HEARTH_03): 점화가 끝나면 H4 재생 (H4 → E1 → ClearGame). 퍼즐은 봉인 해제만 한다
            var altarGo = GameObject.Find("Puzzle_FinalAltar");
            if (altarGo != null)
            {
                var solved = OnSolved(altarGo.GetComponent<PuzzleController>());
                Clean(solved);
                if (gm != null) UnityEventTools.RemovePersistentListener(solved, gm.ClearGame);
                UnityEventTools.RemovePersistentListener(solved, h4.PlayNow);
                EditorUtility.SetDirty(altarGo.GetComponent<PuzzleController>());
            }
            var hearthGo = GameObject.Find("Hearth_03_Altar");
            if (hearthGo == null) { Debug.LogWarning("Hearth_03_Altar를 찾지 못했습니다. 엔딩 연결을 건너뜁니다."); return; }
            var hearth = hearthGo.GetComponent<MainHearth>();
            var activated = Field(hearth, "onActivated");
            Clean(activated);
            UnityEventTools.RemovePersistentListener(activated, h4.PlayNow);
            UnityEventTools.AddPersistentListener(activated, h4.PlayNow);
            EditorUtility.SetDirty(hearth);
        }

        private static void Flashback(string entryName, string id)
        {
            var cp = GameObject.Find(entryName);
            if (cp == null) { Debug.LogWarning($"{entryName}를 찾지 못했습니다 ({id} 생략)"); return; }
            foreach (var old in cp.GetComponents<StoryTrigger>()) Object.DestroyImmediate(old);
            var t = cp.AddComponent<StoryTrigger>();
            SetTrigger(t, AssetDatabase.LoadAssetAtPath<StorySequence>($"{DataDir}/Story_{id}.asset"), true);
        }

        private static void SetTrigger(StoryTrigger t, StorySequence seq, bool onEnter)
        {
            var so = new SerializedObject(t);
            so.FindProperty("sequence").objectReferenceValue = seq;
            so.FindProperty("playOnTriggerEnter").boolValue = onEnter;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>대상이 사라진 리스너(이전 실행의 잔재)를 지운다.</summary>
        private static void Clean(UnityEventBase e)
        {
            for (int i = e.GetPersistentEventCount() - 1; i >= 0; i--)
                if (e.GetPersistentTarget(i) == null) UnityEventTools.RemovePersistentListener(e, i);
        }

        private static UnityEvent OnFinished(StoryTrigger t) => Field(t, "onFinished");
        private static UnityEvent OnSolved(PuzzleController p) => Field(p, "onSolved");

        private static UnityEvent Field(Object o, string name)
        {
            var f = o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            var e = (UnityEvent)f.GetValue(o);
            if (e == null) { e = new UnityEvent(); f.SetValue(o, e); }
            return e;
        }

        // ---------------------------------------------------------------- UI 헬퍼

        private static void MakeButton(Transform parent, string name, string label, Vector2 pos, UnityAction action, Sprite sprite)
        {
            var img = Img(parent, name, new Color(0.22f, 0.13f, 0.1f, 0.95f), sprite);
            img.type = Image.Type.Sliced; img.raycastTarget = true;
            Place(img.rectTransform, new Vector2(0f, 0.5f), pos, new Vector2(320, 60), new Vector2(0f, 0.5f));
            var btn = img.gameObject.AddComponent<UnityEngine.UI.Button>();
            var colors = btn.colors; colors.highlightedColor = new Color(1f, 0.75f, 0.5f); btn.colors = colors;
            UnityEventTools.AddPersistentListener(btn.onClick, action);
            var t = Txt(img.transform, "Label", label, 30, TextAlignmentOptions.Center);
            Stretch(t.rectTransform);
        }

        private static Image Img(Transform parent, string name, Color color, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color; img.sprite = sprite; img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI Txt(Transform parent, string name, string text, float size, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.alignment = align; t.color = Ink; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
    }
}
