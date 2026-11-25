using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Player
{
    /// <summary>
    /// SYS-06 체력: 최대 3, 몬스터·함정 피해 1, 피격 후 무적 1.2초.
    /// 체크포인트에서 전부 회복, 0이면 게임오버.
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float invulnerableTime = 1.2f;

        public int Current { get; private set; }
        public int Max => maxHealth;
        public bool IsInvulnerable => GameManager.Instance != null && GameManager.Instance.GameTime < invulnerableUntil;

        private float invulnerableUntil;

        // 다른 컴포넌트가 Start 전에 읽어도 0이 아니도록 Awake에서 채우고, 이벤트는 구독이 끝난 Start에서 보낸다.
        private void Awake() => Current = maxHealth;

        private void Start() => GameEvents.RaiseHealthChanged(Current);

        /// <returns>실제로 피해를 입었으면 true</returns>
        public bool TakeDamage(int amount = 1)
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying || Current <= 0 || IsInvulnerable) return false;

            Current = Mathf.Max(0, Current - amount);
            invulnerableUntil = gm.GameTime + invulnerableTime;
            GameEvents.RaiseHealthChanged(Current);

            if (Current == 0) gm.GameOver();
            return true;
        }

        public void HealFull()
        {
            Current = maxHealth;
            invulnerableUntil = 0f;
            GameEvents.RaiseHealthChanged(Current);
        }
    }
}
