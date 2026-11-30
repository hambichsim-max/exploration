using BelowTheFlame.Core;
using UnityEngine;
using UnityEngine.Events;

namespace BelowTheFlame.World
{
    /// <summary>
    /// 대상(예: 밀 수 있는 상자)이 처음 자리에서 일정 거리 이상 옮겨지면 한 번 onMoved를 부른다.
    /// S3 배달원: 상자를 길 옆으로 밀면 배달원 대화(DialogueTrigger.PlayNow).
    /// </summary>
    public class MovedAwayTrigger : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [Tooltip("이 거리(수평) 이상 옮겨지면 발동")]
        [SerializeField] private float distance = 0.9f;
        [SerializeField] private UnityEvent onMoved;

        public bool Fired { get; private set; }
        private Vector3 start;

        private void Awake()
        {
            if (target == null) target = transform;
            start = target.position;
        }

        private void Update()
        {
            if (Fired || target == null) return;
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            var d = target.position - start;
            d.y = 0f;
            if (d.magnitude < distance) return;
            Fired = true;
            onMoved?.Invoke();
        }
    }
}
