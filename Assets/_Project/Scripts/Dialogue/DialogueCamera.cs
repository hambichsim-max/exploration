using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Dialogue
{
    /// <summary>
    /// NPC 대화 카메라 (T77). 화자가 있는 대화가 시작되면 NPC 상반신을 앞에서 비추는 카메라로 바꾸고,
    /// 대화가 끝나면 원래 카메라로 돌아간다. 대화 중에는 플레이어를 숨겨 NPC만 보이게 한다.
    /// virtualCamera는 우선순위가 플레이 카메라보다 높은 CinemachineCamera(Follow·LookAt 없음)이고,
    /// 이 스크립트가 위치만 정해 켜고 끈다 → 전환·블렌드는 CinemachineBrain이 한다.
    /// 서 있는 NPC는 대화 중 플레이어 쪽으로 돌아선다 (앉은 NPC 등은 DialogueTrigger에서 끈다).
    /// </summary>
    public class DialogueCamera : MonoBehaviour
    {
        public static DialogueCamera Instance { get; private set; }

        [SerializeField] private GameObject virtualCamera;
        [Tooltip("머리에서 카메라까지 거리 (m)")]
        [SerializeField] private float distance = 1.7f;
        [Tooltip("카메라를 옆으로 비키는 양 (m). 정면보다 살짝 옆에서 비춘다")]
        [SerializeField] private float side = 0.35f;
        [SerializeField] private float height = 0.05f;
        [Tooltip("머리보다 이만큼 아래를 바라본다 → 얼굴이 화면 위쪽에 와서 아래 대화창에 가리지 않는다 (m)")]
        [SerializeField] private float lookDrop = 0.35f;
        [SerializeField] private float npcTurnSpeed = 360f;
        [SerializeField] private bool hidePlayer = true;

        public bool IsActive { get; private set; }
        public Transform Speaker => speaker;

        private Transform speaker;
        private bool turnSpeaker;
        private Renderer[] hidden;
        private readonly RaycastHit[] hits = new RaycastHit[8];

        private void Awake()
        {
            Instance = this;
            if (virtualCamera != null) virtualCamera.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Show(Transform who, bool turnToPlayer)
        {
            if (who == null || virtualCamera == null) return;
            speaker = who;
            turnSpeaker = turnToPlayer;
            IsActive = true;

            var player = GameManager.Instance != null && GameManager.Instance.Player != null ? GameManager.Instance.Player.transform : null;
            if (player != null)
            {
                // 플레이어는 화자를 바라본다
                Vector3 d = who.position - player.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f) player.rotation = Quaternion.LookRotation(d);
                if (hidePlayer)
                {
                    // 켜져 있던 렌더러만 숨기고 기억한다 (원래 꺼져 있던 것을 대화 뒤에 켜지 않게)
                    var list = new System.Collections.Generic.List<Renderer>();
                    foreach (var r in player.GetComponentsInChildren<Renderer>())
                        if (r.enabled) { r.enabled = false; list.Add(r); }
                    hidden = list.ToArray();
                }
            }
            Place(true);
            virtualCamera.SetActive(true);
        }

        public void Hide()
        {
            if (!IsActive) return;
            IsActive = false;
            speaker = null;
            if (virtualCamera != null) virtualCamera.SetActive(false);
            if (hidden != null) foreach (var r in hidden) if (r != null) r.enabled = true;
            hidden = null;
        }

        private void LateUpdate()
        {
            if (!IsActive || speaker == null) return;
            Place(false);
        }

        private void Place(bool snap)
        {
            var player = GameManager.Instance != null && GameManager.Instance.Player != null ? GameManager.Instance.Player.transform : null;
            if (turnSpeaker && player != null)
            {
                Vector3 d = player.position - speaker.position; d.y = 0f;
                if (d.sqrMagnitude > 0.01f)
                {
                    var target = Quaternion.LookRotation(d);
                    speaker.rotation = snap ? target : Quaternion.RotateTowards(speaker.rotation, target, npcTurnSpeed * Time.unscaledDeltaTime);
                }
            }

            Vector3 head = HeadPoint(speaker);
            Vector3 fwd = speaker.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 want = head + fwd * distance + speaker.right * side + Vector3.up * height;

            // 카메라와 머리 사이를 가리는 물체가 있으면 앞으로 당긴다 (화자·플레이어·트리거는 무시)
            Vector3 dir = want - head; float len = dir.magnitude;
            int n = Physics.SphereCastNonAlloc(head, 0.15f, dir / len, hits, len, ~0, QueryTriggerInteraction.Ignore);
            float best = len;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider.transform;
                if (c.IsChildOf(speaker) || (player != null && c.IsChildOf(player))) continue;
                // 투명 막이(NoClimb·EdgeBlocker 등 보이지 않는 콜라이더)는 시야를 가리지 않으므로 당기지 않는다 (T84)
                var vis = c.GetComponent<Renderer>();
                if (vis == null || !vis.enabled) continue;
                if (hits[i].distance > 0f) best = Mathf.Min(best, hits[i].distance - 0.1f);
            }
            Vector3 pos = head + dir / len * Mathf.Max(0.6f, best);

            var cam = virtualCamera.transform;
            cam.position = pos;
            cam.rotation = Quaternion.LookRotation(head - Vector3.up * lookDrop - pos);
        }

        /// <summary>화자 머리 높이: 렌더러 범위 위쪽에서 조금 내려온 곳.</summary>
        private static Vector3 HeadPoint(Transform who)
        {
            // 보이는 몸체만 센다: 꺼진 렌더러, 파티클(꺼져 있으면 범위가 원점), 외곽선 껍질은 뺀다
            bool any = false;
            Bounds b = default;
            foreach (var r in who.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r.name.StartsWith("_Outline")) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!any) return who.position + Vector3.up * 1.5f;
            float h = b.size.y;
            return new Vector3(who.position.x, b.max.y - Mathf.Min(0.22f, h * 0.14f), who.position.z);
        }
    }
}
