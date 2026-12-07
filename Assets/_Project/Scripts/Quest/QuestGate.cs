using UnityEngine;

namespace BelowTheFlame.Quest
{
    /// <summary>
    /// 퀘스트가 시작되기 전(부탁 대화가 끝나기 전)에는 이 오브젝트와 상호작용할 수 없게 막고,
    /// 시작된 뒤 끝날 때까지는 외곽선을 둘러 "이제 이걸 하면 된다"를 보여 준다.
    /// 상호작용 대상(QuestItem, RotatingStone, NoticeBoardTask, PushableBlock 등)의 같은 오브젝트나 부모에 붙인다.
    /// 막는 쪽: PlayerInteraction(E 대상)·PlayerController(밀기)가 QuestGate.Allows로 확인한다.
    /// </summary>
    public class QuestGate : MonoBehaviour
    {
        [Tooltip("이 퀘스트가 시작돼야 상호작용할 수 있다 (비우면 막지 않음)")]
        [SerializeField] private QuestData quest;

        [Header("외곽선")]
        [SerializeField] private bool outline = true;
        [Tooltip("켜면 대상이 지금 쓸 수 있을 때(IInteractable.CanInteract)만 외곽선을 보인다. 게시판처럼 앞 단계가 끝나야 쓰는 것")]
        [SerializeField] private bool outlineOnlyWhenUsable;
        [Tooltip("1보다 크면 블룸으로 빛난다")]
        [SerializeField, ColorUsage(false, true)] private Color outlineColor = new Color(3.2f, 1.7f, 0.35f, 1f);
        [Tooltip("외곽선 두께 (화면 픽셀, 1080p 기준)")]
        [SerializeField, Min(0f)] private float outlineWidth = 7f;
        [Tooltip("밝기가 오르내리는 정도 (0이면 고정)")]
        [SerializeField, Range(0f, 1f)] private float pulse = 0.2f;
        [SerializeField] private float pulseSpeed = 2.5f;
        [Tooltip("외곽선을 두르지 않을 렌더러 (물줄기 등)")]
        [SerializeField] private Renderer[] exclude = new Renderer[0];
        [Tooltip("외곽선 머티리얼 (BelowTheFlame/Outline 셰이더). 비우면 셰이더를 이름으로 찾는다")]
        [SerializeField] private Material outlineMaterial;
        [Tooltip("외곽선 마스크 머티리얼 (BelowTheFlame/OutlineMask 셰이더). 비우면 셰이더를 이름으로 찾는다")]
        [SerializeField] private Material outlineMaskMaterial;

        private readonly Visual.OutlineShells shells = new Visual.OutlineShells();
        private Player.IInteractable interactable;

        public QuestData Quest => quest;

        /// <summary>퀘스트가 시작됐는가 (막지 않는 상태).</summary>
        public bool Open => quest == null || QuestManager.Instance == null || QuestManager.Instance.StatusOf(quest) != QuestStatus.NotStarted;

        /// <summary>c(또는 그 부모)에 QuestGate가 있으면 열려 있을 때만 true. 없으면 항상 true.</summary>
        public static bool Allows(Component c)
        {
            if (c == null) return true;
            var g = c.GetComponentInParent<QuestGate>();
            return g == null || g.Open;
        }

        private void Awake()
        {
            interactable = GetComponentInChildren<Player.IInteractable>(true);
            if (outline) shells.Build(transform, exclude, outlineMaterial, outlineMaskMaterial);
            shells.SetShown(false);
        }

        private void Update()
        {
            if (shells.Count == 0) return;
            bool show = quest != null && QuestManager.Instance != null && QuestManager.Instance.StatusOf(quest) == QuestStatus.Active;
            if (show && outlineOnlyWhenUsable && interactable != null) show = interactable.CanInteract;
            shells.SetShown(show);
            if (show) shells.Apply(outlineColor, outlineWidth, pulse, pulseSpeed);
        }
    }
}
