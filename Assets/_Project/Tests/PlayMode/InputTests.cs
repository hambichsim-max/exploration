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

        [UnityTest]
        public IEnumerator E_Held_Grabs_Block()
        {
            yield return LoadScene(PuzzleScene);
            var block = GameObject.Find("Block_A").GetComponent<PushableBlock>();
            Teleport(new Vector3(-13f, 1.08f, 13.5f), 180f);
            var probe = AimInteractionAt(new Vector3(-13f, 1.6f, 15f), block.transform.position);
            yield return null; yield return null;
            Press(keyboard.eKey, queueEventOnly: true);
            yield return null; yield return null;
            var inter = Player.GetComponent<BelowTheFlame.Player.PlayerInteraction>();
            Assert.IsTrue(inter.IsHoldingBlock, "E를 누르면 블록을 잡는다");
            Release(keyboard.eKey, queueEventOnly: true);
            yield return null; yield return null;
            Assert.IsFalse(inter.IsHoldingBlock, "E를 떼면 놓는다");
            Object.Destroy(probe.gameObject);
        }
    }
}
