using BelowTheFlame.Dialogue;
using BelowTheFlame.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BelowTheFlame.EditorTools
{
    /// <summary>
    /// 대화창(UI_NpcDialogue)·목표 UI(UI_CurrentTarget) 프리팹을 만들고 열린 씬에 놓는다.
    /// 프리팹이 이미 있으면 덮어쓰지 않는다 (배치·글꼴은 프리팹을 열어 고친다).
    /// 자식 위치는 그림 비율(앵커)로 잡아서, 패널 크기를 바꿔도 칸 안에 그대로 맞는다.
    /// </summary>
    public static class DialogueBuilder
    {
        public const string DialoguePrefab = "Assets/_Project/Prefabs/UI/DialogueUI.prefab";
        public const string ObjectivePrefab = "Assets/_Project/Prefabs/UI/ObjectiveUI.prefab";
        private const string DialogueSprite = UiSprites.Dir + "/UI_NpcDialogue.png";
        private const string ObjectiveSprite = UiSprites.Dir + "/UI_CurrentTarget.png";
        private const string DataDir = "Assets/_Project/Data/Dialogue";

        private static readonly Color Ink = new Color(1f, 0.93f, 0.82f);
        private static readonly Color Ember = new Color(1f, 0.72f, 0.4f);

        [MenuItem("BelowTheFlame/Dialogue/Build Dialogue · Objective UI")]
        public static void BuildUi()
        {
            if (Application.isPlaying) { Debug.LogError("플레이 모드에서는 만들 수 없습니다."); return; }
            var dlg = AssetDatabase.LoadAssetAtPath<GameObject>(DialoguePrefab) ?? CreateDialoguePrefab();
            var obj = AssetDatabase.LoadAssetAtPath<GameObject>(ObjectivePrefab) ?? CreateObjectivePrefab();
            PlaceInScene(dlg, "DialogueUI");
            PlaceInScene(obj, "ObjectiveUI");
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("BelowTheFlame/Dialogue/Rebuild UI Prefabs (덮어쓰기)")]
        public static void RebuildUi()
        {
            if (!EditorUtility.DisplayDialog("대화·목표 UI 프리팹 덮어쓰기",
                    "두 프리팹을 기본 배치로 다시 만듭니다. 프리팹에서 손으로 고친 내용이 사라집니다.", "덮어쓰기", "취소")) return;
            CreateDialoguePrefab();
            CreateObjectivePrefab();
            BuildUi();
        }

        /// <summary>
        /// Stage1 임시 흐름: 시작하자마자 불씨가 말함 → 목표 변경 → 에반 근처에 가면 에반 대화 → 목표 변경.
        /// 기획 문서가 오면 Data/Dialogue의 대사와 씬의 Dialogue 오브젝트 위치만 고치면 된다.
        /// 이미 있는 Dialogue 오브젝트·대사 에셋은 덮어쓰지 않는다.
        /// </summary>
        [MenuItem("BelowTheFlame/Dialogue/Setup Opening Dialogue (임시 대사)")]
        public static void SetupOpening()
        {
            if (Application.isPlaying) { Debug.LogError("플레이 모드에서는 만들 수 없습니다."); return; }
            BuildUi();
            if (GameObject.Find("Dialogue") != null) { Debug.Log("씬에 Dialogue 오브젝트가 이미 있습니다. 위치·대사는 거기서 고치세요."); return; }

            var player = GameObject.FindWithTag("Player");
            if (player == null) { Debug.LogError("씬에 Player가 없습니다."); return; }

            var opening = Data("Dlg_Opening", "마을 사람에게 말을 걸어보자",
                ("불씨", "…들리니? 나야, 네 손에 든 불씨."),
                ("불씨", "마을이 너무 조용해. 무슨 일이 있었는지 알아봐야 해."),
                ("불씨", "저기 사람이 보여. 가서 말을 걸어보자."));
            var evan = Data("Dlg_Evan", "마을 안쪽을 둘러보자",
                ("에반", "넌… 불을 들고 있구나. 아직 꺼지지 않은 불이 있었다니."),
                ("에반", "마을 안쪽부터 살펴봐 줘. 다들 그쪽에서 사라졌어."));

            var root = new GameObject("Dialogue");
            Undo.RegisterCreatedObjectUndo(root, "Setup Opening Dialogue");

            var t0 = new GameObject("DLG_Opening");
            t0.transform.SetParent(root.transform, false);
            t0.transform.position = player.transform.position;
            var trigOpening = t0.AddComponent<DialogueTrigger>();

            // 에반 근처 (없으면 플레이어 앞 6m). 위치는 씬에서 옮기면 된다
            var evanObj = GameObject.Find("NPC_Evan");
            var t1 = new GameObject("DLG_Evan");
            t1.transform.SetParent(root.transform, false);
            t1.transform.position = evanObj != null ? evanObj.transform.position : player.transform.position + player.transform.forward * 6f;
            var box = t1.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(4f, 2.5f, 4f);
            box.center = new Vector3(0f, 1.25f, 0f);
            var trigEvan = t1.AddComponent<DialogueTrigger>();

            var so = new SerializedObject(trigOpening);
            so.FindProperty("dialogue").objectReferenceValue = opening;
            so.FindProperty("playOnStart").boolValue = true;
            var next = so.FindProperty("nextObjects");
            next.arraySize = 1;
            next.GetArrayElementAtIndex(0).objectReferenceValue = t1;
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(trigEvan);
            so.FindProperty("dialogue").objectReferenceValue = evan;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(root.scene);
            Selection.activeGameObject = root;
            Debug.Log("임시 대화 흐름 배치 완료: Dialogue/DLG_Opening(시작 시) → DLG_Evan(에반 근처). 대사는 " + DataDir);
        }

        // ---------- 대사 에셋 ----------

        private static DialogueData Data(string name, string objectiveAfter, params (string speaker, string text)[] lines)
        {
            string path = DataDir + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
            if (existing != null) return existing;
            UiSprites.EnsureFolder(DataDir);
            var d = ScriptableObject.CreateInstance<DialogueData>();
            d.objectiveAfter = objectiveAfter;
            d.lines = new DialogueLine[lines.Length];
            for (int i = 0; i < lines.Length; i++) d.lines[i] = new DialogueLine { speaker = lines[i].speaker, text = lines[i].text };
            AssetDatabase.CreateAsset(d, path);
            return d;
        }

        // ---------- 프리팹 ----------

        private static GameObject CreateDialoguePrefab()
        {
            var canvas = NewCanvas("DialogueUI", 20);
            var box = canvas.AddComponent<DialogueBox>();

            // 패널: 그림 비율 1672x941, 화면 아래 가운데. 그림 위·아래 투명 여백은 화면 밖으로 조금 내린다
            // 폭 1160: 왼쪽 아래 HUD(생명·불, 오른쪽 끝 ≈ x 370)와 안 겹치게 테두리 왼쪽 끝이 x ≈ 420
            var panel = Img(canvas.transform, "Panel", Color.white, Sprite(DialogueSprite));
            panel.preserveAspect = true;
            var prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.sizeDelta = new Vector2(1160f, 1160f * 941f / 1672f);
            prt.anchoredPosition = new Vector2(0f, -120f);
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            // 그림 안 칸 위치 (픽셀 → 비율, 아래에서 위로)
            var portrait = Img(panel.transform, "Portrait", Color.white, null);
            portrait.preserveAspect = true;
            Fit(portrait.rectTransform, 120, 270, 400, 595);
            var speaker = Txt(panel.transform, "Speaker", "불씨", 30, TextAlignmentOptions.Center);
            speaker.color = Ember;
            Fit(speaker.rectTransform, 130, 625, 390, 688);
            var body = Txt(panel.transform, "Body", "", 34, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            Fit(body.rectTransform, 470, 320, 1530, 640);
            var hint = Txt(panel.transform, "NextHint", "▼", 26, TextAlignmentOptions.BottomRight);
            hint.color = Ember;
            Fit(hint.rectTransform, 1440, 600, 1540, 650);

            var so = new SerializedObject(box);
            so.FindProperty("root").objectReferenceValue = group;
            so.FindProperty("portrait").objectReferenceValue = portrait;
            so.FindProperty("speakerText").objectReferenceValue = speaker;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("nextHint").objectReferenceValue = hint.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            return Save(canvas, DialoguePrefab);
        }

        private static GameObject CreateObjectivePrefab()
        {
            var canvas = NewCanvas("ObjectiveUI", 11);
            var ui = canvas.AddComponent<ObjectiveUI>();

            var panel = Img(canvas.transform, "Panel", Color.white, Sprite(ObjectiveSprite));
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var text = Txt(panel.transform, "Text", "", 30, TextAlignmentOptions.Center);
            LayoutObjective(panel, text);
            BuildQuestList(canvas.transform);

            var so = new SerializedObject(ui);
            so.FindProperty("root").objectReferenceValue = group;
            so.FindProperty("text").objectReferenceValue = text;
            so.FindProperty("initialObjective").stringValue = "";
            so.ApplyModifiedPropertiesWithoutUndo();
            return Save(canvas, ObjectivePrefab);
        }

        public const string KoreanFont = "Assets/_Project/Fonts/NotoSansKR SDF.asset";

        /// <summary>
        /// 목표 판(UI_CurrentTarget 2172x724)을 원래 비율로, 글씨는 가운데 어두운 띠(가로 152~2020, 세로 348~456 px) 안에 맞춘다 (T93).
        /// 띠 윗선이 화면 위에서 64px(1080 기준)에 오도록 판을 위로 조금 올려 둔다 (그림 위쪽 투명 여백).
        /// </summary>
        public static void LayoutObjective(Image panel, TMP_Text text)
        {
            const float w = 2172f, h = 724f, width = 720f;
            float height = width * h / w;
            panel.preserveAspect = true;
            var prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1f);
            prt.pivot = new Vector2(0.5f, 1f);
            prt.sizeDelta = new Vector2(width, height);
            prt.anchoredPosition = new Vector2(0f, 323f / h * height - 64f);

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFont);
            if (font != null) text.font = font;
            text.color = Ink;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.enableAutoSizing = true;
            text.fontSizeMin = 20f;
            text.fontSizeMax = 30f;
            text.margin = Vector4.zero;
            var trt = text.rectTransform;
            trt.anchorMin = new Vector2(200f / w, 1f - 456f / h);
            trt.anchorMax = new Vector2(1972f / w, 1f - 350f / h);
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            trt.anchoredPosition = Vector2.zero;
        }

        /// <summary>목표 판 바로 아래 퀘스트 목록 자리 (QuestList ▸ Entries). 이미 있으면 그대로 둔다 (T93).</summary>
        public static QuestListUI BuildQuestList(Transform canvas)
        {
            var existing = canvas.GetComponentInChildren<QuestListUI>(true);
            if (existing != null) return existing;

            var go = new GameObject("QuestList", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(540f, 400f);
            rt.anchoredPosition = new Vector2(0f, -126f);   // 목표 판 아랫선(화면 위 ≈ 112px) 바로 아래

            var entries = new GameObject("Entries", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            entries.transform.SetParent(go.transform, false);
            var ert = (RectTransform)entries.transform;
            ert.anchorMin = new Vector2(0f, 1f);
            ert.anchorMax = new Vector2(1f, 1f);
            ert.pivot = new Vector2(0.5f, 1f);
            ert.offsetMin = ert.offsetMax = Vector2.zero;
            var lg = entries.GetComponent<VerticalLayoutGroup>();
            lg.spacing = 8f;
            lg.childControlWidth = lg.childControlHeight = true;
            lg.childForceExpandWidth = true;
            lg.childForceExpandHeight = false;
            entries.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            entries.SetActive(false);

            var ui = go.AddComponent<QuestListUI>();
            var so = new SerializedObject(ui);
            so.FindProperty("container").objectReferenceValue = ert;
            so.FindProperty("font").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFont);
            so.ApplyModifiedPropertiesWithoutUndo();
            return ui;
        }

        // ---------- 도우미 ----------

        private static void PlaceInScene(GameObject prefab, string name)
        {
            if (prefab == null || GameObject.Find(name) != null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            Undo.RegisterCreatedObjectUndo(inst, "Place " + name);
        }

        private static GameObject Save(GameObject go, string path)
        {
            UiSprites.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            Debug.Log("프리팹 생성: " + path);
            return prefab;
        }

        /// <summary>디자인 PNG를 Sprite로 가져오게 바꾼다 (기본 Texture로 들어와 있으면 Image에 못 쓴다).</summary>
        private static Sprite Sprite(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) { Debug.LogWarning("그림 없음: " + path); return null; }
            if (imp.textureType != TextureImporterType.Sprite)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameObject NewCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            return go;
        }

        /// <summary>1672x941 대화창 그림의 픽셀 좌표(왼쪽 위 기준)로 칸을 잡는다.</summary>
        private static void Fit(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            const float w = 1672f, h = 941f;
            rt.anchorMin = new Vector2(x0 / w, 1f - y1 / h);
            rt.anchorMax = new Vector2(x1 / w, 1f - y0 / h);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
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
            return t;
        }
    }
}
