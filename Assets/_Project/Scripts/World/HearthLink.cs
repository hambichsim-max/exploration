using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// T60 (선택) 활성화된 두 화로 사이의 빛 연결. 시각 표현만 담당한다 (경로 탐색·연결망 계산 없음).
    /// 미리 지정한 경로(LineRenderer 점)를 두 화로가 모두 활성화되면 켜고, 불씨 몇 개가 경로를 따라 흐른다.
    /// 틱: World 그룹 (불씨 이동).
    /// </summary>
    public class HearthLink : MonoBehaviour, ITickable
    {
        [SerializeField] private string startHearthId = "HEARTH_00";
        [SerializeField] private string endHearthId = "HEARTH_01";
        [Tooltip("연결 표현 오브젝트 (경로 = LineRenderer 점)")]
        [SerializeField] private LineRenderer connection;
        [SerializeField] private Transform[] embers = new Transform[0];
        [Tooltip("불씨 이동 속도 (m/s)")]
        [SerializeField] private float emberSpeed = 6f;

        public string StartHearthId => startHearthId;
        public string EndHearthId => endHearthId;
        public bool IsConnectionVisible { get; private set; }

        private Vector3[] points = new Vector3[0];
        private float[] cumulative = new float[0];
        private float length;
        private float travel;

        private void Awake()
        {
            if (connection != null)
            {
                points = new Vector3[connection.positionCount];
                connection.GetPositions(points);
                if (!connection.useWorldSpace)
                    for (int i = 0; i < points.Length; i++) points[i] = connection.transform.TransformPoint(points[i]);
            }
            cumulative = new float[points.Length];
            for (int i = 1; i < points.Length; i++) cumulative[i] = cumulative[i - 1] + Vector3.Distance(points[i - 1], points[i]);
            length = points.Length > 0 ? cumulative[points.Length - 1] : 0f;
            SetVisible(false);
        }

        private void OnEnable()
        {
            GameManager.Register(TickGroup.World, this);
            GameEvents.HearthActivated += OnHearthActivated;
        }

        private void OnDisable()
        {
            GameManager.Unregister(TickGroup.World, this);
            GameEvents.HearthActivated -= OnHearthActivated;
        }

        private void Start() => Refresh();

        private void OnHearthActivated(string hearthId, string zoneId) => Refresh();

        private void Refresh()
        {
            var gm = GameManager.Instance;
            SetVisible(gm != null && gm.IsHearthActivated(startHearthId) && gm.IsHearthActivated(endHearthId));
        }

        private void SetVisible(bool on)
        {
            IsConnectionVisible = on;
            if (connection != null) connection.enabled = on;
            foreach (var e in embers) if (e != null) e.gameObject.SetActive(on);
        }

        public void Tick(TickGroup group, float dt)
        {
            if (!IsConnectionVisible || length <= 0f || embers.Length == 0) return;
            travel = (travel + emberSpeed * dt) % length;
            for (int i = 0; i < embers.Length; i++)
            {
                if (embers[i] == null) continue;
                float d = (travel + length * i / embers.Length) % length;
                embers[i].position = PointAt(d);
            }
        }

        private Vector3 PointAt(float d)
        {
            for (int i = 1; i < points.Length; i++)
            {
                if (d > cumulative[i]) continue;
                float seg = cumulative[i] - cumulative[i - 1];
                return Vector3.Lerp(points[i - 1], points[i], seg > 0f ? (d - cumulative[i - 1]) / seg : 0f);
            }
            return points.Length > 0 ? points[points.Length - 1] : transform.position;
        }
    }
}
