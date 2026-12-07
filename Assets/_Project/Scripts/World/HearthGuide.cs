using BelowTheFlame.Visual;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// 표현 전용 (T105): 고대 화로(MainHearth)가 "지금 불을 붙일 수 있는" 동안 빛나는 외곽선을 두른다.
    /// 앞 구역을 끝내 봉인이 풀리면(requiredPuzzleIds 충족) 외곽선이 켜지고, 불을 붙이면 꺼진다.
    /// MainHearth와 같은 오브젝트에 붙인다.
    /// </summary>
    [RequireComponent(typeof(MainHearth))]
    public class HearthGuide : MonoBehaviour
    {
        [Tooltip("1보다 크면 블룸으로 빛난다")]
        [SerializeField, ColorUsage(false, true)] private Color outlineColor = new Color(3.6f, 1.5f, 0.3f, 1f);
        [Tooltip("외곽선 두께 (화면 픽셀, 1080p 기준)")]
        [SerializeField, Min(0f)] private float outlineWidth = 8f;
        [SerializeField, Range(0f, 1f)] private float pulse = 0.35f;
        [SerializeField] private float pulseSpeed = 1.6f;
        [Tooltip("외곽선을 두르지 않을 렌더러 (바닥 문양 등)")]
        [SerializeField] private Renderer[] exclude = new Renderer[0];

        private MainHearth hearth;
        private readonly OutlineShells shells = new OutlineShells();

        /// <summary>지금 외곽선이 보이는가 (봉인이 풀렸고 아직 불을 붙이지 않음).</summary>
        public bool ShowingOutline => hearth != null && hearth.State == HearthState.Dormant && hearth.IsUnlockConditionMet;

        private void Awake()
        {
            hearth = GetComponent<MainHearth>();
            shells.Build(transform, exclude);
            shells.SetShown(false);
        }

        private void Update()
        {
            if (shells.Count == 0) return;
            bool show = ShowingOutline;
            shells.SetShown(show);
            if (show) shells.Apply(outlineColor, outlineWidth, pulse, pulseSpeed);
        }
    }
}
