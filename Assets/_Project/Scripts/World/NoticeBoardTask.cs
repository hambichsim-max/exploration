using BelowTheFlame.Audio;
using BelowTheFlame.Core;
using BelowTheFlame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace BelowTheFlame.World
{
    /// <summary>
    /// S4 에단 게시판: 떨어진 공고(QuestItem)를 모두 주운 뒤 게시판에서 E → 공고가 붙고 onPosted.
    /// 주울 때마다 HUD 퍼즐 진행 문구에 "공고 1 / 2"를 띄운다 (T68). 다 줍기 전에는 안내가 뜨지 않는다.
    /// </summary>
    public class NoticeBoardTask : MonoBehaviour, IInteractable
    {
        [SerializeField] private QuestItem[] items = new QuestItem[0];
        [Tooltip("붙인 뒤 켜지는 공고 (게시판 위 종이)")]
        [SerializeField] private GameObject[] showWhenPosted = new GameObject[0];
        [SerializeField] private string prompt = "E · 공고 붙이기";
        [Tooltip("진행 문구 앞말. 예: \"공고\" → \"공고 1 / 2\"")]
        [SerializeField] private string progressLabel = "공고";
        [SerializeField] private UnityEvent onPosted;

        public bool Posted { get; private set; }
        public string Prompt => prompt;
        public bool CanInteract => !Posted && AllCollected;

        public bool AllCollected => CollectedCount == items.Length;

        public int CollectedCount
        {
            get
            {
                int n = 0;
                foreach (var i in items) if (i == null || i.Collected) n++;
                return n;
            }
        }

        private void Awake()
        {
            foreach (var go in showWhenPosted) if (go != null) go.SetActive(false);
            foreach (var i in items) if (i != null) i.CollectedEvent += OnCollected;
        }

        private void OnDestroy()
        {
            foreach (var i in items) if (i != null) i.CollectedEvent -= OnCollected;
        }

        private void OnCollected(QuestItem _)
        {
            if (Posted || string.IsNullOrEmpty(progressLabel)) return;
            string tail = AllCollected ? " · 게시판에 붙이자" : "";
            GameEvents.RaisePuzzleProgress($"{progressLabel} {CollectedCount} / {items.Length}{tail}");
        }

        public void Interact(PlayerInteraction by)
        {
            if (!CanInteract) return;
            Posted = true;
            foreach (var go in showWhenPosted) if (go != null) go.SetActive(true);
            GameEvents.RaisePuzzleProgress(null);
            Sfx.Play(SfxId.PuzzleSolved);
            onPosted?.Invoke();
        }
    }
}
