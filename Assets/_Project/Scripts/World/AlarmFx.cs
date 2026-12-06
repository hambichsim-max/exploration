using BelowTheFlame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BelowTheFlame.World
{
    /// <summary>
    /// S8~S9 보안 경보 연출. Begin()을 부르면 화면 가장자리가 반투명한 붉은빛으로 경보등처럼 깜빡이고,
    /// 연결한 붉은 조명들이 같은 박자로 맥동한다. End()로 서서히 꺼진다. (UnityEvent에 꽂아 쓴다)
    /// 화면 효과는 실행할 때 HUD 아래 순서의 캔버스를 만들어 그린다 (그림 에셋 없음).
    /// 대화 중에는 글씨가 읽히도록 세기를 줄인다.
    /// </summary>
    public class AlarmFx : MonoBehaviour
    {
        [Tooltip("경보와 함께 맥동할 붉은 조명들 (처음엔 꺼 둔다)")]
        [SerializeField] private Light[] lights = new Light[0];
        [SerializeField] private float lightIntensity = 5f;
        [Tooltip("초당 깜빡임 횟수")]
        [SerializeField] private float pulsesPerSecond = 1.1f;
        [SerializeField] private Color color = new Color(1f, 0.05f, 0.02f, 1f);
        [Tooltip("깜빡임 최소·최대 불투명도 (화면 가장자리 기준)")]
        [SerializeField] private Vector2 alphaRange = new Vector2(0.12f, 0.6f);
        [Tooltip("화면 전체에 깔리는 옅은 붉은 막의 최대 불투명도")]
        [SerializeField] private float washAlpha = 0.14f;
        [Tooltip("대화 중 세기 배율")]
        [SerializeField] private float dialogueScale = 0.35f;
        [SerializeField] private float fadeTime = 0.6f;
        [Tooltip("캔버스 순서. HUD(10)·대화창(20)보다 아래")]
        [SerializeField] private int sortingOrder = 9;

        public bool Active { get; private set; }
        /// <summary>현재 화면 가장자리 불투명도 (테스트용).</summary>
        public float EdgeAlpha => edge != null ? edge.color.a : 0f;

        private Image edge, wash;
        private float strength;   // 0~1, 켜고 끌 때 페이드
        private float t;

        private void Awake()
        {
            foreach (var l in lights) if (l != null) l.enabled = false;
        }

        public void Begin()
        {
            if (Active) return;
            Active = true;
            t = 0f;
            if (edge == null) BuildOverlay();
            edge.transform.parent.gameObject.SetActive(true);
            foreach (var l in lights) if (l != null) l.enabled = true;
        }

        public void End() => Active = false;

        private void Update()
        {
            if (edge == null) return;
            float dt = Time.unscaledDeltaTime;
            strength = Mathf.MoveTowards(strength, Active ? 1f : 0f, dt / Mathf.Max(0.01f, fadeTime));
            if (!Active && strength <= 0f)
            {
                edge.transform.parent.gameObject.SetActive(false);
                foreach (var l in lights) if (l != null) l.enabled = false;
                return;
            }

            t += dt;
            // 경보등: 확 켜졌다가 서서히 사그라드는 박자 (sin보다 "번쩍"하는 느낌)
            float phase = (t * pulsesPerSecond) % 1f;
            float pulse = phase < 0.12f ? phase / 0.12f : Mathf.Pow(1f - (phase - 0.12f) / 0.88f, 2f);

            var gm = GameManager.Instance;
            float scale = strength * (gm != null && gm.State == GameState.Dialogue ? dialogueScale : 1f);
            var c = color;
            c.a = Mathf.Lerp(alphaRange.x, alphaRange.y, pulse) * scale;
            edge.color = c;
            c.a = washAlpha * pulse * scale;
            wash.color = c;
            foreach (var l in lights) if (l != null) l.intensity = lightIntensity * (0.15f + 0.85f * pulse) * strength;
        }

        private void BuildOverlay()
        {
            var canvasGo = new GameObject("AlarmOverlay", typeof(Canvas));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            wash = MakeImage(canvasGo.transform, "Wash", null);
            edge = MakeImage(canvasGo.transform, "Edge", Vignette(256));
        }

        private static Image MakeImage(Transform parent, string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            img.color = new Color(1f, 0f, 0f, 0f);
            return img;
        }

        // 가운데는 투명, 가장자리로 갈수록 진해지는 흰색 비네트 (색은 Image.color로 입힌다)
        private static Sprite Vignette(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "AlarmVignette" };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    // 네모난 화면에 맞춘 둥근 사각형 거리
                    float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 4f) + Mathf.Pow(Mathf.Abs(v), 4f), 0.25f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.05f, d));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
