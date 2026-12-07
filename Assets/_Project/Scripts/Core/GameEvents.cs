using System;
using BelowTheFlame.Fire;
using UnityEngine;

namespace BelowTheFlame.Core
{
    /// <summary>
    /// 시스템 간 이벤트. 값이 바뀔 때만 발행한다 (매 프레임 X).
    /// </summary>
    public static class GameEvents
    {
        // 불
        public static event Action<int> FuelChanged;            // 정수 연료값
        public static event Action FuelLow;                     // 20 아래로 내려간 순간
        public static event Action<FlameMode> FlameModeChanged;
        public static event Action Extinguished;
        public static event Action Relit;
        public static event Action<int> ReserveChanged;         // 보유 보급품 수

        // 플레이어
        public static event Action<int> HealthChanged;
        public static event Action<string> InteractPromptChanged; // null이면 숨김

        // 퍼즐·진행
        public static event Action<string> PuzzleSolved;
        public static event Action<string> ZoneEntered;
        public static event Action<string> PuzzleProgress;        // 예: "석판 1 / 3 활성화"
        public static event Action<string> HintChanged;           // 안내·혼잣말 (HintTrigger). null이면 숨김
        public static event Action<string> ObjectiveChanged;      // 현재 목표 문구 (빈 문자열이면 숨김)

        // 퀘스트 (T93). 상태는 QuestManager가 갖고, 여기선 바뀌었다는 것만 알린다
        public static event Action QuestsChanged;                 // 목록·진행이 바뀜 (UI 다시 그리기)
        public static event Action<string> QuestStarted;          // 퀘스트 ID
        public static event Action<string> QuestCompleted;        // 퀘스트 ID

        // 게임 상태
        public static event Action<GameState> GameStateChanged;

        // 연출 (T32 VFX, T34 카메라 반응). 위치·방향만 넘긴다
        public static event Action<Vector3, Vector3> FlameShockFired;   // 발사 위치, 방향
        public static event Action<Vector3> EnemyStunned;               // 경직된 몬스터 위치

        // 고대 화로 (T50~T53)
        public static event Action RechargeStarted;                     // 화로 반경 안에서 충전 시작
        public static event Action RechargeStopped;                     // 반경 이탈 또는 가득 참
        public static event Action<string, string> HearthActivated;     // 화로 ID, 구역 ID (최초 1회)
        public static event Action<string> ZoneRestored;                // 구역 ID

        public static void RaiseRechargeStarted() => RechargeStarted?.Invoke();
        public static void RaiseRechargeStopped() => RechargeStopped?.Invoke();
        public static void RaiseHearthActivated(string hearthId, string zoneId) => HearthActivated?.Invoke(hearthId, zoneId);
        public static void RaiseZoneRestored(string zoneId) => ZoneRestored?.Invoke(zoneId);

        public static void RaiseFlameShockFired(Vector3 origin, Vector3 dir) => FlameShockFired?.Invoke(origin, dir);
        public static void RaiseEnemyStunned(Vector3 pos) => EnemyStunned?.Invoke(pos);

        public static void RaiseFuelChanged(int v) => FuelChanged?.Invoke(v);
        public static void RaiseFuelLow() => FuelLow?.Invoke();
        public static void RaiseFlameModeChanged(FlameMode m) => FlameModeChanged?.Invoke(m);
        public static void RaiseExtinguished() => Extinguished?.Invoke();
        public static void RaiseRelit() => Relit?.Invoke();
        public static void RaiseReserveChanged(int v) => ReserveChanged?.Invoke(v);
        public static void RaiseHealthChanged(int v) => HealthChanged?.Invoke(v);
        public static void RaiseInteractPrompt(string s) => InteractPromptChanged?.Invoke(s);
        public static void RaisePuzzleSolved(string id) => PuzzleSolved?.Invoke(id);
        public static void RaiseZoneEntered(string name) => ZoneEntered?.Invoke(name);
        public static void RaisePuzzleProgress(string s) => PuzzleProgress?.Invoke(s);
        public static void RaiseHint(string s) => HintChanged?.Invoke(s);
        public static void RaiseObjectiveChanged(string s) => ObjectiveChanged?.Invoke(s);
        public static void RaiseQuestsChanged() => QuestsChanged?.Invoke();
        public static void RaiseQuestStarted(string id) => QuestStarted?.Invoke(id);
        public static void RaiseQuestCompleted(string id) => QuestCompleted?.Invoke(id);
        public static void RaiseGameStateChanged(GameState s) => GameStateChanged?.Invoke(s);
    }
}
