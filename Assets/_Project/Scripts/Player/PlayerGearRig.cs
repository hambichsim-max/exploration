using System;
using System.Collections;
using UnityEngine;

namespace BelowTheFlame.Player
{
    /// <summary>플레이어가 어떤 장비를 어떻게 들고 있는지.</summary>
    public enum GearLoadout
    {
        /// <summary>Stage1: 오른손 망치 + 허리에 꽂은 횃불 (횃불은 장식)</summary>
        HammerAndHipTorch,
        /// <summary>지하세계(다음 스테이지)부터: 망치 없이 오른손에 횃불</summary>
        TorchInHand,
    }

    /// <summary>
    /// 플레이어 모델의 장비 배치(로드아웃)를 관리한다. 판정·조작 로직은 건드리지 않는 표현 담당.
    ///   - Stage1: startLoadout = HammerAndHipTorch → 시작하면 횃불을 허리 옆에 꽂는다.
    ///   - Stage1 마지막 착지 대화(DLG_S9_Landed) onStarted → StowHammerAndTakeTorch():
    ///     화물선(landingFloor) 바닥에 발이 닿으면 망치를 화물선의 빈 오브젝트 자리(dropPoints)에 눕히고
    ///     등 횃불을 오른손으로 옮긴다 (기본 약 3초). 그동안 SceneLoader는 씬 전환을 미룬다.
    ///     이때 CarryOver가 TorchInHand로 정해져, 다음 씬의 PlayerGearRig가 그 상태로 시작한다.
    ///   - 다음 스테이지: startLoadout = TorchInHand (또는 CarryOver로 이어받음).
    ///     Animator에 bool 파라미터(holdingTorchParam)가 있으면 켜 주므로, 횃불 든 걷기·공격 애니메이션을
    ///     그 파라미터나 레이어로 분기하면 된다. LoadoutChanged 이벤트로 다른 스크립트도 반응할 수 있다.
    /// 포즈 값은 뼈 기준 로컬 좌표라 인스펙터에서 바로 다듬을 수 있다.
    /// </summary>
    public class PlayerGearRig : MonoBehaviour
    {
        [Header("시작 로드아웃")]
        [SerializeField] private GearLoadout startLoadout = GearLoadout.HammerAndHipTorch;
        [Tooltip("앞 씬에서 넘겨준 로드아웃(CarryOver)이 있으면 startLoadout 대신 그걸 쓴다")]
        [SerializeField] private bool useCarryOver = true;

        [Header("장비 (비우면 이름으로 찾는다)")]
        [SerializeField] private Transform torch;
        [SerializeField] private Transform hammer;
        [SerializeField] private Transform hipBone;
        [SerializeField] private Transform rightHand;

        [Header("소켓 (씬 뷰에서 끌어 맞추는 위치 표시용 빈 오브젝트)")]
        [Tooltip("허리 횃불 자리. 엉덩이 뼈 아래 빈 오브젝트. 비우면 아래 숫자 값(hipLocal…)을 쓴다.\n" +
                 "횃불이 이미 이 소켓의 자식이면 횃불의 현재 위치를 그대로 쓰므로, 소켓이나 횃불 어느 쪽을 옮겨도 된다")]
        [SerializeField] private Transform hipSocket;
        [Tooltip("오른손 횃불 자리. 오른손 뼈 아래 빈 오브젝트. 비우면 아래 숫자 값(handLocal…)을 쓴다")]
        [SerializeField] private Transform handSocket;

        [Header("소켓이 없을 때 쓰는 값: 허리 횃불 (hipBone 기준)")]
        [SerializeField] private Vector3 hipLocalPosition;
        [SerializeField] private Vector3 hipLocalEuler;

        [Header("소켓이 없을 때 쓰는 값: 오른손 횃불 (rightHand 기준)")]
        [SerializeField] private Vector3 handLocalPosition;
        [SerializeField] private Vector3 handLocalEuler;

