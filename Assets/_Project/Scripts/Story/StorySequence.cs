using System;
using UnityEngine;

namespace BelowTheFlame.Story
{
    public enum PanelMotion
    {
        None,
        ZoomIn,      // 천천히 다가감
        ZoomOut,     // 천천히 멀어짐
        PanLeft,     // 오른쪽에서 왼쪽으로
        PanRight,    // 왼쪽에서 오른쪽으로
        PanUp,       // 아래에서 위로 (지하 → 지상)
        PanDown      // 위에서 아래로 (지상 → 지하)
    }

    [Serializable]
    public class StoryPanel
    {
        [Tooltip("컷 그림. 프로토타입은 세계관 슬라이드 그림을 잘라 써도 된다")]
        public Sprite image;
        [TextArea(2, 4)] public string caption;
        public PanelMotion motion = PanelMotion.ZoomIn;
        [Tooltip("모션 길이(초). 자막은 클릭/Space로 넘긴다")]
        public float motionTime = 6f;
        [Tooltip("이 컷에 불꽃 깜빡임 오버레이를 켠다 (첫 불씨, 화로 컷)")]
        public bool flameFlicker;
    }

    /// <summary>
    /// 2D 스토리 컷 묶음 (프롤로그, 회상, 엔딩 등). Create > BelowTheFlame > Story Sequence.
    /// 목록과 배치는 Docs/Story2D.md 참고.
    /// </summary>
    [CreateAssetMenu(menuName = "BelowTheFlame/Story Sequence", fileName = "Story_")]
    public class StorySequence : ScriptableObject
    {
        [Tooltip("Docs/Story2D.md의 ID (예: S1, H2, E1)")]
        public string id = "S1";
        public string title = "";
        public StoryPanel[] panels = Array.Empty<StoryPanel>();
        [Tooltip("시퀀스 앞뒤 페이드(초)")]
        public float fadeTime = 0.6f;
    }
}
