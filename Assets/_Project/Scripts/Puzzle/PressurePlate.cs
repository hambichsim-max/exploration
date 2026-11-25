using System.Collections.Generic;
using UnityEngine;

namespace BelowTheFlame.Puzzle
{
    /// <summary>
    /// PZ-01 압력판. TriggerCollider로 유효한 대상만 감지한다 (기본: 돌 블록만).
    /// 일부 압력판 표시는 불빛에 드러나도록 Emission 문양 머티리얼을 쓴다(아트).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PressurePlate : MonoBehaviour, IPuzzlePart
    {
        [SerializeField] private PuzzleController puzzle;
        [SerializeField] private bool acceptPlayer = false;
        [Tooltip("이 블록들을 퍼즐 미해결 리셋 때 원위치로 돌린다")]
        [SerializeField] private PushableBlock[] blocksToReset;
        [SerializeField] private Transform plateVisual;
        [SerializeField] private float pressDepth = 0.05f;

        private readonly HashSet<Collider> inside = new HashSet<Collider>();
        private Vector3 visualStart;

        public bool IsSatisfied => inside.Count > 0;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void Awake()
        {
            if (plateVisual != null) visualStart = plateVisual.localPosition;
        }

        private bool IsValid(Collider c)
        {
            if (c.GetComponentInParent<PushableBlock>() != null) return true;
            return acceptPlayer && c.CompareTag("Player");
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsValid(other) || !inside.Add(other)) return;
            if (inside.Count == 1) OnStateChanged();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!inside.Remove(other)) return;
            if (inside.Count == 0) OnStateChanged();
        }

        private void OnStateChanged()
        {
            if (plateVisual != null)
                plateVisual.localPosition = visualStart + (IsSatisfied ? Vector3.down * pressDepth : Vector3.zero);
            if (puzzle != null) puzzle.NotifyChanged();
        }

        public void ResetPart()
        {
            if (blocksToReset != null)
                foreach (var b in blocksToReset) if (b != null) b.ResetToStart();
            inside.Clear();
            OnStateChanged();
        }
    }
}
