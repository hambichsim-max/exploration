using System;
using UnityEngine;

namespace BelowTheFlame.Dialogue
{
    [Serializable]
    public class DialogueLine
    {
        [Tooltip("이름표에 나오는 이름 (예: 불씨, 에반)")]
        public string speaker = "불씨";
        [Tooltip("왼쪽 초상화 칸 그림. 비우면 칸만 보인다")]
        public Sprite portrait;
        [TextArea(2, 4)] public string text;
        [Tooltip("이 줄이 나오는 동안 화면 위쪽에 크게 띄울 사진·문서 (조사한 기록 등). 비우면 없음")]
        public Sprite image;
    }

    /// <summary>
    /// 대화 한 묶음. Create > BelowTheFlame > Dialogue.
    /// DialogueTrigger가 재생하고, 끝나면 objectiveAfter로 목표 UI를 바꾼다.
    /// </summary>
    [CreateAssetMenu(menuName = "BelowTheFlame/Dialogue", fileName = "Dlg_")]
    public class DialogueData : ScriptableObject
    {
        public DialogueLine[] lines = Array.Empty<DialogueLine>();

        [Tooltip("대화가 끝나면 바꿀 목표 문구. 비우면 목표를 바꾸지 않는다")]
        public string objectiveAfter = "";

        [Tooltip("대화가 끝나면 시작할 퀘스트 (NPC의 부탁). 비우면 없음 (T93)")]
        public Quest.QuestData startQuest;
    }
}
