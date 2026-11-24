using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Puzzle
{
    /// <summary>
    /// PZ-01 돌 블록. Rigidbody + BoxCollider.
    /// 잡고 있는 동안 FixedUpdate에서 수평 목표 속도만 제어(회전·튕김 제한), 놓으면 일반 물리.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PushableBlock : MonoBehaviour
    {
        private Rigidbody rb;
        private Vector3 targetVelocity;
        private bool grabbed;
        private Vector3 startPos;
        private Quaternion startRot;

        public bool IsGrabbed => grabbed;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            startPos = transform.position;
            startRot = transform.rotation;
        }

        public void Grab() { grabbed = true; targetVelocity = Vector3.zero; }

        public void Release()
        {
            grabbed = false;
            targetVelocity = Vector3.zero;
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }

        public void SetTargetVelocity(Vector3 planar) => targetVelocity = new Vector3(planar.x, 0f, planar.z);

        private void FixedUpdate()
        {
            var gm = GameManager.Instance;
            bool playing = gm != null && gm.IsPlaying;
            if (rb.isKinematic == playing) rb.isKinematic = !playing; // 일시정지 중 정지
            if (!playing || !grabbed) return;

            Vector3 v = rb.linearVelocity;
            rb.linearVelocity = new Vector3(targetVelocity.x, v.y, targetVelocity.z);
        }

        /// <summary>퍼즐 미해결 상태로 체크포인트 복원 시 PressurePlate가 호출해 원위치시킨다.</summary>
        public void ResetToStart()
        {
            grabbed = false;
            rb.linearVelocity = Vector3.zero;
            rb.position = startPos;
            rb.rotation = startRot;
            transform.SetPositionAndRotation(startPos, startRot);
        }
    }
}