        [Header("망치 내려두기: 자리 (씬 뷰에서 끌어 맞추는 빈 오브젝트)")]
        [Tooltip("이 바닥(예: 화물선) 위에 발이 닿은 뒤에 내려두기 시작한다. 비우면 아무 바닥에나 닿으면 시작")]
        [SerializeField] private Transform landingFloor;
        [Tooltip("망치를 눕혀 둘 자리들. 빈 오브젝트의 위치 = 망치 바닥 중심, 회전 = 망치 방향.\n" +
                 "플레이어와 가장 가까우면서 플레이어·다른 콜라이더와 겹치지 않는 자리를 고른다. 화물선 자식으로 두면 같이 움직인다")]
        [SerializeField] private Transform[] dropPoints = new Transform[0];
        [Tooltip("이 거리(m, 수평)보다 플레이어에 가까운 자리는 고르지 않는다 (발과 겹침 방지)")]
        [SerializeField, Min(0f)] private float minPlayerDistance = 0.6f;
        [Tooltip("이 거리(m, 수평)보다 먼 자리는 손이 안 닿으므로 고르지 않는다 (없으면 발 앞 바닥을 찾는다)")]
        [SerializeField, Min(0f)] private float maxReachDistance = 1.0f;

        [Header("망치 내려두기: 자리가 없을 때 쓰는 값 (발 앞 바닥을 찾아본다)")]
        [Tooltip("발 앞 몇 m에 내려둘지 (플레이어 정면 기준)")]
        [SerializeField] private Vector3 dropOffset = new Vector3(0.3f, 0f, 0.45f);
        [Tooltip("바닥에 눕힌 망치의 회전 (플레이어 방향 기준)")]
        [SerializeField] private Vector3 dropEuler = new Vector3(0f, 0f, 90f);
        [SerializeField] private float dropLift = 0.06f;

        [Header("망치 머리 불꽃 (게임용 불꽃: 망치를 내려놓으면 끈다)")]
        [Tooltip("망치 머리를 따라다니는 불꽃 오브젝트. 비우면 망치를 따라가도록 묶인(ParentConstraint) 오브젝트를 찾는다")]
        [SerializeField] private Transform hammerFlame;
        [Tooltip("불빛이 줄어들며 꺼지는 시간")]
        [SerializeField, Min(0f)] private float flameFadeTime = 0.5f;

        [Header("연출 시간 (초) — 기본값 합계 약 3초")]
        [Tooltip("바닥에 닿은 뒤 망치를 내려두기 전까지 숨 고르기")]
        [SerializeField, Min(0f)] private float settleDelay = 0.3f;
        [Tooltip("망치를 들어 올렸다가 바닥에 눕히는 시간")]
        [SerializeField, Min(0.05f)] private float hammerMoveTime = 1.3f;
        [Tooltip("망치를 놓고 횃불을 잡으러 가기 전 멈춤")]
        [SerializeField, Min(0f)] private float betweenDelay = 0.35f;
        [Tooltip("등 횃불을 오른손으로 옮기는 시간")]
        [SerializeField, Min(0.05f)] private float torchMoveTime = 0.85f;
        [Tooltip("횃불을 쥔 뒤 끝났다고 알리기 전 여유 (다음 씬으로 넘어가기 전 보여주는 시간)")]
        [SerializeField, Min(0f)] private float endHold = 0.25f;
        [Tooltip("바닥에 닿기를 기다리는 최대 시간. 넘으면 그냥 시작")]
        [SerializeField, Min(0f)] private float landingTimeout = 6f;

        [Header("애니메이션 연동 (선택)")]
        [Tooltip("Animator에 이 이름의 bool 파라미터가 있으면 TorchInHand일 때 true로 켠다. 없으면 무시")]
        [SerializeField] private string holdingTorchParam = "HoldingTorch";

        /// <summary>씬을 넘어갈 때 다음 씬 플레이어가 이어받을 로드아웃. 쓰고 나면 비운다.</summary>
        public static GearLoadout? CarryOver { get; set; }

