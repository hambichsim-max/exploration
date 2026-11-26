using System.Collections;
using System.Linq;
using BelowTheFlame.Core;
using BelowTheFlame.UI;
using BelowTheFlame.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BelowTheFlame.Tests
{
    /// <summary>
    /// T59 고대 화로 시스템 통합·회귀 테스트 (명세 QA-01~QA-14). QA-15(Windows 빌드)는 T38 최종 빌드에서 확인한다.
    /// 기존 검증 기준(T35)은 ChecklistTests·StoryFlowTests가 그대로 맡는다.
    /// </summary>
    public class HearthTests : BtfTestBase
    {
        private int activatedEvents;
        private void CountActivation(string id, string zone) => activatedEvents++;

        public override void Setup()
        {
            base.Setup();
            activatedEvents = 0;
            GameEvents.HearthActivated += CountActivation;
        }

        public override void TearDown()
        {
            GameEvents.HearthActivated -= CountActivation;
            base.TearDown();
        }

        private IEnumerator Die()
        {
            for (int i = 0; i < 3; i++) { Health.TakeDamage(1); yield return WaitGameTime(1.3f); }
            Assert.AreEqual(GameState.GameOver, Gm.State);
            Gm.RestartFromCheckpoint();
            yield return WaitGameTime(0.2f);
        }

        private static ZoneRestoration Zone(string id) =>
            Object.FindObjectsByType<ZoneRestoration>(FindObjectsSortMode.None).First(z => z.ZoneId == id);

        // QA-01 미활성 화로 근처: 충전 없음
        [UnityTest]
        public IEnumerator QA01_DormantHearth_NoRecharge()
        {
            yield return LoadScene(MainScene);
            Fire.TrySpend(50f);
            Teleport(Hearth("Hearth_00").SpawnPoint.position);
            float before = Fire.Fuel;
            yield return WaitGameTime(1f);
            Assert.LessOrEqual(Fire.Fuel, before, "꺼진 화로는 충전하지 않는다");
            Assert.IsFalse(Fire.IsRecharging);
        }

        // QA-02 최초 점화 + QA-06 중복 활성화 없음
        [UnityTest]
        public IEnumerator QA02_QA06_FirstIgnition_Once()
        {
            yield return LoadScene(MainScene);
            var h = Hearth("Hearth_00");
            Assert.AreEqual(HearthState.Dormant, h.State);
            Assert.IsFalse(h.IsUnlockConditionMet);
            Assert.AreEqual("고대 화로가 봉인되어 있다", h.Prompt, "조건 미충족 안내");
            Assert.IsFalse(h.TryIgnite(), "튜토리얼 화로 전에는 점화 불가");

            Teleport(new Vector3(0f, 1.08f, 19.5f));           // 튜토리얼 퍼즐 화로 (기존 화염 충격 점화)
            yield return WaitGameTime(0.1f);
            yield return Click();
            Assert.IsTrue(Gm.IsPuzzleSolved("zone1_brazier"));
            Assert.AreEqual(HearthState.Dormant, h.State, "퍼즐 화로를 켜도 고대 화로는 저절로 켜지지 않는다 (QA-09)");
            Assert.AreEqual("E · 화로에 불꽃을 전달한다", h.Prompt);

            Assert.IsTrue(h.TryIgnite());
            Assert.AreEqual(HearthState.Igniting, h.State);
            Assert.IsFalse(h.TryIgnite(), "점화 중 중복 입력 무시");
            Assert.IsFalse(h.CanInteract);
            yield return WaitGameTime(2.2f);
            Assert.AreEqual(HearthState.Activated, h.State);
            Assert.AreEqual(1, activatedEvents, "활성화 이벤트 1번");
            Assert.IsTrue(GameObject.Find("Door_1").GetComponent<Door>().IsOpen, "출구 문 열림");
            Assert.AreEqual("HEARTH_00", Gm.LatestCheckpointId);

            Assert.IsFalse(h.TryIgnite(), "활성화 후 재점화 불가");
            yield return WaitGameTime(0.5f);
            Assert.AreEqual(1, activatedEvents, "중복 활성화 없음");
        }

        // QA-03 활성화 후 자동 충전, QA-04 범위 이탈 시 정지, 화로 2개 범위가 겹쳐도 한 번만
        [UnityTest]
        public IEnumerator QA03_QA04_Recharge_InRange_StopsOutside()
        {
            yield return LoadScene(MainScene);
            yield return ActivateHearth("Hearth_00", "zone1_brazier");
            Teleport(new Vector3(0f, 1.08f, 8f));
            Fire.TrySpend(Fire.Fuel - 20f);
            yield return null;

            var hud = Object.FindFirstObjectByType<HUDView>();
            Teleport(Hearth("Hearth_00").SpawnPoint.position);
            float t0 = Gm.GameTime, f0 = Fire.Fuel;
            yield return WaitGameTime(1.5f);
            float rate = (Fire.Fuel - f0) / (Gm.GameTime - t0);
            Assert.That(rate, Is.EqualTo(20f).Within(2.5f), "초당 20 회복");
            Assert.IsTrue(Fire.IsRecharging);
            Assert.IsTrue(hud.IsRecharging, "HUD 충전 표시 (T55)");

            Teleport(new Vector3(0f, 1.08f, 8f));               // 반경 밖
            yield return WaitGameTime(0.2f);
            float f1 = Fire.Fuel;
            yield return WaitGameTime(1f);
            Assert.LessOrEqual(Fire.Fuel, f1, "범위를 벗어나면 즉시 중지");
            Assert.IsFalse(Fire.IsRecharging);
            Assert.IsFalse(hud.IsRecharging);

            // 같은 출처를 두 번 등록해도(겹친 범위) 회복은 한 번만
            Fire.SetRechargeSource(Hearth("Hearth_00"), true);
            Fire.SetRechargeSource(Hearth("Hearth_01"), true);
            float t2 = Gm.GameTime, f2 = Fire.Fuel;
            yield return WaitGameTime(0.5f);
            Assert.That((Fire.Fuel - f2) / (Gm.GameTime - t2), Is.EqualTo(20f).Within(2.5f), "중복 적용 없음");
            Fire.SetRechargeSource(Hearth("Hearth_00"), false);
            Fire.SetRechargeSource(Hearth("Hearth_01"), false);
        }

        // QA-05 연료 0으로 활성화된 화로 접근: 재점화, 최대 100을 넘지 않음
        [UnityTest]
        public IEnumerator QA05_FuelZero_RelightsAndCapsAt100()
        {
            yield return LoadScene(MainScene);
            yield return ActivateHearth("Hearth_00", "zone1_brazier");
            Teleport(new Vector3(0f, 1.08f, 8f));
            Fire.TrySpend(Fire.Fuel);
            yield return null;
            Assert.IsFalse(Fire.IsLit);
            Teleport(Hearth("Hearth_00").SpawnPoint.position);
            yield return WaitGameTime(0.5f);
            Assert.IsTrue(Fire.IsLit, "최초의 불꽃 재점화");
            yield return WaitGameTime(5.5f);
            Assert.AreEqual(100f, Fire.Fuel, 0.01f, "최대치에서 멈춤");
            Assert.IsFalse(Fire.IsRecharging, "가득 차면 충전 표시 종료");
        }

        // QA-07 사망 후 최신 체크포인트 (T52 완료 판정: 1번 → 2번 활성화 후 1번에서 충전해도 2번에서 부활)
        [UnityTest]
        public IEnumerator QA07_Death_RespawnsAtLatestHearth()
        {
            yield return LoadScene(MainScene);
            KeepAway("ShadowGuardian", new Vector3(-9f, 0f, 45f));
            yield return ActivateHearth("Hearth_00", "zone1_brazier");
            Teleport(Hearth("Hearth_01").SpawnPoint.position);
            yield return ActivateHearth("Hearth_01", "zone2_plates");
            Assert.AreEqual("HEARTH_01", Gm.LatestCheckpointId);

            Teleport(Hearth("Hearth_00").SpawnPoint.position);  // 첫 화로로 돌아가 충전
            Fire.TrySpend(30f);
            yield return WaitGameTime(1f);
            Assert.AreEqual("HEARTH_01", Gm.LatestCheckpointId, "재접근·충전은 체크포인트를 바꾸지 않는다");

            yield return Die();
            Assert.Less(Vector3.Distance(Player.transform.position, Hearth("Hearth_01").SpawnPoint.position), 0.5f, "두 번째 화로에서 부활");
            Assert.IsTrue(Hearth("Hearth_00").IsHearthActive && Hearth("Hearth_01").IsHearthActive, "두 화로 모두 활성 유지");
            Assert.GreaterOrEqual(Fire.Fuel, 49.9f, "최소 연료 50");
            Assert.AreEqual(3, Health.Current);
        }

        // T53 완료 판정 + QA-08: 화로 점화 → 조명·문 동시 복구, 사망 후에도 유지, 연출은 한 번
        [UnityTest]
        public IEnumerator QA08_ZoneRestoration_PersistsAfterDeath()
        {
            yield return LoadScene(MainScene);
            var zone = Zone("zone1");
            var lights = zone.GetComponentsInChildren<Light>(true);
            Assert.IsTrue(lights.Length > 0 && lights.All(l => !l.enabled), "복구 전 구역 조명 꺼짐");

            yield return ActivateHearth("Hearth_00", "zone1_brazier");
            yield return WaitGameTime(2.2f);                      // 복구 지연 0.6초 + 조명 1.2초
            Assert.IsTrue(zone.IsRestored);
            Assert.IsTrue(zone.HasPlayedRestoration);
            Assert.IsTrue(lights.All(l => l.enabled && l.intensity > 0.1f), "조명 복구");
            Assert.IsTrue(GameObject.Find("Door_1").GetComponent<Door>().IsOpen, "문 복구");
            Assert.IsTrue(Gm.IsZoneRestored("zone1"));

            yield return Die();
            Assert.IsTrue(zone.IsRestored, "사망 후에도 복구 상태 유지");
            Assert.IsTrue(lights.All(l => l.enabled));
            Assert.IsTrue(zone.GetComponentsInChildren<RestorationTarget>().All(t => t.EffectPlayCount == 1), "복구 연출은 다시 재생하지 않는다");
        }

        // QA-10 NPC 해방 (일회성)
        [UnityTest]
        public IEnumerator QA10_Npc_RevivesOnce_AndTalks()
        {
            yield return LoadScene(MainScene);
            KeepAway("ShadowGuardian", new Vector3(-9f, 0f, 45f));
            var npc = Object.FindFirstObjectByType<PetrifiedNpc>();
            Assert.AreEqual(NpcState.Petrified, npc.State);
            Assert.IsFalse(npc.CanInteract, "석화 상태에서는 대화 불가");
            Assert.IsFalse(npc.Talk());

            Teleport(Hearth("Hearth_01").SpawnPoint.position);
            yield return ActivateHearth("Hearth_01", "zone2_plates");
            float dl = Deadline(3f);
            while (npc.State != NpcState.Revived && Before(dl)) yield return null;
            Assert.AreEqual(NpcState.Revived, npc.State, "화로 활성화 → 해방");
            Assert.IsTrue(npc.CanInteract);
            Assert.IsTrue(npc.Talk());
            Assert.AreEqual(1, npc.DialogueCount, "대화 가능");

            yield return Die();
            Assert.AreEqual(NpcState.Revived, npc.State, "사망 후에도 석화로 돌아가지 않는다");
            Assert.AreEqual(1, npc.EffectPlayCount, "해방 연출 1번");
        }

        // QA-11 환경 복구: 두 구역이 서로 다른 변화, 중복 실행 없음 (T57)
        [UnityTest]
        public IEnumerator QA11_Environment_DifferentPerZone_NoDuplicate()
        {
            yield return LoadScene(MainScene);
            foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None)) d.Open();
            KeepAway("ShadowGuardian", new Vector3(-9f, 0f, 45f));
            KeepAway("FlameStalker", new Vector3(3f, 0f, 104f));

            var gear = GameObject.Find("Machinery").transform.Find("Gear");
            Quaternion r0 = gear.rotation;
            Teleport(Hearth("Hearth_02").SpawnPoint.position);
            yield return ActivateHearth("Hearth_02", "zone3_stones", "zone3_braziers");
            yield return WaitGameTime(1.5f);
            Assert.Greater(Quaternion.Angle(r0, gear.rotation), 5f, "회랑: 기계장치가 돈다");

            var plants = GameObject.Find("Plants").GetComponentInChildren<Renderer>();
            var stone = plants.sharedMaterial;
            Teleport(Hearth("Hearth_01").SpawnPoint.position);
            yield return ActivateHearth("Hearth_01", "zone2_plates");
            yield return WaitGameTime(1f);
            Assert.AreNotEqual(stone, plants.sharedMaterial, "보관실: 석화 식물이 생명을 되찾는다");

            var z3 = Zone("zone3");
            z3.Restore(true);                                      // 다시 요청해도
            Assert.IsTrue(z3.GetComponentsInChildren<RestorationTarget>().All(t => t.EffectPlayCount == 1), "중복 실행 없음");
        }

        // QA-13 기존 화염 공격: 충전 중에도 비용은 적용
        [UnityTest]
        public IEnumerator QA13_FlameAttack_CostStillApplies_WhileRecharging()
        {
            yield return LoadScene(MainScene);
            yield return ActivateHearth("Hearth_00", "zone1_brazier");
            Teleport(new Vector3(0f, 1.08f, 8f));
            Fire.TrySpend(Fire.Fuel - 60f);
            Teleport(Hearth("Hearth_00").SpawnPoint.position);
            yield return WaitGameTime(0.2f);
            Assert.IsTrue(Fire.IsRecharging);
            float before = Fire.Fuel;
            yield return WaitCooldown();
            yield return Click();
            Assert.Less(Fire.Fuel, before - 10f, "공격 비용 12 적용 (충전과 별개)");
            Assert.Greater(Attack.Cooldown, 0f, "공격 정상 발동");
        }

        // T60 빛 연결: 두 화로가 모두 켜졌을 때만
        [UnityTest]
        public IEnumerator T60_Link_VisibleOnlyWhenBothActive()
        {
            yield return LoadScene(MainScene);
            KeepAway("ShadowGuardian", new Vector3(-9f, 0f, 45f));
            var links = Object.FindObjectsByType<HearthLink>(FindObjectsSortMode.None);
            var l01 = links.First(l => l.StartHearthId == "HEARTH_00" && l.EndHearthId == "HEARTH_01");
            var l12 = links.First(l => l.StartHearthId == "HEARTH_01" && l.EndHearthId == "HEARTH_02");
            yield return ActivateHearth("Hearth_00", "zone1_brazier");
            Assert.IsFalse(l01.IsConnectionVisible, "한쪽만 켜지면 표시 안 함");
            Teleport(Hearth("Hearth_01").SpawnPoint.position);
            yield return ActivateHearth("Hearth_01", "zone2_plates");
            Assert.IsTrue(l01.IsConnectionVisible, "두 화로가 켜지면 연결 표시");
            Assert.IsFalse(l12.IsConnectionVisible, "꺼진 화로와의 연결은 표시 안 함");
        }

        // T55 활성화 알림은 화로마다 한 번
        [UnityTest]
        public IEnumerator T55_ActivationNotice_ShownOnce()
        {
            yield return LoadScene(MainScene);
            var hud = Object.FindFirstObjectByType<HUDView>();
            Assert.IsFalse(hud.IsNoticeVisible);
            yield return ActivateHearth("Hearth_00", "zone1_brazier");
            Assert.IsTrue(hud.IsNoticeVisible, "고대 화로가 깨어났다");
            float dl = Time.realtimeSinceStartup + 6f;
            while (hud.IsNoticeVisible && Time.realtimeSinceStartup < dl) yield return null;
            Assert.IsFalse(hud.IsNoticeVisible, "잠시 후 사라짐");
            Hearth("Hearth_00").TryIgnite();
            yield return WaitGameTime(0.5f);
            Assert.IsFalse(hud.IsNoticeVisible, "다시 나오지 않음");
        }

        // QA-12·QA-14 네 화로를 차례로 깨우면 기존 엔딩까지 진행 (컷은 테스트에서 건너뜀)
        [UnityTest]
        public IEnumerator QA12_QA14_AllHearths_ToClear()
        {
            yield return LoadScene(MainScene);
            KeepAway("ShadowGuardian", new Vector3(-9f, 0f, 45f));
            KeepAway("FlameStalker", new Vector3(3f, 0f, 104f));
            string[] doors = { "Door_1", "Door_2", "Door_3b" };
            var plan = new (string hearth, string[] puzzles)[]
            {
                ("Hearth_00", new[] { "zone1_brazier" }),
                ("Hearth_01", new[] { "zone2_plates" }),
                ("Hearth_02", new[] { "zone3_stones", "zone3_braziers" }),
            };
            for (int i = 0; i < plan.Length; i++)
            {
                Assert.IsFalse(GameObject.Find(doors[i]).GetComponent<Door>().IsOpen, doors[i] + "는 화로 전에는 닫혀 있다");
                Teleport(Hearth(plan[i].hearth).SpawnPoint.position);
                yield return ActivateHearth(plan[i].hearth, plan[i].puzzles);
                Assert.IsTrue(GameObject.Find(doors[i]).GetComponent<Door>().IsOpen, doors[i] + " 열림");
            }
            Assert.AreEqual(GameState.Playing, Gm.State);
            var altar = Hearth("Hearth_03_Altar");
            Assert.IsFalse(altar.TryIgnite(), "제단 퍼즐 전에는 점화 불가");
            Teleport(altar.SpawnPoint.position);
            yield return ActivateHearth("Hearth_03_Altar", "zone4_altar");
            float dl = Deadline(2f);
            while (Gm.State != GameState.Clear && Before(dl)) yield return null;
            Assert.AreEqual(GameState.Clear, Gm.State, "제단 화로 → H4 → E1 → 클리어");
            Assert.AreEqual(4, activatedEvents);
        }
    }
}
