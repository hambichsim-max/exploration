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
        // 잡은 동안 바닥 마찰 때문에 블록이 플레이어보다 느려져(2.0 → 1.76 m/s) 간격이 벌어지므로
        // 잡은 동안만 마찰 0 재질로 바꾼다. 놓으면 원래 재질로 돌아가 제자리에 선다.
        private static PhysicsMaterial frictionless;

        private Rigidbody rb;
        private Collider col;
        private PhysicsMaterial originalMaterial;
        private Vector3 targetVelocity;
        private bool grabbed;
        private Vector3 startPos;
        private Quaternion startRot;

        public bool IsGrabbed => grabbed;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            startPos = transform.position;
            startRot = transform.rotation;
            if (col != null) originalMaterial = col.sharedMaterial;
            if (frictionless == null)
            {
                frictionless = new PhysicsMaterial("PushableBlock_Grabbed")
                {
                    dynamicFriction = 0f,
                    staticFriction = 0f,
                    frictionCombine = PhysicsMaterialCombine.Minimum
                };
            }
        }

        public void Grab()
        {
            grabbed = true;
            targetVelocity = Vector3.zero;
            if (col != null) col.sharedMaterial = frictionless;
        }

        public void Release()
        {
            grabbed = false;
            targetVelocity = Vector3.zero;
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            if (col != null) col.sharedMaterial = originalMaterial;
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
            if (col != null) col.sharedMaterial = originalMaterial;
            rb.linearVelocity = Vector3.zero;
            rb.position = startPos;
            rb.rotation = startRot;
            transform.SetPositionAndRotation(startPos, startRot);
        }
    }
}
