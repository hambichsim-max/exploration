using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Fx
{
    /// <summary>
    /// T32 VFX (임시, 코드로 만든 파티클). 화염 충격 불꽃, 몬스터 경직 불티, 소화 연기.
    /// 이벤트만 구독하고, 미리 만든 파티클 시스템 3개에 Emit만 한다(오브젝트 생성 없음).
    /// GameManager가 있는 씬이면 자동으로 하나 생긴다 (씬 편집 불필요).
    /// 디자인 단계에서 실제 이펙트로 바꿀 때는 이 클래스의 시스템 대신 프리팹을 재생하면 된다.
    /// 머티리얼: Resources/Fx/M_Fx_Additive, M_Fx_Smoke (빌드에 셰이더 변형이 포함되도록 에셋으로 둔다)
    /// </summary>
    public class FxPlayer : MonoBehaviour
    {
        public static FxPlayer Instance { get; private set; }

        public ParticleSystem Shock { get; private set; }
        public ParticleSystem Sparks { get; private set; }
        public ParticleSystem Smoke { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure();
        }

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Ensure();

        private static void Ensure()
        {
            if (Instance != null || Object.FindFirstObjectByType<GameManager>() == null) return;
            new GameObject("Fx", typeof(FxPlayer));
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            var dot = SoftDot();
            var add = Mat("Fx/M_Fx_Additive", dot);
            var smoke = Mat("Fx/M_Fx_Smoke", dot);
            Shock = Make("Shock", add, 0.35f, new Color(1f, 0.75f, 0.3f), new Color(1f, 0.25f, 0.05f), 0.25f, 0f);
            Sparks = Make("Sparks", add, 0.5f, new Color(1f, 0.95f, 0.7f), new Color(1f, 0.5f, 0.1f), 0.12f, 1.5f);
            Smoke = Make("Smoke", smoke, 1.6f, new Color(0.35f, 0.33f, 0.3f, 0.6f), new Color(0.2f, 0.2f, 0.2f, 0f), 0.45f, -0.15f);
            var sol = Smoke.sizeOverLifetime; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnEnable()
        {
            GameEvents.FlameShockFired += OnShock;
            GameEvents.EnemyStunned += OnStun;
            GameEvents.Extinguished += OnExtinguished;
        }

        private void OnDisable()
        {
            GameEvents.FlameShockFired -= OnShock;
            GameEvents.EnemyStunned -= OnStun;
            GameEvents.Extinguished -= OnExtinguished;
        }

        // 화염 충격: 전방 70° 부채꼴로 퍼지는 불꽃
        private void OnShock(Vector3 origin, Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < 40; i++)
            {
                Vector3 d = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(-35f, 35f), 0f) * Quaternion.LookRotation(dir) * Vector3.forward;
                p.position = origin;
                p.velocity = d * Random.Range(6f, 10f);
                p.startLifetime = Random.Range(0.25f, 0.4f);
                Shock.Emit(p, 1);
            }
        }

        // 경직: 몬스터 주위로 튀는 불티
        private void OnStun(Vector3 pos)
        {
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < 24; i++)
            {
                p.position = pos;
                p.velocity = Random.onUnitSphere * Random.Range(2f, 4f) + Vector3.up;
                Sparks.Emit(p, 1);
            }
        }

        /// <summary>퍼즐 해결 등: 위로 솟는 따뜻한 불티 (T72). 위치만 주면 된다.</summary>
        public void Burst(Vector3 pos, int count = 36)
        {
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                p.position = pos + Random.insideUnitSphere * 0.25f;
                p.velocity = new Vector3(Random.Range(-1f, 1f), Random.Range(2.5f, 4.5f), Random.Range(-1f, 1f));
                p.startLifetime = Random.Range(0.6f, 1.0f);
                Sparks.Emit(p, 1);
            }
        }

        // 소화: 횃불에서 피어오르는 연기
        private void OnExtinguished()
        {
            var gm = GameManager.Instance;
            Vector3 pos = gm != null && gm.Fire != null ? gm.Fire.TorchPosition : transform.position;
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < 14; i++)
            {
                p.position = pos + Random.insideUnitSphere * 0.1f;
                p.velocity = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.4f, 0.9f), Random.Range(-0.2f, 0.2f));
                Smoke.Emit(p, 1);
            }
        }

        private ParticleSystem Make(string n, Material mat, float life, Color from, Color to, float size, float gravity)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = life; main.startSpeed = 0f; main.startSize = size;
            main.gravityModifier = gravity; main.maxParticles = 300;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(from, 0f), new GradientColorKey(to, 1f) },
                      new[] { new GradientAlphaKey(from.a, 0f), new GradientAlphaKey(to.a, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var sol = ps.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        private static Material Mat(string resPath, Texture2D tex)
        {
            var src = Resources.Load<Material>(resPath);
            var m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetTexture("_BaseMap", tex);
            return m;
        }

        private static Texture2D softDot;
        private static Texture2D SoftDot()
        {
            if (softDot != null) return softDot;
            const int n = 32;
            softDot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "FxSoftDot" };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d); a *= a;
                    softDot.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            softDot.Apply();
            return softDot;
        }
    }
}
