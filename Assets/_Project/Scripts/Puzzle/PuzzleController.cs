using System.Collections.Generic;
using BelowTheFlame.Core;
using UnityEngine;
using UnityEngine.Events;

namespace BelowTheFlame.Puzzle
{
    /// <summary>퍼즐 조건 하나 (압력판, 석판, 화로).</summary>
    public interface IPuzzlePart
    {
        bool IsSatisfied { get; }
        void ResetPart();
    }

    /// <summary>
    /// SYS-04. 등록된 파트가 모두 만족되면 해결. 화로 순서가 있으면 순서도 검사한다.
    /// 해결 상태는 GameManager에 저장되어 사망 후에도 유지된다. 틱 없음(이벤트로만 판정).
    /// 최종 제단은 onSolved에 GameManager.ClearGame을 연결.
    /// </summary>
    public class PuzzleController : MonoBehaviour, IResettable
    {
        [SerializeField] private string puzzleId = "zone1_plates";
        [SerializeField] private string progressLabel = "";           // 예: "석판" → "석판 1 / 3 활성화"
        [SerializeField] private MonoBehaviour[] parts;               // IPuzzlePart 구현체
        [Tooltip("순서가 있는 화로 퍼즐이면 정답 순서대로 넣는다. 비우면 순서 검사 안 함")]
        [SerializeField] private Brazier[] brazierOrder;
        [SerializeField] private UnityEvent onSolved;

        public bool IsSolved { get; private set; }

        private readonly List<IPuzzlePart> partList = new List<IPuzzlePart>();
        private int nextBrazier;

        private void Awake()
        {
            foreach (var p in parts)
                if (p is IPuzzlePart part) partList.Add(part);
                else if (p != null) Debug.LogWarning($"{p.name}은(는) IPuzzlePart가 아닙니다", this);
        }

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.IsPuzzleSolved(puzzleId)) Solve(silent: true);
        }

        /// <summary>파트 상태가 바뀔 때 호출.</summary>
        public void NotifyChanged()
        {
            if (IsSolved) return;

            if (!string.IsNullOrEmpty(progressLabel))
            {
                int done = 0;
                foreach (var p in partList) if (p.IsSatisfied) done++;
                GameEvents.RaisePuzzleProgress($"{progressLabel} {done} / {partList.Count} 활성화");
            }

            foreach (var p in partList) if (!p.IsSatisfied) return;
            Solve(silent: false);
        }

        /// <summary>화로가 점화될 때 호출. 순서가 틀리면 퍼즐 화로 전부 초기화.</summary>
        public void NotifyBrazierLit(Brazier b)
        {
            if (IsSolved) return;
            if (brazierOrder != null && brazierOrder.Length > 0)
            {
                if (nextBrazier < brazierOrder.Length && brazierOrder[nextBrazier] == b) nextBrazier++;
                else
                {
                    ResetBraziers();
                    // 꺼지는 이유를 알려준다 (HUD 퍼즐 진행 문구)
                    if (!string.IsNullOrEmpty(progressLabel))
                        GameEvents.RaisePuzzleProgress($"{progressLabel} 순서가 틀렸다 · 불이 꺼졌다");
                    return;
                }
            }
            NotifyChanged();
        }

        private void ResetBraziers()
        {
            nextBrazier = 0;
            foreach (var p in partList) if (p is Brazier br) br.ResetPart();
        }

        private void Solve(bool silent)
        {
            IsSolved = true;
            GameManager.Instance?.MarkPuzzleSolved(puzzleId);
            onSolved?.Invoke();
            if (!silent) GameEvents.RaisePuzzleProgress(null);
        }

        /// <summary>체크포인트 복원: 해결한 퍼즐은 유지, 미해결이면 초기화.</summary>
        public void ResetState()
        {
            if (IsSolved) return;
            nextBrazier = 0;
            foreach (var p in partList) p.ResetPart();
        }
    }
}
