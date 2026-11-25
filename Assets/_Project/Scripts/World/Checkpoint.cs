using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// 재점화 지점 = 체크포인트. 주요 구역마다 1개 + 화로 퍼즐 근처.
    /// 들어오면: 체크포인트 저장, 체력 전부 회복, 연료를 50까지 회복(횟수 제한 없음), 꺼진 불 재점화.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private string zoneName = "입구";
        [SerializeField] private GameObject litVisual;   // 사용하면 켜지는 불꽃

        public Transform SpawnPoint => spawnPoint != null ? spawnPoint : transform;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void Awake()
        {
            if (litVisual != null) litVisual.SetActive(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;

            gm.SetCheckpoint(this);
            if (gm.PlayerHealth != null) gm.PlayerHealth.HealFull();
            if (gm.Fire != null && gm.Fire.Config != null) gm.Fire.EnsureMinimumFuel(gm.Fire.Config.checkpointMinFuel);
            if (litVisual != null) litVisual.SetActive(true);
            GameEvents.RaiseZoneEntered(zoneName);
        }
    }
}
