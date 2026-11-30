using System.Collections;
using BelowTheFlame.Core;
using BelowTheFlame.Dialogue;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BelowTheFlame.Tests
{
    /// <summary>
    /// 대화 시스템: 위치 기반 트리거 → 대화(게임 멈춤) → 목표 변경 → 다음 대화 오브젝트 켜짐.
    /// UI 없이 DialogueBox 로직만 런타임에 만들어 확인한다 (UI 배치는 프리팹 몫).
    /// </summary>
    public class DialogueTests : BtfTestBase
    {
        private DialogueBox box;
        private string lastObjective;

        private void OnObjective(string s) => lastObjective = s;

        private IEnumerator SetupScene()
        {
            yield return LoadScene(MainScene);
            box = new GameObject("TestDialogueBox").AddComponent<DialogueBox>();
            lastObjective = null;
            GameEvents.ObjectiveChanged += OnObjective;
        }

        public override void TearDown()
        {
            GameEvents.ObjectiveChanged -= OnObjective;
            base.TearDown();
        }

        private static DialogueData Data(string objective, params string[] lines)
        {
            var d = ScriptableObject.CreateInstance<DialogueData>();
            d.objectiveAfter = objective;
            d.lines = new DialogueLine[lines.Length];
            for (int i = 0; i < lines.Length; i++) d.lines[i] = new DialogueLine { speaker = "불씨", text = lines[i] };
            return d;
        }

        /// <summary>trigger를 만든다. Awake가 돌기 전에 필드를 채우려고 비활성 상태에서 컴포넌트를 붙인다.</summary>
        private static DialogueTrigger MakeTrigger(string name, DialogueData data, Vector3 pos, GameObject next = null, bool collider = false)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.position = pos;
            if (collider)
            {
                var b = go.AddComponent<BoxCollider>();
                b.isTrigger = true; b.size = new Vector3(3f, 3f, 3f); b.center = new Vector3(0f, 1.5f, 0f);
            }
            var t = go.AddComponent<DialogueTrigger>();
            var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(DialogueTrigger).GetField("dialogue", f).SetValue(t, data);
            if (next != null) typeof(DialogueTrigger).GetField("nextObjects", f).SetValue(t, new[] { next });
            go.SetActive(true);
            return t;
        }

        /// <summary>대화가 끝날 때까지 줄을 넘긴다 (글자 다 보이기 → 다음 줄).</summary>
        private IEnumerator FinishDialogue()
        {
            float dl = Time.realtimeSinceStartup + 10f;
            while (box.IsPlaying && Time.realtimeSinceStartup < dl)
            {
                box.Advance();
                yield return null;
            }
            Assert.IsFalse(box.IsPlaying, "대화가 끝나지 않음");
        }

        [UnityTest]
        public IEnumerator Dialogue_PausesGame_ThenSetsObjective_AndUnlocksNext()
        {
            yield return SetupScene();
            var next = new GameObject("NextDialogue");
            var trig = MakeTrigger("DLG_Test", Data("에반에게 말을 걸자", "첫 줄", "둘째 줄"), Vector3.zero, next);
            Assert.IsFalse(next.activeSelf, "이전 대화를 하기 전에는 다음 대화 오브젝트가 꺼져 있다");

            trig.PlayNow();
            yield return null;
            Assert.AreEqual(GameState.Dialogue, Gm.State, "대화 중에는 Dialogue 상태");
            float t0 = Gm.GameTime;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(t0, Gm.GameTime, "대화 중에는 게임 시계(이동·연료 소모)가 멈춘다");

            yield return FinishDialogue();
            Assert.AreEqual(GameState.Playing, Gm.State, "대화가 끝나면 다시 Playing");
            Assert.IsTrue(trig.Done);
            Assert.AreEqual("에반에게 말을 걸자", lastObjective, "대화가 끝나면 목표 변경");
            Assert.IsTrue(next.activeSelf, "대화가 끝나면 다음 대화 오브젝트가 켜진다");
        }

        [UnityTest]
        public IEnumerator Dialogue_PlaysOnlyOnce()
        {
            yield return SetupScene();
            var trig = MakeTrigger("DLG_Once", Data("", "한 줄"), Vector3.zero);
            trig.PlayNow();
            yield return null;
            yield return FinishDialogue();
            trig.PlayNow();
            yield return null;
            Assert.IsFalse(box.IsPlaying, "같은 대화는 다시 뜨지 않는다");
            Assert.AreEqual(GameState.Playing, Gm.State);
            Assert.IsNull(lastObjective, "objectiveAfter가 비어 있으면 목표를 바꾸지 않는다");
        }

        [UnityTest]
        public IEnumerator Dialogue_StartsWhenPlayerEntersTrigger()
        {
            yield return SetupScene();
            var spot = Player.transform.position + Player.transform.forward * 20f;
            MakeTrigger("DLG_Area", Data("", "여기서 뜬다"), spot, collider: true);
            yield return null;
            Assert.IsFalse(box.IsPlaying, "멀리 있으면 뜨지 않는다");

            Teleport(spot + Vector3.up * 0.1f);
            float dl = Time.realtimeSinceStartup + 3f;
            while (!box.IsPlaying && Time.realtimeSinceStartup < dl)
            {
                Player.GetComponent<CharacterController>().Move(Vector3.down * 0.01f);   // 트리거 감지를 위해 한 번 움직인다
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(box.IsPlaying, "플레이어가 영역에 들어오면 대화가 뜬다");
            yield return FinishDialogue();
        }
    }
}
