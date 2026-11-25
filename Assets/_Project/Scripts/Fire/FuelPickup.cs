using System.Collections.Generic;
using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Fire
{
    /// <summary>
    /// 연료 보급품. 닿으면 ReserveFuel +1 (최대 2개). 가득 차 있으면 줍지 않는다.
    /// 콜라이더는 Trigger.
    /// 사망 후 재시작하면 주웠던 보급품이 모두 제자리에 다시 생긴다 (RespawnAll).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class FuelPickup : MonoBehaviour
    {
        // 주운 보급품은 비활성이라 FindObjectsByType에 잡히지 않으므로 직접 목록을 둔다.
        private static readonly List<FuelPickup> all = new List<FuelPickup>();

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void Awake() => all.Add(this);

        private void OnDestroy() => all.Remove(this);

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying || gm.Fire == null) return;
            if (gm.Fire.AddReserve()) gameObject.SetActive(false);
        }

        /// <summary>체크포인트 재시작 시 호출. 주웠던 보급품을 모두 다시 활성화한다.</summary>
        public static void RespawnAll()
        {
            foreach (var p in all)
                if (p != null) p.gameObject.SetActive(true);
        }
    }
}
