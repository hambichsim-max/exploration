using UnityEngine;
using UnityEngine.InputSystem;

namespace BelowTheFlame.Story
{
    /// <summary>
    /// 자동 재생 컷신 씬에 하나 둔다. 켜져 있는 동안 마우스·키보드 입력을 받지 않고 커서를 숨긴다.
    /// (Input System 장치를 꺼 두므로 UI 클릭·키 입력·카메라 회전 모두 먹히지 않는다.)
    /// 창 포커스가 돌아오면 Input System이 장치를 다시 켜므로(Background Behavior) 매 프레임 다시 끈다.
    /// 꺼지거나 씬이 바뀌면 장치를 다시 켠다.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class CutsceneInputBlock : MonoBehaviour
    {
        private void OnEnable() => Block();

        private void Update() => Block();

        private static void Block()
        {
            foreach (var device in InputSystem.devices)
                if ((device is Keyboard || device is Mouse) && device.enabled)
                    InputSystem.DisableDevice(device);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            foreach (var device in InputSystem.devices)
                if ((device is Keyboard || device is Mouse) && !device.enabled)
                    InputSystem.EnableDevice(device);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
