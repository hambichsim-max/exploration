using BelowTheFlame.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BelowTheFlame.Player
{
    /// <summary>
    /// 틱 그룹 Input. 이번 프레임의 입력을 한 번만 읽어 저장한다.
    /// Input System 패키지의 Keyboard/Mouse를 직접 읽는다 (액션 에셋 불필요).
    /// 조작: WASD 이동, 마우스 카메라, Shift 달리기, Space 점프, E 상호작용(누르는 동안 잡기),
    /// 좌클릭 화염 충격, 우클릭 조준, F 불 크기, R 연료 보급. Esc는 GameManager가 처리.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class PlayerInputReader : MonoBehaviour, ITickable
    {
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool Run { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool InteractHeld { get; private set; }
        public bool AttackPressed { get; private set; }
        public bool Aim { get; private set; }
        public bool FlameCyclePressed { get; private set; }
        public bool RefuelPressed { get; private set; }

        private void OnEnable() => GameManager.Register(TickGroup.Input, this);
        private void OnDisable() => GameManager.Unregister(TickGroup.Input, this);

        private static int lockCount;
        /// <summary>연출(장비 바꾸기 등) 동안 조작을 막는다. Lock 한 번에 Unlock 한 번.</summary>
        public static bool Locked => lockCount > 0;
        public static void Lock() => lockCount++;
        public static void Unlock() => lockCount = Mathf.Max(0, lockCount - 1);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLock() => lockCount = 0;

        public void Tick(TickGroup group, float dt)
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;
            if (Locked)
            {
                Move = Look = Vector2.zero;
                Run = JumpPressed = InteractPressed = InteractHeld = AttackPressed = Aim = FlameCyclePressed = RefuelPressed = false;
                return;
            }

            Vector2 m = Vector2.zero;
            if (kb.wKey.isPressed) m.y += 1f;
            if (kb.sKey.isPressed) m.y -= 1f;
            if (kb.dKey.isPressed) m.x += 1f;
            if (kb.aKey.isPressed) m.x -= 1f;
            Move = Vector2.ClampMagnitude(m, 1f);

            Look = mouse.delta.ReadValue();
            Run = kb.leftShiftKey.isPressed;
            JumpPressed = kb.spaceKey.wasPressedThisFrame;
            InteractPressed = kb.eKey.wasPressedThisFrame;
            InteractHeld = kb.eKey.isPressed;
            AttackPressed = mouse.leftButton.wasPressedThisFrame;
            Aim = mouse.rightButton.isPressed;
            FlameCyclePressed = kb.fKey.wasPressedThisFrame;
            RefuelPressed = kb.rKey.wasPressedThisFrame;
        }
    }
}
