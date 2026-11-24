using BelowTheFlame.Core;
using BelowTheFlame.Player;
using UnityEngine;

namespace BelowTheFlame.Fire
{
    /// <summary>화염 충격을 받는 대상 (몬스터, 화로).</summary>
    public interface IFlameTarget
    {
        void OnFlameHit(Vector3 hitDirection);
    }

    /// <summary>
    /// SYS-01 화염 충격: 전방 부채꼴 3.5m / 70° / 연료 12 / 쿨타임 0.8초.
    /// OverlapSphere로 후보 → 내적으로 각도 → 장애물 Raycast로 벽 너머 제외.
    /// 틱: Player 그룹.
    /// </summary>
    public class FireAttack : MonoBehaviour, ITickable
    {
        [SerializeField] private FireController fire;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerInteraction interaction;
        [SerializeField] private Transform origin;          // 횃불 끝 또는 가슴 높이
        [SerializeField] private LayerMask targetMask = ~0;
        [SerializeField] private LayerMask obstacleMask;    // 벽 레이어
        [SerializeField] private ParticleSystem attackVfx;

        private float cooldown;
        private readonly Collider[] hits = new Collider[16];

        private void OnEnable() => GameManager.Register(TickGroup.Player, this);
        private void OnDisable() => GameManager.Unregister(TickGroup.Player, this);

        public void Tick(TickGroup group, float dt)
        {
            if (cooldown > 0f) cooldown -= dt;
            if (!input.AttackPressed || cooldown > 0f) return;
            if (interaction != null && interaction.IsHoldingBlock) return;

            var cfg = fire.Config;
            if (!fire.TrySpend(cfg.attackCost)) return; // 꺼짐 또는 연료 부족

            cooldown = cfg.attackCooldown;
            if (attackVfx != null) attackVfx.Play();
            Fire(cfg);
        }

        private void Fire(FireConfig cfg)
        {
            Vector3 o = origin != null ? origin.position : transform.position + Vector3.up;
            Vector3 fwd = transform.forward;
            float cosHalf = Mathf.Cos(cfg.attackAngle * 0.5f * Mathf.Deg2Rad);

            int n = Physics.OverlapSphereNonAlloc(o, cfg.attackRange, hits, targetMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var target = hits[i].GetComponentInParent<IFlameTarget>();
                if (target == null) continue;

                Vector3 p = hits[i].bounds.center;
                Vector3 to = p - o;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                if (flat.sqrMagnitude < 0.0001f) continue;
                if (Vector3.Dot(fwd, flat.normalized) < cosHalf) continue;

                // 벽 너머 대상 제외 (검증 기준: 벽 너머의 몬스터가 맞지 않음)
                if (Physics.Raycast(o, to.normalized, to.magnitude, obstacleMask, QueryTriggerInteraction.Ignore)) continue;

                target.OnFlameHit(flat.normalized);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (fire == null || fire.Config == null) return;
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
            Gizmos.DrawWireSphere(origin != null ? origin.position : transform.position, fire.Config.attackRange);
        }
    }
}
