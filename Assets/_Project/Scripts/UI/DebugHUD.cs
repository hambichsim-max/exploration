using System.Text;
using BelowTheFlame.Core;
using BelowTheFlame.Enemy;
using BelowTheFlame.Puzzle;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BelowTheFlame.UI
{
    /// <summary>
    /// F3 디버그 HUD: 연료량, 불 상태, 몬스터 FSM 상태, 퍼즐 완료 여부, 플레이어 좌표.
    /// 발표·QA용. OnGUI라 별도 UI 세팅이 필요 없다.
    /// </summary>
    public class DebugHUD : MonoBehaviour
    {
        [SerializeField] private bool visible = false;

        private EnemyController[] enemies;
        private PuzzleController[] puzzles;
        private readonly StringBuilder sb = new StringBuilder();
        private GUIStyle style;

        private void Start()
        {
            enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
            puzzles = FindObjectsByType<PuzzleController>(FindObjectsSortMode.None);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) visible = !visible;
        }

        private void OnGUI()
        {
            if (!visible) return;
            var gm = GameManager.Instance;
            if (gm == null) return;

            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 14 };

            // 아직 씬에 없는 시스템(D2엔 체력·몬스터·퍼즐 없음)은 "-"로 표시한다.
            sb.Clear();
            int lines = 0;
            sb.AppendLine($"State {gm.State}   GameTime {gm.GameTime:0.0}s"); lines++;

            var f = gm.Fire;
            if (f != null && f.Config != null)
                sb.AppendLine($"Fuel {f.Fuel:0.0}  Mode {f.Mode}  Lit {f.IsLit}  Reserve {f.Reserve}  Radius {f.LightRadius:0.0}m  Drain {(f.IsLit ? f.Config.RateOf(f.Mode) : 0f):0.00}/s");
            else
                sb.AppendLine("Fuel -");
            lines++;

            string hp = gm.PlayerHealth != null ? $"{gm.PlayerHealth.Current}/{gm.PlayerHealth.Max}" : "-";
            string pos = gm.Player != null ? gm.Player.transform.position.ToString("F1") : "-";
            sb.AppendLine($"HP {hp}  Pos {pos}"); lines++;

            var inter = gm.Player != null ? gm.Player.GetComponent<BelowTheFlame.Player.PlayerInteraction>() : null;
            if (inter != null)
            {
                var pushing = gm.Player != null ? gm.Player.PushingBlock : null;
                sb.AppendLine($"Prompt {inter.CurrentPrompt ?? "-"}  Pushing {(pushing != null ? pushing.name + " " + pushing.PushAxis : "-")}"); lines++;
            }

            sb.AppendLine("-- Enemies"); lines++;
            foreach (var e in enemies)
            {
                if (e == null) continue;
                string kind = e.Config != null ? e.Config.displayName : "?";
                sb.AppendLine($"{e.name} ({kind}): {e.State}"); lines++;
            }
            sb.AppendLine("-- Puzzles"); lines++;
            foreach (var p in puzzles)
            {
                if (p == null) continue;
                sb.AppendLine($"{p.name}: {(p.IsSolved ? "완료" : "진행 중")}"); lines++;
            }

            GUI.Box(new Rect(10, 10, 560, 24 + 18 * lines), sb.ToString(), style);
        }
    }
}
