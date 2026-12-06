using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// S7 자동 하역 플랫폼. 화물을 실은 판이 출발점 ↔ 도착점을 일정 간격으로 오간다.
    /// 플레이어가 타지 않는 "보여주기용" (S9 탈출 복선). 자식으로 둔 화물도 같이 움직인다.
    /// </summary>
    public class CargoShuttle : MonoBehaviour
    {
        [Tooltip("도착점 (월드). 출발점은 시작할 때의 위치")]
        [SerializeField] private Vector3 destination;
        [SerializeField, Min(0.1f)] private float travelTime = 8f;
        [Tooltip("양 끝에서 멈춰 있는 시간 (초)")]
        [SerializeField, Min(0f)] private float waitTime = 3f;
        [Tooltip("HoldAtDestination 뒤 도착점으로 가는 속도 (m/s). 0이면 평소 속도 (거리 ÷ travelTime)")]
        [SerializeField, Min(0f)] private float holdSpeed;

        private Vector3 start;
        private float t;
        private bool hold;

        /// <summary>S9 탈출: 도착점(선착장 아래)으로 가서 그대로 멈춰 기다린다.</summary>
        public void HoldAtDestination() => hold = true;

        private void Awake() => start = transform.position;

        private void Update()
        {
            if (hold)
            {
                float speed = holdSpeed > 0f ? holdSpeed : Vector3.Distance(start, destination) / travelTime;
                transform.position = Vector3.MoveTowards(transform.position, destination, speed * Time.deltaTime);
                return;
            }
            t += Time.deltaTime;
            float cycle = 2f * (travelTime + waitTime);
            float c = t % cycle;
            float k;
            if (c < waitTime) k = 0f;                                         // 출발점에서 대기
            else if (c < waitTime + travelTime) k = (c - waitTime) / travelTime;   // 가는 중
            else if (c < 2f * waitTime + travelTime) k = 1f;                  // 도착점에서 대기 (하역)
            else k = 1f - (c - 2f * waitTime - travelTime) / travelTime;     // 돌아오는 중
            transform.position = Vector3.Lerp(start, destination, Mathf.SmoothStep(0f, 1f, k));
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.7f, 0.2f, 0.8f);
            Vector3 a = Application.isPlaying ? start : transform.position;
            Gizmos.DrawLine(a, destination);
            Gizmos.DrawWireCube(destination, Vector3.one * 0.5f);
        }
    }
}
