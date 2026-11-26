using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// 구역 입구 표시. 들어오면 HUD에 구역 이름을 띄운다 (회상 컷 StoryTrigger도 여기에 붙는다).
    /// T52: 예전 재점화 지점(Checkpoint)의 체크포인트 저장·체력·연료 회복은 고대 화로(MainHearth)로 옮겼다.
    /// (스크립트 GUID는 예전 Checkpoint와 같다)
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ZoneEntry : MonoBehaviour
    {
        [SerializeField] private string zoneName = "입구";

        public string ZoneName => zoneName;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;
            GameEvents.RaiseZoneEntered(zoneName);
        }
    }
}
