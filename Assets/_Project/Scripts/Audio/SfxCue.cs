using UnityEngine;

namespace BelowTheFlame.Audio
{
    /// <summary>
    /// UnityEvent(퍼즐 onSolved 등)에서 효과음 하나를 울리는 연결용 컴포넌트 (T69).
    /// 예: 가로등이 켜질 때 Ignite.
    /// </summary>
    public class SfxCue : MonoBehaviour
    {
        [SerializeField] private SfxId id = SfxId.PuzzleSolved;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;

        public void Play() => Sfx.Play(id, volume);
    }
}
