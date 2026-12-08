using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BelowTheFlame.UI
{
    /// <summary>
    /// 메뉴 버튼 호버 효과: 마우스를 올리거나(키보드·패드로 선택해도) 살짝 커지고 밝아진다. 누르면 살짝 눌린다.
    /// 일시정지와 무관하게 동작한다 (unscaled time). 버튼의 기본 Transition은 None으로 둔다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class MenuButtonHover : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Graphic target;
        [SerializeField, Min(1f)] private float hoverScale = 1.08f;
        [SerializeField, Range(0.5f, 1f)] private float pressScale = 0.96f;
        [SerializeField] private Color normalColor = new Color(0.86f, 0.86f, 0.86f, 1f);
        [SerializeField] private Color hoverColor = Color.white;
        [SerializeField, Min(1f)] private float speed = 14f;

        private Vector3 baseScale;
        private bool hovered, selected, pressed;

        private void Awake()
        {
            baseScale = transform.localScale;
            if (target == null) target = GetComponent<Graphic>();
            if (target != null) target.color = normalColor;
        }

        private void OnDisable()
        {
            hovered = selected = pressed = false;
            transform.localScale = baseScale;
            if (target != null) target.color = normalColor;
        }

        private void Update()
        {
            bool on = hovered || selected;
            float s = pressed ? pressScale : on ? hoverScale : 1f;
            float t = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale * s, t);
            if (target != null) target.color = Color.Lerp(target.color, on ? hoverColor : normalColor, t);
        }

        public void OnPointerEnter(PointerEventData e) => hovered = true;
        public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData e) => pressed = true;
        public void OnPointerUp(PointerEventData e) => pressed = false;
        public void OnSelect(BaseEventData e) => selected = true;
        public void OnDeselect(BaseEventData e) => selected = false;
    }
}
