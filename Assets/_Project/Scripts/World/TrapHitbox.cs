using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// 함정의 피해 판정용 Trigger. 가시 메쉬나 진자 추에 붙인다.
    /// 무적 시간(1.2초)은 PlayerHealth가 처리하므로 머무는 동안 계속 호출해도 된다.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class TrapHitbox : MonoBehaviour
    {
        [SerializeField] private TrapController trap;
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockback = 0f;  // 진자는 2 정도 (초안)

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerStay(Collider other)
        {
            if (trap == null || !trap.IsDangerous || !other.CompareTag("Player")) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.PlayerHealth == null) return;
            if (gm.PlayerHealth.TakeDamage(damage) && knockback > 0f)
            {
                var cc = other.GetComponent<CharacterController>();
                Vector3 dir = other.transform.position - transform.position; dir.y = 0f;
                if (cc != null && dir.sqrMagnitude > 0.001f) cc.Move(dir.normalized * knockback);
            }
        }
    }
}
