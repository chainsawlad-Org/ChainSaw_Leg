using System.Collections;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    /// <summary>
    /// Dynamic-Rigidbody enemy movement for the beat-em-up section. The enemy
    /// chases the player through physics and flips horizontally toward them.
    /// </summary>
    public sealed class BeatEmUpEnemyController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0.01f)] private float moveSpeed = 2.5f;

        [Header("Knockback")]
        [SerializeField, Min(0f)] private float knockbackForce = 10f;
        [SerializeField, Min(0.01f)] private float knockbackDuration = 0.2f;

        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private Collider2D bodyCollider;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private BeatEmUpEnemyHealth health;

        private const float HitStunDuration = 0.55f;

        private Vector3 spawnLocalPosition;
        private Vector2 movementDirection;
        private float hitStunRemaining;
        private Coroutine knockbackRoutine;
        private bool isKnockbackActive;
        private bool bodyStateCaptured;
        private RigidbodyType2D bodyTypeBeforeKnockback;
        private bool triggerBeforeKnockback;
        private bool bodySimulatedBeforeKnockback;
        private float gravityBeforeKnockback;

        public Vector2 FacingDirection { get; private set; } = Vector2.left;
        public bool IsKnockbackActive => isKnockbackActive;
        public bool IsHitStunned => hitStunRemaining > 0f;
        public bool IsAlive => health == null || health.IsAlive;

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (health == null) health = GetComponent<BeatEmUpEnemyHealth>();

            ConfigureDynamicBody();

            if (player == null)
            {
                BeatEmUpPlayerController playerController = FindFirstObjectByType<BeatEmUpPlayerController>();
                if (playerController != null) player = playerController.transform;
            }

            spawnLocalPosition = transform.localPosition;
            UpdateVisualFacing(-1f);
        }

        private void ConfigureDynamicBody()
        {
            if (body != null)
            {
                body.bodyType = RigidbodyType2D.Dynamic;
                body.gravityScale = 0f;
                body.freezeRotation = true;
                body.simulated = true;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
            }

            if (bodyCollider != null) bodyCollider.isTrigger = false;
        }

        private void Update()
        {
            if (hitStunRemaining > 0f)
                hitStunRemaining = Mathf.Max(0f, hitStunRemaining - Time.deltaTime);

            if (isKnockbackActive) return;
            if (hitStunRemaining > 0f)
            {
                movementDirection = Vector2.zero;
                return;
            }

            if (health != null && !health.IsAlive)
            {
                movementDirection = Vector2.zero;
                return;
            }

            if (player == null)
            {
                BeatEmUpPlayerController playerController = FindFirstObjectByType<BeatEmUpPlayerController>();
                if (playerController == null)
                {
                    movementDirection = Vector2.zero;
                    return;
                }

                player = playerController.transform;
            }

            Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
            if (toPlayer.sqrMagnitude > 0.0001f)
            {
                FacingDirection = GetCardinalDirection(toPlayer);
                UpdateVisualFacing(toPlayer.x);
                movementDirection = toPlayer.normalized;
            }
            else
            {
                movementDirection = Vector2.zero;
            }
        }

        private void FixedUpdate()
        {
            if (body == null || isKnockbackActive) return;
            if (hitStunRemaining > 0f)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            if (health != null && !health.IsAlive)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            body.linearVelocity = movementDirection * moveSpeed;
        }

        /// <summary>Stops normal walking briefly when the enemy takes damage.</summary>
        public void NotifyHit()
        {
            hitStunRemaining = HitStunDuration;
            movementDirection = Vector2.zero;

            // A third-hit knockback owns the velocity while it is active.
            if (!isKnockbackActive && body != null) body.linearVelocity = Vector2.zero;
        }

        /// <summary>Applies a short physics impulse away from the player.</summary>
        public void ApplyKnockback(Vector2 direction)
        {
            if (body == null || (health != null && !health.IsAlive)) return;
            if (direction.sqrMagnitude < 0.0001f) return;

            CancelKnockback();
            knockbackRoutine = StartCoroutine(KnockbackRoutine(direction.normalized));
        }

        public void ResetToSpawn()
        {
            CancelKnockback();
            movementDirection = Vector2.zero;
            hitStunRemaining = 0f;
            transform.localPosition = spawnLocalPosition;
            if (body != null)
            {
                body.position = new Vector2(transform.position.x, transform.position.y);
                body.linearVelocity = Vector2.zero;
            }

            FacingDirection = Vector2.left;
            UpdateVisualFacing(-1f);
        }

        private IEnumerator KnockbackRoutine(Vector2 direction)
        {
            isKnockbackActive = true;
            CaptureBodyState();

            if (bodyCollider != null) bodyCollider.isTrigger = false;
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.simulated = true;
            body.linearVelocity = direction * knockbackForce;

            float elapsed = 0f;
            while (elapsed < knockbackDuration)
            {
                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }

            if (body != null)
            {
                Vector2 finalPosition = body.position;
                RestoreBodyState(finalPosition);
            }

            knockbackRoutine = null;
        }

        private void CaptureBodyState()
        {
            bodyTypeBeforeKnockback = body.bodyType;
            triggerBeforeKnockback = bodyCollider != null && bodyCollider.isTrigger;
            bodySimulatedBeforeKnockback = body.simulated;
            gravityBeforeKnockback = body.gravityScale;
            bodyStateCaptured = true;
        }

        private void RestoreBodyState(Vector2? finalPosition = null)
        {
            isKnockbackActive = false;
            if (!bodyStateCaptured || body == null)
            {
                bodyStateCaptured = false;
                return;
            }

            Vector2 final = finalPosition ?? body.position;
            body.linearVelocity = Vector2.zero;
            body.bodyType = bodyTypeBeforeKnockback;
            body.gravityScale = gravityBeforeKnockback;
            if (bodyCollider != null) bodyCollider.isTrigger = triggerBeforeKnockback;
            body.simulated = bodySimulatedBeforeKnockback;
            body.position = final;
            transform.position = new Vector3(final.x, final.y, transform.position.z);
            bodyStateCaptured = false;
        }

        private void CancelKnockback()
        {
            if (knockbackRoutine != null)
            {
                StopCoroutine(knockbackRoutine);
                knockbackRoutine = null;
            }

            RestoreBodyState();
        }

        private void UpdateVisualFacing(float horizontalDirection)
        {
            if (visual == null) return;

            visual.transform.localRotation = Quaternion.identity;
            if (Mathf.Abs(horizontalDirection) < 0.001f) return;

            // Muxa sprites are authored facing left, so flip when the player is right.
            visual.flipX = horizontalDirection > 0f;
        }

        private static Vector2 GetCardinalDirection(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return Vector2.zero;

            return Mathf.Abs(input.x) >= Mathf.Abs(input.y)
                ? (input.x >= 0f ? Vector2.right : Vector2.left)
                : (input.y >= 0f ? Vector2.up : Vector2.down);
        }

        private void OnDisable()
        {
            CancelKnockback();
        }
    }
}
