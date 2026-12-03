using BelowTheFlame.Player;
using UnityEngine;

namespace BelowTheFlame.Visual
{
    /// <summary>
    /// 표현 전용 (T95): 대상(IInteractable)이 지금 상호작용 가능할 때만 머리 위에 표식을 띄운다.
    /// 예: 공고를 다 주우면 게시판 위에 ▼가 떠서 "여기 붙이면 된다"를 알려 준다.
    /// 표식(visual)은 카메라를 바라보고 위아래로 천천히 오르내린다.
    /// </summary>
    public class InteractMarker : MonoBehaviour
    {
        [Tooltip("IInteractable을 가진 컴포넌트 (NoticeBoardTask, QuestItem 등)")]
        [SerializeField] private MonoBehaviour target;
        [Tooltip("켜고 끌 표식 (자식 오브젝트)")]
        [SerializeField] private Transform visual;
        [SerializeField] private float bob = 0.08f;
        [SerializeField] private float bobSpeed = 2.2f;

        private IInteractable interactable;
        private Vector3 basePos;

        private void Awake()
        {
            interactable = target as IInteractable;
            if (visual != null) basePos = visual.localPosition;
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            bool show = interactable != null && interactable.CanInteract;
            if (visual.gameObject.activeSelf != show) visual.gameObject.SetActive(show);
            if (!show) return;
            visual.localPosition = basePos + Vector3.up * (bob * Mathf.Sin(Time.time * bobSpeed));
            var cam = Camera.main;
            if (cam != null) visual.rotation = Quaternion.LookRotation(visual.position - cam.transform.position, Vector3.up);
        }
    }
}
