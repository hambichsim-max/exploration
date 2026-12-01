using BelowTheFlame.Core;
using BelowTheFlame.Puzzle;
using UnityEngine;

namespace BelowTheFlame.Player
{
    /// <summary>
    /// 낙하 복귀 (T66). 땅을 딛고 있는 동안 주기적으로 안전 지점을 기록하고,
    /// 마지막 안전 지점보다 fallDepth 이상 떨어지면 그곳으로 되돌린다 (마을처럼 죽음이 없는 구간용).
    /// 가장자리에서 걸어 나간 직후 자리로 돌아오지 않도록, 바로 직전이 아닌 한 단계 이전 기록으로 돌아간다.
    /// 밀 수 있는 블록 위는 안전 지점으로 치지 않는다. 틱: Player 그룹.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class FallRecovery : MonoBehaviour, ITickable
    {
        [Tooltip("마지막 안전 지점보다 이만큼 아래로 떨어지면 복귀 (m)")]
        [SerializeField] private float fallDepth = 6f;
        [Tooltip("안전 지점 기록 간격 (초)")]
        [SerializeField] private float sampleInterval = 0.5f;

        private PlayerController controller;
        private Vector3 safe, prevSafe;
        private Quaternion safeRot, prevSafeRot;
        private bool hasSafe;
        private float timer;

        /// <summary>지금까지 복귀한 횟수 (테스트·디버그용).</summary>
        public int RecoverCount { get; private set; }

        private void Awake() => controller = GetComponent<PlayerController>();
        private void OnEnable() => GameManager.Register(TickGroup.Player, this);
        private void OnDisable() => GameManager.Unregister(TickGroup.Player, this);

        public void Tick(TickGroup group, float dt)
        {
            if (controller.IsGrounded)
            {
                timer -= dt;
                if (timer <= 0f && OnSafeGround())
                {
                    timer = sampleInterval;
                    prevSafe = hasSafe ? safe : transform.position;
                    prevSafeRot = hasSafe ? safeRot : transform.rotation;
                    safe = transform.position;
                    safeRot = transform.rotation;
                    hasSafe = true;
                }
                return;
            }

            if (hasSafe && transform.position.y < safe.y - fallDepth)
            {
                controller.TeleportTo(prevSafe, prevSafeRot);
                safe = prevSafe; safeRot = prevSafeRot;
                timer = sampleInterval;
                RecoverCount++;
            }
        }

        private readonly RaycastHit[] hits = new RaycastHit[8];

        private bool OnSafeGround()
        {
            int n = Physics.RaycastNonAlloc(transform.position + Vector3.up * 0.2f, Vector3.down, hits, 2.5f, ~0, QueryTriggerInteraction.Ignore);
            Collider ground = null; float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.transform.IsChildOf(transform)) continue;   // 플레이어 자신
                if (hits[i].distance < best) { best = hits[i].distance; ground = hits[i].collider; }
            }
            return ground != null && ground.GetComponentInParent<PushableBlock>() == null;
        }
    }
}
