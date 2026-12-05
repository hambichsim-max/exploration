using UnityEngine;

namespace BelowTheFlame.Quest
{
    /// <summary>
    /// 퀘스트 목표 칸 하나를 채우는 연결 부품 (T93).
    /// 조건이 일어나는 곳의 UnityEvent(onMoved, onSolved, onCollected, onPosted …)에 Advance나 Complete를 꽂는다.
    /// 퍼즐·물건 쪽 코드는 퀘스트를 몰라도 된다.
    /// </summary>
    public class QuestStep : MonoBehaviour
    {
        [SerializeField] private QuestData quest;
        [Tooltip("채울 목표 ID (QuestData의 objectives.id)")]
        [SerializeField] private string objectiveId = "main";
        [SerializeField, Min(1)] private int amount = 1;

        public void Advance()
        {
            if (quest != null) QuestManager.Instance.Advance(quest, objectiveId, amount);
        }

        public void Complete()
        {
            if (quest != null) QuestManager.Instance.CompleteObjective(quest, objectiveId);
        }

        /// <summary>대화 등에서 퀘스트를 시작할 때 (DialogueData.startQuest 대신 쓰고 싶을 때).</summary>
        public void BeginQuest()
        {
            if (quest != null) QuestManager.Instance.Begin(quest);
        }
    }
}
