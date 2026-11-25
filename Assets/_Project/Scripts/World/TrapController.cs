using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.World
{
    public enum TrapType { Spike, Pendulum }

    /// <summary>
    /// SYS-05 함정 2종. 피해 1, 피격 무적 1.2초(PlayerHealth), 자동 재작동.
    /// 가시: 감지 → 경고 0.6초 → 상승 → 복귀.
    /// 진자: GameTime 기준 주기 왕복 (일시정지 후에도 리듬 유지).
    /// 틱: World 그룹. 피해 판정은 hitbox(Trigger)에 붙인 TrapHitbox가 호출.
    /// </summary>
    public class TrapController : MonoBehaviour, ITickable, IResettable
    {
        [SerializeField] private TrapType type = TrapType.Spike;

        [Header("가시 발판")]
        [SerializeField] private Transform spikes;
        [SerializeField] private float warnTime = 0.6f;
        [SerializeField] private float raisedTime = 1.0f;   // 초안
        [SerializeField] private float rearmTime = 0.8f;    // 초안: 복귀 후 재작동 대기
        [SerializeField] private float spikeHeight = 0.6f;
        [SerializeField] private GameObject warningVisual;  // 바닥 발광 (경고 중 깜빡임)
        [SerializeField] private float warningBlinkHz = 8f;
        [SerializeField] private AudioSource warningSound;  // 기계음 (클립이 없으면 코드로 만든 비프)

        [Header("진자")]
        [SerializeField] private Transform pivot;
        [SerializeField] private float period = 3f;         // 초안: 왕복 주기
        [SerializeField] private float maxAngle = 60f;
        [SerializeField] private float phaseOffset = 0f;    // 여러 진자 엇갈리게

        private enum SpikePhase { Idle, Warning, Raised, Rearm }
        private SpikePhase phase;
        private float timer;
        private Vector3 spikesDown;

        private static AudioClip fallbackBeep;
        private float warnStartTime;

        /// <summary>지금 피해를 주는 상태인가 (가시 상승 중, 진자는 항상).</summary>
        public bool IsDangerous => type == TrapType.Pendulum || phase == SpikePhase.Raised;
        public bool IsWarning => phase == SpikePhase.Warning;
        public string SpikePhaseName => phase.ToString();

        private void Awake()
        {
            if (spikes != null) spikesDown = spikes.localPosition;
            if (warningSound != null && warningSound.clip == null) warningSound.clip = GetFallbackBeep();
            SetSpikePhase(SpikePhase.Idle);
        }

        /// <summary>사운드 에셋(T33)이 들어오기 전까지 쓸 기계음: 0.5초 동안 끊어지는 사각파 비프.</summary>
        private static AudioClip GetFallbackBeep()
        {
            if (fallbackBeep != null) return fallbackBeep;
            const int rate = 22050;
            int len = rate / 2;
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / rate;
                bool on = ((int)(t * 8f) % 2) == 0;                 // 8Hz로 끊김
                float square = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 880f * t));
                data[i] = on ? square * 0.25f : 0f;
            }
            fallbackBeep = AudioClip.Create("TrapWarningBeep", len, 1, rate, false);
            fallbackBeep.SetData(data, 0);
            return fallbackBeep;
        }

        private void OnEnable() => GameManager.Register(TickGroup.World, this);
        private void OnDisable() => GameManager.Unregister(TickGroup.World, this);

        public void Tick(TickGroup group, float dt)
        {
            if (type == TrapType.Pendulum) { PendulumTick(); return; }

            if (phase == SpikePhase.Idle) return;
            timer -= dt;
            if (timer > 0f) return;
            switch (phase)
            {
                case SpikePhase.Warning: SetSpikePhase(SpikePhase.Raised); break;
                case SpikePhase.Raised: SetSpikePhase(SpikePhase.Rearm); break;
                case SpikePhase.Rearm: SetSpikePhase(SpikePhase.Idle); break;
            }
        }

        private void PendulumTick()
        {
            if (pivot == null || GameManager.Instance == null) return;
            float t = GameManager.Instance.GameTime + phaseOffset;
            float angle = maxAngle * Mathf.Sin(2f * Mathf.PI * t / period);
            pivot.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <summary>현재 진자 각도(도). 테스트·디버그용.</summary>
        public float PendulumAngle => pivot != null ? Mathf.DeltaAngle(0f, pivot.localEulerAngles.z) : 0f;

        // 가시 발판 감지 Trigger (이 오브젝트의 Trigger 콜라이더).
        // Enter만 쓰면 복귀 후 발판 위에 계속 서 있을 때 다시 작동하지 않으므로 Stay로도 감지한다 (자동 재작동).
        private void OnTriggerEnter(Collider other) => TryArm(other);
        private void OnTriggerStay(Collider other) => TryArm(other);

        private void TryArm(Collider other)
        {
            if (type != TrapType.Spike || phase != SpikePhase.Idle) return;
            if (!other.CompareTag("Player")) return;
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
            SetSpikePhase(SpikePhase.Warning);
        }

        // 표현: 경고 중 바닥 발광 깜빡임 (Playing일 때만, GameTime 기준)
        private void LateUpdate()
        {
            if (warningVisual == null || phase != SpikePhase.Warning) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;
            bool on = ((int)((gm.GameTime - warnStartTime) * warningBlinkHz * 2f) % 2) == 0;
            if (warningVisual.activeSelf != on) warningVisual.SetActive(on);
        }

        private void SetSpikePhase(SpikePhase p)
        {
            phase = p;
            timer = p switch
            {
                SpikePhase.Warning => warnTime,
                SpikePhase.Raised => raisedTime,
                SpikePhase.Rearm => rearmTime,
                _ => 0f
            };
            if (warningVisual != null) warningVisual.SetActive(p == SpikePhase.Warning);
            if (p == SpikePhase.Warning)
            {
                warnStartTime = GameManager.Instance != null ? GameManager.Instance.GameTime : 0f;
                if (warningSound != null) warningSound.Play();
            }
            if (spikes != null)
                spikes.localPosition = spikesDown + (p == SpikePhase.Raised ? Vector3.up * spikeHeight : Vector3.zero);
        }

        public void ResetState()
        {
            SetSpikePhase(SpikePhase.Idle);
            PendulumTick();
        }
    }
}
