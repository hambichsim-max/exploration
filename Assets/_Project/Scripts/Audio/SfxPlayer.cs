using System;
using BelowTheFlame.Core;
using BelowTheFlame.Fire;
using UnityEngine;

namespace BelowTheFlame.Audio
{
    public enum SfxId
    {
        FlameShock,     // 화염 충격 발사
        FlameUp,        // 불 크기 변경
        Extinguish,     // 소화
        Ignite,         // 재점화·화로 점화
        Hit,            // 플레이어 피격
        Pickup,         // 보급품 획득
        PuzzleSolved,   // 퍼즐 해결
        DoorOpen,       // 봉인문 열림
        EnemyAlert,     // 몬스터 발견
        GameOver,
        Clear
    }

    /// <summary>
    /// 임시 사운드 (프로토타입). 오디오 파일 없이 코드로 만든 효과음을 낸다.
    /// 디자인 단계에서 overrides에 같은 SfxId로 실제 클립을 넣으면 그 클립으로 바뀐다(코드 수정 불필요).
    /// 횃불 타는 소리는 불 크기에 따라 볼륨이 바뀌는 반복음.
    /// 이벤트(GameEvents)로 대부분 자동 재생되고, 이벤트가 없는 것은 Sfx.Play로 직접 부른다.
    /// </summary>
    public class SfxPlayer : MonoBehaviour
    {
        [Serializable]
        public struct Override
        {
            public SfxId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        [SerializeField] private Override[] overrides = Array.Empty<Override>();
        [SerializeField] private AudioClip torchLoopOverride;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.8f;
        [SerializeField] private float[] torchLoopVolume = { 0.08f, 0.14f, 0.24f }; // 약, 중, 강
        [Tooltip("횃불 타는 소리 반복음. 횃불 없는 주인공을 쓰는 씬(Stage1 마을)에서는 끈다")]
        [SerializeField] private bool torchLoopEnabled = true;

        public static SfxPlayer Instance { get; private set; }

        private AudioClip[] clips;
        private float[] volumes;
        private AudioSource oneShot;
        private AudioSource torchLoop;
        private int lastHealth = int.MaxValue;
        private int lastReserve;
        private bool ready;

        private const int Rate = 44100;

        private void Awake()
        {
            Instance = this;
            int n = Enum.GetValues(typeof(SfxId)).Length;
            clips = new AudioClip[n];
            volumes = new float[n];
            for (int i = 0; i < n; i++) { clips[i] = Generate((SfxId)i); volumes[i] = 0.7f; }
            foreach (var o in overrides)
                if (o.clip != null) { clips[(int)o.id] = o.clip; volumes[(int)o.id] = o.volume > 0f ? o.volume : 0.7f; }

            oneShot = gameObject.AddComponent<AudioSource>();
            oneShot.playOnAwake = false;

            torchLoop = gameObject.AddComponent<AudioSource>();
            torchLoop.clip = torchLoopOverride != null ? torchLoopOverride : Crackle(2f);
            torchLoop.loop = true;
            torchLoop.volume = torchLoopVolume[1] * masterVolume;
            torchLoop.playOnAwake = false;
        }

        private void OnEnable()
        {
            GameEvents.FlameModeChanged += OnMode;
            GameEvents.Extinguished += OnExtinguished;
            GameEvents.Relit += OnRelit;
            GameEvents.HealthChanged += OnHealth;
            GameEvents.ReserveChanged += OnReserve;
            GameEvents.PuzzleSolved += OnPuzzle;
            GameEvents.GameStateChanged += OnState;
        }

        private void OnDisable()
        {
            GameEvents.FlameModeChanged -= OnMode;
            GameEvents.Extinguished -= OnExtinguished;
            GameEvents.Relit -= OnRelit;
            GameEvents.HealthChanged -= OnHealth;
            GameEvents.ReserveChanged -= OnReserve;
            GameEvents.PuzzleSolved -= OnPuzzle;
            GameEvents.GameStateChanged -= OnState;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (torchLoopEnabled) torchLoop.Play();
            Invoke(nameof(MarkReady), 0.5f); // 시작 시 초기화 이벤트로 소리가 나지 않게
        }

        private void MarkReady() => ready = true;

        public void Play(SfxId id, float volumeScale = 1f)
        {
            var c = clips[(int)id];
            if (c != null) oneShot.PlayOneShot(c, volumes[(int)id] * volumeScale * masterVolume);
        }

        // ---------- 이벤트 ----------

        private void OnMode(FlameMode m)
        {
            torchLoop.volume = torchLoopVolume[(int)m] * masterVolume;
            if (ready) Play(SfxId.FlameUp, 0.4f + 0.3f * (int)m);
        }

        private void OnExtinguished() { torchLoop.Pause(); if (ready) Play(SfxId.Extinguish); }
        private void OnRelit() { torchLoop.UnPause(); if (ready) Play(SfxId.Ignite); }

        private void OnHealth(int hp)
        {
            if (ready && hp < lastHealth) Play(SfxId.Hit);
            lastHealth = hp;
        }

        private void OnReserve(int r)
        {
            if (ready && r > lastReserve) Play(SfxId.Pickup);
            lastReserve = r;
        }

