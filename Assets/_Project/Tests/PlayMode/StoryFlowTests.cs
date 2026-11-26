using System.Collections;
using BelowTheFlame.Core;
using BelowTheFlame.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BelowTheFlame.Tests
{
    /// <summary>
    /// T29: 타이틀 → 프롤로그 → 플레이 → 회상 → 엔딩 → 클리어. 스토리 컷을 실제로 재생한다
    /// (다른 테스트는 StoryPlayer.DisabledForTests로 건너뛴다).
    /// 컷은 Esc로 건너뛴다 — Esc는 시퀀스 하나를 통째로 건너뛴다.
    /// </summary>
    public class StoryFlowTests : BtfTestBase
    {
        public override void Setup()
        {
            base.Setup();
            StoryPlayer.DisabledForTests = false;   // 이 클래스는 컷을 실제로 재생
        }

        private IEnumerator WaitState(GameState s, float realSeconds = 15f)
        {
            float dl = Time.realtimeSinceStartup + realSeconds;
            while (Gm.State != s && Time.realtimeSinceStartup < dl) yield return null;
            Assert.AreEqual(s, Gm.State, $"{s} 상태가 되지 않음");
        }

        /// <summary>컷 하나(시퀀스)를 Esc로 건너뛰고 페이드가 끝날 때까지 기다린다.</summary>
        private IEnumerator SkipSequence()
        {
            float dl = Time.realtimeSinceStartup + 5f;
            while (!StoryPlayer.Instance.IsPlaying && Time.realtimeSinceStartup < dl) yield return null;
            yield return new WaitForSecondsRealtime(0.8f);   // 페이드 인
            yield return Tap(keyboard.escapeKey);
            dl = Time.realtimeSinceStartup + 5f;
            while (StoryPlayer.Instance.IsPlaying && Time.realtimeSinceStartup < dl) yield return null;
        }

        [UnityTest]
        public IEnumerator T29a_Title_Start_PlaysPrologue_ThenPlaying()
        {
            yield return LoadScene(MainScene);
            Assert.AreEqual(GameState.Title, Gm.State, "시작하면 타이틀");
            var title = Object.FindFirstObjectByType<TitleScreen>();
            Assert.IsTrue(GameObject.Find("StoryUI").transform.Find("TitlePanel").gameObject.activeSelf);
            float t0 = Gm.GameTime;

            title.OnClickStart();
            for (int i = 0; i < 3; i++)   // S1, S2, S3
            {
                yield return SkipSequence();
                if (i < 2) Assert.AreEqual(GameState.Cutscene, Gm.State, "프롤로그 사이에는 컷신 상태 유지");
            }
            yield return WaitState(GameState.Playing);
            // Playing이 된 뒤 한두 프레임은 흐를 수 있다. 타이틀·프롤로그(실제 수 초) 동안 멈춰 있었는지만 본다
            Assert.Less(Gm.GameTime - t0, 0.1f, "타이틀·프롤로그 동안 GameTime은 흐르지 않는다");
            Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState, "플레이 시작 시 커서 잠금");
        }

        [UnityTest]
        public IEnumerator T29b_Flashback_PlaysOnce_EvenAfterDeath()
        {
            yield return LoadScene(MainScene);
            Object.FindFirstObjectByType<TitleScreen>().OnClickStart();
            for (int i = 0; i < 3; i++) yield return SkipSequence();
            yield return WaitState(GameState.Playing);
            KeepAway("ShadowGuardian", new Vector3(9f, 0f, 56f));

            foreach (var d in Object.FindObjectsByType<BelowTheFlame.World.Door>(FindObjectsSortMode.None)) d.Open();
            Teleport(new Vector3(0f, 1.08f, 34f));
            yield return null;
            Teleport(new Vector3(0f, 1.08f, 39f));            // 석재 보관실 입구 → H1
            yield return WaitState(GameState.Cutscene, 5f);
            yield return SkipSequence();
            yield return WaitState(GameState.Playing);

            for (int i = 0; i < 3; i++) { Health.TakeDamage(1); yield return WaitGameTime(1.3f); }
            Assert.AreEqual(GameState.GameOver, Gm.State);
            Gm.RestartFromCheckpoint();                        // 체크포인트로 복귀 → H1 다시 나오면 안 됨
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(GameState.Playing, Gm.State, "본 회상은 다시 나오지 않는다");
            Assert.IsFalse(StoryPlayer.Instance.IsPlaying);
        }

        [UnityTest]
        public IEnumerator T29c_FinalAltar_Plays_H4_E1_ThenClear()
        {
            yield return LoadScene(MainScene);
            Object.FindFirstObjectByType<TitleScreen>().OnClickStart();
            for (int i = 0; i < 3; i++) yield return SkipSequence();
            yield return WaitState(GameState.Playing);

            foreach (var d in Object.FindObjectsByType<BelowTheFlame.World.Door>(FindObjectsSortMode.None)) d.Open();
            Teleport(new Vector3(0f, 1.08f, 130f));
            yield return null;
            Teleport(new Vector3(0f, 1.08f, 135f));           // 최종 제단 입구 → H3
            yield return WaitState(GameState.Cutscene, 5f);
            yield return SkipSequence();
            yield return WaitState(GameState.Playing);

            MoveBody(GameObject.Find("Block_Altar").GetComponent<Rigidbody>(), GameObject.Find("Plate_Altar").transform.position + Vector3.up * 0.6f);
            var stone = GameObject.Find("Stone_Altar").GetComponent<BelowTheFlame.Puzzle.RotatingStone>();
            for (int k = 0; k < 2; k++)
            {
                stone.Interact(null);
                float dl = Deadline(1f);
                while (stone.IsRotating && Before(dl)) yield return null;
            }
            Teleport(new Vector3(0f, 1.08f, 147.6f));
            yield return WaitGameTime(0.1f);
            yield return Click();                               // 제단 퍼즐 화로 → 퍼즐 해결 → 제단 봉인 해제
            Assert.IsTrue(GameObject.Find("Puzzle_FinalAltar").GetComponent<BelowTheFlame.Puzzle.PuzzleController>().IsSolved);
            Assert.AreEqual(GameState.Playing, Gm.State, "퍼즐만으로는 엔딩이 시작되지 않는다");

            var altar = Hearth("Hearth_03_Altar");
            Teleport(altar.SpawnPoint.position);
            Assert.IsTrue(altar.TryIgnite(), "E · 최초의 불꽃을 근원으로");  // 점화 2초 → H4
            yield return WaitState(GameState.Cutscene, 10f);
            yield return SkipSequence();                        // H4
            yield return SkipSequence();                        // E1
            yield return WaitState(GameState.Clear);
            Assert.IsTrue(GameObject.Find("HUD").transform.Find("ClearPanel").gameObject.activeSelf, "클리어 화면");
        }

        [UnityTest]
        public IEnumerator T29d_StoryRequestDuringPlayback_IsQueued_NotDropped()
        {
            yield return LoadScene(MainScene);
            Object.FindFirstObjectByType<TitleScreen>().OnClickStart();
            for (int i = 0; i < 3; i++) yield return SkipSequence();
            yield return WaitState(GameState.Playing);

            var s1 = ScriptableObject.CreateInstance<StorySequence>();
            s1.id = "TEST_A"; s1.fadeTime = 0.1f; s1.panels = new[] { new StoryPanel { caption = "A" } };
            var s2 = ScriptableObject.CreateInstance<StorySequence>();
            s2.id = "TEST_B"; s2.fadeTime = 0.1f; s2.panels = new[] { new StoryPanel { caption = "B" } };
            bool aDone = false, bDone = false;
            StoryPlayer.Instance.Play(s1, () => aDone = true);
            StoryPlayer.Instance.Play(s2, () => bDone = true);   // 재생 중 요청
            Assert.IsFalse(bDone, "재생 중 요청이 바로 끝난 것으로 처리되면 안 된다");
            yield return SkipSequence();
            Assert.IsTrue(aDone);
            yield return SkipSequence();
            Assert.IsTrue(bDone, "대기열의 두 번째 컷도 재생된다");
            yield return WaitState(GameState.Playing);
        }
    }
}
