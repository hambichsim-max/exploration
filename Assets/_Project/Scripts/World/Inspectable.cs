using BelowTheFlame.Audio;
using BelowTheFlame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace BelowTheFlame.World
{
    /// <summary>
    /// E로 한 번 조사·조작하는 물건 (관문소 기록, 하역 레버 등). 사라지지 않고 그 자리에 남는다.
    /// 쓰고 나면 onUsed (대화 재생·문 열기 등). 부탁 전 잠금·외곽선은 QuestGate가 맡는다.
    /// </summary>
    public class Inspectable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "E · 조사하기";
        [Tooltip("켜 두면 이 오브젝트가 켜져 있어도 앞 단계가 끝나기 전엔 쓸 수 없다 (SetUsable(true)로 연다)")]
        [SerializeField] private bool startLocked;
        [Tooltip("조작할 때 움직일 부품 (레버 손잡이 등). 비우면 움직이지 않는다")]
        [SerializeField] private Transform handle;
        [SerializeField] private Vector3 handleRotation = new Vector3(-70f, 0f, 0f);
        [SerializeField] private SfxId sound = SfxId.Pickup;
        [SerializeField] private UnityEvent onUsed;

        public bool Used { get; private set; }
        public bool Locked { get; private set; }
        public string Prompt => prompt;
        public bool CanInteract => !Used && !Locked;

        private Quaternion from, to;
        private float t = -1f;

        private void Awake() => Locked = startLocked;

        public void SetUsable(bool usable) => Locked = !usable;

        public void Interact(PlayerInteraction by)
        {
            if (!CanInteract) return;
            Used = true;
            Sfx.Play(sound);
            if (handle != null)
            {
                from = handle.localRotation;
                to = from * Quaternion.Euler(handleRotation);
                t = 0f;
            }
            onUsed?.Invoke();
        }

        private void Update()
        {
            if (t < 0f || handle == null) return;
            t = Mathf.Min(1f, t + Time.deltaTime / 0.4f);
            handle.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            if (t >= 1f) t = -1f;
        }
    }
}
