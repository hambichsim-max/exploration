using UnityEngine;

namespace BelowTheFlame.Fx
{
    /// <summary>
    /// UnityEvent(퍼즐 onSolved 등)에서 이 위치에 불티를 터뜨리는 연결용 컴포넌트 (T72).
    /// 예: 우물 출수구가 맞춰졌을 때, 가로등이 켜질 때, 공고를 붙였을 때.
    /// </summary>
    public class FxCue : MonoBehaviour
    {
        [SerializeField] private Vector3 offset = Vector3.zero;
        [SerializeField] private int count = 36;

        public void Play()
        {
            if (FxPlayer.Instance != null) FxPlayer.Instance.Burst(transform.position + offset, count);
        }
    }
}
