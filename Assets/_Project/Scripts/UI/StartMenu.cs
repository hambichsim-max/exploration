using UnityEngine;

namespace BelowTheFlame.UI
{
    /// <summary>
    /// 시작 화면(Start 씬) 버튼. 게임 시작은 같은 오브젝트의 SceneLoader(→ 시작 컷신)로 넘기고,
    /// 게임 종료는 빌드에서는 앱을 닫고 에디터에서는 플레이를 멈춘다.
    /// </summary>
    public class StartMenu : MonoBehaviour
    {
        [SerializeField] private Core.SceneLoader startLoader;

        private void Start()
        {
            Time.timeScale = 1f;   // 게임오버·일시정지 뒤 돌아와도 멈춰 있지 않게
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void StartGame()
        {
            if (startLoader != null) startLoader.Load();
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
