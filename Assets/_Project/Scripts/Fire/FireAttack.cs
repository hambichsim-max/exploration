using System.Collections.Generic;
using BelowTheFlame.Audio;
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
    /// 판정 기준점은 플레이어 가슴(캡슐 안)이다. 횃불 끝은 벽에 붙으면 벽 안에 들어가
    /// Raycast가 그 벽을 못 보므로 판정에 쓰지 않고 VFX 위치로만 쓴다.
    /// 틱: Player 그룹.
    /// </summary>
    public class FireAttack : MonoBehaviour, ITickable
    {
        [SerializeField] private FireController fire;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerInteraction interaction;
        [SerializeField] private Transform origin;          // 횃불 끝 (VFX 위치)
        [SerializeField] private float chestHeight = 0.5f;  // 판정 기준점: 플레이어 중심 + 이 높이
        [SerializeField] private LayerMask targetMask = ~0;
        [SerializeField] private LayerMask obstacleMask;    // 벽 레이어
        [SerializeField] private ParticleSystem attackVfx;

        private float cooldown;
        private readonly Collider[] hits = new Collider[32];
        private readonly HashSet<IFlameTarget> hitThisAttack = new HashSet<IFlameTarget>();

        public float Cooldown => Mathf.Max(0f, cooldown);
        public Vector3 SenseOrigin => transform.position + Vector3.up * chestHeight;

        private void Awake()
        {
            if (fire == null) fire = GetComponent<FireController>();
            if (input == null) input = GetComponent<PlayerInputReader>();
            if (interaction == null) interaction = GetComponent<PlayerInteraction>();
        }

        private void OnEnable() => GameManager.Register(TickGroup.Player, this);
        private void OnDisable() => GameManager.Unregister(TickGroup.Player, this);

        public void Tick(TickGroup group, float dt)
        {
            if (cooldown > 0f) cooldown -= dt;
            if (input == null || !input.AttackPressed) return;
            TryAttack();
        }

        /// <summary>쿨타임·연료 조건을 확인하고 화염 충격을 낸다. 실제로 발동했으면 맞힌 대상 수, 아니면 -1.</summary>
        public int TryAttack()
        {
            if (fire == null || fire.Config == null || cooldown > 0f) return -1;
            if (interaction != null && interaction.IsHoldingBlock) return -1;

            var cfg = fire.Config;
            if (!fire.TrySpend(cfg.attackCost)) return -1; // 꺼짐 또는 연료 부족

            cooldown = cfg.attackCooldown;
            if (attackVfx != null) attackVfx.Play();
            Sfx.Play(SfxId.FlameShock);
            Vector3 fxFrom = origin != null ? origin.position : SenseOrigin;
            Vector3 fxDir = transform.forward; fxDir.y = 0f;
            GameEvents.RaiseFlameShockFired(fxFrom, fxDir.normalized);
            return Fire(cfg);
        }

        private int Fire(FireConfig cfg)
        {
            Vector3 o = SenseOrigin;
            Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
            float cosHalf = Mathf.Cos(cfg.attackAngle * 0.5f * Mathf.Deg2Rad);

            hitThisAttack.Clear();
            int n = Physics.OverlapSphereNonAlloc(o, cfg.attackRange, hits, targetMask, QueryTriggerInteraction.Collide);
            // 가까운 대상부터 처리한다. OverlapSphere 결과 순서는 정해져 있지 않아서,
            // 화로 두 개가 한 번에 맞으면 점화 순서(=퍼즐 성공/실패)가 매번 달라질 수 있다.
            SortByDistance(n, o);
            for (int i = 0; i < n; i++)
            {
                var target = hits[i].GetComponentInParent<IFlameTarget>();
                if (target == null || hitThisAttack.Contains(target)) continue;

                // 각도·벽 판정은 콜라이더에서 기준점에 가장 가까운 점으로 (큰 대상도 가장자리에 닿으면 맞음)
                var col = hits[i];
                bool concaveMesh = col is MeshCollider mc && !mc.convex;  // ClosestPoint 미지원
                Vector3 p = concaveMesh ? col.bounds.ClosestPoint(o) : col.ClosestPoint(o);
                if ((p - o).sqrMagnitude < 0.0001f) p = hits[i].bounds.center;
                Vector3 to = p - o;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                if (flat.sqrMagnitude < 0.0001f) continue;
                if (Vector3.Dot(fwd, flat.normalized) < cosHalf) continue;

                // 벽 너머 대상 제외 (검증 기준: 벽 너머의 몬스터가 맞지 않음)
                if (Physics.Raycast(o, to.normalized, to.magnitude, obstacleMask, QueryTriggerInteraction.Ignore)) continue;

                hitThisAttack.Add(target);
                target.OnFlameHit(flat.normalized);
            }
            return hitThisAttack.Count;
        }

        // 할당 없는 삽입 정렬 (n ≤ 32). 바닥·벽(볼록하지 않은 MeshCollider 포함)도 섞여 있으므로
        // Collider.ClosestPoint 대신 bounds 기준으로 거리를 잰다.
        private void SortByDistance(int n, Vector3 o)
        {
            for (int i = 1; i < n; i++)
            {
                var c = hits[i];
                float d = c.bounds.SqrDistance(o);
                int j = i - 1;
                while (j >= 0 && hits[j].bounds.SqrDistance(o) > d) { hits[j + 1] = hits[j]; j--; }
                hits[j + 1] = c;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (fire == null || fire.Config == null) return;
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
            Gizmos.DrawWireSphere(SenseOrigin, fire.Config.attackRange);
        }
    }
}
