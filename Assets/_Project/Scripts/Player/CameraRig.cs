using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Player
{
    /// <summary>
    /// T04 3인칭 카메라 회전. Cinemachine ThirdPersonFollow의 Follow 대상(이 오브젝트)을
    /// 마우스로 돌린다. 수직 -30° ~ +55° (GDD). 표현 단계라 LateUpdate에서 돈다.
    /// 플레이어 자식으로 두되 회전은 월드 기준으로 직접 정해서 플레이어 회전에 끌려가지 않는다.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private float sensitivity = 0.12f;   // 도/픽셀 (초안)
        [SerializeField] private float minPitch = -30f;
        [SerializeField] private float maxPitch = 55f;

        private float yaw;
        private float pitch;

        private void Awake()
        {
            if (input == null) input = GetComponentInParent<PlayerInputReader>();
            yaw = transform.eulerAngles.y;
        }

        private void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (input != null && (gm == null || gm.IsPlaying))
            {
                Vector2 look = input.Look;
                yaw += look.x * sensitivity;
                pitch = Mathf.Clamp(pitch - look.y * sensitivity, minPitch, maxPitch);
            }
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
