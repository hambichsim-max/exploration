using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>S8 보안 경보: 켜지면 붉은 빛이 깜빡인다. Trigger()로 켠다 (UnityEvent에 꽂기).</summary>
    [RequireComponent(typeof(Light))]
    public class AlarmLight : MonoBehaviour
    {
        [SerializeField] private float maxIntensity = 6f;
        [SerializeField] private float speed = 4f;

        private Light lt;
        private bool on;

        private void Awake()
        {
            lt = GetComponent<Light>();
            lt.enabled = false;
        }

        public void Trigger()
        {
            on = true;
            lt.enabled = true;
            Audio.Sfx.Play(Audio.SfxId.EnemyAlert);
        }

        private void Update()
        {
            if (!on) return;
            lt.intensity = maxIntensity * (0.5f + 0.5f * Mathf.Sin(Time.time * speed * Mathf.PI));
        }
    }
}
