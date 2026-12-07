using UnityEngine;
using UnityEngine.SceneManagement;

namespace BelowTheFlame.Core
{
    /// <summary>
    /// UnityEvent에 꽂아 다음 씬으로 넘어간다 (예: Stage1 마지막 착지 대화 onFinished → 낙하 컷신 씬).
    /// 씬은 Build Settings에 등록되어 있어야 한다.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        [Tooltip("불러올 씬 이름 (Build Settings에 등록된 이름, 확장자 없이)")]
        [SerializeField] private string sceneName;
        [Tooltip("Load()를 부른 뒤 넘어가기까지 기다리는 시간 (초, 일시정지와 무관)")]
        [SerializeField, Min(0f)] private float delay;

        private bool loading;

        public void Load()
        {
            if (loading) return;
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogWarning("SceneLoader: 다음 씬이 아직 정해지지 않았습니다 (sceneName 비어 있음)", this);
                return;
            }
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"SceneLoader: '{sceneName}' 씬이 Build Settings에 없습니다", this);
                return;
            }
            loading = true;
            if (delay > 0f || Player.PlayerGearRig.AnyBusy) StartCoroutine(LoadLater());
            else SceneManager.LoadScene(sceneName);
        }

        private System.Collections.IEnumerator LoadLater()
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            // 망치 내려두기·횃불 들기 같은 장비 연출이 끝날 때까지 기다린다 (중간에 끊기지 않게)
            while (Player.PlayerGearRig.AnyBusy) yield return null;
            SceneManager.LoadScene(sceneName);
        }
    }
}
