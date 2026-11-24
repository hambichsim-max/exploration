using System;
using BelowTheFlame.Fire;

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

        // 게임 상태
        public static event Action<GameState> GameStateChanged;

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
        public static void RaiseGameStateChanged(GameState s) => GameStateChanged?.Invoke(s);
    }
}
