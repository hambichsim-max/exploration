using System.Collections.Generic;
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

        private const string OutlineShader = "BelowTheFlame/Outline";
        private const string MaskShader = "BelowTheFlame/OutlineMask";
        private static readonly int ColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int WidthId = Shader.PropertyToID("_Width");
        private static readonly int CenterId = Shader.PropertyToID("_CenterWS");
        private static readonly Dictionary<Mesh, Mesh> smoothCache = new Dictionary<Mesh, Mesh>();
        private static Material sharedMat, maskMat;

        private readonly List<Renderer> outlines = new List<Renderer>();
        private readonly List<Renderer> sources = new List<Renderer>();   // outlines[i]를 만든 원래 렌더러
        private Player.IInteractable interactable;
        private MaterialPropertyBlock mpb;
        private bool? shown;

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
            if (outline) BuildOutlines();
            SetShown(false);
        }

        private void Update()
        {
            if (outlines.Count == 0) return;
            bool show = quest != null && QuestManager.Instance != null && QuestManager.Instance.StatusOf(quest) == QuestStatus.Active;
            if (show && outlineOnlyWhenUsable && interactable != null) show = interactable.CanInteract;
            SetShown(show);
            if (!show) return;

            float k = pulse > 0f ? 1f - pulse * 0.5f * (1f + Mathf.Sin(Time.time * pulseSpeed * Mathf.PI)) : 1f;
            var c = outlineColor * k; c.a = outlineColor.a;
            mpb ??= new MaterialPropertyBlock();
            mpb.SetColor(ColorId, c);
            mpb.SetFloat(WidthId, outlineWidth);
            for (int i = 0; i < outlines.Count; i++)
            {
                if (outlines[i] == null) continue;
                // 껍질 방향을 맞추는 기준점: 원래 부품의 중심 (회전하는 손잡이도 매 프레임 따라간다)
                mpb.SetVector(CenterId, sources[i] != null ? sources[i].bounds.center : outlines[i].transform.position);
                outlines[i].SetPropertyBlock(mpb);
            }
        }

        private void SetShown(bool on)
        {
            if (shown == on) return;
            shown = on;
            foreach (var r in outlines) if (r != null) r.enabled = on;
        }

        // 렌더러마다 자식 둘을 만든다: 물체 자리를 스텐실로 찍는 마스크(원래 메쉬) + 바깥으로 부풀린 껍질(매끈한 법선 사본).
        // 껍질은 마스크가 찍힌 곳을 피해 그려지므로 물체 바깥 테두리만 남는다.
        // 메쉬를 부모에 그대로 붙이므로 회전하는 손잡이 등도 같이 따라간다.
        private void BuildOutlines()
        {
            if (outlineMaterial != null) sharedMat = outlineMaterial;
            if (outlineMaskMaterial != null) maskMat = outlineMaskMaterial;
            if (sharedMat == null) sharedMat = MakeMat(OutlineShader);
            if (maskMat == null) maskMat = MakeMat(MaskShader);
            if (sharedMat == null || maskMat == null) return;

            var skip = new HashSet<Renderer>(exclude);
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (skip.Contains(r) || r.name.StartsWith("_Outline")) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                outlines.Add(AddShell(r, "_OutlineMask", mf.sharedMesh, maskMat)); sources.Add(r);
                outlines.Add(AddShell(r, "_Outline", Smoothed(mf.sharedMesh), sharedMat)); sources.Add(r);
            }
            // 캐릭터(스킨드 메쉬)는 같은 뼈대를 쓰는 껍질을 옆에 붙인다 → 자세가 바뀌어도 따라간다
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skip.Contains(r) || r.name.StartsWith("_Outline") || r.sharedMesh == null) continue;
                outlines.Add(AddSkinnedShell(r, "_OutlineMask", r.sharedMesh, maskMat)); sources.Add(r);
                outlines.Add(AddSkinnedShell(r, "_Outline", Smoothed(r.sharedMesh), sharedMat)); sources.Add(r);
            }
        }

        private Material MakeMat(string shader)
        {
            var sh = Shader.Find(shader);
            if (sh == null) { Debug.LogWarning($"{shader} 셰이더가 없습니다", this); return null; }
            return new Material(sh) { name = shader + " (runtime)" };
        }

        private static Renderer AddSkinnedShell(SkinnedMeshRenderer src, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.layer = src.gameObject.layer;
            go.transform.SetParent(src.transform.parent, false);
            go.transform.localPosition = src.transform.localPosition;
            go.transform.localRotation = src.transform.localRotation;
            go.transform.localScale = src.transform.localScale;
            var r = go.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh;
            r.bones = src.bones;
            r.rootBone = src.rootBone;
            r.localBounds = src.localBounds;
            var mats = new Material[mesh.subMeshCount];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return r;
        }

        private static Renderer AddShell(Renderer src, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.layer = src.gameObject.layer;
            go.transform.SetParent(src.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            var mats = new Material[mesh.subMeshCount];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return r;
        }

        // 모서리가 각진 메쉬는 같은 위치의 정점이 법선을 나눠 가져 껍질이 벌어진다.
        // 위치가 같은 정점끼리 법선을 평균 내 UV3에 담는다 (메쉬마다 한 번만).
        private static Mesh Smoothed(Mesh src)
        {
            if (smoothCache.TryGetValue(src, out var m) && m != null) return m;
            // 읽을 수 없는 메쉬(Read/Write 꺼짐)는 원래 법선으로 껍질을 만든다
            if (!src.isReadable) { smoothCache[src] = src; return src; }
            m = Object.Instantiate(src);
            m.name = src.name + " (outline)";
            var v = src.vertices;
            var n = src.normals;
            var sum = new Dictionary<Vector3, Vector3>();
            for (int i = 0; i < v.Length; i++)
            {
                var key = new Vector3(Mathf.Round(v[i].x * 1e4f), Mathf.Round(v[i].y * 1e4f), Mathf.Round(v[i].z * 1e4f));
                sum.TryGetValue(key, out var s);
                sum[key] = s + (n.Length == v.Length ? n[i] : Vector3.zero);
            }
            var smooth = new List<Vector3>(v.Length);
            for (int i = 0; i < v.Length; i++)
            {
                var key = new Vector3(Mathf.Round(v[i].x * 1e4f), Mathf.Round(v[i].y * 1e4f), Mathf.Round(v[i].z * 1e4f));
                smooth.Add(sum[key].normalized);
            }
            m.SetUVs(3, smooth);
            smoothCache[src] = m;
            return m;
        }
    }
}
