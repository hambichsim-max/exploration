using System.Collections;
using BelowTheFlame.Core;
using UnityEngine;
using UnityEngine.Events;

namespace BelowTheFlame.Dialogue
{
    /// <summary>
    /// 위치 기반 대화 오브젝트. 씬에 빈 오브젝트로 두고 Trigger 콜라이더 크기·위치로 대화가 뜨는 곳을 정한다.
    ///   - playOnStart: 게임이 시작(Playing)되면 바로 재생 (시작하자마자 불씨가 말하기)
    ///   - 아니면 플레이어가 콜라이더에 들어올 때 재생
    /// 대화가 끝나면: 목표 UI 변경 → nextObjects 켜기 → onFinished.
    /// nextObjects는 시작할 때 꺼 두므로, 이 대화를 하지 않으면 다음 대화 오브젝트가 뜨지 않는다.
    /// </summary>
    public class DialogueTrigger : MonoBehaviour
    {
        [SerializeField] private DialogueData dialogue;
        [SerializeField] private bool playOnStart;
        [Tooltip("playOnStart일 때 게임 시작 후 기다리는 시간(초)")]
        [SerializeField] private float startDelay = 0.5f;

        [Tooltip("이 대화가 끝나야 켜지는 오브젝트 (다음 DialogueTrigger 등). 시작할 때 자동으로 꺼진다")]
        [SerializeField] private GameObject[] nextObjects = new GameObject[0];
        [SerializeField] private UnityEvent onFinished;
        [Tooltip("대화가 시작될 때 (첫 줄이 뜨기 전)")]
        [SerializeField] private UnityEvent onStarted;
        [Tooltip("대화 중 카메라가 비출 화자 (NPC). 비우면 카메라를 돌리지 않는다 (T74·T77)")]
        [SerializeField] private Transform speaker;
        [Tooltip("대화 중 화자가 플레이어 쪽으로 돌아선다 (앉아 있는 NPC는 끈다)")]
        [SerializeField] private bool speakerTurnsToPlayer = true;
        [Tooltip("켜면 대화 범위(이 오브젝트)가 화자(NPC) 위치 + followOffset에 붙어 다닌다 (T96). NPC를 옮겨도 범위가 따라간다")]
        [SerializeField] private bool followSpeaker;
        [Tooltip("화자 기준 범위 위치 (월드 축, m). 0이면 NPC 발밑이 중심")]
        [SerializeField] private Vector3 followOffset;
        [Tooltip("켜면 플레이어가 범위에 들어와도 땅(발판)에 발이 닿을 때까지 기다렸다가 재생한다 (뛰어내려 착지하는 곳: 대화가 공중에서 시작되면 대화 중 멈춰 공중에 뜬다)")]
        [SerializeField] private bool waitUntilGrounded;

        public bool Done { get; private set; }
        private bool started;

        private void Awake()
        {
            HideChain(this, new System.Collections.Generic.HashSet<DialogueTrigger>());
            Follow();
        }

        // 다음 대화들을 연쇄 끝까지 꺼 둔다. Awake 순서는 정해져 있지 않아서, 앞 대화가 중간 대화를 먼저 꺼 버리면
        // 중간 대화의 Awake가 돌지 않아 그 뒤 대화(playOnStart 등)가 켜진 채 남아 시작하자마자 재생될 수 있다.
        private static void HideChain(DialogueTrigger t, System.Collections.Generic.HashSet<DialogueTrigger> seen)
        {
            if (!seen.Add(t)) return;
            foreach (var go in t.nextObjects)
            {
                if (go == null) continue;
                go.SetActive(false);
                foreach (var next in go.GetComponentsInChildren<DialogueTrigger>(true)) HideChain(next, seen);
            }
        }

        // 화자가 대화 중 돌아서도 범위는 돌지 않게 위치만 맞춘다 (매 프레임: 걸어 다니는 NPC 대비)
        private void FixedUpdate() => Follow();

        private void Follow()
        {
            if (!followSpeaker || speaker == null) return;
            var p = speaker.position + followOffset;
            if ((transform.position - p).sqrMagnitude > 1e-6f) transform.position = p;
        }

