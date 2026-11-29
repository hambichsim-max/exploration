using System.Collections;
using BelowTheFlame.Core;
using BelowTheFlame.Fire;
using BelowTheFlame.Puzzle;
using BelowTheFlame.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BelowTheFlame.Tests
{
    /// <summary>
    /// 한 번 누르는 키를 실제 입력 경로(Input System → PlayerInputReader → 각 시스템)로 확인한다.
    /// D1~D10 동안 에디터 백그라운드에서는 확인하지 못했던 항목들.
    /// </summary>
    public class InputTests : BtfTestBase
    {
        [UnityTest]
        public IEnumerator Space_Jumps_About_1_2m()
        {
            yield return LoadScene(MainScene);
            yield return WaitGameTime(0.5f);
            float baseY = Player.transform.position.y, maxY = baseY;
            yield return Tap(keyboard.spaceKey);
            float end = Gm.GameTime + 1.2f, dl = Deadline(1.2f);
            while (Gm.GameTime < end && Before(dl)) { maxY = Mathf.Max(maxY, Player.transform.position.y); yield return null; }
            float h = maxY - baseY;
            Assert.That(h, Is.InRange(1.05f, 1.3f), $"점프 높이 {h:F2}m (기획 1.2m)");
        }

        [UnityTest]
        public IEnumerator F_Cycles_Flame_Low_Mid_High()
        {
            yield return LoadScene(MainScene);
            Assert.AreEqual(FlameMode.Mid, Fire.Mode);
            yield return Tap(keyboard.fKey);
            Assert.AreEqual(FlameMode.High, Fire.Mode);
            yield return Tap(keyboard.fKey);
            Assert.AreEqual(FlameMode.Low, Fire.Mode);
        }

        [UnityTest]
        public IEnumerator R_Uses_Reserve_Plus35()
        {
            yield return LoadScene(MainScene);
            Fire.AddReserve();
            Fire.TrySpend(40f);
            float before = Fire.Fuel;
            yield return Tap(keyboard.rKey);
            Assert.AreEqual(0, Fire.Reserve);
            Assert.That(Fire.Fuel - before, Is.InRange(34.5f, 35.01f), "보급 +35");
        }

        [UnityTest]
        public IEnumerator LeftClick_FlameAttack_Costs12_And_Cooldown()
        {
            yield return LoadScene(MainScene);
            float before = Fire.Fuel;
            yield return Click();
            Assert.That(before - Fire.Fuel, Is.InRange(11.9f, 12.2f), "화염 충격 연료 12");
            Assert.Greater(Attack.Cooldown, 0f, "쿨타임 시작");
            float fuelAfter = Fire.Fuel;
            yield return Click();   // 쿨타임 중 → 무시
            Assert.That(fuelAfter - Fire.Fuel, Is.LessThan(0.1f), "쿨타임 중 재사용 불가");
        }

        [UnityTest]
        public IEnumerator Esc_Pauses_And_Resumes()
        {
            yield return LoadScene(MainScene);
            yield return Tap(keyboard.escapeKey);
            Assert.AreEqual(GameState.Paused, Gm.State);
            float t = Gm.GameTime;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(t, Gm.GameTime, "일시정지 중 GameTime 정지");
            yield return Tap(keyboard.escapeKey);
            Assert.AreEqual(GameState.Playing, Gm.State);
        }

        [UnityTest]
        public IEnumerator F3_Toggles_DebugHud()
        {
            yield return LoadScene(MainScene);
            var hud = Object.FindFirstObjectByType<DebugHUD>();
            var f = typeof(DebugHUD).GetField("visible", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            bool before = (bool)f.GetValue(hud);
            yield return Tap(keyboard.f3Key);
            Assert.AreNotEqual(before, (bool)f.GetValue(hud));
        }

        [UnityTest]
        public IEnumerator W_Moves_At_Walk_Speed_And_Shift_Runs()
        {
            yield return LoadScene(MainScene);
            Press(keyboard.wKey, queueEventOnly: true);
            yield return WaitGameTime(0.5f);
            var pc = Player.GetComponent<BelowTheFlame.Player.PlayerController>();
            Assert.That(pc.PlanarVelocity.magnitude, Is.EqualTo(3.5f).Within(0.05f), "걷기 3.5");
            Press(keyboard.leftShiftKey, queueEventOnly: true);
            yield return WaitGameTime(0.2f);
            Assert.That(pc.PlanarVelocity.magnitude, Is.EqualTo(5.5f).Within(0.05f), "달리기 5.5");
            Release(keyboard.leftShiftKey, queueEventOnly: true);
            Release(keyboard.wKey, queueEventOnly: true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator E_Rotates_Stone()
        {
            yield return LoadScene(StoneBrazierScene);
            var stone = GameObject.Find("Stone_1").GetComponent<RotatingStone>();
            Teleport(new Vector3(-14f, 1.08f, 8f));
            var probe = AimInteractionAt(new Vector3(-14f, 1.6f, 6.5f), stone.transform.position);
            yield return null; yield return null;
            int before = stone.State;
            yield return Tap(keyboard.eKey);
            Assert.AreEqual((before + 1) % 4, stone.State, "E로 석판 90° 회전");
            Object.Destroy(probe.gameObject);
        }

        /// <summary>이동 기준 카메라를 지정한 방향으로 고정한다 (W = 이 방향으로 걷기).</summary>
        private Transform FaceMoveCamera(Vector3 forward)
        {
            var probe = new GameObject("TestMoveCamera").transform;
            probe.rotation = Quaternion.LookRotation(forward);
            var f = typeof(BelowTheFlame.Player.PlayerController).GetField("cameraTransform", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            f.SetValue(Player.GetComponent<BelowTheFlame.Player.PlayerController>(), probe);
            return probe;
        }

        private IEnumerator Walk(UnityEngine.InputSystem.Controls.KeyControl key, float seconds)
        {
            Press(key, queueEventOnly: true);
            yield return WaitGameTime(seconds);
            Release(key, queueEventOnly: true);
            yield return WaitGameTime(0.3f);
        }

        // 몸으로 밀기: 북쪽 면에서 남쪽으로 걸으면 남쪽(-Z)으로만 밀리고 압력판에 올라간다. 뒤로 걸어도 당겨지지 않는다
        [UnityTest]
        public IEnumerator Push_Block_ByWalking_OneAxis_NoPull()
        {
            yield return LoadScene(PuzzleScene);
            var block = GameObject.Find("Block_A").GetComponent<PushableBlock>();
            var plate = GameObject.Find("Plate_A").GetComponent<PressurePlate>();
            Vector3 b0 = block.transform.position;
            var cam = FaceMoveCamera(Vector3.back);
            Teleport(new Vector3(b0.x + 0.25f, 1.08f, b0.z + 1.15f), 180f);   // 북쪽 면, 살짝 비껴 서도
            yield return null;

            yield return Walk(keyboard.wKey, 2.4f);
            Vector3 b1 = block.transform.position;
            Assert.Less(b1.z, b0.z - 2f, "남쪽으로 밀린다");
            Assert.AreEqual(b0.x, b1.x, 0.05f, "한 축으로만 (옆으로 미끄러지지 않음)");
            Assert.IsTrue(plate.IsSatisfied, "밀어서 압력판에 올림");

            yield return Walk(keyboard.sKey, 1f);              // 뒤로 걷기
            Assert.Less(Vector3.Distance(block.transform.position, b1), 0.05f, "당기기 없음");
            Object.Destroy(cam.gameObject);
        }

        // 다른 면(동쪽)에서 밀면 서쪽(-X)으로 밀린다. E 없이, 미는 동안 안내 문구 없음
        [UnityTest]
        public IEnumerator Push_Block_FromAnySide()
        {
            yield return LoadScene(PuzzleScene);
            var block = GameObject.Find("Block_A").GetComponent<PushableBlock>();
            Vector3 b0 = block.transform.position;
            var cam = FaceMoveCamera(Vector3.left);
            Teleport(new Vector3(b0.x + 1.15f, 1.08f, b0.z), -90f);
            yield return null;

            Press(keyboard.wKey, queueEventOnly: true);
            yield return WaitGameTime(0.6f);
            Assert.IsNotNull(Player.GetComponent<BelowTheFlame.Player.PlayerController>().PushingBlock, "미는 중");
            yield return WaitGameTime(0.6f);
            Release(keyboard.wKey, queueEventOnly: true);
            yield return WaitGameTime(0.3f);
            Vector3 b1 = block.transform.position;
            Assert.Less(b1.x, b0.x - 0.8f, "서쪽으로 밀린다");
            Assert.AreEqual(b0.z, b1.z, 0.05f, "한 축으로만");
            Assert.IsNull(Player.GetComponent<BelowTheFlame.Player.PlayerController>().PushingBlock, "멈추면 블록도 선다");
            Object.Destroy(cam.gameObject);
        }
    }
}
