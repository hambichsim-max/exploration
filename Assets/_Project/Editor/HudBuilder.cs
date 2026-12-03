using BelowTheFlame.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BelowTheFlame.EditorTools
{
    /// <summary>
    /// D10 (T28): 열린 씬에 HUD Canvas를 만든다 (기존 "HUD"는 지우고 다시).
    /// 9장 HUD: 배경 없이 모서리에 작게. 하트 3, 연료바(점멸), 불 상태, 구역, 퍼즐 진행, 중앙 상호작용 안내.
    /// 화면: 일시정지(계속/체크포인트에서 다시/종료), 게임오버(체크포인트에서 다시/종료), 클리어(시간·사망, 처음부터/종료).
    /// </summary>
    public static class HudBuilder
    {
        private static readonly Color Ink = new Color(1f, 0.93f, 0.82f);
        private static readonly Color Ember = new Color(1f, 0.55f, 0.2f);

        public const string PrefabPath = "Assets/_Project/Prefabs/UI/HUD.prefab";

        /// <summary>
        /// HUD는 프리팹(Prefabs/UI/HUD.prefab)이다. 배치·색·글꼴은 프리팹을 열어 에디터에서 고친다.
        /// 이 메뉴는 프리팹이 없을 때 기본 HUD를 한 번 만들고, 씬에 없으면 프리팹을 놓기만 한다 (기존 것은 덮어쓰지 않는다).
        /// </summary>
        [MenuItem("BelowTheFlame/Build HUD")]
        public static void Build()
        {
            if (Application.isPlaying) { Debug.LogError("플레이 모드에서는 HUD를 만들 수 없습니다."); return; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab != null)
            {
                if (GameObject.Find("HUD") == null)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    inst.name = "HUD";
                    EditorSceneManager.MarkSceneDirty(inst.scene);
                    Debug.Log("HUD 프리팹을 씬에 놓았습니다.");
                }
                else Debug.Log("HUD가 이미 있습니다. 배치는 HUD 프리팹을 열어 고치세요. (처음부터 다시 만들려면 Rebuild HUD Prefab)");
                SceneSetup();
                return;
            }
            CreateDefault();
        }

        [MenuItem("BelowTheFlame/Rebuild HUD Prefab (덮어쓰기)")]
        public static void Rebuild()
        {
            if (!EditorUtility.DisplayDialog("HUD 프리팹 덮어쓰기",
                    "HUD 프리팹을 기본 배치로 다시 만듭니다. 프리팹에서 손으로 고친 배치·그림이 모두 사라집니다.", "덮어쓰기", "취소")) return;
            CreateDefault();
        }

        private static void CreateDefault()
        {
            var old = GameObject.Find("HUD");
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var hud = root.AddComponent<HUDView>();
            var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            // --- 왼쪽 위: 하트 3 + 연료바 + 불 상태 ---
            var hearts = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                hearts[i] = Img(root.transform, "Heart" + (i + 1), new Color(0.9f, 0.2f, 0.15f), sprite);
                Place(hearts[i].rectTransform, new Vector2(0, 1), new Vector2(40 + i * 44, -40), new Vector2(34, 34));
            }
            var barBg = Img(root.transform, "FuelBarBg", new Color(0f, 0f, 0f, 0.45f), sprite);
            Place(barBg.rectTransform, new Vector2(0, 1), new Vector2(40, -88), new Vector2(300, 18), pivot: new Vector2(0, 0.5f));
            var bar = Img(barBg.transform, "FuelBar", Ember, sprite);
            bar.type = Image.Type.Filled; bar.fillMethod = Image.FillMethod.Horizontal; bar.fillAmount = 1f;
            Stretch(bar.rectTransform, 2f);
            var fuelText = Txt(root.transform, "FuelText", "100", 26, TextAlignmentOptions.Left);
            Place(fuelText.rectTransform, new Vector2(0, 1), new Vector2(352, -88), new Vector2(80, 30), pivot: new Vector2(0, 0.5f));
            var flameIcon = Img(root.transform, "FlameIcon", new Color(1f, 0.55f, 0.2f), null);   // HudFx가 그림을 채운다
            Place(flameIcon.rectTransform, new Vector2(0, 1), new Vector2(56, -128), new Vector2(30, 38));
            var flameText = Txt(root.transform, "FlameText", "중불 · 연료 0/2", 24, TextAlignmentOptions.Left);
            Place(flameText.rectTransform, new Vector2(0, 1), new Vector2(80, -128), new Vector2(420, 32), pivot: new Vector2(0, 0.5f));

            // --- 위 가운데: 구역 / 오른쪽 위: 퍼즐 진행 ---
            var zoneText = Txt(root.transform, "ZoneText", "", 30, TextAlignmentOptions.Center);
            Place(zoneText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(700, 40));
            var puzzleText = Txt(root.transform, "PuzzleText", "", 26, TextAlignmentOptions.Right);
            Place(puzzleText.rectTransform, new Vector2(1, 1), new Vector2(-40, -44), new Vector2(700, 36), pivot: new Vector2(1, 0.5f));

            // --- 중앙 아래: 상호작용 안내 ---
            var prompt = Txt(root.transform, "InteractPrompt", "", 30, TextAlignmentOptions.Center);
            Place(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -140), new Vector2(600, 44));

            // --- 중앙 위: 고대 화로 활성화 알림 (T55) ---
            var notice = Txt(root.transform, "HearthNotice", "", 36, TextAlignmentOptions.Center);
            notice.color = new Color(1f, 0.8f, 0.5f);
            Place(notice.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(1000, 110));
            notice.gameObject.SetActive(false);

            // --- 화면 3개 ---
            var pause = Panel(root.transform, "PausePanel", "일시정지", null, sprite,
                ("계속", (UnityAction)hud.OnClickResume), ("체크포인트에서 다시", hud.OnClickRestart), ("종료", hud.OnClickQuit));
            var over = Panel(root.transform, "GameOverPanel", "불씨가 꺼졌다", "마지막으로 깨운 고대 화로에서 다시 시작한다", sprite,
                ("다시 시작", (UnityAction)hud.OnClickRestart), ("종료", hud.OnClickQuit));
            var clear = Panel(root.transform, "ClearPanel", "최초의 불꽃이 근원으로 돌아왔다", "클리어 시간 0:00\n사망 0회", sprite,
                ("처음부터", (UnityAction)hud.OnClickRestartGame), ("종료", hud.OnClickQuit));

            var so = new SerializedObject(hud);
            var h = so.FindProperty("hearts"); h.arraySize = 3;
            for (int i = 0; i < 3; i++) h.GetArrayElementAtIndex(i).objectReferenceValue = hearts[i];
            so.FindProperty("fuelBar").objectReferenceValue = bar;
            so.FindProperty("fuelText").objectReferenceValue = fuelText;
            so.FindProperty("flameText").objectReferenceValue = flameText;
            so.FindProperty("zoneText").objectReferenceValue = zoneText;
            so.FindProperty("puzzleText").objectReferenceValue = puzzleText;
            so.FindProperty("interactPrompt").objectReferenceValue = prompt;
            so.FindProperty("interactPlate").objectReferenceValue = BuildPromptPlate(prompt);
            so.FindProperty("hearthNotice").objectReferenceValue = notice;
            so.FindProperty("pausePanel").objectReferenceValue = pause;
            so.FindProperty("gameOverPanel").objectReferenceValue = over;
            so.FindProperty("clearPanel").objectReferenceValue = clear;
            so.FindProperty("clearStatsText").objectReferenceValue = clear.transform.Find("Body").GetComponent<TMP_Text>();
            so.ApplyModifiedPropertiesWithoutUndo();

            // T45 HUD 2D 연출 (임시 원 그림은 에셋으로 넣어 에디터에서도 보이고 바로 교체할 수 있게)
            var dot = UiSprites.SoftDot();
            flameIcon.sprite = dot;
            var overGroup = over.AddComponent<CanvasGroup>();
            var ember = Img(over.transform, "Ember", new Color(1f, 0.55f, 0.2f), dot);
            Place(ember.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(90, 110));
            var fx = root.AddComponent<HudFx>();
            var fso = new SerializedObject(fx);
            fso.FindProperty("flameIcon").objectReferenceValue = flameIcon;
            var fh = fso.FindProperty("hearts"); fh.arraySize = 3;
            for (int i = 0; i < 3; i++) fh.GetArrayElementAtIndex(i).objectReferenceValue = hearts[i];
            fso.FindProperty("gameOverGroup").objectReferenceValue = overGroup;
            fso.FindProperty("gameOverEmber").objectReferenceValue = ember;
            fso.ApplyModifiedPropertiesWithoutUndo();

            UiSprites.EnsureFolder(System.IO.Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);
            SceneSetup();
            EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log("HUD 프리팹 생성 완료: " + PrefabPath);
        }

        /// <summary>씬 쪽 준비: EventSystem, F3 디버그 HUD 숨김.</summary>
        private static void SceneSetup()
        {
            // --- EventSystem (Input System 전용 프로젝트이므로 InputSystemUIInputModule) ---
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetAsLastSibling();
            }

            // F3 디버그 HUD는 기본 숨김
            var dbg = Object.FindFirstObjectByType<DebugHUD>();
            if (dbg != null)
            {
                var dso = new SerializedObject(dbg);
                dso.FindProperty("visible").boolValue = false;
                dso.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static GameObject Panel(Transform parent, string name, string title, string body, Sprite sprite, params (string label, UnityAction action)[] buttons)
        {
            var dim = Img(parent, name, new Color(0f, 0f, 0f, 0.7f), null);
            Stretch(dim.rectTransform, 0f);
            var t = Txt(dim.transform, "Title", title, 64, TextAlignmentOptions.Center);
            t.color = Ember;
            Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 180), new Vector2(1200, 90));
            var b = Txt(dim.transform, "Body", body ?? "", 30, TextAlignmentOptions.Center);
            Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1200, 90));
            for (int i = 0; i < buttons.Length; i++)
            {
                var btnImg = Img(dim.transform, "Button_" + buttons[i].label, new Color(0.18f, 0.12f, 0.08f, 0.95f), sprite);
                btnImg.type = Image.Type.Sliced;
                btnImg.raycastTarget = true;   // 버튼은 클릭을 받아야 한다
                Place(btnImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -10 - i * 76), new Vector2(380, 60));
                var btn = btnImg.gameObject.AddComponent<Button>();
                var colors = btn.colors; colors.highlightedColor = new Color(1f, 0.75f, 0.5f); btn.colors = colors;
                UnityEventTools.AddPersistentListener(btn.onClick, buttons[i].action);
                var label = Txt(btnImg.transform, "Label", buttons[i].label, 28, TextAlignmentOptions.Center);
                Stretch(label.rectTransform, 0f);
            }
            dim.gameObject.SetActive(false);
            return dim.gameObject;
        }

        /// <summary>
        /// 상호작용 안내를 어두운 둥근 받침(InteractPlate) 안에 넣는다. 받침은 글씨 길이에 맞춰 늘고 준다 (T95).
        /// 이미 받침 안에 있으면 그 받침을 돌려준다.
        /// </summary>
        public static GameObject BuildPromptPlate(TMP_Text prompt)
        {
            if (prompt.transform.parent != null && prompt.transform.parent.name == "InteractPlate")
                return prompt.transform.parent.gameObject;
            var prt = prompt.rectTransform;
            var plate = new GameObject("InteractPlate", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            plate.transform.SetParent(prt.parent, false);
            plate.transform.SetSiblingIndex(prt.GetSiblingIndex());
            var rt = (RectTransform)plate.transform;
            rt.anchorMin = rt.anchorMax = prt.anchorMin;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = prt.anchoredPosition;
            var img = plate.GetComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            img.type = Image.Type.Sliced;
            img.color = new Color(0.09f, 0.06f, 0.045f, 0.85f);
            img.raycastTarget = false;
            var lg = plate.GetComponent<HorizontalLayoutGroup>();
            lg.padding = new RectOffset(28, 28, 8, 10);
            lg.childAlignment = TextAnchor.MiddleCenter;
            lg.childControlWidth = lg.childControlHeight = true;
            lg.childForceExpandWidth = lg.childForceExpandHeight = false;
            var fit = plate.GetComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            prt.SetParent(plate.transform, false);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/NotoSansKR SDF.asset");
            if (font != null) prompt.font = font;
            prompt.fontSize = 28;
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.textWrappingMode = TextWrappingModes.NoWrap;
            prompt.color = new Color(1f, 0.95f, 0.88f);
            plate.SetActive(false);
            return plate;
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

        private static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
