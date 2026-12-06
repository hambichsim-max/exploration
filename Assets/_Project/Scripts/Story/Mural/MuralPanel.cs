using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BelowTheFlame.Story.Mural
{
    /// <summary>
    /// 벽화 한 장. 불(커서)이 지나간 자리를 마스크에 기록하고, 충분히 비추면 완성 연출을 한다.
    /// 상태: Hidden(안 보임) → Teaser(흐릿하게 보임, 다음 벽화 예고) → Active(비추는 중) → Revealed(완성).
    /// </summary>
    public class MuralPanel : MonoBehaviour
    {
        public enum State { Hidden, Teaser, Active, Revealed }

        [Header("이미지")]
        [Tooltip("회색 벽화 본체. MuralReveal 머티리얼을 쓴다.")]
        public Image baseImage;
        [Tooltip("아직 밝히지 않은 상태에서 보이는 흐린 벽화")]
        public Image blurImage;
        [Tooltip("인물 주변에서 맥동하는 흐린 빛 (가산)")]
        public Image hintGlow;
        [Tooltip("완성되면 나타나는 채색 조각들")]
        public Image[] colorPieces;
        [Tooltip("완성 순간 터지는 빛(선택)")]
        public Image burst;
        [Tooltip("벽화 뒤 그림자")]
        public Image shadow;

        [Header("내레이션")]
        [TextArea(2, 4)] public string narration = "누군가 급히\n어떤 집으로 들어갑니다";

        [Header("완성 시 셰이더 값")]
        [Range(0, 1)] public float revealedWarm = 0f;
        [Range(0, 1)] public float startDesat = 0f;

        [Header("밝히기")]
        [Tooltip("불빛 반경 (벽화 높이 대비)")]
        public float lightRadius = 0.24f;
        [Tooltip("초당 마스크가 차는 속도")]
        public float paintRate = 2.6f;
        [Tooltip("이 비율만큼 밝히면 완성")]
        [Range(0.3f, 1f)] public float completeAt = 0.78f;

        public State CurrentState { get; private set; }
        public float Progress { get; private set; }
        public RectTransform Rect { get { return (RectTransform)transform; } }
        public event System.Action<MuralPanel> Revealed;

        private const int MaskW = 64;
        private Texture2D mask;
        private float[] maskValues;
        private Color32[] maskPixels;
        private int maskH;
        private Material baseMat, blurMat, glowMat, burstMat;
        private Material[] pieceMats;
        private CanvasGroup group;
        private float teaserPulseT;
        private Vector2 lightUv = new Vector2(-10, -10);

        private static readonly int LightPosId = Shader.PropertyToID("_LightPos");
        private static readonly int LightRadiusId = Shader.PropertyToID("_LightRadius");
        private static readonly int AspectId = Shader.PropertyToID("_Aspect");
        private static readonly int MaskId = Shader.PropertyToID("_MaskTex");
        private static readonly int RevealId = Shader.PropertyToID("_Reveal");
        private static readonly int WarmId = Shader.PropertyToID("_Warm");
        private static readonly int DesatId = Shader.PropertyToID("_Desat");
        private static readonly int AfterglowId = Shader.PropertyToID("_Afterglow");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private float lastStage, flash;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            float aspect = Aspect;
            maskH = Mathf.Max(8, Mathf.RoundToInt(MaskW / aspect));
            mask = new Texture2D(MaskW, maskH, TextureFormat.R8, false, true);
            mask.wrapMode = TextureWrapMode.Clamp;
            mask.filterMode = FilterMode.Bilinear;
            maskValues = new float[MaskW * maskH];
            maskPixels = new Color32[MaskW * maskH];
            UploadMask();

            baseMat = Instance(baseImage);
            blurMat = Instance(blurImage);
            glowMat = Instance(hintGlow);
            burstMat = Instance(burst);
            pieceMats = new Material[colorPieces != null ? colorPieces.Length : 0];
            for (int i = 0; i < pieceMats.Length; i++) pieceMats[i] = Instance(colorPieces[i]);

            if (baseMat != null)
            {
                baseMat.SetTexture(MaskId, mask);
                baseMat.SetFloat(AspectId, aspect);
                baseMat.SetFloat(LightRadiusId, lightRadius);
                baseMat.SetFloat(DesatId, startDesat);
                baseMat.SetFloat(WarmId, 0f);
                baseMat.SetFloat(RevealId, 0f);
            }
            SetAlpha(hintGlow, 0f);
            SetAlpha(burst, 0f);
            if (colorPieces != null) foreach (var p in colorPieces) SetAlpha(p, 0f);
            SetState(State.Hidden, true);
        }

        private float Aspect
        {
            get { var r = Rect.rect; return r.height > 0 ? r.width / r.height : 1f; }
        }

        private static Material Instance(Image img)
        {
            if (img == null || img.material == null) return null;
            var m = new Material(img.material);
            img.material = m;
            return m;
        }

        private static void SetAlpha(Graphic g, float a)
        {
            if (g == null) return;
            var c = g.color; c.a = a; g.color = c;
        }

        // ── 상태 ─────────────────────────────────────────────

        public void SetState(State s, bool instant = false)
        {
            CurrentState = s;
            StopAllCoroutines();
            switch (s)
            {
                case State.Hidden:
                    group.alpha = 0f;
                    break;
                case State.Teaser:
                    if (instant) { group.alpha = 1f; SetAlpha(blurImage, 1f); SetAlpha(baseImage, 0f); }
                    else StartCoroutine(FadeTeaserIn());
                    break;
                case State.Active:
                    StartCoroutine(Activate(instant));
                    break;
                case State.Revealed:
                    StartCoroutine(RevealRoutine(instant));
                    break;
            }
        }

        private IEnumerator FadeTeaserIn()
        {
            SetAlpha(blurImage, 1f); SetAlpha(baseImage, 0f);
            float a0 = group.alpha;
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.1f)
            {
                group.alpha = Mathf.Lerp(a0, 1f, Smooth(t));
                yield return null;
            }
            group.alpha = 1f;
        }

        private IEnumerator Activate(bool instant)
        {
            float dur = instant ? 0.0001f : 0.9f;
            float g0 = group.alpha;
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                float k = Smooth(t);
                group.alpha = Mathf.Lerp(g0, 1f, k);
                SetAlpha(baseImage, k);
                SetAlpha(blurImage, 1f - k);
                yield return null;
            }
            group.alpha = 1f; SetAlpha(baseImage, 1f); SetAlpha(blurImage, 0f);
        }

        private IEnumerator RevealRoutine(bool instant)
        {
            SetAlpha(baseImage, 1f); SetAlpha(blurImage, 0f); group.alpha = 1f;
            float dur = instant ? 0.0001f : 1.6f;
            float glow0 = hintGlow != null ? hintGlow.color.a : 0f;
            float piece0 = colorPieces != null && colorPieces.Length > 0 && colorPieces[0] != null ? colorPieces[0].color.a : 0f;
            float warm0 = baseMat != null ? baseMat.GetFloat(WarmId) : 0f;
            float desat0 = baseMat != null ? baseMat.GetFloat(DesatId) : 0f;
            if (baseMat != null) baseMat.SetFloat(FlashId, 0f);
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                float k = Smooth(t);
                if (baseMat != null)
                {
                    baseMat.SetFloat(RevealId, k);
                    baseMat.SetFloat(WarmId, Mathf.Lerp(warm0, revealedWarm, k));
                    baseMat.SetFloat(DesatId, Mathf.Lerp(desat0, 0f, k));
                }
                if (colorPieces != null) foreach (var p in colorPieces) SetAlpha(p, Mathf.Lerp(piece0, 1f, k));
                // 완성 순간 인물 빛이 크게 번졌다가 가라앉는다
                SetAlpha(hintGlow, Mathf.Lerp(glow0, 0f, k) + Mathf.Sin(k * Mathf.PI) * 0.9f);
                if (burst != null)
                {
                    SetAlpha(burst, Mathf.Clamp01(k * 2f));
                    burst.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, k);
                }
                yield return null;
            }
            if (baseMat != null) { baseMat.SetFloat(RevealId, 1f); baseMat.SetFloat(WarmId, revealedWarm); baseMat.SetFloat(DesatId, 0f); }
            if (colorPieces != null) foreach (var p in colorPieces) SetAlpha(p, 1f);
            SetAlpha(hintGlow, 0f);
            for (int i = 0; i < maskValues.Length; i++) maskValues[i] = 1f;
            UploadMask();
            Progress = 1f;
            // 불꽃은 은은하게 일렁인다
            while (burst != null)
            {
                SetAlpha(burst, 0.85f + Mathf.Sin(Time.time * 3.1f) * 0.1f + Mathf.Sin(Time.time * 7.3f) * 0.05f);
                yield return null;
            }
        }

        // ── 매 프레임: 불빛으로 밝히기 ──────────────────────

        /// <summary>컨트롤러가 매 프레임 커서 화면 좌표를 넘겨준다.</summary>
        public void TickLight(Vector2 screenPos, Camera uiCam, bool canPaint)
        {
            Vector2 local;
            bool inside = RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, screenPos, uiCam, out local);
            var r = Rect.rect;
            if (inside && r.width > 0)
                lightUv = new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
            else
                lightUv = new Vector2(-10, -10);

            bool lightable = CurrentState == State.Active || CurrentState == State.Revealed;
            if (baseMat != null) baseMat.SetVector(LightPosId, lightable ? (Vector4)lightUv : new Vector4(-10, -10, 0, 0));

            if (CurrentState == State.Active && canPaint && group.alpha > 0.9f) Paint(lightUv);

            // 클리어율에 따라 인물이 점점 강조된다:
            //  - 인물 쪽 빛 번짐이 커지고 맥동한다
            //  - 채색 조각이 조금씩 비쳐 보인다
            //  - 1/3, 2/3 지점을 넘으면 한 번 번쩍인다
            if (CurrentState == State.Active)
            {
                float k = Mathf.Clamp01(Progress / completeAt);
                float stage = Mathf.Floor(k * 3f);
                if (stage > lastStage) { lastStage = stage; flash = 1f; }
                flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 1.4f);

                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * (2.2f + k * 2f));
                if (hintGlow != null)
                {
                    SetAlpha(hintGlow, Mathf.Lerp(0.1f, 0.6f, Smooth(k)) * pulse + flash * 0.7f);
                    hintGlow.rectTransform.localScale = Vector3.one * (1f + flash * 0.06f + k * 0.03f);
                }
                if (colorPieces != null)
                    foreach (var p in colorPieces) SetAlpha(p, Smooth(Mathf.InverseLerp(0.2f, 1f, k)) * 0.5f + flash * 0.25f);
                if (baseMat != null)
                {
                    // 채색본이 없는 벽화(06 등)는 그림 자체가 조금씩 색을 되찾는다
                    baseMat.SetFloat(DesatId, Mathf.Lerp(startDesat, startDesat * 0.55f, k));
                    baseMat.SetFloat(WarmId, revealedWarm * 0.6f * k);
                    baseMat.SetFloat(FlashId, flash);
                }
            }
            // 다음 벽화 예고: 흐린 그림이 숨쉬듯 밝아진다
            //  뒤의 그림자 자리가 주황빛 후광으로 바뀌어 어두운 벽에서도 잘 보이게 한다
            if (CurrentState == State.Teaser && blurImage != null)
            {
                teaserPulseT += Time.deltaTime;
                float s = 0.5f + 0.5f * Mathf.Sin(teaserPulseT * 2.2f);
                float p = 0.9f + 0.1f * s;
                blurImage.color = new Color(p, p * 0.97f, p * 0.92f, blurImage.color.a);
                if (shadow != null) shadow.color = new Color(1f, 0.5f, 0.18f, (0.35f + 0.3f * s) * group.alpha);
            }
            else if (CurrentState == State.Active && shadow != null && shadow.color.r > 0.01f)
            {
                // 활성화되면 후광은 그림자로 돌아간다
                shadow.color = Color.Lerp(shadow.color, new Color(0, 0, 0, 0.6f), Time.deltaTime * 3f);
                if (shadow.color.r < 0.02f) shadow.color = new Color(0, 0, 0, 0.6f);
            }
        }

        public bool Contains(Vector2 screenPos, Camera uiCam)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(Rect, screenPos, uiCam);
        }

        private void Paint(Vector2 uv)
        {
            if (uv.x < -0.5f) return;
            float aspect = Aspect;
            float rad = lightRadius * 0.85f;
            float step = paintRate * Time.deltaTime;
            bool changed = false;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((uv.x - rad / aspect) * MaskW));
            int x1 = Mathf.Min(MaskW - 1, Mathf.CeilToInt((uv.x + rad / aspect) * MaskW));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((uv.y - rad) * maskH));
            int y1 = Mathf.Min(maskH - 1, Mathf.CeilToInt((uv.y + rad) * maskH));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = ((x + 0.5f) / MaskW - uv.x) * aspect;
                    float dy = (y + 0.5f) / maskH - uv.y;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / rad;
                    if (d >= 1f) continue;
                    int i = y * MaskW + x;
                    float v = maskValues[i];
                    if (v >= 1f) continue;
                    maskValues[i] = Mathf.Min(1f, v + step * (1f - d * d));
                    changed = true;
                }
            }
            if (!changed) return;
            UploadMask();

            // 가장자리 6%는 빼고 계산 (그림 테두리가 비뚤어서)
            int lit = 0, total = 0;
            int mx = Mathf.RoundToInt(MaskW * 0.06f), my = Mathf.RoundToInt(maskH * 0.06f);
            for (int y = my; y < maskH - my; y++)
                for (int x = mx; x < MaskW - mx; x++)
                {
                    total++;
                    if (maskValues[y * MaskW + x] > 0.8f) lit++;
                }
            Progress = total > 0 ? (float)lit / total : 0f;
            if (Progress >= completeAt)
            {
                SetState(State.Revealed);
                if (Revealed != null) Revealed(this);
            }
        }

        private void UploadMask()
        {
            for (int i = 0; i < maskValues.Length; i++)
            {
                byte b = (byte)(Mathf.Clamp01(maskValues[i]) * 255f);
                maskPixels[i] = new Color32(b, b, b, 255);
            }
            mask.SetPixels32(maskPixels);
            mask.Apply(false);
        }

        /// <summary>피날레: 완성된 벽화가 따뜻하게 빛난다.</summary>
        public void SetAfterglow(float k)
        {
            if (baseMat != null) baseMat.SetFloat(AfterglowId, k);
            if (pieceMats != null) foreach (var m in pieceMats) if (m != null) m.SetFloat(AfterglowId, k);
            if (shadow != null)
            {
                var c = Color.Lerp(new Color(0, 0, 0, 0.55f), new Color(1f, 0.55f, 0.2f, 0.55f), k);
                shadow.color = c;
            }
        }

        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        private void OnDestroy()
        {
            if (mask != null) Destroy(mask);
            if (baseMat != null) Destroy(baseMat);
            if (blurMat != null) Destroy(blurMat);
            if (glowMat != null) Destroy(glowMat);
            if (burstMat != null) Destroy(burstMat);
            if (pieceMats != null) foreach (var m in pieceMats) if (m != null) Destroy(m);
        }
    }
}
