using System.Collections.Generic;
using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Quest
{
    public enum QuestStatus { NotStarted, Active, Completed }

    /// <summary>퀘스트 하나의 진행 상태.</summary>
    public class QuestState
    {
        public readonly QuestData Data;
        public QuestStatus Status = QuestStatus.NotStarted;
        public readonly int[] Progress;

        public QuestState(QuestData data)
        {
            Data = data;
            Progress = new int[data.objectives.Length];
        }

        public bool IsObjectiveDone(int i) => Progress[i] >= Data.objectives[i].required;

        public bool AllDone
        {
            get
            {
                for (int i = 0; i < Progress.Length; i++) if (!IsObjectiveDone(i)) return false;
                return true;
            }
        }

        /// <summary>sequential일 때 지금 해야 하는 목표 (모두 끝났으면 길이).</summary>
        public int CurrentIndex
        {
            get
            {
                for (int i = 0; i < Progress.Length; i++) if (!IsObjectiveDone(i)) return i;
                return Progress.Length;
            }
        }
    }

    /// <summary>
    /// 퀘스트 진행 장부 (T93). 씬에 없으면 처음 쓸 때 저절로 생긴다.
    ///  - Begin: NPC가 부탁하면 (대화 끝 → DialogueData.startQuest) 목록에 올라간다.
    ///  - Advance: 조건이 일어나면 (QuestStep) 목표 칸을 채운다. 시작 전에 먼저 해 둔 일도 기억했다가 시작하는 순간 반영한다.
    ///  - 목표를 모두 채우면 Completed → QuestCompleted 이벤트 (QuestListener로 씬 반응을 붙인다).
    /// 바뀔 때마다 GameEvents.QuestsChanged를 보내고, QuestListUI가 그걸 받아 다시 그린다.
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        private static QuestManager instance;
        private readonly Dictionary<string, QuestState> states = new Dictionary<string, QuestState>();
        private readonly List<QuestState> order = new List<QuestState>();

        public static QuestManager Instance
        {
            get
            {
                if (instance == null && Application.isPlaying)
                    instance = new GameObject("[QuestManager]").AddComponent<QuestManager>();
                return instance;
            }
        }

        /// <summary>받은 순서대로의 모든 퀘스트 (시작 전 것 포함).</summary>
        public IReadOnlyList<QuestState> All => order;

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(this); return; }
            instance = this;
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public QuestState Get(QuestData q)
        {
            if (q == null) return null;
            if (!states.TryGetValue(q.Id, out var s))
            {
                s = new QuestState(q);
                states[q.Id] = s;
                order.Add(s);
            }
            return s;
        }

        public QuestStatus StatusOf(QuestData q) => q != null && states.TryGetValue(q.Id, out var s) ? s.Status : QuestStatus.NotStarted;

        public void Begin(QuestData q)
        {
            var s = Get(q);
            if (s == null || s.Status != QuestStatus.NotStarted) return;
            s.Status = QuestStatus.Active;
            GameEvents.RaiseQuestStarted(q.Id);
            if (!TryComplete(s)) GameEvents.RaiseQuestsChanged();
        }

        /// <summary>목표 칸을 amount만큼 채운다. 시작 전이면 기록만 해 둔다.</summary>
        public void Advance(QuestData q, string objectiveId, int amount = 1)
        {
            var s = Get(q);
            if (s == null || s.Status == QuestStatus.Completed) return;
            int i = q.IndexOf(objectiveId);
            if (i < 0) { Debug.LogWarning($"퀘스트 {q.Id}에 목표 '{objectiveId}'가 없습니다", q); return; }
            s.Progress[i] = Mathf.Clamp(s.Progress[i] + amount, 0, q.objectives[i].required);
            if (s.Status != QuestStatus.Active) return;
            if (!TryComplete(s)) GameEvents.RaiseQuestsChanged();
        }

        /// <summary>목표를 바로 끝낸다 (조건이 "한 번 일어나면 끝"인 경우).</summary>
        public void CompleteObjective(QuestData q, string objectiveId)
        {
            int i = q != null ? q.IndexOf(objectiveId) : -1;
            if (i >= 0) Advance(q, objectiveId, q.objectives[i].required);
        }

        private bool TryComplete(QuestState s)
        {
            if (s.Status != QuestStatus.Active || !s.AllDone) return false;
            s.Status = QuestStatus.Completed;
            GameEvents.RaiseQuestCompleted(s.Data.Id);
            GameEvents.RaiseQuestsChanged();
            return true;
        }
    }
}
