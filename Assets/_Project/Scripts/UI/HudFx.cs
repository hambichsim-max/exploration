using BelowTheFlame.Core;
using BelowTheFlame.Fire;
using UnityEngine;
using UnityEngine.UI;

namespace BelowTheFlame.UI
{
    /// <summary>
    /// T45 HUD 2D 연출 (임시 그림은 코드로 만든 부드러운 원). HUDView와 같은 오브젝트에 둔다.
    /// - 불꽃 아이콘: 약·중·강 크기, 깜빡임. 소화되면 회색 연기로 사그라듦
    /// - 하트: 피격 시 잃은 하트가 커지며 깨져 사라짐
    /// - 게임오버: 패널이 서서히 나타나며 제목 아래 불씨가 꺼져 감
    /// 그림을 바꿀 때는 flameIcon/heart Image의 sprite만 교체하면 된다.
    /// </summary>
    public class HudFx : MonoBehaviour
    {
        [SerializeField] private Image flameIcon;
        [SerializeField] private Image[] hearts;
        [SerializeField] private CanvasGroup gameOverGroup;
        [SerializeField] private Image gameOverEmber;
        [Tooltip("에디터에서 정한 아이콘 크기에 곱하는 배율 (약, 중, 강)")]
        [SerializeField] private float[] modeScale = { 0.7f, 1f, 1.35f };
        [SerializeField] private float outScale = 0.55f;
        [Tooltip("소화됐을 때 아이콘 색. 불이 켜졌을 때 색은 에디터에서 Image에 정한 색")]
        [SerializeField] private Color smokeColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);

        // 에디터에서 정한 값 (코드는 이 값을 기준으로만 움직인다)
        private Vector3 iconBaseScale = Vector3.one;
        private Color flameColor = new Color(1f, 0.55f, 0.2f);
        private Vector3 emberBaseScale = Vector3.one;
        private Color emberColor = new Color(1f, 0.55f, 0.2f);

        private FlameMode mode = FlameMode.Mid;
        private bool extinguished;
        private float iconScale = 1f;
        private int lastHp = int.MaxValue;
        private float gameOverT = -1f;

        /// <summary>에디터 기준 크기 대비 현재 배율.</summary>
        public float FlameIconScale => flameIcon != null ? flameIcon.rectTransform.localScale.x / Mathf.Max(0.0001f, iconBaseScale.x) : 0f;
        public bool FlameIconIsSmoke => extinguished;
        public int ActiveHeartBreaks { get; private set; }
        public float GameOverAlpha => gameOverGroup != null ? gameOverGroup.alpha : 0f;

        private void OnEnable()
        {
            GameEvents.FlameModeChanged += OnMode;
            GameEvents.Extinguished += OnOut;
            GameEvents.Relit += OnRelit;
            GameEvents.HealthChanged += OnHealth;
            GameEvents.GameStateChanged += OnState;
        }

        private void OnDisable()
        {
            GameEvents.FlameModeChanged -= OnMode;
            GameEvents.Extinguished -= OnOut;
            GameEvents.Relit -= OnRelit;
            GameEvents.HealthChanged -= OnHealth;
            GameEvents.GameStateChanged -= OnState;
        }

        private void Awake()
        {
            // 그림이 비어 있을 때만 임시 원을 쓴다 (프리팹에 그림을 넣으면 그 그림을 쓴다)
            if (flameIcon != null)
            {
                if (flameIcon.sprite == null) flameIcon.sprite = SoftDot();
                iconBaseScale = flameIcon.rectTransform.localScale;
                flameColor = flameIcon.color;
            }
            if (gameOverEmber != null)
            {
                if (gameOverEmber.sprite == null) gameOverEmber.sprite = SoftDot();
                emberBaseScale = gameOverEmber.rectTransform.localScale;
                emberColor = gameOverEmber.color;
            }
        }

        private void OnMode(FlameMode m) => mode = m;
        private void OnOut() => extinguished = true;
        private void OnRelit() => extinguished = false;

        private void OnHealth(int hp)
        {
            // 잃은 하트마다 깨지는 연출
            if (hearts != null && hp < lastHp && lastHp != int.MaxValue)
                for (int i = hp; i < Mathf.Min(lastHp, hearts.Length); i++)
                    if (hearts[i] != null) SpawnHeartBreak(hearts[i]);
            lastHp = hp;
        }

        private void OnState(GameState s)
        {
            gameOverT = s == GameState.GameOver ? 0f : -1f;
            if (gameOverGroup != null) gameOverGroup.alpha = s == GameState.GameOver ? 0f : 1f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // 불꽃 아이콘
            if (flameIcon != null)
            {
                float target = extinguished ? outScale : modeScale[(int)mode];
                iconScale = Mathf.MoveTowards(iconScale, target, dt * 3f);
                float flicker = extinguished ? 1f : 1f + 0.08f * (Mathf.PerlinNoise(Time.unscaledTime * 6f, 0f) - 0.5f) * 2f;
                flameIcon.rectTransform.localScale = Vector3.Scale(iconBaseScale, new Vector3(iconScale, iconScale * flicker, 1f));
                flameIcon.color = Color.Lerp(flameIcon.color, extinguished ? smokeColor : flameColor, dt * 6f);
            }

            // 게임오버: 0.8초 동안 나타나고, 불씨는 1.6초에 걸쳐 꺼진다
            if (gameOverT >= 0f)
            {
                gameOverT += dt;
                if (gameOverGroup != null) gameOverGroup.alpha = Mathf.Clamp01(gameOverT / 0.8f);
                if (gameOverEmber != null)
                {
                    float k = Mathf.Clamp01(gameOverT / 1.6f);
                    gameOverEmber.rectTransform.localScale = emberBaseScale * Mathf.Lerp(1f, 0.05f, k);
                    gameOverEmber.color = Color.Lerp(emberColor, new Color(0.2f, 0.2f, 0.2f, 0f), k);
                }
            }
        }

        private void SpawnHeartBreak(Image heart)
        {
            var ghost = Instantiate(heart.gameObject, heart.transform.parent);
            ghost.name = heart.name + "_Break";
            var img = ghost.GetComponent<Image>();
            img.enabled = true;
            ActiveHeartBreaks++;
            StartCoroutine(BreakRoutine(img));
        }

        private System.Collections.IEnumerator BreakRoutine(Image img)
        {
            float t = 0f;
            var rt = img.rectTransform;
            Color c0 = img.color;
            Vector3 s0 = rt.localScale;
            while (t < 0.45f)
            {
                t += Time.unscaledDeltaTime;
                float k = t / 0.45f;
                rt.localScale = s0 * (1f + 0.8f * k);
                rt.localRotation = Quaternion.Euler(0f, 0f, 25f * k);
                img.color = new Color(1f, Mathf.Lerp(c0.g, 0.9f, k), Mathf.Lerp(c0.b, 0.9f, k), 1f - k);
                yield return null;
            }
            ActiveHeartBreaks--;
            Destroy(img.gameObject);
        }

        private static Sprite softDot;
        private static Sprite SoftDot()
        {
            if (softDot != null) return softDot;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "HudSoftDot" };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            softDot = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return softDot;
        }
    }
}
