using BelowTheFlame.Player;
using UnityEngine;

namespace BelowTheFlame.Visual
{
    /// <summary>
    /// 표현 전용 (T95): 대상(IInteractable)이 지금 상호작용 가능할 때만 머리 위에 표식을 띄운다.
    /// 예: 공고를 다 주우면 게시판 위에 ▼가 떠서 "여기 붙이면 된다"를 알려 준다.
    /// T96: 자리를 대상 모델의 맨 위에 맞춰 저절로 잡는다 → 대상을 옮기거나 모델을 바꿔도 표식이 따라간다.
    /// 표식(visual)은 카메라를 바라보고 위아래로 천천히 오르내린다.
    /// </summary>
    public class InteractMarker : MonoBehaviour
    {
        [Tooltip("IInteractable을 가진 컴포넌트 (NoticeBoardTask, QuestItem 등)")]
        [SerializeField] private MonoBehaviour target;
        [Tooltip("켜고 끌 표식 (자식 오브젝트)")]
        [SerializeField] private Transform visual;
        [Tooltip("켜면 대상 모델(렌더러) 맨 위 가운데에 저절로 놓는다. 끄면 이 오브젝트를 둔 자리 그대로")]
        [SerializeField] private bool followTarget = true;
        [Tooltip("대상 맨 위에서 얼마나 위에 띄울지 (m)")]
        [SerializeField] private float heightAbove = 0.6f;
        [SerializeField] private float bob = 0.08f;
        [SerializeField] private float bobSpeed = 2.2f;

        private IInteractable interactable;

        private void Awake()
        {
            interactable = target as IInteractable;
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            bool show = interactable != null && interactable.CanInteract;
            if (visual.gameObject.activeSelf != show) visual.gameObject.SetActive(show);
            if (!show) return;
            if (followTarget && TryGetTop(out var top)) transform.position = top + Vector3.up * heightAbove;
            visual.localPosition = Vector3.up * (bob * Mathf.Sin(Time.time * bobSpeed));
            var cam = Camera.main;
            if (cam != null) visual.rotation = Quaternion.LookRotation(visual.position - cam.transform.position, Vector3.up);
        }

        /// <summary>대상 렌더러들을 합친 범위의 윗면 가운데.</summary>
        private bool TryGetTop(out Vector3 top)
        {
            top = default;
            if (target == null) return false;
            bool any = false;
            Bounds b = default;
            foreach (var r in target.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r.transform.IsChildOf(transform)) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!any) return false;
            top = new Vector3(b.center.x, b.max.y, b.center.z);
            return true;
        }
    }
}
