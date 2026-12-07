using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// 이야기 중간 체크포인트. UnityEvent에서 Save()를 부르면 여기서 다시 시작하게 된다
    /// (예: S8 하역 레버 → 경보가 울리고 처형자에게 쫓기기 시작하는 순간).
    /// atPlayer를 켜면 부른 순간 플레이어가 서 있는 자리·방향을 저장한다.
    /// 한 번만 저장한다 (이미 지난 체크포인트로 되돌아가지 않게).
    /// </summary>
    public class CheckpointPoint : MonoBehaviour
    {
        [SerializeField] private string checkpointId = "S8_ALARM";
        [Tooltip("켜면 Save() 순간의 플레이어 위치·방향을 부활 지점으로 쓴다. 끄면 이 오브젝트 위치")]
        [SerializeField] private bool atPlayer = true;

        public bool Saved { get; private set; }

        public void Save()
        {
            var gm = GameManager.Instance;
            if (Saved || gm == null) return;
            Saved = true;
            if (atPlayer && gm.Player != null)
            {
                var p = gm.Player.transform;
                transform.SetPositionAndRotation(p.position, Quaternion.Euler(0f, p.eulerAngles.y, 0f));
            }
            gm.SetRespawn(transform, checkpointId);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Saved ? Color.gray : new Color(0.3f, 1f, 0.5f, 0.8f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.5f);
            Gizmos.DrawLine(transform.position + Vector3.up, transform.position + Vector3.up + transform.forward);
        }
    }
}
