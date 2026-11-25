using UnityEngine;
using BelowTheFlame.Audio;

namespace BelowTheFlame.World
{
    /// <summary>
    /// 봉인문. PuzzleController.onSolved에 Open()을 연결한다. 열린 문은 사망 후에도 유지(복원 대상 아님).
    /// 열릴 때 NavMeshObstacle(Carve)을 끄면 몬스터 경로도 열린다.
    /// </summary>
    public class Door : MonoBehaviour
    {
        [SerializeField] private Transform panel;
        [SerializeField] private Vector3 openOffset = new Vector3(0f, -3f, 0f);
        [SerializeField] private float openTime = 1.2f;
        [SerializeField] private Collider blocker;

        public bool IsOpen { get; private set; }

        private Vector3 closedPos;
        private float t = 1f;

        private void Awake()
        {
            if (panel == null) panel = transform;
            closedPos = panel.localPosition;
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            t = 0f;
            Sfx.Play(SfxId.DoorOpen);
            if (blocker != null) blocker.enabled = false;
            var obstacle = GetComponentInChildren<UnityEngine.AI.NavMeshObstacle>();
            if (obstacle != null) obstacle.enabled = false;
        }

        private void Update()
        {
            if (t >= 1f) return;
            t += Time.deltaTime / openTime;
            panel.localPosition = Vector3.Lerp(closedPos, closedPos + openOffset, Mathf.SmoothStep(0f, 1f, t));
        }
    }
}
