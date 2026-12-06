using BelowTheFlame.Core;
using BelowTheFlame.Fire;
using BelowTheFlame.Player;
using UnityEngine;

namespace BelowTheFlame.Puzzle
{
    /// <summary>
    /// PZ-02 회전 석판. E로 90° 회전, 상태는 정수 0~3. 회전 연출 중에는 입력 무시(연속 입력 방지).
    /// 강불이 닿으면 문양이 발광(단서). MVP는 독립 회전만.
    /// </summary>
    public class RotatingStone : MonoBehaviour, IInteractable, IPuzzlePart
    {
        [SerializeField] private PuzzleController puzzle;
        [SerializeField] private Transform rotor;                 // 회전시킬 메쉬
        [SerializeField, Range(0, 3)] private int startState = 0;
        [SerializeField, Range(0, 3)] private int targetState = 0;
        [SerializeField] private float rotateTime = 0.35f;
        [SerializeField] private Renderer glyphRenderer;          // 문양 Emission
        [SerializeField] private Color glyphGlow = new Color(1f, 0.55f, 0.2f) * 2f;
        [SerializeField] private string prompt = "E · 석판 회전";
        [Tooltip("끄면 E로는 돌릴 수 없다 (망치로 내려쳐 돌리는 장치: HammerHitTarget이 Advance를 부른다)")]
        [SerializeField] private bool allowInteract = true;

        public int State { get; private set; }
        public bool IsSatisfied => State == targetState;
        public string Prompt => prompt;
        // 회전 중(연속 입력 방지)이거나 퍼즐이 이미 풀렸으면 돌릴 수 없다
        public bool CanAdvance => !rotating && (puzzle == null || !puzzle.IsSolved);
        public bool CanInteract => allowInteract && CanAdvance;
        public Transform Rotor => rotor;
        public bool IsRotating => rotating;
        public bool GlyphLit { get; private set; }

        private bool rotating;
        private float t;
        private Quaternion from, to;
        private MaterialPropertyBlock mpb;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            if (rotor == null) rotor = transform;
            mpb = new MaterialPropertyBlock();
            SetStateImmediate(startState);
        }

        public void Interact(PlayerInteraction by)
        {
            if (!CanInteract) return;
            Advance();
        }

        /// <summary>한 단계(90°) 돌린다. 현재 회전에서 이어서 돌므로 중간에 비틀어 둔 상태에서 불러도 된다.</summary>
        public void Advance()
        {
            if (!CanAdvance) return;
            State = (State + 1) % 4;
            from = rotor.localRotation;
            to = Quaternion.Euler(0f, 0f, State * 90f);
            t = 0f;
            rotating = true;
        }

        private void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;

            if (rotating)
            {
                t += Time.deltaTime / rotateTime;
                rotor.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                if (t >= 1f) { rotating = false; if (puzzle != null) puzzle.NotifyChanged(); }
            }

            if (gm.Fire != null && gm.Player != null) UpdateGlyph(gm.Fire, gm.Player.transform.position);
        }

        private void UpdateGlyph(FireController fire, Vector3 playerPos)
        {
            bool lit = fire.IsLit && fire.Mode == FlameMode.High
                       && Vector3.Distance(playerPos, transform.position) <= fire.LightRadius;
            GlyphLit = lit;
            if (glyphRenderer == null) return;
            glyphRenderer.GetPropertyBlock(mpb);
            mpb.SetColor(EmissionId, lit ? glyphGlow : Color.black);
            glyphRenderer.SetPropertyBlock(mpb);
        }

        private void SetStateImmediate(int s)
        {
            State = s;
            rotating = false;
            rotor.localRotation = Quaternion.Euler(0f, 0f, s * 90f);
        }

        public void ResetPart() => SetStateImmediate(startState);
    }
}