        private void OnPuzzle(string id) { if (ready) Play(SfxId.PuzzleSolved); }

        private void OnState(GameState s)
        {
            if (s == GameState.GameOver) Play(SfxId.GameOver);
            else if (s == GameState.Clear) Play(SfxId.Clear);
            // 타이틀·컷신 중에는 횃불 소리를 줄인다
            torchLoop.mute = s == GameState.Title || s == GameState.Cutscene;
        }

        // ---------- 코드로 만드는 임시 소리 ----------

        private static AudioClip Generate(SfxId id) => id switch
        {
            SfxId.FlameShock => Noise("FlameShock", 0.35f, 900f, 2500f, 0.01f, 0.9f),
            SfxId.FlameUp => Noise("FlameUp", 0.25f, 400f, 1600f, 0.03f, 0.6f),
            SfxId.Extinguish => Noise("Extinguish", 0.6f, 3000f, 800f, 0.01f, 0.5f),
            SfxId.Ignite => Noise("Ignite", 0.4f, 300f, 1800f, 0.02f, 0.8f),
            SfxId.Hit => Tone("Hit", 0.25f, 160f, 70f, 0.9f),
            SfxId.Pickup => Chord("Pickup", 0.35f, 660f, 990f),
            SfxId.PuzzleSolved => Chord("PuzzleSolved", 0.9f, 523f, 659f, 784f),
            SfxId.DoorOpen => Tone("DoorOpen", 1.2f, 55f, 45f, 0.6f, rumble: true),
            SfxId.EnemyAlert => Tone("EnemyAlert", 0.5f, 220f, 140f, 0.5f, rumble: true),
            SfxId.GameOver => Tone("GameOver", 1.4f, 180f, 60f, 0.5f),
            SfxId.Clear => Chord("Clear", 1.8f, 392f, 523f, 659f, 784f),
            _ => null
        };

        /// <summary>대역이 from→to로 움직이는 잡음 (불·바람 계열).</summary>
        private static AudioClip Noise(string name, float len, float fromHz, float toHz, float attack, float gain)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            var rng = new System.Random(name.GetHashCode());
            float lp = 0f, hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float cutoff = Mathf.Lerp(fromHz, toHz, t);
                float a = Mathf.Clamp01(2f * Mathf.PI * cutoff / Rate);
                float w = (float)(rng.NextDouble() * 2 - 1);
                lp += a * (w - lp);                 // 저역 통과
                hp = 0.95f * (hp + lp - prev);      // 직류 제거
                prev = lp;
                float env = Mathf.Min(1f, t * len / Mathf.Max(0.001f, attack)) * Mathf.Pow(1f - t, 1.5f);
                d[i] = hp * env * gain * 3f;
            }
            return Make(name, d);
        }

        /// <summary>주파수가 미끄러지는 단음 (피격, 경고, 문).</summary>
        private static AudioClip Tone(string name, float len, float fromHz, float toHz, float gain, bool rumble = false)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            var rng = new System.Random(name.GetHashCode());
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float f = Mathf.Lerp(fromHz, toHz, t);
                ph += 2 * Math.PI * f / Rate;
                float s = (float)Math.Sin(ph) + 0.3f * (float)Math.Sin(ph * 2);
                if (rumble) s += 0.35f * (float)(rng.NextDouble() * 2 - 1);
                float env = Mathf.Min(1f, t * 40f) * (1f - t);
                d[i] = s * env * gain * 0.5f;
            }
            return Make(name, d);
        }

        /// <summary>여러 음을 차례로 겹친 짧은 화음 (획득, 해결, 클리어).</summary>
        private static AudioClip Chord(string name, float len, params float[] hz)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            for (int k = 0; k < hz.Length; k++)
            {
                int start = (int)(k * 0.08f * Rate);
                for (int i = start; i < n; i++)
                {
                    float t = (float)(i - start) / Rate;
                    float env = Mathf.Exp(-t * 3.5f / len) * Mathf.Min(1f, t * 200f);
                    d[i] += (float)Math.Sin(2 * Math.PI * hz[k] * t) * env * 0.25f;
                }
            }
            return Make(name, d);
        }

        /// <summary>횃불 타는 소리 반복음.</summary>
        private static AudioClip Crackle(float len)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            var rng = new System.Random(7);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float w = (float)(rng.NextDouble() * 2 - 1);
                lp += 0.05f * (w - lp);
                float pop = rng.NextDouble() < 0.0006 ? (float)(rng.NextDouble() * 2 - 1) * 4f : 0f;
                d[i] = lp * 1.5f + pop;
            }
            for (int i = 0; i < 2000; i++) { float k = i / 2000f; d[i] *= k; d[n - 1 - i] *= k; } // 이음매
            return Make("TorchLoop", d);
        }

        private static AudioClip Make(string name, float[] data)
        {
            var c = AudioClip.Create("Sfx_" + name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }
    }

    /// <summary>이벤트가 없는 곳에서 부르는 짧은 진입점. SfxPlayer가 씬에 없으면 아무 일도 안 한다.</summary>
    public static class Sfx
    {
        public static void Play(SfxId id, float volume = 1f)
        {
            if (SfxPlayer.Instance != null) SfxPlayer.Instance.Play(id, volume);
        }
    }
}
