using UnityEngine;

namespace BelowTheFlame.Fire
{
    public enum FlameMode { Low = 0, Mid = 1, High = 2 }

    /// <summary>
    /// 불 자원 수치. 원본 기획서 v0.3 SYS-01/02 값이 기본값이다.
    /// Create > BelowTheFlame > Fire Config 로 에셋을 만들어 FireController에 연결.
    /// </summary>
    [CreateAssetMenu(menuName = "BelowTheFlame/Fire Config", fileName = "FireConfig")]
    public class FireConfig : ScriptableObject
    {
        [Header("연료")]
        public float maxFuel = 100f;
        public float startFuel = 100f;
        [Tooltip("이 값 아래로 내려가면 연료바 점멸")]
        public float lowFuelThreshold = 20f;

        [Header("불 크기별 (Low, Mid, High)")]
        public float[] lightRadius = { 3f, 5f, 8f };
        public float[] fuelPerSecond = { 0.10f, 0.20f, 0.40f };
        [Tooltip("초안. D2에서 URP 어두운 환경(환경광 0.17)에 맞춰 조정")]
        public float[] lightIntensity = { 1.5f, 2.5f, 4.0f };
        [Tooltip("모드 전환 시 빛 보간 시간")]
        public float lightLerpTime = 0.3f;

        [Header("보급")]
        public int maxReserve = 2;
        public float reserveAmount = 35f;
        public float checkpointMinFuel = 50f;

        [Header("고대 화로 충전 (T50)")]
        [Tooltip("활성화된 화로 반경 안에서 초당 회복량. 화로가 여러 개 겹쳐도 한 번만 적용")]
        public float hearthRechargeRate = 20f;

        [Header("화염 충격")]
        public float attackRange = 3.5f;
        public float attackAngle = 70f;   // 전체 각
        public float attackCost = 12f;
        public float attackCooldown = 0.8f;

        public float RadiusOf(FlameMode m) => lightRadius[(int)m];
        public float RateOf(FlameMode m) => fuelPerSecond[(int)m];
        public float IntensityOf(FlameMode m) => lightIntensity[(int)m];
    }
}
