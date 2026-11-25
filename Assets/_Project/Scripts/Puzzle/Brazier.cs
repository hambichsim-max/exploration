using BelowTheFlame.Fire;
using BelowTheFlame.Audio;
using UnityEngine;

namespace BelowTheFlame.Puzzle
{
    /// <summary>
    /// PZ-03 고대 화로. 화염 충격(연료 12)을 맞으면 점화. 별도 조작 없음.
    /// 순서는 PuzzleController.brazierOrder가 검사하고, 틀리면 퍼즐 화로 전부 초기화.
    /// 튜토리얼처럼 화로 하나로 문을 여는 경우에도 PuzzleController 하나에 연결해서 쓴다.
    /// </summary>
    public class Brazier : MonoBehaviour, IFlameTarget, IPuzzlePart
    {
        [SerializeField] private PuzzleController puzzle;
        [SerializeField] private GameObject flameVisual;
        [SerializeField] private Light flameLight;

        public bool IsLit { get; private set; }
        public bool IsSatisfied => IsLit;

        private void Awake() => SetLit(false);

        public void OnFlameHit(Vector3 hitDirection)
        {
            if (IsLit) return;
            SetLit(true);
            if (puzzle != null) puzzle.NotifyBrazierLit(this);
        }

        public void ResetPart() => SetLit(false);

        private void SetLit(bool on)
        {
            if (on && !IsLit) Sfx.Play(SfxId.Ignite);
            IsLit = on;
            if (flameVisual != null) flameVisual.SetActive(on);
            if (flameLight != null) flameLight.enabled = on;
        }
    }
}
