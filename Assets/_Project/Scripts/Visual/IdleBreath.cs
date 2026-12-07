using BelowTheFlame.Core;
using BelowTheFlame.Player;
using UnityEngine;

namespace BelowTheFlame.Visual
{
    /// <summary>
    /// 표현 전용 대기 움직임 (T76): 가만히 서 있을 때 숨쉬기·머리 흔들림·팔 살짝 움직임.
    /// Mixamo 뼈대(mixamorig:Spine1·Spine2·Neck·Head·Shoulder·Arm)를 이름으로 찾아 아주 작게 돌린다.
    ///  - Animator가 있으면 애니메이션 위에 더한다 (LateUpdate). 주인공은 걷거나 밀거나 공중에 있으면 서서히 꺼진다.
    ///  - Animator가 없으면(정지 모델 NPC) 원래 자세를 기준으로 돌린다.
    ///  - 뼈대가 없으면(임시 캡슐) 몸 전체를 살짝 부풀렸다 줄인다.
    /// 일시정지·게임오버 동안은 멈춘다. 게임 규칙에는 관여하지 않는다.
    /// </summary>
    public class IdleBreath : MonoBehaviour
    {
        [Tooltip("움직임 크기 배율 (0이면 끔)")]
        [SerializeField, Range(0f, 3f)] private float strength = 1f;
        [Tooltip("숨 한 번 걸리는 시간 (초)")]
        [SerializeField] private float breathPeriod = 3.6f;
        [SerializeField] private float spineDeg = 1.2f;
        [SerializeField] private float chestDeg = 1.8f;
        [SerializeField] private float shoulderDeg = 1.5f;
        [SerializeField] private float headDeg = 2.5f;
        [SerializeField] private float armDeg = 2f;
        [Tooltip("뼈대 없는 모델의 숨쉬기 크기 (세로 비율)")]
        [SerializeField] private float scaleBreath = 0.015f;

        private Animator animator;
        private PlayerController player;
        private Transform spine, chest, neck, head, lShoulder, rShoulder, lArm, rArm;
        private Quaternion[] rest;
        private Quaternion[] lastBasis;
        private Quaternion?[] lastSet;
        private Transform[] bones;
        private Vector3 restScale;
        private float seed, weight = 1f;

        /// <summary>지금 적용 중인 세기 0~1 (테스트·디버그용).</summary>
        public float Weight => weight;
        public bool HasBones => spine != null || chest != null || head != null;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            player = GetComponentInParent<PlayerController>();
            seed = Random.value * 100f;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.EndsWith(":Spine1")) spine = t;
                else if (n.EndsWith(":Spine2")) chest = t;
                else if (n.EndsWith(":Neck")) neck = t;
                else if (n.EndsWith(":Head")) head = t;
                else if (n.EndsWith(":LeftShoulder")) lShoulder = t;
                else if (n.EndsWith(":RightShoulder")) rShoulder = t;
                else if (n.EndsWith(":LeftArm")) lArm = t;
                else if (n.EndsWith(":RightArm")) rArm = t;
            }
            bones = new[] { spine, chest, neck, head, lShoulder, rShoulder, lArm, rArm };
            rest = new Quaternion[bones.Length];
            lastBasis = new Quaternion[bones.Length];
            lastSet = new Quaternion?[bones.Length];
            for (int i = 0; i < bones.Length; i++) if (bones[i] != null) rest[i] = bones[i].localRotation;
            restScale = transform.localScale;
        }

        private void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm != null && (gm.State == GameState.Paused || gm.State == GameState.GameOver)) return;

            float target = strength;
            if (player != null)
            {
                bool still = player.PlanarVelocity.sqrMagnitude < 0.01f && player.PushingBlock == null && player.IsGrounded;
                if (!still) target = 0f;
            }
            weight = Mathf.MoveTowards(weight, target, Time.deltaTime * 2f);

            float t = Time.time + seed;
            float breath = Mathf.Sin(t * Mathf.PI * 2f / Mathf.Max(0.5f, breathPeriod));          // -1~1
            float sway = Mathf.PerlinNoise(seed, t * 0.25f) * 2f - 1f;                             // 느린 머리 흔들림
            float nod = Mathf.PerlinNoise(t * 0.3f, seed) * 2f - 1f;
            float w = weight;

            if (!HasBones)
            {
                float k = 1f + breath * scaleBreath * w;
                transform.localScale = new Vector3(restScale.x * (2f - k), restScale.y * k, restScale.z * (2f - k));
                return;
            }

            Apply(0, Quaternion.Euler(-breath * spineDeg * w, 0f, 0f));
            Apply(1, Quaternion.Euler(-breath * chestDeg * w, 0f, 0f));
            Apply(2, Quaternion.Euler(nod * headDeg * 0.4f * w, sway * headDeg * 0.5f * w, 0f));
            Apply(3, Quaternion.Euler(nod * headDeg * 0.6f * w, sway * headDeg * w, sway * headDeg * 0.3f * w));
            Apply(4, Quaternion.Euler(0f, 0f, breath * shoulderDeg * w));
            Apply(5, Quaternion.Euler(0f, 0f, -breath * shoulderDeg * w));
            Apply(6, Quaternion.Euler(0f, 0f, (breath * 0.5f + sway * 0.5f) * armDeg * w));
            Apply(7, Quaternion.Euler(0f, 0f, -(breath * 0.5f - sway * 0.5f) * armDeg * w));
        }

        private void Apply(int i, Quaternion offset)
        {
            var b = bones[i];
            if (b == null) return;
            // Animator가 있으면 이번 프레임 애니메이션 자세 위에, 없으면 원래 자세 위에 더한다
            Quaternion basis = rest[i];
            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                // 애니메이션이 이 뼈를 안 움직이면 지난 프레임에 더한 값이 그대로 남아 있다 → 지난 기준을 다시 쓴다 (누적되어 팔이 돌아가던 문제)
                basis = lastSet[i].HasValue && b.localRotation == lastSet[i].Value ? lastBasis[i] : b.localRotation;
            }
            lastBasis[i] = basis;
            b.localRotation = basis * offset;
            lastSet[i] = b.localRotation;
        }
    }
}
