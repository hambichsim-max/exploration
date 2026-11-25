using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Dev
{
    /// <summary>
    /// 테스트 씬 전용: 플레이어가 머무는 동안 계속 피해를 준다.
    /// 무적 1.2초는 PlayerHealth가 처리하므로 1.2초마다 1씩 깎인다.
    /// 함정(D8)·몬스터(D5)가 생기기 전 체력 확인용.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class DamageZone : MonoBehaviour
    {
        [SerializeField] private int damage = 1;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerStay(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.PlayerHealth == null) return;
            gm.PlayerHealth.TakeDamage(damage);
        }
    }
}
