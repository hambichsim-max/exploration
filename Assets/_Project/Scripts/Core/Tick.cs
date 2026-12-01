namespace BelowTheFlame.Core
{
    /// <summary>
    /// 한 프레임 안의 갱신 순서. GameManager가 이 순서대로 호출한다.
    /// (Docs/TickStructure.md 참고)
    /// </summary>
    public enum TickGroup
    {
        Input = 0,       // 입력 수집
        Player = 1,      // 이동, 상호작용, 화염 충격
        Fire = 2,        // 연료 소모, 불 크기, 소화
        EnemySense = 3,  // 몬스터 감지 (각 몬스터가 0.2초 간격으로 실제 계산)
        EnemyBrain = 4,  // FSM, NavMeshAgent
        World = 5        // 함정 타이머
    }

    public enum GameState
    {
        Playing,
        Paused,
        GameOver,
        Clear,
        Title,      // 타이틀 화면
        Cutscene,   // 2D 스토리 컷 재생 중 (StoryPlayer)
        Dialogue    // NPC 대화창 재생 중 (DialogueBox)
    }

    /// <summary>GameManager가 호출하는 갱신 대상. 한 컴포넌트가 여러 그룹에 등록될 수 있다.</summary>
    public interface ITickable
    {
        void Tick(TickGroup group, float dt);
    }

    /// <summary>체크포인트 복원 시 초기 상태로 돌아가는 대상 (몬스터, 함정, 미해결 퍼즐).</summary>
    public interface IResettable
    {
        void ResetState();
    }
}
