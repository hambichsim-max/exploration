using UnityEngine;
using UnityEngine.InputSystem;

namespace BelowTheFlame.Story.Mural
{
    /// <summary>
    /// 마우스 커서를 불꽃으로 바꾼다. 시스템 커서는 숨기고 불꽃 이미지와 빛 번짐이 포인터를 따라간다.
    /// </summary>
    public class FlameCursor : MonoBehaviour
    {
        [Tooltip("불꽃 이미지 (포인터 위치에 놓인다)")]
        public RectTransform flame;
        [Tooltip("불꽃 주위 빛 번짐")]
        public RectTransform glow;
        [Tooltip("따라가는 부드러움 (클수록 빠름)")]
        public float follow = 22f;
        public bool hideSystemCursor = true;

        /// <summary>테스트용: 값이 있으면 실제 마우스 대신 이 화면 좌표를 쓴다.</summary>
        [System.NonSerialized] public Vector2? pointerOverride;

        public Vector2 ScreenPosition { get; private set; }

        private RectTransform canvasRect;
        private Vector2 smoothed;
        private bool initialized;

        private void Awake()
        {
            var canvas = GetComponentInParent<Canvas>();
            canvasRect = canvas != null ? (RectTransform)canvas.transform : null;
        }

        private void OnEnable() { if (hideSystemCursor) Cursor.visible = false; }
        private void OnDisable() { Cursor.visible = true; }

        public Vector2 RawPointer()
        {
            if (pointerOverride.HasValue) return pointerOverride.Value;
            var m = Mouse.current;
            return m != null ? m.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        private void Update()
        {
            Vector2 target = RawPointer();
            if (!initialized) { smoothed = target; initialized = true; }
            smoothed = Vector2.Lerp(smoothed, target, 1f - Mathf.Exp(-follow * Time.deltaTime));
            ScreenPosition = smoothed;

            if (canvasRect == null) return;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, smoothed, null, out local);
            float flicker = 1f + Mathf.Sin(Time.time * 11f) * 0.03f + Mathf.Sin(Time.time * 17.3f) * 0.02f;
            if (flame != null)
            {
                flame.anchoredPosition = local;
                flame.localScale = new Vector3(1f, flicker, 1f);
                flame.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 3.7f) * 4f);
            }
            if (glow != null)
            {
                glow.anchoredPosition = local;
                glow.localScale = Vector3.one * (0.95f + (flicker - 1f) * 2.5f);
            }
        }
    }
}
