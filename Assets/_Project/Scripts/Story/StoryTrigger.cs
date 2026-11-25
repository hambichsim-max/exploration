using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BelowTheFlame.Story
{
    /// <summary>
    /// 스토리 컷을 한 번만 재생한다 (세션 안에서, 사망·재시작 후에도 다시 안 나옴).
    /// 두 가지로 쓴다:
    ///   1) Trigger 콜라이더에 붙여 플레이어가 들어오면 재생 (회상 컷 H1~H3)
    ///   2) UnityEvent에서 PlayNow() 호출 (엔딩: 최종 퍼즐 onSolved → PlayNow, onFinished → GameManager.ClearGame)
    /// </summary>
    public class StoryTrigger : MonoBehaviour
    {
        [SerializeField] private StorySequence sequence;
        [SerializeField] private bool playOnTriggerEnter = true;
        [SerializeField] private UnityEvent onFinished;

        private static readonly HashSet<string> played = new HashSet<string>();

        private void OnTriggerEnter(Collider other)
        {
            if (playOnTriggerEnter && other.CompareTag("Player")) PlayNow();
        }

        public void PlayNow()
        {
            // 이미 본 컷(또는 시퀀스 없음)은 건너뛰고 뒤에 이어질 동작만 실행한다 (엔딩 → 클리어 등)
            if (sequence == null || played.Contains(sequence.id)) { onFinished?.Invoke(); return; }
            if (StoryPlayer.Instance == null)
            {
                Debug.LogWarning("StoryPlayer가 씬에 없습니다", this);
                onFinished?.Invoke();
                return;
            }
            played.Add(sequence.id);
            StoryPlayer.Instance.Play(sequence, () => onFinished?.Invoke());
        }

        // 에디터에서 플레이를 다시 시작할 때 기록 초기화 (Enter Play Mode 옵션 대비)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetPlayed() => played.Clear();
    }
}
