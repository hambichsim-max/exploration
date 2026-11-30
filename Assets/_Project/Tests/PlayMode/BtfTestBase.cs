using System.Collections;
using BelowTheFlame.Core;
using BelowTheFlame.Fire;
using BelowTheFlame.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

namespace BelowTheFlame.Tests
{
    /// <summary>
    /// 플레이 모드 테스트 공통. InputTestFixture가 가상 키보드·마우스를 만들어 실제 입력 경로로 누른다.
    /// 키는 queueEventOnly로 넣어 다음 프레임의 입력 업데이트에서 처리되게 한다
    /// (그래야 게임 Update에서 wasPressedThisFrame이 true가 된다).
    /// </summary>
    public abstract class BtfTestBase : InputTestFixture
    {
        protected const string MainScene = "Assets/_Project/Scenes/Dev-test/TestScene.unity";
        protected const string CombatScene = "Assets/_Project/Scenes/Dev-test/D3_Combat.unity";
        protected const string PuzzleScene = "Assets/_Project/Scenes/Dev-test/D4_Puzzle.unity";
        protected const string EnemyScene = "Assets/_Project/Scenes/Dev-test/D5_Enemy.unity";
        protected const string StoneBrazierScene = "Assets/_Project/Scenes/Dev-test/D7_StoneBrazier.unity";

        protected Keyboard keyboard;
        protected Mouse mouse;

        protected GameManager Gm => GameManager.Instance;
        protected GameObject Player => GameObject.FindWithTag("Player");
        protected FireController Fire => Player.GetComponent<FireController>();
        protected FireAttack Attack => Player.GetComponent<FireAttack>();
        protected PlayerHealth Health => Player.GetComponent<PlayerHealth>();

        public override void TearDown()
        {
            BelowTheFlame.Story.StoryPlayer.DisabledForTests = false;
            base.TearDown();
        }

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            Application.runInBackground = true;   // 에디터 창이 포커스를 잃어도 프레임이 돈다
            BelowTheFlame.Story.StoryPlayer.DisabledForTests = true;   // 타이틀·스토리 컷 건너뛰기
        }

        protected IEnumerator LoadScene(string path)
        {
#if UNITY_EDITOR
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
#else
            yield return SceneManager.LoadSceneAsync(System.IO.Path.GetFileNameWithoutExtension(path));
#endif
            yield return null;
            yield return null;
            Assert.IsNotNull(GameManager.Instance, "GameManager가 없는 씬: " + path);
        }

        /// <summary>GameTime(일시정지 중에는 멈추는 게임 시계)이 seconds만큼 지날 때까지 기다린다.</summary>
        protected IEnumerator WaitGameTime(float seconds)
        {
            float end = Gm.GameTime + seconds;
            float guard = Time.realtimeSinceStartup + seconds * 20f + 10f;
            while (Gm.GameTime < end && Time.realtimeSinceStartup < guard) yield return null;
        }

        /// <summary>
        /// 직접 쓰는 대기 반복문의 실제 시간 제한. 게임오버 등으로 GameTime이 멈추면 무한 대기가 되므로 꼭 함께 쓴다.
        /// </summary>
        protected static float Deadline(float gameSeconds) => Time.realtimeSinceStartup + gameSeconds * 20f + 10f;
        protected static bool Before(float deadline) => Time.realtimeSinceStartup < deadline;

        protected IEnumerator Tap(KeyControl key)
        {
            Press(key, queueEventOnly: true);
            yield return null;
            Release(key, queueEventOnly: true);
            yield return null;
        }

        protected IEnumerator Click()
        {
            Press(mouse.leftButton, queueEventOnly: true);
            yield return null;
            Release(mouse.leftButton, queueEventOnly: true);
            yield return null;
        }

        protected void Teleport(Vector3 pos, float yaw = 0f)
        {
            var cc = Player.GetComponent<CharacterController>();
            cc.enabled = false;
            Player.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            cc.enabled = true;
            Physics.SyncTransforms();
        }

        /// <summary>카메라 중앙 대신 지정한 지점에서 대상을 겨누게 한다 (상호작용 조준을 결정적으로).</summary>
        protected Transform AimInteractionAt(Vector3 from, Vector3 target)
        {
            var probe = new GameObject("TestAimProbe").transform;
            probe.position = from;
            probe.LookAt(target);
            var f = typeof(PlayerInteraction).GetField("rayOrigin", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            f.SetValue(Player.GetComponent<PlayerInteraction>(), probe);
            return probe;
        }

        protected IEnumerator WaitCooldown()
        {
            float dl = Deadline(1f);
            while (Attack.Cooldown > 0f && Before(dl)) yield return null;
        }

        protected static void MoveBody(Rigidbody rb, Vector3 pos)
        {
            rb.linearVelocity = Vector3.zero;
            rb.position = pos;
            rb.transform.position = pos;
            Physics.SyncTransforms();
        }

        protected static void KeepAway(string enemyName, Vector3 pos)
        {
            var e = GameObject.Find(enemyName);
            if (e != null) e.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(pos);
        }

        protected static BelowTheFlame.World.MainHearth Hearth(string name) =>
            GameObject.Find(name).GetComponent<BelowTheFlame.World.MainHearth>();

        /// <summary>
        /// 고대 화로를 점화하고 활성화될 때까지 기다린다. solvePuzzles: 조건 퍼즐을 해결된 것으로 표시 (진행 단축용).
        /// </summary>
        protected IEnumerator ActivateHearth(string name, params string[] solvePuzzles)
        {
            foreach (var id in solvePuzzles) Gm.MarkPuzzleSolved(id);
            var h = Hearth(name);
            Assert.IsTrue(h.TryIgnite(), name + " 점화 시작");
            float dl = Deadline(3f);
            while (!h.IsHearthActive && Before(dl)) yield return null;
            Assert.IsTrue(h.IsHearthActive, name + " 활성화");
        }
    }
}
