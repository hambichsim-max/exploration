using System.Collections;
using BelowTheFlame.Fx;
using BelowTheFlame.Player;
using BelowTheFlame.UI;
using BelowTheFlame.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace BelowTheFlame.Tests
{
    /// <summary>T32 VFX, T34 카메라 반응, T44 벽화, T45 HUD 2D 연출 (임시 연출이 실제로 동작하는지).</summary>
    public class FxTests : BtfTestBase
    {
        [UnityTest]
        public IEnumerator T32_FlameShock_Emits_Particles_And_T34_Camera_Kicks()
        {
            yield return LoadScene(MainScene);
            Assert.IsNotNull(FxPlayer.Instance, "FxPlayer가 자동으로 생긴다");
            var rig = Player.GetComponentInChildren<CameraRig>();
            yield return Click();
            Assert.Greater(FxPlayer.Instance.Shock.particleCount, 10, "화염 충격 불꽃");
            Assert.Greater(rig.KickOffset, 0.1f, "공격 시 카메라 반동");
            yield return WaitGameTime(0.4f);
            Assert.Less(rig.KickOffset, 0.01f, "반동은 0.18초 안에 끝나고 원래 조준으로 돌아온다");
        }

        [UnityTest]
        public IEnumerator T32_Stun_Emits_Sparks()
        {
            yield return LoadScene(EnemyScene);
            var e = GameObject.Find("ShadowGuardian");
            e.GetComponent<NavMeshAgent>().Warp(new Vector3(12f, 0f, -12f));
            Teleport(new Vector3(12f, 1.08f, -14.2f));
            yield return WaitGameTime(0.2f);
            yield return Click();
            Assert.Greater(FxPlayer.Instance.Sparks.particleCount, 5, "경직 불티");
        }

        [UnityTest]
        public IEnumerator T32_Extinguish_Emits_Smoke_And_T45_Icon_Turns_To_Smoke()
        {
            yield return LoadScene(MainScene);
            var hud = Object.FindFirstObjectByType<HudFx>();
            Fire.TrySpend(Fire.Fuel);
            yield return null;
            Assert.Greater(FxPlayer.Instance.Smoke.particleCount, 5, "소화 연기");
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsTrue(hud.FlameIconIsSmoke);
            Assert.Less(hud.FlameIconScale, 0.7f, "꺼진 불꽃 아이콘은 작아진다");
        }

        [UnityTest]
        public IEnumerator T45_FlameIcon_Grows_With_Mode()
        {
            yield return LoadScene(MainScene);
            var hud = Object.FindFirstObjectByType<HudFx>();
            yield return new WaitForSecondsRealtime(0.4f);
            float mid = hud.FlameIconScale;
            yield return Tap(keyboard.fKey);   // 강불
            yield return new WaitForSecondsRealtime(0.4f);
            float high = hud.FlameIconScale;
            yield return Tap(keyboard.fKey);   // 약불
            yield return new WaitForSecondsRealtime(0.4f);
            float low = hud.FlameIconScale;
            Assert.Greater(high, mid); Assert.Greater(mid, low);
        }

        [UnityTest]
        public IEnumerator T45_HeartBreaks_On_Damage_And_GameOver_FadesIn()
        {
            yield return LoadScene(MainScene);
            var hud = Object.FindFirstObjectByType<HudFx>();
            Health.TakeDamage(1);
            yield return null;
            Assert.AreEqual(1, hud.ActiveHeartBreaks, "잃은 하트가 깨지는 연출");
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(0, hud.ActiveHeartBreaks, "연출이 끝나면 정리된다");
            for (int i = 0; i < 2; i++) { yield return WaitGameTime(1.3f); Health.TakeDamage(1); }
            yield return null;
            Assert.Less(hud.GameOverAlpha, 0.5f, "게임오버 화면은 서서히 나타난다");
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(1f, hud.GameOverAlpha, 0.01f);
        }

        [UnityTest]
        public IEnumerator T44_Mural_Glows_Only_With_HighFlame_Nearby()
        {
            yield return LoadScene(MainScene);
            foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None)) d.Open();
            KeepAway("FlameStalker", new Vector3(-3f, 0f, 112f));
            var mural = GameObject.Find("Mural_1").GetComponent<Mural>();
            Teleport(new Vector3(3f, 1.08f, 102.5f));
            yield return WaitGameTime(0.6f);
            Assert.IsFalse(mural.Revealed, "중불에서는 드러나지 않는다");
            float idle = mural.Glow;
            yield return Tap(keyboard.fKey);   // 강불
            yield return WaitGameTime(0.6f);
            Assert.IsTrue(mural.Revealed, "강불 + 반경 안에서 드러난다");
            Assert.Greater(mural.Glow, idle + 0.5f);
        }
    }
}
