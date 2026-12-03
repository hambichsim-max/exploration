using System;
using BelowTheFlame.Audio;
using BelowTheFlame.Player;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// E로 줍는 물건 (예: 바닥에 떨어진 공고). 주우면 사라지고 Collected가 켜진다.
    /// 몇 개를 모았는지는 이걸 참조하는 쪽(NoticeBoardTask 등)이 Collected 이벤트로 센다.
    /// </summary>
    public class QuestItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "E · 줍기";
        [Tooltip("주웠을 때 (QuestStep.Advance 등을 꽂는다, T93)")]
        [SerializeField] private UnityEngine.Events.UnityEvent onCollected;

        public bool Collected { get; private set; }
        public string Prompt => prompt;
        public bool CanInteract => !Collected;

        /// <summary>주웠을 때 한 번.</summary>
        public event Action<QuestItem> CollectedEvent;

        public void Interact(PlayerInteraction by)
        {
            if (Collected) return;
            Collected = true;
            Sfx.Play(SfxId.Pickup);
            gameObject.SetActive(false);
            CollectedEvent?.Invoke(this);
            onCollected?.Invoke();
        }
    }
}
