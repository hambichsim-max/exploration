using BelowTheFlame.Core;
using UnityEngine;
using UnityEngine.Events;

namespace BelowTheFlame.Quest
{
    /// <summary>
    /// 퀘스트가 시작·완료될 때 씬에서 반응할 것 (보상, 문 열기, 다음 대화 켜기 …) (T93).
    /// </summary>
    public class QuestListener : MonoBehaviour
    {
        [SerializeField] private QuestData quest;
        [SerializeField] private UnityEvent onStarted;
        [SerializeField] private UnityEvent onCompleted;

        private void OnEnable()
        {
            GameEvents.QuestStarted += OnStarted;
            GameEvents.QuestCompleted += OnCompleted;
        }

        private void OnDisable()
        {
            GameEvents.QuestStarted -= OnStarted;
            GameEvents.QuestCompleted -= OnCompleted;
        }

        private void OnStarted(string id)
        {
            if (quest != null && id == quest.Id) onStarted?.Invoke();
        }

        private void OnCompleted(string id)
        {
            if (quest != null && id == quest.Id) onCompleted?.Invoke();
        }
    }
}