        private IEnumerator Start()
        {
            if (!playOnStart) yield break;
            // 타이틀·스토리 컷이 끝나 실제 플레이가 시작될 때까지 기다린다
            while (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) yield return null;
            if (startDelay > 0f) yield return new WaitForSeconds(startDelay);
            PlayNow();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!playOnStart && other.CompareTag("Player")) PlayWhenReady(other.transform);
        }

        private bool waiting;

        private void PlayWhenReady(Transform player)
        {
            if (!waitUntilGrounded) { PlayNow(); return; }
            if (!waiting && !started) StartCoroutine(WaitGrounded(player.GetComponentInParent<Player.PlayerController>()));
        }

        private IEnumerator WaitGrounded(Player.PlayerController pc)
        {
            waiting = true;
            while (pc != null && !pc.IsGrounded) yield return null;
            waiting = false;
            PlayNow();
        }

        // 앞 대화가 끝나 이 범위가 켜질 때 플레이어가 이미 안에 서 있으면 OnTriggerEnter가 오지 않는다
        // (CharacterController는 움직일 때만 들어옴을 알린다). 켜진 직후 한 번 겹침을 직접 확인한다.
        private void OnEnable()
        {
            if (!playOnStart && !started) StartCoroutine(CheckAlreadyInside());
        }

        private IEnumerator CheckAlreadyInside()
        {
            yield return new WaitForFixedUpdate();
            var box = GetComponent<BoxCollider>();
            if (box == null || !box.enabled || started) yield break;
            Vector3 center = transform.TransformPoint(box.center);
            Vector3 half = Vector3.Scale(box.size, transform.lossyScale) * 0.5f;
            foreach (var c in Physics.OverlapBox(center, half, transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                if (c.CompareTag("Player")) { PlayWhenReady(c.transform); yield break; }
        }

        public void PlayNow()
        {
            if (started) return;
            started = true;
            onStarted?.Invoke();
            if (DialogueBox.Instance == null)
            {
                Debug.LogWarning("씬에 DialogueBox(DialogueUI 프리팹)가 없습니다", this);
                Finish();
                return;
            }
            if (speaker != null)
            {
                // 대화 카메라가 있으면 NPC만 비추고, 없으면 플레이 카메라를 화자 쪽으로 돌린다
                if (DialogueCamera.Instance != null) DialogueCamera.Instance.Show(speaker, speakerTurnsToPlayer);
                else if (Rig != null) Rig.FocusOn(speaker.position + Vector3.up * 1.2f);
            }
            DialogueBox.Instance.Play(dialogue, Finish);
        }

        private static Player.CameraRig Rig
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && gm.Player != null ? gm.Player.GetComponentInChildren<Player.CameraRig>() : null;
            }
        }

        private void Finish()
        {
            Done = true;
            if (speaker != null)
            {
                if (DialogueCamera.Instance != null && DialogueCamera.Instance.Speaker == speaker) DialogueCamera.Instance.Hide();
                if (Rig != null) Rig.ClearFocus();
            }
            if (dialogue != null && !string.IsNullOrEmpty(dialogue.objectiveAfter))
                GameEvents.RaiseObjectiveChanged(dialogue.objectiveAfter);
            if (dialogue != null && dialogue.startQuest != null)
                Quest.QuestManager.Instance.Begin(dialogue.startQuest);
            foreach (var go in nextObjects) if (go != null) go.SetActive(true);
            onFinished?.Invoke();
        }

        private void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            Gizmos.color = Done ? new Color(0.5f, 0.5f, 0.5f, 0.6f) : new Color(1f, 0.6f, 0.2f, 0.8f);
            // 화자를 따라가는 범위는 에디터에서도 화자 기준 자리에 그린다
            Vector3 pos = followSpeaker && speaker != null ? speaker.position + followOffset : transform.position;
            Gizmos.matrix = Matrix4x4.TRS(pos, transform.rotation, transform.lossyScale);
            if (box != null) Gizmos.DrawWireCube(box.center, box.size);
            else Gizmos.DrawWireSphere(Vector3.zero, 0.4f);
        }
    }
}
