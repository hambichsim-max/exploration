using BelowTheFlame.Core;
using BelowTheFlame.Player;
using BelowTheFlame.Story;
using UnityEngine;

namespace BelowTheFlame.World
{
    public enum NpcState { Petrified, Reviving, Revived }

    /// <summary>
    /// T56 석화 NPC. 구역 복구(ZoneRestoration)의 대상으로 붙는다.
    /// Petrified(돌 재질, 멈춤) → Reviving(돌빛이 걷히는 연출) → Revived(원래 재질, 대기 동작, E로 대화).
    /// 사망 복귀 후에도 석화로 돌아가지 않는다 (복구는 한 번뿐). 대화는 StoryPlayer를 재사용한다.
    /// </summary>
    public class PetrifiedNpc : RestorationTarget, IInteractable, ITickable
    {
        [SerializeField] private string npcId = "NPC_01";
        [SerializeField] private StorySequence dialogue;
        [SerializeField] private Renderer[] renderers = new Renderer[0];
        [SerializeField] private Material stoneMaterial;
        [SerializeField] private Animator animator;
        [SerializeField] private float reviveDuration = 1.6f;
        [SerializeField] private string promptTalk = "E · 말을 건다";

        public string NpcId => npcId;
        public NpcState State { get; private set; } = NpcState.Petrified;
        public int DialogueCount { get; private set; }

        private Material[][] originals;
        private Material[][] fadeMats;
        private float reviveTimer;

        private void Awake()
        {
            originals = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                originals[i] = renderers[i].sharedMaterials;
                if (stoneMaterial != null && !IsRestored)
                {
                    var arr = new Material[originals[i].Length];
                    for (int k = 0; k < arr.Length; k++) arr[k] = stoneMaterial;
                    renderers[i].sharedMaterials = arr;
                }
            }
            if (animator != null && !IsRestored) animator.speed = 0f;   // 석상: 멈춘 자세
        }

        private void OnEnable() => GameManager.Register(TickGroup.World, this);
        private void OnDisable() => GameManager.Unregister(TickGroup.World, this);

        protected override void OnRestore(bool playEffect)
        {
            if (!playEffect) { FinishRevive(); return; }
            State = NpcState.Reviving;
            reviveTimer = 0f;
            // 원래 재질 위에 돌빛을 덮었다가 걷어낸다
            fadeMats = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || originals[i] == null) continue;
                fadeMats[i] = new Material[originals[i].Length];
                for (int k = 0; k < originals[i].Length; k++)
                {
                    fadeMats[i][k] = new Material(originals[i][k]);
                    fadeMats[i][k].SetColor("_BaseColor", new Color(0.45f, 0.45f, 0.45f));
                    fadeMats[i][k].EnableKeyword("_EMISSION");
                }
                renderers[i].sharedMaterials = fadeMats[i];
            }
        }

        public void Tick(TickGroup group, float dt)
        {
            if (State != NpcState.Reviving) return;
            reviveTimer += dt;
            float k = Mathf.Clamp01(reviveTimer / Mathf.Max(0.01f, reviveDuration));
            for (int i = 0; i < renderers.Length; i++)
            {
                if (fadeMats == null || fadeMats[i] == null) continue;
                foreach (var m in fadeMats[i])
                {
                    m.SetColor("_BaseColor", Color.Lerp(new Color(0.45f, 0.45f, 0.45f), Color.white, k));
                    m.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.2f) * Mathf.Sin(k * Mathf.PI) * 1.5f);   // 불빛이 스며들었다 사라짐
                }
            }
            if (animator != null) animator.speed = k;
            if (k >= 1f) FinishRevive();
        }

        private void FinishRevive()
        {
            State = NpcState.Revived;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null && originals[i] != null) renderers[i].sharedMaterials = originals[i];
            if (animator != null) animator.speed = 1f;
        }

        // ---------- 대화 (E) ----------

        public bool CanInteract => State == NpcState.Revived && (StoryPlayer.Instance == null || !StoryPlayer.Instance.IsPlaying);
        public string Prompt => promptTalk;

        public void Interact(PlayerInteraction by) => Talk();

        public bool Talk()
        {
            if (State != NpcState.Revived) return false;
            DialogueCount++;
            if (dialogue != null && StoryPlayer.Instance != null) StoryPlayer.Instance.Play(dialogue);
            return true;
        }
    }
}
