using System.Collections;
using BelowTheFlame.Core;
using BelowTheFlame.Dev;
using BelowTheFlame.Enemy;
using BelowTheFlame.Fire;
using BelowTheFlame.Puzzle;
using BelowTheFlame.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace BelowTheFlame.Tests
{
    /// <summary>
    /// Docs/Checklist.md "시스템 검증 기준" 10항목 (T35). 10번(최종 빌드)은 T38에서 빌드로 확인한다.
    /// </summary>
    public class ChecklistTests : BtfTestBase
    {
        // 1. 연료 0 상태: 게임이 멈추거나 진행 불능이 되지 않음
        [UnityTest]
        public IEnumerator C01_FuelZero_DoesNotSoftlock()
        {
            yield return LoadScene(MainScene);
            yield return ActivateHearth("Hearth_00", "zone1_brazier");   // 입구 고대 화로
            Teleport(new Vector3(0f, 1.08f, 6f));
            Fire.TrySpend(Fire.Fuel);
            yield return null;
            Assert.IsFalse(Fire.IsLit, "연료 0이면 소화");
            Assert.AreEqual(GameState.Playing, Gm.State, "게임은 계속");
            Vector3 p0 = Player.transform.position;
            Press(keyboard.wKey, queueEventOnly: true);
            yield return WaitGameTime(1f);
            Release(keyboard.wKey, queueEventOnly: true);
            Assert.Greater(Vector3.Distance(p0, Player.transform.position), 2.5f, "꺼진 상태에서도 이동 가능");
            // 활성화된 고대 화로 곁으로 돌아가면 다시 켜지고 충전된다
            Teleport(Hearth("Hearth_00").SpawnPoint.position);
            yield return WaitGameTime(1f);
            Assert.IsTrue(Fire.IsLit, "화로 곁에서 다시 켜짐");
            Assert.GreaterOrEqual(Fire.Fuel, 15f, "초당 20 충전");
        }

        // 8. 체크포인트: 사망 후 문과 퍼즐 상태 일관성 유지
        [UnityTest]
        public IEnumerator C08_Checkpoint_DoorsAndPuzzlesConsistentAfterDeath()
        {
            yield return LoadScene(MainScene);
            KeepAway("ShadowGuardian", new Vector3(9f, 0f, 56f));
            Teleport(new Vector3(0f, 1.08f, 19.5f));
            yield return WaitGameTime(0.1f);
            yield return Click();                              // 튜토리얼 화로 → 고대 화로 봉인 해제
            yield return WaitGameTime(0.1f);
            Assert.IsFalse(GameObject.Find("Door_1").GetComponent<Door>().IsOpen, "문은 고대 화로를 켜야 열린다");
            yield return ActivateHearth("Hearth_00");          // → 체크포인트 + 문 1
            Assert.IsTrue(GameObject.Find("Door_1").GetComponent<Door>().IsOpen);
            var respawn = Hearth("Hearth_00").SpawnPoint.position;
            Teleport(new Vector3(0f, 1.08f, 39f));            // 보관실
            yield return WaitGameTime(0.2f);
            var blockA = GameObject.Find("Block_A").GetComponent<Rigidbody>();
            Vector3 start = blockA.position;
            MoveBody(blockA, GameObject.Find("Plate_A").transform.position + Vector3.up * 0.6f);
            yield return WaitGameTime(0.2f);
            for (int i = 0; i < 3; i++) { Health.TakeDamage(1); yield return WaitGameTime(1.3f); }
            Assert.AreEqual(GameState.GameOver, Gm.State);
            Gm.RestartFromCheckpoint();
            yield return WaitGameTime(0.2f);
            Assert.AreEqual(GameState.Playing, Gm.State);
            Assert.AreEqual(3, Health.Current);
            Assert.GreaterOrEqual(Fire.Fuel, 49.9f);
            Assert.IsTrue(GameObject.Find("Door_1").GetComponent<Door>().IsOpen, "해결한 퍼즐의 문은 열린 채");
            Assert.Less(Vector3.Distance(blockA.position, start), 0.1f, "미해결 퍼즐 블록은 원위치");
            Assert.Less(Vector3.Distance(Player.transform.position, respawn), 0.5f, "마지막으로 켠 고대 화로에서 시작");
            Assert.IsTrue(Hearth("Hearth_00").IsHearthActive, "화로는 사망 후에도 활성화 상태");
        }

        // 8-2. 사망 시 보유 보급품은 사라지고, 마지막 체크포인트 이후 주운 보급품만 다시 생긴다
        [UnityTest]
        public IEnumerator C08b_Death_ClearsReserve_RespawnsPickupsSinceCheckpoint()
        {
            yield return LoadScene(MainScene);
            foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None)) d.Open();
            KeepAway("ShadowGuardian", new Vector3(9f, 0f, 56f));
            var cpPos = Hearth("Hearth_00").SpawnPoint.position;   // 입구 고대 화로 = 체크포인트

            // 체크포인트 전: 입구 보급품을 먼저 줍는다
            FuelPickup early = null;
            foreach (var p in Object.FindObjectsByType<FuelPickup>(FindObjectsSortMode.None))
                if (p.transform.position.z < 28f) { early = p; break; }
            Assert.IsNotNull(early, "입구 보급품");
            Teleport(early.transform.position + Vector3.up * 0.68f);
            yield return WaitGameTime(0.2f);
            Assert.IsFalse(early.gameObject.activeSelf, "입구 보급품을 주움");

            Teleport(cpPos);
            yield return ActivateHearth("Hearth_00", "zone1_brazier");   // 여기서 체크포인트 갱신

            // 체크포인트 후: 보관실에서 체크포인트와 가장 먼 보급품 (재시작 위치에서 바로 다시 줍지 않도록)
            FuelPickup pickup = null;
            foreach (var p in Object.FindObjectsByType<FuelPickup>(FindObjectsSortMode.None))
            {
                var z = p.transform.position.z;
                if (z < 36f || z > 66f) continue;
                if (pickup == null || Vector3.Distance(p.transform.position, cpPos) > Vector3.Distance(pickup.transform.position, cpPos))
                    pickup = p;
            }
            Assert.IsNotNull(pickup, "보관실 보급품");
            Assert.Greater(Vector3.Distance(pickup.transform.position, cpPos), 3f);

            int before = Fire.Reserve;
            Teleport(pickup.transform.position + Vector3.up * 0.68f);
            yield return WaitGameTime(0.2f);
            Assert.AreEqual(before + 1, Fire.Reserve, "보급품을 주움");
            Assert.IsFalse(pickup.gameObject.activeSelf);

            for (int i = 0; i < 3; i++) { Health.TakeDamage(1); yield return WaitGameTime(1.3f); }
            Assert.AreEqual(GameState.GameOver, Gm.State);
            Gm.RestartFromCheckpoint();
            yield return WaitGameTime(0.2f);
            Assert.AreEqual(0, Fire.Reserve, "보유 보급품은 사망 시 사라짐");
            Assert.IsTrue(pickup.gameObject.activeSelf, "체크포인트 이후 주운 보급품은 다시 생김");
            Assert.IsFalse(early.gameObject.activeSelf, "체크포인트 전에 주운 보급품은 그대로 먹은 상태");
        }

        // 9. 재점화: 연료가 부족해도 진행 가능 (연료 0에서도 고대 화로 점화 → 충전)
        [UnityTest]
        public IEnumerator C09_Relight_LowFuel_CanStillProgress()
        {
            yield return LoadScene(MainScene);
            foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None)) d.Open();
            KeepAway("FlameStalker", new Vector3(3f, 0f, 104f));
            KeepAway("ShadowGuardian", new Vector3(-9f, 0f, 45f));
            Fire.TrySpend(Fire.Fuel);                          // 연료 0, 보급품 없음
            Teleport(Hearth("Hearth_01").SpawnPoint.position);
            yield return ActivateHearth("Hearth_01", "zone2_plates");   // 연료 0이어도 점화 가능
            yield return WaitGameTime(2f);                     // 충전 (초당 20)
            Assert.IsTrue(Fire.IsLit, "충전되면 다시 켜짐");
            Assert.GreaterOrEqual(Fire.Fuel, 36f, "화로 3개를 켤 만큼 충전");
            Teleport(new Vector3(0f, 1.08f, 110f));
            foreach (var x in new[] { 0f, -4f, 4f })           // B2 → B1 → B3
            {
                yield return WaitCooldown();
                Teleport(new Vector3(x, 1.08f, 118.6f));
                yield return WaitGameTime(0.1f);
                yield return Click();
            }
            Assert.IsTrue(GameObject.Find("Puzzle_Braziers").GetComponent<PuzzleController>().IsSolved, "충전한 연료로 화로 3개(36)를 풀 수 있다");
        }
    }
}
