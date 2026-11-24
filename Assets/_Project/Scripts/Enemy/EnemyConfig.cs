using UnityEngine;

namespace BelowTheFlame.Enemy
{
    public enum LightReaction
    {
        /// <summary>그림자 수호자: 강불 4m 이내에서 경계·접근 지연</summary>
        RepelledByHighFlame,
        /// <summary>불꽃 추적자: 불 크기에 따라 빛 탐지 거리 증가</summary>
        AttractedByLight
    }

    /// <summary>
    /// 몬스터별 수치 (SYS-03). 같은 EnemyController에 Config만 바꿔 2종을 만든다.
    /// 에셋 2개: ShadowGuardian, FlameStalker.
    /// </summary>
    [CreateAssetMenu(menuName = "BelowTheFlame/Enemy Config", fileName = "EnemyConfig")]
    public class EnemyConfig : ScriptableObject
    {
        public string displayName = "그림자 수호자";
        public LightReaction lightReaction = LightReaction.RepelledByHighFlame;

        [Header("이동")]
        public float moveSpeed = 2f;            // 수호자 2 / 추적자 2.7

        [Header("탐지")]
        [Tooltip("불과 무관한 기본 탐지 거리. 수호자 5 / 추적자(근접) 3")]
        public float baseDetectRange = 5f;
        [Tooltip("추적자 빛 탐지 (Low, Mid, High). 수호자는 사용 안 함")]
        public float[] lightDetectRange = { 2f, 5f, 8f };
        [Tooltip("수호자: 이 거리 안에서 강불이면 접근 지연")]
        public float highFlameRepelRange = 4f;
        public float senseInterval = 0.2f;

        [Header("불이 꺼졌을 때 (두 몬스터 공통)")]
        public float darkDetectRange = 8f;
        public float darkChaseSpeedMultiplier = 1.2f;

        [Header("공격")]
        public float attackRange = 1.5f;        // 수호자 1.5 / 추적자 1.2
        public int damage = 1;
        [Tooltip("초안: 공격 예비 동작 시간")]
        public float attackWindup = 0.4f;
        [Tooltip("초안: 공격 후 다음 공격까지")]
        public float attackCooldown = 1.2f;

        [Header("상태 시간")]
        [Tooltip("초안: Alert에서 탐지가 이 시간 유지되면 Chase")]
        public float alertDuration = 0.5f;
        [Tooltip("초안: Chase 중 이 시간 동안 못 보면 Return")]
        public float loseTargetTime = 3f;
        public float stunDuration = 0.7f;
        [Tooltip("넉백 거리(대상별 설정)")]
        public float knockbackDistance = 1.5f;
    }
}
