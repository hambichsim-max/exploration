using UnityEngine;

namespace BelowTheFlame.Visual
{
    [DisallowMultipleComponent]
    public sealed class CloudGroupMotion : MonoBehaviour
    {
        private const float FullTurn = 2f * Mathf.PI;
        private const float SidewaysRatio = 0.16f;

        [Tooltip("Direction of the long axis of the horizontal loop, in local X and Z.")]
        [SerializeField] private Vector2 moveDirection = Vector2.right;
        [Tooltip("Maximum horizontal speed in scene units per second.")]
        [SerializeField, Min(0f)] private float moveSpeed = 0.16f;
        [Tooltip("Maximum vertical displacement in scene units.")]
        [SerializeField, Min(0f)] private float bobAmount = 0.16f;
        [Tooltip("Vertical cycles per second.")]
        [SerializeField, Min(0f)] private float bobSpeed = 0.018f;
        [Tooltip("Full length of the closed loop along its long axis.")]
        [SerializeField, Min(0f)] private float loopDistance = 5f;
        [Tooltip("Starting phase. Assign a different offset to each group for repeatable variation.")]
        [SerializeField, Range(0f, 1f)] private float randomOffset;
        [SerializeField] private bool animationEnabled = true;

        private Vector3 origin;
        private float movePhase;
        private float bobPhase;

        private void Awake()
        {
            origin = transform.localPosition;
            movePhase = randomOffset;
            bobPhase = Mathf.Repeat(randomOffset + 0.25f, 1f);

            if (animationEnabled)
                ApplyPose();
        }

        private void LateUpdate()
        {
            if (!animationEnabled)
                return;

            float delta = Time.deltaTime;
            float radius = loopDistance * 0.5f;
            if (radius > 0f)
                movePhase = Mathf.Repeat(movePhase + moveSpeed * delta / (FullTurn * radius), 1f);
            bobPhase = Mathf.Repeat(bobPhase + bobSpeed * delta, 1f);
            ApplyPose();
        }

        private void ApplyPose()
        {
            transform.localPosition = origin + CalculateOffset(movePhase, bobPhase);
        }

        private Vector3 CalculateOffset(float horizontalPhase, float verticalPhase)
        {
            Vector2 direction = moveDirection.normalized;
            Vector2 sideways = new(-direction.y, direction.x);
            float radians = horizontalPhase * FullTurn;
            Vector2 horizontal = (direction * Mathf.Cos(radians) + sideways * (SidewaysRatio * Mathf.Sin(radians)))
                * (loopDistance * 0.5f);
            return new Vector3(horizontal.x, Mathf.Sin(verticalPhase * FullTurn) * bobAmount, horizontal.y);
        }
    }
}
