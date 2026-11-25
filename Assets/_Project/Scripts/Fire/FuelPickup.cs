using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Fire
{
    /// <summary>
    /// 연료 보급품. 닿으면 ReserveFuel +1 (최대 2개). 가득 차 있으면 줍지 않는다.
    /// 콜라이더는 Trigger.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class FuelPickup : MonoBehaviour
    {
        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying || gm.Fire == null) return;
            if (gm.Fire.AddReserve()) gameObject.SetActive(false);
        }
    }
}