        /// <summary>로드아웃이 바뀔 때 (이전, 새 값).</summary>
        public event Action<GearLoadout, GearLoadout> LoadoutChanged;

        public GearLoadout Loadout { get; private set; }
        public Transform Torch => torch;
        /// <summary>장비를 바꾸는 연출 중인지 (착지 대기 포함).</summary>
        public bool Busy => busy;
        /// <summary>씬 어딘가에서 장비 연출이 진행 중이면 true (씬 전환을 미루는 데 쓴다).</summary>
        public static bool AnyBusy => busyCount > 0;
        private static int busyCount;

        private Animator animator;
        private CharacterController controller;
        private bool busy;
        private Vector3 hammerMin, hammerMax;   // 망치 메시 범위 (망치 로컬 좌표)

        private void Awake()
        {
            if (torch == null) torch = FindDeep(transform, "Torch");
            if (hammer == null) hammer = FindDeep(transform, "Hammer");
            if (hipBone == null) hipBone = FindDeep(transform, "mixamorig:Hips");
            if (rightHand == null) rightHand = FindDeep(transform, "mixamorig:RightHand");
            animator = GetComponentInChildren<Animator>();
            controller = GetComponent<CharacterController>();
            if (hammer != null) MeasureLocalBounds(hammer, out hammerMin, out hammerMax);
            if (hammerFlame == null && hammer != null) hammerFlame = FindFollower(transform, hammer);
        }

        // 망치(또는 그 자식)를 따라가도록 ParentConstraint로 묶인 오브젝트 (예: 왼손 Torch → Hammer/FlameAnchor)
        private static Transform FindFollower(Transform root, Transform target)
        {
            foreach (var pc in root.GetComponentsInChildren<UnityEngine.Animations.ParentConstraint>(true))
                for (int i = 0; i < pc.sourceCount; i++)
                {
                    var src = pc.GetSource(i).sourceTransform;
                    if (src != null && src.IsChildOf(target)) return pc.transform;
                }
            return null;
        }

