using BelowTheFlame.Fire;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// 이 Trigger 콜라이더 안에서는 불꽃 게이지(연료)가 줄지 않는다. 시간 소모·공격 비용 모두.
    /// 예: 마리 섬 (망치로 출수구 장치를 내려치는 동안 게이지 걱정 없이).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class FuelFreeZone : MonoBehaviour
    {
        private FireController inside;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            var fire = other.GetComponentInParent<FireController>();
            if (fire == null) return;
            inside = fire;
            fire.SetFuelFreeSource(this, true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            var fire = other.GetComponentInParent<FireController>();
            if (fire == null) return;
            fire.SetFuelFreeSource(this, false);
            if (fire == inside) inside = null;
        }

        private void OnDisable()
        {
            if (inside != null) inside.SetFuelFreeSource(this, false);
            inside = null;
        }
    }
}
