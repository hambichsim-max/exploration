using BelowTheFlame.Core;
using BelowTheFlame.Puzzle;
using UnityEngine;
using UnityEngine.Events;

namespace BelowTheFlame.World
{
    /// <summary>
    /// 대상(예: 밀 수 있는 상자)이 처음 자리에서 일정 거리 이상 옮겨지면 한 번 onMoved를 부른다.
    /// S3 배달원: 상자를 길 밖까지 다 밀고 손을 떼면 배달원 대화(DialogueTrigger.PlayNow).
    /// </summary>
    public class MovedAwayTrigger : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [Tooltip("이 거리(수평) 이상 옮겨지면 발동")]
        [SerializeField] private float distance = 0.9f;
        [Tooltip("대상이 밀리는 블록이면, 다 밀고 이 시간(초) 동안 더 밀지 않을 때 발동한다 (밀자마자 말 걸지 않게, T83). 0이면 바로")]
        [SerializeField] private float settleTime = 0.5f;
        [SerializeField] private UnityEvent onMoved;

        public bool Fired { get; private set; }
        private Vector3 start;
        private PushableBlock block;
        private float stillFor;

        private void Awake()
        {
            if (target == null) target = transform;
            start = target.position;
            block = target.GetComponent<PushableBlock>();
        }

        private void Update()
        {
            if (Fired || target == null) return;
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            var d = target.position - start;
            d.y = 0f;
            if (d.magnitude < distance) { stillFor = 0f; return; }

            // 아직 미는 중이면 손을 뗄 때까지 기다린다
            if (block != null && block.IsBeingPushed) stillFor = 0f;
            else stillFor += Time.deltaTime;
            if (stillFor < settleTime) return;

            Fired = true;
            onMoved?.Invoke();
        }
    }
}
