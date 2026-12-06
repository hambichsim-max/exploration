using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Fire
{
    /// <summary>
    /// SYS-02 불 자원. Fuel / FlameMode / ReserveFuel 세 변수를 관리한다.
    /// Fuel_next = max(0, Fuel - r*dt - C)
    /// 틱: Fire 그룹. 조명 보간은 LateUpdate(표현).
    /// </summary>
    public class FireController : MonoBehaviour, ITickable
    {
        [SerializeField] private FireConfig config;
        [SerializeField] private Light torchLight;
        [SerializeField] private ParticleSystem flameParticles;

        public FireConfig Config => config;
        public float Fuel { get; private set; }
        public FlameMode Mode { get; private set; } = FlameMode.Mid;
        public int Reserve { get; private set; }
        public bool IsLit { get; private set; } = true;

        /// <summary>횃불 불꽃 위치 (소화 연기 등 연출용).</summary>
        public Vector3 TorchPosition => torchLight != null ? torchLight.transform.position : transform.position + Vector3.up;

        /// <summary>현재 시야 반경. 꺼져 있으면 0.</summary>
        public float LightRadius => IsLit ? config.RadiusOf(Mode) : 0f;

        [Header("불꽃 파티클 크기 배율 (Low, Mid, High)")]
        [SerializeField] private float[] particleScale = { 0.6f, 1f, 1.6f };

        private int lastReportedFuel = -1;
        private bool lowRaised;
        private float baseStartSize = 1f;
        private float baseEmission = 10f;

        private void Awake()
        {
            if (config == null)
            {
                Debug.LogError($"{name}: FireController에 FireConfig가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }
            Fuel = config.startFuel;

            if (flameParticles != null)
            {
                baseStartSize = flameParticles.main.startSizeMultiplier;
                baseEmission = flameParticles.emission.rateOverTimeMultiplier;
            }
        }

        private void OnEnable() => GameManager.Register(TickGroup.Fire, this);
        private void OnDisable() => GameManager.Unregister(TickGroup.Fire, this);

        private void Start()
        {
            ReportAll();
            if (torchLight != null)
            {
                torchLight.range = LightRadius;
                torchLight.intensity = IsLit ? config.IntensityOf(Mode) : 0f;
            }
            ApplyParticleScale();
        }

        public void Tick(TickGroup group, float dt)
        {
            if (rechargeSources.Count > 0)
            {
                // T50: 화로 반경 안(안전 구역)에서는 소모를 멈추고 최대치까지 회복한다. 꺼져 있었다면 다시 켠다
                bool recharge = Fuel < config.maxFuel;
                SetRecharging(recharge);
                if (recharge) SetFuel(Fuel + config.hearthRechargeRate * dt);
                Relight();
                return;
            }
            SetRecharging(false);
            if (!IsLit) return;
            if (IsFuelFree) return;   // 연료 소모 없는 구역 (FuelFreeZone)
            SetFuel(Fuel - config.RateOf(Mode) * dt);
        }

        // ---------- 연료 소모 없는 구역 ----------

        private readonly System.Collections.Generic.HashSet<Object> fuelFreeSources = new System.Collections.Generic.HashSet<Object>();

        /// <summary>FuelFreeZone 안에 있는지. 안에서는 시간 소모도, 공격·점화 비용도 들지 않는다.</summary>
        public bool IsFuelFree => fuelFreeSources.Count > 0;

        public void SetFuelFreeSource(Object source, bool inside)
        {
            if (inside) fuelFreeSources.Add(source);
            else fuelFreeSources.Remove(source);
        }

        // ---------- 화로 충전 (T50) ----------

        private readonly System.Collections.Generic.HashSet<Object> rechargeSources = new System.Collections.Generic.HashSet<Object>();

        /// <summary>지금 화로에서 충전 중인지 (반경 안 + 연료가 최대 미만).</summary>
        public bool IsRecharging { get; private set; }

        /// <summary>
        /// 활성화된 화로가 플레이어가 반경 안에 있는지 알린다. 연료 변경은 FireController만 한다.
        /// 여러 화로가 겹쳐도 회복은 한 번만 적용된다.
        /// </summary>
        public void SetRechargeSource(Object source, bool inRange)
        {
            if (inRange) rechargeSources.Add(source);
            else rechargeSources.Remove(source);
        }

        private void SetRecharging(bool on)
        {
            if (IsRecharging == on) return;
            IsRecharging = on;
            if (on) GameEvents.RaiseRechargeStarted();
            else GameEvents.RaiseRechargeStopped();
        }

        // ---------- 플레이어 조작 ----------

        /// <summary>F: 약 → 중 → 강 순환.</summary>
        public void CycleMode()
        {
            Mode = (FlameMode)(((int)Mode + 1) % 3);
            ApplyParticleScale();
            GameEvents.RaiseFlameModeChanged(Mode);
        }

        /// <summary>즉시 소모(공격·점화). 불이 꺼졌거나 연료가 모자라면 false.</summary>
        public bool TrySpend(float cost)
        {
            if (!IsLit) return false;
            if (IsFuelFree) return true;
            if (Fuel < cost) return false;
            SetFuel(Fuel - cost);
            return true;
        }

        /// <summary>R: 보유 연료 1개 사용(+35). 꺼져 있었다면 다시 켠다.</summary>
        public bool UseReserve()
        {
            if (Reserve <= 0 || Fuel >= config.maxFuel) return false;
            Reserve--;
            GameEvents.RaiseReserveChanged(Reserve);
            SetFuel(Fuel + config.reserveAmount);
            Relight();
            return true;
        }

        /// <summary>FuelPickup에서 호출. 최대 보유 수를 넘으면 false(줍지 않음).</summary>
        public bool AddReserve()
        {
            if (Reserve >= config.maxReserve) return false;
            Reserve++;
            GameEvents.RaiseReserveChanged(Reserve);
            return true;
        }

        /// <summary>사망 후 재시작: 가지고 있던 보급품을 모두 잃는다.</summary>
        public void ClearReserve()
        {
            if (Reserve == 0) return;
            Reserve = 0;
            GameEvents.RaiseReserveChanged(Reserve);
        }

        /// <summary>재점화 지점·체크포인트 복원: 연료를 최소 값까지 채우고 다시 켠다.</summary>
        public void EnsureMinimumFuel(float min)
        {
            if (Fuel < min) SetFuel(min);
            Relight();
        }

        // ---------- 내부 ----------

        private void SetFuel(float value)
        {
            Fuel = Mathf.Clamp(value, 0f, config.maxFuel);

            int rounded = Mathf.CeilToInt(Fuel);
            if (rounded != lastReportedFuel)
            {
                lastReportedFuel = rounded;
                GameEvents.RaiseFuelChanged(rounded);
            }

            if (Fuel <= config.lowFuelThreshold && !lowRaised) { lowRaised = true; GameEvents.RaiseFuelLow(); }
            else if (Fuel > config.lowFuelThreshold) lowRaised = false;

            if (Fuel <= 0f && IsLit) Extinguish();
        }

        private void Extinguish()
        {
            IsLit = false;
            if (flameParticles != null) flameParticles.Stop();
            GameEvents.RaiseExtinguished();
        }

        private void Relight()
        {
            if (IsLit || Fuel <= 0f) return;
            IsLit = true;
            if (flameParticles != null) flameParticles.Play();
            GameEvents.RaiseRelit();
        }

        /// <summary>T06: 불 크기에 따라 불꽃 파티클 크기·양을 바꾼다.</summary>
        private void ApplyParticleScale()
        {
            if (flameParticles == null || particleScale == null || particleScale.Length < 3) return;
            float s = particleScale[(int)Mode];
            var main = flameParticles.main;
            main.startSizeMultiplier = baseStartSize * s;
            var emission = flameParticles.emission;
            emission.rateOverTimeMultiplier = baseEmission * s;
        }

        private void ReportAll()
        {
            lastReportedFuel = -1;
            SetFuel(Fuel);
            GameEvents.RaiseFlameModeChanged(Mode);
            GameEvents.RaiseReserveChanged(Reserve);
        }

        // 표현: 일시정지 중에도 보간이 멈추도록 Playing일 때만
        private void LateUpdate()
        {
            if (config == null || torchLight == null || GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
            float targetRange = LightRadius;
            float targetIntensity = IsLit ? config.IntensityOf(Mode) : 0f;
            float k = config.lightLerpTime <= 0f ? 1f : Time.deltaTime / config.lightLerpTime;
            torchLight.range = Mathf.Lerp(torchLight.range, targetRange, Mathf.Clamp01(k * 3f));
            torchLight.intensity = Mathf.Lerp(torchLight.intensity, targetIntensity, Mathf.Clamp01(k * 3f));
        }
    }
}
