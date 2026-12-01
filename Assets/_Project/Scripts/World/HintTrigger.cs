using System.Collections;
using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// 조작 안내 (T71). HUD 진행 문구 자리에 잠깐 띄웠다가 지운다 (다른 문구로 바뀌었으면 건드리지 않는다).
    /// Trigger 콜라이더가 있으면 플레이어가 들어올 때, 없으면 UnityEvent에서 Show()를 불러 띄운다. 한 번만.
    /// </summary>
    public class HintTrigger : MonoBehaviour
    {
        [TextArea(1, 3)] [SerializeField] private string text = "WASD 이동 · Shift 달리기 · Space 점프 · 마우스 둘러보기";
        [SerializeField] private float seconds = 6f;

        public bool Shown { get; private set; }

        private static string current;

        private void OnEnable() => GameEvents.PuzzleProgress += Track;
        private void OnDisable() => GameEvents.PuzzleProgress -= Track;
        private static void Track(string s) => current = s;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) Show();
        }

        public void Show()
        {
            if (Shown || string.IsNullOrEmpty(text)) return;
            Shown = true;
            GameEvents.RaisePuzzleProgress(text);
            StartCoroutine(Hide());
        }

        private IEnumerator Hide()
        {
            // 대화 중에는 시간이 멈춘 것처럼 기다린다
            float t = 0f;
            while (t < seconds)
            {
                if (GameManager.Instance == null || GameManager.Instance.IsPlaying) t += Time.deltaTime;
                yield return null;
            }
            if (current == text) GameEvents.RaisePuzzleProgress(null);
        }
    }
}
