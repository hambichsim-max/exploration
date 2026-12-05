using System;
using UnityEngine;

namespace BelowTheFlame.Quest
{
    [Serializable]
    public class QuestObjective
    {
        [Tooltip("퀘스트 안에서만 쓰는 짧은 ID (예: collect, post). QuestStep이 이 ID로 진행을 올린다")]
        public string id = "main";
        [Tooltip("목록에 보일 문구 (예: 떨어진 공고 줍기)")]
        public string text = "";
        [Tooltip("몇 번 채워야 끝나는지. 2 이상이면 문구 뒤에 \"0 / 2\"가 붙는다")]
        [Min(1)] public int required = 1;
    }

    /// <summary>
    /// NPC가 맡기는 일 하나 (T93). Create > BelowTheFlame > Quest.
    /// 목표(objectives)를 모두 채우면 끝난다. 진행 상태는 QuestManager가 갖고, 이 에셋은 내용만 담는다.
    /// </summary>
    [CreateAssetMenu(menuName = "BelowTheFlame/Quest", fileName = "Q_")]
    public class QuestData : ScriptableObject
    {
        [Tooltip("저장·조회용 고유 ID. 비우면 에셋 이름을 쓴다")]
        [SerializeField] private string id = "";
        [Tooltip("목록 제목 (예: 에단의 부탁)")]
        public string title = "";
        [Tooltip("켜면 앞 목표를 끝내야 다음 목표가 목록에 보인다")]
        public bool sequential;
        public QuestObjective[] objectives = Array.Empty<QuestObjective>();

        public string Id => string.IsNullOrEmpty(id) ? name : id;

        public int IndexOf(string objectiveId)
        {
            for (int i = 0; i < objectives.Length; i++)
                if (objectives[i] != null && objectives[i].id == objectiveId) return i;
            return -1;
        }
    }
}
