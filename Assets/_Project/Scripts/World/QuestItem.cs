using BelowTheFlame.Player;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// E로 줍는 물건 (예: 바닥에 떨어진 공고). 주우면 사라지고 Collected가 켜진다.
    /// 몇 개를 모았는지는 이걸 참조하는 쪽(NoticeBoardTask 등)이 센다.
    /// </summary>
    public class QuestItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "E · 줍기";

        public bool Collected { get; private set; }
        public string Prompt => prompt;
        public bool CanInteract => !Collected;

        public void Interact(PlayerInteraction by)
        {
            if (Collected) return;
            Collected = true;
            gameObject.SetActive(false);
        }
    }
}
