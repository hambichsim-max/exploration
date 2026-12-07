using System.Collections.Generic;
using UnityEngine;

namespace BelowTheFlame.Visual
{
    /// <summary>
    /// 물체 둘레에 빛나는 외곽선을 두르는 공용 도구 (QuestGate·HearthGuide가 같이 쓴다).
    /// 렌더러마다 자식 둘을 만든다: 물체 자리를 스텐실로 찍는 마스크(원래 메쉬) + 바깥으로 부풀린 껍질(매끈한 법선 사본).
    /// 껍질은 마스크가 찍힌 곳을 피해 그려지므로 물체 바깥 테두리만 남는다.
    /// </summary>
    public class OutlineShells
    {
        private const string OutlineShader = "BelowTheFlame/Outline";
        private const string MaskShader = "BelowTheFlame/OutlineMask";
        private static readonly int ColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int WidthId = Shader.PropertyToID("_Width");
        private static readonly int CenterId = Shader.PropertyToID("_CenterWS");
        private static readonly Dictionary<Mesh, Mesh> smoothCache = new Dictionary<Mesh, Mesh>();
        private static Material sharedMat, maskMat;

        private readonly List<Renderer> outlines = new List<Renderer>();
        private readonly List<Renderer> sources = new List<Renderer>();   // outlines[i]를 만든 원래 렌더러
        private MaterialPropertyBlock mpb;
        private bool? shown;

        public int Count => outlines.Count;

        /// <summary>root 아래 렌더러마다 껍질을 만든다. 머티리얼을 비우면 셰이더를 이름으로 찾는다.</summary>
        public void Build(Transform root, IEnumerable<Renderer> exclude, Material outlineMaterial = null, Material outlineMaskMaterial = null)
        {
            if (outlineMaterial != null) sharedMat = outlineMaterial;
            if (outlineMaskMaterial != null) maskMat = outlineMaskMaterial;
            if (sharedMat == null) sharedMat = MakeMat(OutlineShader, root);
            if (maskMat == null) maskMat = MakeMat(MaskShader, root);
            if (sharedMat == null || maskMat == null) return;

            var skip = exclude != null ? new HashSet<Renderer>(exclude) : new HashSet<Renderer>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (skip.Contains(r) || r.name.StartsWith("_Outline")) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                outlines.Add(AddShell(r, "_OutlineMask", mf.sharedMesh, maskMat)); sources.Add(r);
                outlines.Add(AddShell(r, "_Outline", Smoothed(mf.sharedMesh), sharedMat)); sources.Add(r);
            }
            // 캐릭터(스킨드 메쉬)는 같은 뼈대를 쓰는 껍질을 옆에 붙인다 → 자세가 바뀌어도 따라간다
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skip.Contains(r) || r.name.StartsWith("_Outline") || r.sharedMesh == null) continue;
                outlines.Add(AddSkinnedShell(r, "_OutlineMask", r.sharedMesh, maskMat)); sources.Add(r);
                outlines.Add(AddSkinnedShell(r, "_Outline", Smoothed(r.sharedMesh), sharedMat)); sources.Add(r);
            }
        }

        public void SetShown(bool on)
        {
            if (shown == on && !on) return;
            shown = on;
            // 원래 부품이 꺼져 있으면(숨긴 모델) 외곽선도 그리지 않는다 → 보이지 않는 물체에 테두리만 뜨지 않게
            for (int i = 0; i < outlines.Count; i++)
                if (outlines[i] != null) outlines[i].enabled = on && sources[i] != null && sources[i].enabled;
        }

        /// <summary>보이는 동안 매 프레임 부른다: 색(밝기 맥동 포함)·두께·껍질 기준점.</summary>
        public void Apply(Color color, float width, float pulse, float pulseSpeed)
        {
            float k = pulse > 0f ? 1f - pulse * 0.5f * (1f + Mathf.Sin(Time.time * pulseSpeed * Mathf.PI)) : 1f;
            var c = color * k; c.a = color.a;
            mpb ??= new MaterialPropertyBlock();
            mpb.SetColor(ColorId, c);
            mpb.SetFloat(WidthId, width);
            for (int i = 0; i < outlines.Count; i++)
            {
                if (outlines[i] == null) continue;
                // 껍질 방향을 맞추는 기준점: 원래 부품의 중심 (회전하는 손잡이도 매 프레임 따라간다)
                mpb.SetVector(CenterId, sources[i] != null ? sources[i].bounds.center : outlines[i].transform.position);
                outlines[i].SetPropertyBlock(mpb);
            }
        }

        private static Material MakeMat(string shader, Object context)
        {
            var sh = Shader.Find(shader);
            if (sh == null) { Debug.LogWarning($"{shader} 셰이더가 없습니다", context); return null; }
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
            SetupRenderer(r, mesh, mat);
            return r;
        }

        private static Renderer AddShell(Renderer src, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.layer = src.gameObject.layer;
            go.transform.SetParent(src.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            SetupRenderer(r, mesh, mat);
            return r;
        }

        private static void SetupRenderer(Renderer r, Mesh mesh, Material mat)
        {
            var mats = new Material[mesh.subMeshCount];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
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
