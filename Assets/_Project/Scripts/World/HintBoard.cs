using BelowTheFlame.Audio;
using BelowTheFlame.Dialogue;
using BelowTheFlame.Player;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// 벽에 걸린 도면·안내판 (T105). E를 누를 때마다 대화(그림 줄 포함)를 다시 보여 준다.
    /// 한 번 쓰면 끝나는 Inspectable과 달리 몇 번이고 다시 볼 수 있다 (예: 공방 회전석·분배기 도면).
    /// </summary>
    public class HintBoard : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "E · 도면 보기";
        [Tooltip("보여 줄 대화. 줄의 image에 도면 그림을 넣는다")]
        [SerializeField] private DialogueData dialogue;
        [SerializeField] private SfxId sound = SfxId.Pickup;

        public string Prompt => prompt;
        public bool CanInteract => dialogue != null && DialogueBox.Instance != null && !DialogueBox.Instance.IsPlaying;

        public void Interact(PlayerInteraction by)
        {
            if (!CanInteract) return;
            Sfx.Play(sound);
            DialogueBox.Instance.Play(dialogue);
        }
    }
}
