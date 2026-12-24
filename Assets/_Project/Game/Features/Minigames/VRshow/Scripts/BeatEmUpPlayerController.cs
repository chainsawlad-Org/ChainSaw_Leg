using UnityEngine;
using UnityEngine.InputSystem;

namespace ChainSawLeg.Features.Minigames
{
    /// <summary>
    /// Dynamic-Rigidbody player for the beat-em-up section. Movement is handled
    /// by physics so the scene colliders, rather than script bounds, constrain it.
    /// </summary>
    public sealed class BeatEmUpPlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0.01f)] private float moveSpeed = 6f;

        [Header("References")]
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private Collider2D bodyCollider;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private BeatEmUpPlayerHealth health;
        [SerializeField] private BeatEmUpPlayerAttack attack;

        [Header("Camera")]
        [SerializeField] private Camera sectionCamera;
        [SerializeField] private Vector3 cameraOffset = new Vector3(0f, 0f, -10f);
        [SerializeField, Min(0.01f)] private float cameraSmoothTime = 0.12f;
        [SerializeField, Min(0f)] private float cameraShakeStrength = 0.2f;
        [SerializeField, Min(0f)] private float cameraShakeDuration = 0.25f;

        private Vector3 spawnLocalPosition;
        private Vector3 cameraFollowPosition;
        private Vector3 cameraVelocity;
        private Vector2 movementInput;
        private float shakeRemaining;

        public Vector2 FacingDirection { get; private set; } = Vector2.right;

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (health == null) health = GetComponent<BeatEmUpPlayerHealth>();
            if (attack == null) attack = GetComponent<BeatEmUpPlayerAttack>();
            if (sectionCamera == null) sectionCamera = transform.root.GetComponentInChildren<Camera>(true);

            ConfigureDynamicBody();
            spawnLocalPosition = transform.localPosition;
            UpdateVisualFacing();

            if (sectionCamera != null)
            {
                cameraFollowPosition = GetDesiredCameraPosition();
                sectionCamera.transform.position = cameraFollowPosition;
            }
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
            if (health != null && !health.IsAlive)
            {
                movementInput = Vector2.zero;
                return;
            }

            movementInput = ReadMoveInput();
            if (movementInput.sqrMagnitude > 0.001f)
            {
                Vector2 facing = GetCardinalDirection(movementInput);
                if (facing != Vector2.zero) FacingDirection = facing;
                UpdateVisualFacing();
            }
            else
            {
                FaceNearestEnemy();
            }
        }

        private void FixedUpdate()
        {
            if (body == null) return;
            if (attack != null && attack.IsAttacking)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            if (health != null && !health.IsAlive)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            body.linearVelocity = Vector2.ClampMagnitude(movementInput, 1f) * moveSpeed;
        }

        private void LateUpdate()
        {
            if (sectionCamera == null) return;

            cameraFollowPosition = Vector3.SmoothDamp(
                cameraFollowPosition,
                GetDesiredCameraPosition(),
                ref cameraVelocity,
                cameraSmoothTime);

            Vector3 shakeOffset = Vector3.zero;
            if (shakeRemaining > 0f && cameraShakeDuration > 0f)
            {
                shakeRemaining = Mathf.Max(0f, shakeRemaining - Time.deltaTime);
                float strength = cameraShakeStrength * Mathf.Clamp01(shakeRemaining / cameraShakeDuration);
                shakeOffset = new Vector3(
                    Random.Range(-strength, strength),
                    Random.Range(-strength, strength),
                    0f);
            }

            sectionCamera.transform.position = cameraFollowPosition + shakeOffset;
        }

        public static Vector2 GetCardinalDirection(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f) return Vector2.zero;

            return Mathf.Abs(input.x) >= Mathf.Abs(input.y)
                ? (input.x >= 0f ? Vector2.right : Vector2.left)
                : (input.y >= 0f ? Vector2.up : Vector2.down);
        }

        public void StopMovement()
        {
            movementInput = Vector2.zero;
            if (body != null) body.linearVelocity = Vector2.zero;
        }

        public void ShakeCamera()
        {
            if (sectionCamera == null)
                sectionCamera = transform.root.GetComponentInChildren<Camera>(true);

            if (sectionCamera == null || cameraShakeDuration <= 0f) return;
            shakeRemaining = cameraShakeDuration;
        }

        public void ResetToSpawn()
        {
            movementInput = Vector2.zero;
            transform.localPosition = spawnLocalPosition;
            if (body != null)
            {
                body.position = new Vector2(transform.position.x, transform.position.y);
                body.linearVelocity = Vector2.zero;
            }

            FacingDirection = Vector2.right;
            UpdateVisualFacing();

            cameraVelocity = Vector3.zero;
            shakeRemaining = 0f;
            if (sectionCamera != null)
            {
                cameraFollowPosition = GetDesiredCameraPosition();
                sectionCamera.transform.position = cameraFollowPosition;
            }
        }

        private void FaceNearestEnemy()
        {
            FaceEnemy(FindNearestLivingEnemy());
        }

        public void TurnToFaceBehindEnemy()
        {
            FaceEnemy(FindNearestLivingEnemy(true));
        }

        private BeatEmUpEnemyController FindNearestLivingEnemy(bool behindOnly = false)
        {
            BeatEmUpEnemyController nearest = null;
            float nearestDistance = Mathf.Infinity;

            foreach (BeatEmUpEnemyController enemy in FindObjectsByType<BeatEmUpEnemyController>(FindObjectsSortMode.None))
            {
                if (!enemy.IsAlive) continue;

                Vector2 offset = (Vector2)enemy.transform.position - (Vector2)transform.position;
                float distance = offset.sqrMagnitude;
                if (distance < 0.0001f) continue;
                if (behindOnly && Vector2.Dot(FacingDirection, offset.normalized) >= 0f) continue;
                if (distance >= nearestDistance) continue;

                nearest = enemy;
                nearestDistance = distance;
            }

            return nearest;
        }

        private void FaceEnemy(BeatEmUpEnemyController enemy)
        {
            if (enemy == null) return;

            Vector2 direction = GetCardinalDirection((Vector2)enemy.transform.position - (Vector2)transform.position);
            if (direction == Vector2.zero) return;

            FacingDirection = direction;
            UpdateVisualFacing();
        }

        private Vector3 GetDesiredCameraPosition()
        {
            return transform.position + cameraOffset;
        }

        private void UpdateVisualFacing()
        {
            if (visual == null || Mathf.Abs(FacingDirection.x) < 0.001f) return;
            visual.flipX = FacingDirection.x < 0f;
        }

        private static Vector2 ReadMoveInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return Vector2.zero;

            Vector2 input = Vector2.zero;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;

            return input;
        }
    }
}
