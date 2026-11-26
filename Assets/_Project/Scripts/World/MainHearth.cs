using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// 고대 화로 (메인 화로). 퍼즐 화로(Brazier)와 별개.
    /// T50: 활성화되어 있으면 반경 안의 플레이어 불꽃을 자동 충전한다 (연료는 FireController가 바꾼다).
    /// 틱: World 그룹.
    /// </summary>
    public class MainHearth : MonoBehaviour, ITickable
    {
        [SerializeField] private string hearthId = "HEARTH_00";
        [SerializeField] private string zoneId = "zone1";
        [Tooltip("충전 반경 (m, 수평 거리)")]
        [SerializeField] private float rechargeRadius = 4f;

        public string HearthId => hearthId;
        public string ZoneId => zoneId;
        public float RechargeRadius => rechargeRadius;
        public bool IsHearthActive { get; protected set; }
        public bool IsPlayerInRange { get; private set; }

        protected virtual void OnEnable() => GameManager.Register(TickGroup.World, this);

        protected virtual void OnDisable()
        {
            GameManager.Unregister(TickGroup.World, this);
            SetInRange(false);
        }

        public virtual void Tick(TickGroup group, float dt)
        {
            var gm = GameManager.Instance;
            bool inRange = false;
            if (IsHearthActive && gm != null && gm.Player != null)
            {
                Vector3 d = gm.Player.transform.position - transform.position; d.y = 0f;
                inRange = d.sqrMagnitude <= rechargeRadius * rechargeRadius;
            }
            SetInRange(inRange);
        }

        private void SetInRange(bool on)
        {
            if (IsPlayerInRange == on) return;
            IsPlayerInRange = on;
            var fire = GameManager.Instance != null ? GameManager.Instance.Fire : null;
            if (fire != null) fire.SetRechargeSource(this, on);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, rechargeRadius);
        }
    }
}
