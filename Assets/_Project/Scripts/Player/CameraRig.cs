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
        [Tooltip("시작할 때 아래로 내려다보는 각도 (T67). 0이면 수평")]
        [SerializeField] private float startPitch = 12f;

        [Header("공격 시 카메라 반응 (T34)")]
        [SerializeField] private float kickPitch = 2.5f;      // 위로 튀는 각도 (초안)
        [SerializeField] private float kickShake = 0.8f;      // 좌우 흔들림 (초안)
        [SerializeField] private float kickTime = 0.18f;

        private float yaw;
        private float pitch;
        private float kickLeft;

        /// <summary>지금 더해지고 있는 반동 각도 (테스트·디버그용).</summary>
        public float KickOffset { get; private set; }

        private void Awake()
        {
            if (input == null) input = GetComponentInParent<PlayerInputReader>();
            yaw = transform.eulerAngles.y;
            pitch = Mathf.Clamp(startPitch, minPitch, maxPitch);
        }

        private void OnEnable() => GameEvents.FlameShockFired += OnShock;
        private void OnDisable() => GameEvents.FlameShockFired -= OnShock;

        private void OnShock(Vector3 origin, Vector3 dir) => kickLeft = kickTime;

        private void LateUpdate()
        {
            var gm = GameManager.Instance;
            bool playing = gm == null || gm.IsPlaying;
            if (input != null && playing)
            {
                Vector2 look = input.Look;
                yaw += look.x * sensitivity;
                pitch = Mathf.Clamp(pitch - look.y * sensitivity, minPitch, maxPitch);
            }

            // 반동은 조준값(pitch/yaw)에 쌓지 않고 표시에만 더한다 → 끝나면 원래 조준으로 돌아온다
            float kp = 0f, ky = 0f;
            if (kickLeft > 0f && playing)
            {
                kickLeft -= Time.deltaTime;
                float k = Mathf.Clamp01(kickLeft / kickTime);
                kp = -kickPitch * k;
                ky = Mathf.Sin(kickLeft * 90f) * kickShake * k;
            }
            KickOffset = Mathf.Abs(kp) + Mathf.Abs(ky);
            transform.rotation = Quaternion.Euler(pitch + kp, yaw + ky, 0f);
        }
    }
}