        /// <summary>망치 머리 불꽃을 끈다: 파티클은 새로 안 뿜고 남은 불씨만 사라지게, 불빛은 줄였다가 끈다 (연료 수치는 그대로).</summary>
        public void DouseHammerFlame(bool instant = false)
        {
            if (hammerFlame == null) return;
            foreach (var ps in hammerFlame.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (instant) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                else ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            foreach (var l in hammerFlame.GetComponentsInChildren<Light>(true))
            {
                if (instant || flameFadeTime <= 0f || !isActiveAndEnabled) l.enabled = false;
                else StartCoroutine(FadeOut(l));
            }
        }

        private IEnumerator FadeOut(Light l)
        {
            float i0 = l.intensity;
            for (float e = 0f; e < flameFadeTime && l != null; e += Time.deltaTime)
            {
                l.intensity = Mathf.Lerp(i0, 0f, e / flameFadeTime);
                yield return null;
            }
            if (l != null) l.enabled = false;
        }

        private void OnDisable()
        {
            EndBusy();
        }

        private void Start()
        {
            var first = startLoadout;
            if (useCarryOver && CarryOver.HasValue) { first = CarryOver.Value; CarryOver = null; }
            Loadout = first;
            ApplyImmediate(first);
        }

        /// <summary>로드아웃을 바로 바꾼다 (연출 없이). 망치는 TorchInHand일 때 숨긴다.</summary>
        public void SetLoadout(GearLoadout loadout)
        {
            if (busy) return;
            var prev = Loadout;
            Loadout = loadout;
            ApplyImmediate(loadout);
            if (prev != loadout) LoadoutChanged?.Invoke(prev, loadout);
        }

        /// <summary>
        /// 바닥(landingFloor)에 발이 닿으면 망치를 내려둘 자리(dropPoints)에 눕히고 등 횃불을 오른손으로 옮긴다
        /// (Stage1 마지막). 다음 씬도 횃불 든 상태로 시작.
        /// </summary>
        public void StowHammerAndTakeTorch()
        {
            if (busy || Loadout == GearLoadout.TorchInHand) return;
            CarryOver = GearLoadout.TorchInHand;
            StartCoroutine(StowRoutine());
        }

        private IEnumerator StowRoutine()
        {
            busy = true;
            busyCount++;
            PlayerInputReader.Lock();   // 연출 동안 플레이어 조작을 받지 않는다
            var prev = Loadout;

            // 1) 화물선 바닥에 발이 닿을 때까지 (공중에서 대화 범위에 들어와도 기다린다)
            for (float e = 0f; e < landingTimeout && !IsStandingOnLandingFloor(); e += Time.deltaTime)
                yield return null;
            if (settleDelay > 0f) yield return new WaitForSeconds(settleDelay);

            var ik = EnsureIK();

            // 2) 망치: 무릎을 굽혀 몸을 낮추고, 손에 쥔 채로 바닥 자리까지 가져가 눕힌 뒤 일어선다
            if (hammer != null)
            {
                Transform parent;
                Vector3 pos;
                Quaternion rot;
                if (!FindDropPointPose(out parent, out pos, out rot)) FindDropPose(out parent, out pos, out rot);
                if (ik != null && rightHand != null && hammer.IsChildOf(rightHand))
                    yield return PlaceHammerByHand(ik, parent, pos, rot);
                else
                {
                    ReleaseConstraints(hammer);
                    hammer.SetParent(parent, true);
                    yield return MoveWorld(hammer, pos, rot, hammerMoveTime, 0.35f);
                    DouseHammerFlame();   // 바닥에 놓는 순간 망치 머리 불꽃이 꺼진다
                }
            }
            if (betweenDelay > 0f) yield return new WaitForSeconds(betweenDelay);

            // 3) 등 횃불: 오른손을 뒤로 뻗어 잡고, 손을 앞으로 가져오며 쥔다
            if (torch != null && (handSocket != null || rightHand != null))
            {
                Transform grip = handSocket != null ? handSocket : rightHand;
                Vector3 gripPos = handSocket != null ? Vector3.zero : handLocalPosition;
                Quaternion gripRot = handSocket != null ? Quaternion.identity : Quaternion.Euler(handLocalEuler);
                if (ik != null) yield return TakeTorchByHand(ik, grip, gripPos, gripRot);
                else
                {
                    ReleaseConstraints(torch);
                    torch.SetParent(grip, true);
                    yield return MoveLocal(torch, gripPos, gripRot, torchMoveTime);
                }
            }
            if (ik != null) ik.Clear();
            Loadout = GearLoadout.TorchInHand;
            SetAnimatorFlag(true);
            if (endHold > 0f) yield return new WaitForSeconds(endHold);
            EndBusy();
            LoadoutChanged?.Invoke(prev, Loadout);
        }

        private void EndBusy()
        {
            if (!busy) return;
            busy = false;
            busyCount = Mathf.Max(0, busyCount - 1);
            PlayerInputReader.Unlock();
        }

        private PlayerGearIK EnsureIK()
        {
            if (animator == null || !animator.isHuman) return null;
            var ik = animator.GetComponent<PlayerGearIK>();
            return ik != null ? ik : animator.gameObject.AddComponent<PlayerGearIK>();
        }

        // 망치를 쥔 손이 어디에 있어야 망치가 눕힌 자리(pos, rot)에 오는지 계산해 그 손 위치로 IK를 건다.
        // 손이 닿는 만큼 몸이 내려가고, 남은 짧은 거리만 놓으면서 맞춘다.
        private IEnumerator PlaceHammerByHand(PlayerGearIK ik, Transform parent, Vector3 pos, Quaternion rot)
        {
            ReleaseConstraints(hammer);
            Matrix4x4 handInHammer = hammer.worldToLocalMatrix * rightHand.localToWorldMatrix;
            Matrix4x4 goal = Matrix4x4.TRS(pos, rot, hammer.lossyScale) * handInHammer;
            Vector3 goalPos = goal.GetColumn(3);
            Quaternion goalRot = Quaternion.LookRotation(goal.GetColumn(2), goal.GetColumn(1));
            ik.HandPos = goalPos;
            ik.HandRot = goalRot;
            ik.LookPos = pos;

            float down = hammerMoveTime * 0.55f, up = hammerMoveTime * 0.45f;
            for (float e = 0f; e < down; e += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, e / down);
                ik.Crouch = k;
                ik.HandWeight = k;
                ik.HandRotWeight = k;
                ik.LookWeight = 0.8f * k;
                yield return null;
            }
            ik.Crouch = ik.HandWeight = ik.HandRotWeight = 1f;
            yield return null;   // IK가 한 번 더 적용된 손 위치에서 놓는다

            // 손을 놓는다: 망치는 바닥 자리에 남고 (못 닿은 만큼만 짧게 맞춘다) 불꽃이 꺼진다
            hammer.SetParent(parent, true);
            yield return MoveWorld(hammer, pos, rot, 0.12f, 0f);
            DouseHammerFlame();
            yield return new WaitForSeconds(0.15f);

            for (float e = 0f; e < up; e += Time.deltaTime)
            {
                float k = 1f - Mathf.SmoothStep(0f, 1f, e / up);
                ik.Crouch = k;
                ik.HandWeight = k;
                ik.HandRotWeight = k;
                ik.LookWeight = 0.8f * k;
                yield return null;
            }
            ik.Clear();
        }

