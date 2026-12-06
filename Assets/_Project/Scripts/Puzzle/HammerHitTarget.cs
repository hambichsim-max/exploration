using BelowTheFlame.Core;
using BelowTheFlame.Fire;
using BelowTheFlame.Quest;
using UnityEngine;

namespace BelowTheFlame.Puzzle
{
    /// <summary>
    /// 망치(좌클릭 공격)로 내려쳐 돌리는 장치. hitsToTurn번 맞을 때마다 RotatingStone을 한 단계(90°) 돌린다.
    /// 중간 타격마다 회전자가 그만큼 비틀려 "조금씩 돌아가는" 게 보인다.
    /// 공격 판정은 FireAttack이 자식 콜라이더에서 GetComponentInParent&lt;IFlameTarget&gt;로 찾는다.
    /// QuestGate가 있으면 부탁을 받기 전에는 맞아도 돌지 않는다.
    /// </summary>
    [RequireComponent(typeof(RotatingStone))]
    public class HammerHitTarget : MonoBehaviour, IFlameTarget
    {
        [SerializeField, Min(1)] private int hitsToTurn = 2;
        [Tooltip("중간 타격 때 비틀리는 연출 시간(초)")]
        [SerializeField] private float nudgeTime = 0.15f;

        public int Hits { get; private set; }

        private RotatingStone stone;
        private Quaternion from, to;
        private float t = -1f;

        private void Awake() => stone = GetComponent<RotatingStone>();

        public void OnFlameHit(Vector3 hitDirection)
        {
            if (stone == null || !stone.CanAdvance || !QuestGate.Allows(this)) return;
            Hits++;
            if (Hits >= hitsToTurn)
            {
                Hits = 0;
                t = -1f;
                stone.Advance();
                return;
            }
            if (stone.Rotor == null) return;
            from = stone.Rotor.localRotation;
            to = Quaternion.Euler(0f, 0f, (stone.State + (float)Hits / hitsToTurn) * 90f);
            t = 0f;
        }

        private void LateUpdate()
        {
            if (t < 0f || stone == null || stone.Rotor == null) return;
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;
            t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.01f, nudgeTime));
            stone.Rotor.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            if (t >= 1f) t = -1f;
        }
    }
}
