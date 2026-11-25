using BelowTheFlame.Fire;
using UnityEngine;

namespace BelowTheFlame.Dev
{
    /// <summary>
    /// 테스트 씬 전용: 화염 충격을 맞으면 맞은 횟수를 세고 잠깐 주황색으로 빛난다.
    /// 몬스터(D5)가 생기기 전 FireAttack 판정 확인용.
    /// </summary>
    public class FlameTargetDummy : MonoBehaviour, IFlameTarget
    {
        [SerializeField] private float flashTime = 0.4f;

        public int HitCount { get; private set; }

        private Renderer rend;
        private MaterialPropertyBlock block;
        private Color baseColor = Color.gray;
        private float flashUntil;

        private void Awake()
        {
            rend = GetComponentInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            if (rend != null && rend.sharedMaterial != null && rend.sharedMaterial.HasProperty("_BaseColor"))
                baseColor = rend.sharedMaterial.GetColor("_BaseColor");
        }

        public void OnFlameHit(Vector3 hitDirection)
        {
            HitCount++;
            flashUntil = Time.time + flashTime;
            Debug.Log($"[Dummy] {name} 화염 충격 {HitCount}회");
        }

        private void Update()
        {
            if (rend == null) return;
            rend.GetPropertyBlock(block);
            block.SetColor("_BaseColor", Time.time < flashUntil ? new Color(1f, 0.45f, 0.1f) : baseColor);
            rend.SetPropertyBlock(block);
        }
    }
}