        // 오른손을 횃불 손잡이까지 뻗었다가(손 회전은 애니메이션 그대로), 잡는 순간 손에 붙이고
        // IK를 풀어 손이 원래 자세로 돌아오는 동안 횃불을 쥔 자리(grip)로 맞춘다.
        private IEnumerator TakeTorchByHand(PlayerGearIK ik, Transform grip, Vector3 gripPos, Quaternion gripRot)
        {
            float reach = torchMoveTime * 0.45f, bring = torchMoveTime * 0.55f;
            ik.HandRotWeight = 0f;
            for (float e = 0f; e < reach; e += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, e / reach);
                ik.HandPos = TorchGrabPoint();
                ik.HandWeight = k;
                ik.LookPos = ik.HandPos;
                ik.LookWeight = 0.35f * k;
                yield return null;
            }
            ik.HandWeight = 1f;
            yield return null;

            ReleaseConstraints(torch);
            torch.SetParent(grip, true);
            Vector3 p0 = torch.localPosition;
            Quaternion r0 = torch.localRotation;
            for (float e = 0f; e < bring; e += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, e / bring);
                ik.HandWeight = 1f - k;
                ik.LookWeight = 0.35f * (1f - k);
                torch.localPosition = Vector3.Lerp(p0, gripPos, k);
                torch.localRotation = Quaternion.Slerp(r0, gripRot, k);
                yield return null;
            }
            torch.localPosition = gripPos;
            torch.localRotation = gripRot;
            ik.Clear();
        }

        // 손이 잡을 곳: 횃불 메시의 가운데 (없으면 횃불 기준점)
        private Vector3 TorchGrabPoint()
        {
            bool any = false;
            var b = new Bounds();
            foreach (var r in torch.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any ? b.center : torch.position;
        }

        // 발(캐릭터 컨트롤러 바닥) 바로 아래가 landingFloor(또는 그 자식)인지
        private bool IsStandingOnLandingFloor()
        {
            Vector3 feet = controller != null ? new Vector3(transform.position.x, controller.bounds.min.y, transform.position.z) : transform.position;
            foreach (var hit in Physics.RaycastAll(feet + Vector3.up * 0.3f, Vector3.down, 0.45f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform)) continue;
                if (landingFloor == null || hit.transform.IsChildOf(landingFloor)) return true;
            }
            return false;
        }

        // dropPoints 중 플레이어와 가까운 순서로, 발과 떨어져 있고 다른 콜라이더와 겹치지 않는 자리
        private bool FindDropPointPose(out Transform parent, out Vector3 pos, out Quaternion rot)
        {
            parent = null; pos = default; rot = default;
            if (dropPoints == null || dropPoints.Length == 0) return false;
            var order = new System.Collections.Generic.List<Transform>();
            foreach (var p in dropPoints) if (p != null && p.gameObject.activeInHierarchy) order.Add(p);
            Vector3 me = transform.position;
            order.Sort((a, b) => Flat(a.position - me).sqrMagnitude.CompareTo(Flat(b.position - me).sqrMagnitude));
            Transform fallback = null;
            foreach (var p in order)
            {
                float d = Flat(p.position - me).magnitude;
                if (d < minPlayerDistance || d > maxReachDistance) continue;
                if (fallback == null) fallback = p;
                Vector3 pp; Quaternion pr;
                RestPose(p, out pp, out pr);
                if (!Blocked(pp, pr)) { parent = p; pos = pp; rot = pr; return true; }
            }
            if (fallback == null) return false;
            parent = fallback;
            RestPose(fallback, out pos, out rot);   // 다 막혔으면 가장 가까운 (발과 안 겹치는) 자리
            return true;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // 자리의 회전 그대로 눕히고, 메시 가장 낮은 점이 자리 높이에 닿도록·메시 중심이 자리 위에 오도록 맞춘다
        private void RestPose(Transform point, out Vector3 pos, out Quaternion rot)
        {
            rot = point.rotation;
            Vector3 s = hammer.lossyScale;
            Vector3 center = rot * Vector3.Scale((hammerMin + hammerMax) * 0.5f, s);
            pos = point.position - center;
            float lowest = float.PositiveInfinity;
            for (int i = 0; i < 8; i++) lowest = Mathf.Min(lowest, (pos + rot * Vector3.Scale(Corner(i), s)).y);
            pos.y += point.position.y + 0.005f - lowest;
        }

        private Vector3 Corner(int i) => new Vector3((i & 1) == 0 ? hammerMin.x : hammerMax.x,
                                                      (i & 2) == 0 ? hammerMin.y : hammerMax.y,
                                                      (i & 4) == 0 ? hammerMin.z : hammerMax.z);

        // 눕힌 망치 부피에 플레이어(캐릭터 컨트롤러 포함)나 다른 단단한 콜라이더가 걸리는지 (바닥 판은 살짝 띄워서 제외)
        private bool Blocked(Vector3 pos, Quaternion rot)
        {
            Vector3 s = hammer.lossyScale;
            Vector3 c = pos + rot * Vector3.Scale((hammerMin + hammerMax) * 0.5f, s) + Vector3.up * 0.03f;
            Vector3 half = Vector3.Scale((hammerMax - hammerMin) * 0.5f, s) * 0.95f;
            foreach (var col in Physics.OverlapBox(c, half, rot, ~0, QueryTriggerInteraction.Ignore))
                if (!col.transform.IsChildOf(hammer)) return true;
            return false;
        }

        private static void MeasureLocalBounds(Transform t, out Vector3 min, out Vector3 max)
        {
            min = Vector3.one * float.PositiveInfinity;
            max = Vector3.one * float.NegativeInfinity;
            var w2l = t.worldToLocalMatrix;
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds;
                var m = w2l * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var q = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    min = Vector3.Min(min, q);
                    max = Vector3.Max(max, q);
                }
            }
            if (float.IsInfinity(min.x)) { min = new Vector3(-0.07f, -0.3f, -0.14f); max = new Vector3(0.07f, 0.37f, 0.14f); }
            // 망치 자신의 스케일은 lossyScale로 따로 곱하므로 여기선 로컬 단위 그대로 둔다
        }

        private void ApplyImmediate(GearLoadout loadout)
        {
            switch (loadout)
            {
                case GearLoadout.HammerAndHipTorch:
                    if (torch != null && hipSocket != null) AttachToSocket(torch, hipSocket);
                    else if (torch != null && hipBone != null) Attach(torch, hipBone, hipLocalPosition, hipLocalEuler);
                    if (hammer != null) hammer.gameObject.SetActive(true);
                    SetAnimatorFlag(false);
                    break;
                case GearLoadout.TorchInHand:
                    if (torch != null && handSocket != null) AttachToSocket(torch, handSocket);
                    else if (torch != null && rightHand != null) Attach(torch, rightHand, handLocalPosition, handLocalEuler);
                    if (hammer != null) hammer.gameObject.SetActive(false);
                    DouseHammerFlame(true);   // 망치가 없으니 망치 머리 불꽃도 없다
                    SetAnimatorFlag(true);
                    break;
            }
        }

        private void SetAnimatorFlag(bool holdingTorch)
        {
            if (animator == null || string.IsNullOrEmpty(holdingTorchParam)) return;
            foreach (var p in animator.parameters)
                if (p.type == AnimatorControllerParameterType.Bool && p.name == holdingTorchParam)
                {
                    animator.SetBool(holdingTorchParam, holdingTorch);
                    return;
                }
        }

        // 망치를 둘 자리: dropOffset부터 시작해 주변 후보를 돌며, 발 높이와 비슷한 평평한 바닥이고
        // 상자 등 다른 물건과 겹치지 않는 첫 자리를 고른다 (화물 사이에 묻혀 안 보이는 것 방지).
        private static readonly Vector3[] DropCandidates =
        {
            new Vector3(0.5f, 0f, 0.15f), new Vector3(0.55f, 0f, -0.3f), new Vector3(-0.5f, 0f, 0.15f),
            new Vector3(-0.55f, 0f, -0.3f), new Vector3(0f, 0f, 0.6f), new Vector3(0f, 0f, -0.6f),
            new Vector3(0.8f, 0f, 0.5f), new Vector3(-0.8f, 0f, 0.5f),
        };

        private void FindDropPose(out Transform floor, out Vector3 pos, out Quaternion rot)
        {
            var root = transform;
            Vector3 fwd = Vector3.ProjectOnPlane(root.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            var facing = Quaternion.LookRotation(fwd, Vector3.up);
            rot = facing * Quaternion.Euler(dropEuler);

            for (int i = -1; i < DropCandidates.Length; i++)
            {
                Vector3 local = i < 0 ? dropOffset : DropCandidates[i];
                if (TryDropAt(root, facing, local, rot, out floor, out pos)) return;
            }
            // 마땅한 자리가 없으면 발 앞 그대로
            floor = null;
            pos = root.position + facing * dropOffset + Vector3.up * dropLift;
        }

        private bool TryDropAt(Transform root, Quaternion facing, Vector3 local, Quaternion rot, out Transform floor, out Vector3 pos)
        {
            floor = null;
            pos = default;
            Vector3 probe = root.position + facing * new Vector3(local.x, 0f, local.z) + Vector3.up * 1.0f;
            float bestY = float.NegativeInfinity;
            RaycastHit best = default;
            foreach (var hit in Physics.RaycastAll(probe, Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(root) || hit.point.y < bestY) continue;
                bestY = hit.point.y;
                best = hit;
            }
            if (best.collider == null) return false;
            if (Mathf.Abs(best.point.y - root.position.y) > 0.35f || best.normal.y < 0.8f) return false;   // 상자 위·턱 아래는 제외

            Vector3 p = best.point + Vector3.up * dropLift;
            var half = new Vector3(0.1f, 0.42f, 0.18f);    // 망치 로컬 축 기준 대략 크기 (손잡이 = Y)
            foreach (var c in Physics.OverlapBox(p + Vector3.up * 0.14f, half, rot, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(root) && c != best.collider) return false;

            floor = best.transform;
            pos = p;
            return true;
        }

        // 목표는 부모(자리) 기준으로 계산해 두므로, 화물선이 움직여도 같이 따라간다
        private IEnumerator MoveWorld(Transform t, Vector3 pos, Quaternion rot, float time, float arc)
        {
            Transform parent = t.parent;
            Vector3 pLocal = parent != null ? parent.InverseTransformPoint(pos) : pos;
            Quaternion rLocal = parent != null ? Quaternion.Inverse(parent.rotation) * rot : rot;
            Vector3 p0 = parent != null ? parent.InverseTransformPoint(t.position) : t.position;
            Quaternion r0 = t.localRotation;
            for (float e = 0f; e < time; e += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, e / time);
                Vector3 local = Vector3.Lerp(p0, pLocal, k);
                Vector3 world = parent != null ? parent.TransformPoint(local) : local;
                // 들어 올렸다가 내려놓는 호
                t.position = world + Vector3.up * Mathf.Sin(k * Mathf.PI) * arc;
                t.localRotation = Quaternion.Slerp(r0, rLocal, k);
                yield return null;
            }
            t.position = parent != null ? parent.TransformPoint(pLocal) : pLocal;
            t.localRotation = rLocal;
        }

        private IEnumerator MoveLocal(Transform t, Vector3 pos, Quaternion rot, float time)
        {
            Vector3 p0 = t.localPosition;
            Quaternion r0 = t.localRotation;
            for (float e = 0f; e < time; e += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, e / time);
                t.localPosition = Vector3.Lerp(p0, pos, k);
                t.localRotation = Quaternion.Slerp(r0, rot, k);
                yield return null;
            }
            t.localPosition = pos;
            t.localRotation = rot;
        }

        // 손에 붙여 두는 구속(ParentConstraint 등)이 있으면 꺼야 새 자리에 머문다
        private static void ReleaseConstraints(Transform t)
        {
            foreach (var c in t.GetComponents<UnityEngine.Animations.IConstraint>())
                c.constraintActive = false;
        }

        private static void Attach(Transform t, Transform parent, Vector3 localPos, Vector3 localEuler)
        {
            ReleaseConstraints(t);
            t.SetParent(parent, true);   // 월드 크기 유지
            t.localPosition = localPos;
            t.localRotation = Quaternion.Euler(localEuler);
        }

        // 이미 소켓의 자식이면 씬에서 맞춰 둔 위치를 그대로 두고, 아니면 소켓 자리에 딱 붙인다
        private static void AttachToSocket(Transform t, Transform socket)
        {
            ReleaseConstraints(t);
            if (t.parent == socket) return;
            t.SetParent(socket, true);   // 월드 크기 유지
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
        }

        // 씬 뷰에서 소켓 자리를 보이게: 횃불 막대 길이만큼 선을 그린다 (막대 = 소켓의 위쪽 축)
        private void OnDrawGizmosSelected()
        {
            DrawSocket(hipSocket, new Color(1f, 0.6f, 0.2f));
            DrawSocket(handSocket, new Color(0.3f, 0.9f, 1f));
            DrawDropPoints();
        }

        // 망치 내려둘 자리: 눕힌 망치가 차지할 상자를 그린다 (상자끼리·화물과 안 겹치게 맞추는 용도)
        private void DrawDropPoints()
        {
            if (dropPoints == null || hammer == null) return;
            if (!Application.isPlaying) MeasureLocalBounds(hammer, out hammerMin, out hammerMax);
            foreach (var p in dropPoints)
            {
                if (p == null) continue;
                Vector3 pos; Quaternion rot;
                RestPose(p, out pos, out rot);
                Vector3 s = hammer.lossyScale;
                Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
                Gizmos.matrix = Matrix4x4.TRS(pos + rot * Vector3.Scale((hammerMin + hammerMax) * 0.5f, s), rot, Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, Vector3.Scale(hammerMax - hammerMin, s));
                Gizmos.matrix = Matrix4x4.identity;
                Gizmos.DrawWireSphere(p.position, 0.04f);
            }
        }

        private static void DrawSocket(Transform s, Color c)
        {
            if (s == null) return;
            Gizmos.color = c;
            Gizmos.DrawLine(s.position - s.up * 0.24f, s.position + s.up * 0.24f);
            Gizmos.DrawWireSphere(s.position + s.up * 0.28f, 0.04f);
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }
    }
}
