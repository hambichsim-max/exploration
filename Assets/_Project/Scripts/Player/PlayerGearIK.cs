using UnityEngine;

namespace BelowTheFlame.Player
{
    /// <summary>
    /// PlayerGearRig 연출용 Humanoid IK (표현 전용). Animator가 붙은 모델 오브젝트에 PlayerGearRig가 런타임에 붙인다.
    ///  - Crouch(0~1): 발을 그 자리에 고정하고 몸을 낮추고 앞으로 숙인다 (무릎이 굽는다)
    ///  - Hand*: 오른손을 목표 위치·회전으로 뻗는다
    ///  - Look*: 고개를 목표 쪽으로
    /// 컨트롤러 레이어 0에 IK Pass가 켜져 있어야 OnAnimatorIK가 불린다. 값이 모두 0이면 아무것도 바꾸지 않는다.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class PlayerGearIK : MonoBehaviour
    {
        [Range(0f, 1f)] public float Crouch;
        [Tooltip("다 숙였을 때 엉덩이가 내려가는 비율 (엉덩이 높이 대비)")]
        public float CrouchDepth = 0.42f;
        [Tooltip("다 숙였을 때 상체를 앞으로 기울이는 각도")]
        public float Lean = 28f;

        [Range(0f, 1f)] public float HandWeight;
        [Range(0f, 1f)] public float HandRotWeight;
        public Vector3 HandPos;
        public Quaternion HandRot = Quaternion.identity;

        [Range(0f, 1f)] public float LookWeight;
        public Vector3 LookPos;

        private Animator animator;
        private bool feetPinned;
        private Vector3 lFoot, rFoot;
        private Quaternion lFootRot, rFootRot;
        private float hipHeight;

        private void Awake() => animator = GetComponent<Animator>();

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || animator == null) return;

            if (Crouch > 0.001f)
            {
                if (!feetPinned) PinFeet();
                Pin(AvatarIKGoal.LeftFoot, lFoot, lFootRot);
                Pin(AvatarIKGoal.RightFoot, rFoot, rFootRot);
                float k = Crouch;
                animator.bodyPosition += Vector3.down * (hipHeight * CrouchDepth * k);
                Vector3 side = Vector3.Cross(Vector3.up, Flat(transform.forward)).normalized;
                if (side.sqrMagnitude > 0.01f)
                    animator.bodyRotation = Quaternion.AngleAxis(Lean * k, side) * animator.bodyRotation;
            }
            else
            {
                feetPinned = false;
                animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0f);
                animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0f);
                animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, 0f);
                animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, 0f);
            }

            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, HandWeight);
            animator.SetIKRotationWeight(AvatarIKGoal.RightHand, HandRotWeight);
            if (HandWeight > 0f) animator.SetIKPosition(AvatarIKGoal.RightHand, HandPos);
            if (HandRotWeight > 0f) animator.SetIKRotation(AvatarIKGoal.RightHand, HandRot);

            animator.SetLookAtWeight(LookWeight, 0.25f, 0.7f, 0f, 0.5f);
            if (LookWeight > 0f) animator.SetLookAtPosition(LookPos);
        }

        public void Clear()
        {
            Crouch = HandWeight = HandRotWeight = LookWeight = 0f;
        }

        // 숙이기 시작할 때의 발 위치를 고정점으로 잡는다
        private void PinFeet()
        {
            var lf = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rf = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (lf == null || rf == null || hips == null) return;
            lFoot = lf.position; rFoot = rf.position;
            lFootRot = lf.rotation; rFootRot = rf.rotation;
            hipHeight = Mathf.Max(0.05f, hips.position.y - Mathf.Min(lFoot.y, rFoot.y));
            feetPinned = true;
        }

        private void Pin(AvatarIKGoal goal, Vector3 pos, Quaternion rot)
        {
            if (!feetPinned) return;
            // 위치만 고정한다 (뼈 회전과 IK 목표 회전은 기준이 달라 발이 비틀릴 수 있다)
            animator.SetIKPositionWeight(goal, 1f);
            animator.SetIKPosition(goal, pos);
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
