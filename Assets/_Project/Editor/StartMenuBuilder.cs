using BelowTheFlame.Core;
using BelowTheFlame.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BelowTheFlame.EditorTools
{
    /// <summary>
    /// 시작 화면: 지금 열린 씬에 배경(노을빛 부유성) + 오른쪽 반투명 판 + 로고 + 게임 시작·종료 버튼을 만든다.
    /// 기준 해상도 1920×1080, 로고·버튼은 오른쪽 판 가운데 정렬. 게임 시작 → "Start cutScene".
    /// 같은 이름의 Canvas가 있으면 지우고 다시 만든다 (손으로 고친 배치는 사라짐).
    /// </summary>
    public static class StartMenuBuilder
    {
        private const string Dir = "Assets/_Project/Art/UI/START/";
        private const string CanvasName = "Start Menu Canvas";
        private const string NextScene = "Start cutScene";
        private const float ColumnX = -549f;   // 1920 기준 오른쪽 끝에서 로고·버튼 가운데까지

        [MenuItem("BelowTheFlame/Start 메뉴 화면 만들기 (열린 씬)")]
        public static void BuildInActiveScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var old = GameObject.Find(CanvasName);
            if (old != null) Undo.DestroyObjectImmediate(old);

            var canvasGo = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Start Menu");
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            // 배경: 화면을 꽉 채우되 비율 유지 (넘치는 쪽은 잘림)
            var bg = MakeImage("Background", canvasGo.transform, LoadSprite("노을빛 부유성의 모험가 1.png"));
            Stretch(bg.rectTransform);
            bg.raycastTarget = false;
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 1920f / 1080f;

            // 오른쪽 반투명 판
            var panel = MakeImage("Right Panel", canvasGo.transform, LoadSprite("Rectangle 7.png"));
            var pr = panel.rectTransform;
            pr.anchorMin = new Vector2(1, 0); pr.anchorMax = new Vector2(1, 1); pr.pivot = new Vector2(1, 0.5f);
            pr.sizeDelta = new Vector2(1300, 0); pr.anchoredPosition = Vector2.zero;
            panel.color = new Color(1, 1, 1, 0.7f);
            panel.raycastTarget = false;

            var logo = MakeImage("Logo", canvasGo.transform, LoadSprite("거친 벽화풍 BEYOND FLAME 로고 1.png"));
            Place(logo.rectTransform, new Vector2(ColumnX, 197), new Vector2(700, 308));
            logo.raycastTarget = false;

            var menu = canvasGo.AddComponent<StartMenu>();
            var loader = canvasGo.AddComponent<SceneLoader>();
            var so = new SerializedObject(loader);
            so.FindProperty("sceneName").stringValue = NextScene;
            so.ApplyModifiedPropertiesWithoutUndo();
            var mso = new SerializedObject(menu);
            mso.FindProperty("startLoader").objectReferenceValue = loader;
            mso.ApplyModifiedPropertiesWithoutUndo();

            var start = MakeButton("Start Button", canvasGo.transform, LoadSprite("불꽃 장식의 게임 시작 바위 표지판-1 1.png"),
                new Vector2(ColumnX, -169), new Vector2(400, 133));
            UnityEventTools.AddPersistentListener(start.onClick, menu.StartGame);
            var quit = MakeButton("Quit Button", canvasGo.transform, LoadSprite("게임 종료 돌판 배너-2 1.png"),
                new Vector2(ColumnX, -335), new Vector2(316, 106));
            UnityEventTools.AddPersistentListener(quit.onClick, menu.QuitGame);

            // 키보드·패드: 위아래로 버튼 이동
            var nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = quit, selectOnUp = quit };
            start.navigation = nav;
            quit.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = start, selectOnDown = start };

            // EventSystem (Input System 전용)
            var es = Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                Undo.RegisterCreatedObjectUndo(esGo, "Start Menu");
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                var legacy = es.GetComponent<StandaloneInputModule>();
                if (legacy != null) Undo.DestroyObjectImmediate(legacy);
                Undo.AddComponent<InputSystemUIInputModule>(es.gameObject);
            }

            // 카메라는 UI 뒤에서 검은 바탕만 그린다 (비율이 달라 잘려도 빈틈 없게)
            var cam = Camera.main;
            if (cam != null)
            {
                Undo.RecordObject(cam, "Start Menu");
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = canvasGo;
        }

        private static Sprite LoadSprite(string file)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + file);
            if (s == null) Debug.LogError($"StartMenuBuilder: 스프라이트를 찾을 수 없음 {Dir}{file}");
            return s;
        }

        private static Image MakeImage(string name, Transform parent, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            return img;
        }

        private static Button MakeButton(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size)
        {
            var img = MakeImage(name, parent, sprite);
            Place(img.rectTransform, pos, size);
            var btn = img.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;   // 호버는 MenuButtonHover가 맡는다
            btn.targetGraphic = img;
            var hover = img.gameObject.AddComponent<MenuButtonHover>();
            var hso = new SerializedObject(hover);
            hso.FindProperty("target").objectReferenceValue = img;
            hso.ApplyModifiedPropertiesWithoutUndo();
            return btn;
        }

        private static void Place(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
