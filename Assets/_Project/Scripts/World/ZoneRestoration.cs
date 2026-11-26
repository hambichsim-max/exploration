using System.Collections.Generic;
using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// T53 구역 복구. 같은 ZoneID의 고대 화로가 처음 활성화되면 등록된 복구 대상에 복구를 요청한다.
    /// 상태와 연출을 분리한다: 최초 활성화 때만 연출을 재생하고, 이미 복구된 구역은 상태만 유지한다.
    /// 복구 기록은 GameManager(세션)에 남는다. 틱: World 그룹 (지연 시간).
    /// </summary>
    public class ZoneRestoration : MonoBehaviour, ITickable
    {
        [SerializeField] private string zoneId = "zone1";
        [Tooltip("이 화로만 복구를 일으킨다. 비우면 같은 구역의 어떤 화로든")]
        [SerializeField] private string linkedHearthId = "";
        [Tooltip("화로 활성화 후 복구 시작까지 (초, 게임 시간)")]
        [SerializeField] private float restorationDelay = 0.6f;
        [Tooltip("비우면 자식에서 찾는다")]
        [SerializeField] private RestorationTarget[] targets = new RestorationTarget[0];

        public string ZoneId => zoneId;
        public bool IsRestored { get; private set; }
        public bool HasPlayedRestoration { get; private set; }

        private float pendingTimer = -1f;
        private readonly List<RestorationTarget> list = new List<RestorationTarget>();

        private void Awake()
        {
            if (targets != null) foreach (var t in targets) if (t != null) list.Add(t);
            if (list.Count == 0) list.AddRange(GetComponentsInChildren<RestorationTarget>(true));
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

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.IsZoneRestored(zoneId)) Restore(playEffect: false);
        }

        private void OnHearthActivated(string hearthId, string zone)
        {
            if (zone != zoneId || IsRestored || pendingTimer >= 0f) return;
            if (!string.IsNullOrEmpty(linkedHearthId) && hearthId != linkedHearthId) return;
            pendingTimer = 0f;
            if (restorationDelay <= 0f) Restore(playEffect: true);
        }

        public void Tick(TickGroup group, float dt)
        {
            if (pendingTimer < 0f || IsRestored) return;
            pendingTimer += dt;
            if (pendingTimer >= restorationDelay) Restore(playEffect: true);
        }

        /// <summary>복구 적용. playEffect=false면 상태만 (사망 복귀·재로드).</summary>
        public void Restore(bool playEffect)
        {
            if (IsRestored) return;
            IsRestored = true;
            pendingTimer = -1f;
            if (playEffect) HasPlayedRestoration = true;
            foreach (var t in list) if (t != null) t.Restore(playEffect);
            var gm = GameManager.Instance;
            if (gm != null) gm.MarkZoneRestored(zoneId);
            GameEvents.RaiseZoneRestored(zoneId);
        }
    }

    /// <summary>복구 대상 공통. 한 번만 복구되고, 연출 재생 여부를 받는다.</summary>
    public abstract class RestorationTarget : MonoBehaviour
    {
        public bool IsRestored { get; private set; }
        /// <summary>연출이 실제로 재생된 횟수 (검증용).</summary>
        public int EffectPlayCount { get; private set; }

        public void Restore(bool playEffect)
        {
            if (IsRestored) return;
            IsRestored = true;
            if (playEffect) EffectPlayCount++;
            OnRestore(playEffect);
        }

        protected abstract void OnRestore(bool playEffect);
    }
}
