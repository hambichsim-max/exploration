using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BelowTheFlame.EditorTools
{
    /// <summary>
    /// 열린 씬의 Player를 프리팹 2개로 나눈다.
    ///   Player_Torch   : 횃불 자루(Torch/Stick)까지 든 원본
    ///   Player_NoTorch : Player_Torch의 Variant. 자루만 끄고 손 위의 불씨(빛·불꽃)는 그대로
    /// 씬의 Player는 Player_NoTorch로 바꾼다 (GameManager 등 씬 참조는 유지).
    /// 나중에 횃불을 들게 할 때는 Player_Torch로 바꾸거나 Stick만 다시 켜면 된다.
    /// 모델을 바꿀 때는 먼저 Apply Character Models를 실행한 뒤 이 메뉴를 다시 실행한다.
    /// </summary>
    public static class PlayerPrefabBuilder
    {
        private const string Dir = "Assets/_Project/Prefabs/Player";
        public const string TorchPath = Dir + "/Player_Torch.prefab";
        public const string NoTorchPath = Dir + "/Player_NoTorch.prefab";

        [MenuItem("BelowTheFlame/Build Player Prefabs (Torch · NoTorch)")]
        public static void Build()
        {
            if (Application.isPlaying) { Debug.LogError("플레이 모드에서는 만들 수 없습니다."); return; }
            var player = GameObject.FindWithTag("Player");
            if (player == null) { Debug.LogError("씬에 Player 태그 오브젝트가 없습니다."); return; }
            if (PrefabUtility.IsPartOfPrefabInstance(player) && PrefabUtility.GetNearestPrefabInstanceRoot(player) == player
                && AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(player)).StartsWith(Dir))
            {
                Debug.Log("Player가 이미 Player 프리팹입니다. 프리팹을 열어 고치세요.");
                return;
            }

            var stick = FindDeep(player.transform, "Stick");
            if (stick == null) Debug.LogWarning("Torch/Stick을 찾지 못했습니다. NoTorch도 자루가 보입니다.");

            UiSprites.EnsureFolder(Dir);
            // 1) 원본(횃불 자루 포함)을 Player_Torch로 저장하고 씬 오브젝트를 연결
            var torchPrefab = PrefabUtility.SaveAsPrefabAssetAndConnect(player, TorchPath, InteractionMode.UserAction);

            // 2) Variant: 자루만 끈다
            var tmp = (GameObject)PrefabUtility.InstantiatePrefab(torchPrefab);
            var tmpStick = FindDeep(tmp.transform, "Stick");
            if (tmpStick != null) tmpStick.gameObject.SetActive(false);
            var noTorchPrefab = PrefabUtility.SaveAsPrefabAsset(tmp, NoTorchPath);
            Object.DestroyImmediate(tmp);

            // 3) 씬의 Player를 NoTorch로 교체 (같은 이름의 오브젝트·컴포넌트끼리 맞춰 씬 참조를 유지)
            var settings = new PrefabReplacingSettings
            {
                changeRootNameToAssetName = false,
                logInfo = true,
                objectMatchMode = ObjectMatchMode.ByHierarchy,
                prefabOverridesOptions = PrefabOverridesOptions.ClearAllNonDefaultOverrides,
            };
            PrefabUtility.ReplacePrefabAssetOfPrefabInstance(player, noTorchPrefab, settings, InteractionMode.UserAction);

            EditorSceneManager.MarkSceneDirty(player.scene);
            Debug.Log($"플레이어 프리팹 생성: {TorchPath}, {NoTorchPath}. 씬의 Player는 NoTorch로 교체됨");
        }

        private static Transform FindDeep(Transform t, string name)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
            return null;
        }
    }
}
