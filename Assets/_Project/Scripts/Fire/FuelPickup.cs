using System.Collections.Generic;
using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Fire
{
    /// <summary>
    /// 연료 보급품. 닿으면 ReserveFuel +1 (최대 2개). 가득 차 있으면 줍지 않는다.
    /// 콜라이더는 Trigger.
    /// 사망 후 체크포인트에서 재시작하면, 마지막 체크포인트 이후에 주운 보급품만 다시 생긴다.
    /// 체크포인트 전에 주운 것은 주운 상태로 남는다.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class FuelPickup : MonoBehaviour
    {
        // 마지막 체크포인트 이후 주운 보급품 (비활성이라 FindObjectsByType에 잡히지 않으므로 직접 둔다)
        private static readonly List<FuelPickup> takenSinceCheckpoint = new List<FuelPickup>();

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnDestroy() => takenSinceCheckpoint.Remove(this);

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying || gm.Fire == null) return;
            if (!gm.Fire.AddReserve()) return;
            gameObject.SetActive(false);
            takenSinceCheckpoint.Add(this);
        }

        /// <summary>체크포인트 저장 시 호출. 지금까지 주운 보급품은 확정(재시작해도 다시 생기지 않음).</summary>
        public static void CommitTaken() => takenSinceCheckpoint.Clear();

        /// <summary>체크포인트 재시작 시 호출. 마지막 체크포인트 이후 주운 보급품만 다시 활성화한다.</summary>
        public static void RespawnSinceCheckpoint()
        {
            foreach (var p in takenSinceCheckpoint)
                if (p != null) p.gameObject.SetActive(true);
            takenSinceCheckpoint.Clear();
        }
    }
}
