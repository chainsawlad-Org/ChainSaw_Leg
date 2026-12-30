using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Serialization;

namespace ChainSawLeg.Features.Minigames
{
    public sealed class MonsterHealth : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        [SerializeField, Min(1)] private int maxHealth = 3;

        [Header("Death")]
        [SerializeField] private bool destroyOnDeath = true;

        [Header("Pixel Death")]
        [InspectorName("Pixelation Duration")]
        [Tooltip("Time in seconds for the sprite to pixelate.")]
        [SerializeField, Min(0.05f), FormerlySerializedAs("deathDuration")]
        private float pixelationDuration = 1f;
        [InspectorName("Explosion Delay")]
        [Tooltip("Time in seconds to hold and shake the fully pixelated sprite before the explosion.")]
        [SerializeField, Min(0f)] private float explosionDelay = 0f;
        [SerializeField] private Shader pixelationShader;
        [SerializeField] private Shader pixelParticleShader;
        [SerializeField, Range(4, 64)] private int pixelGridSize = 32;
        [InspectorName("Pixel Lifetime Min")]
        [Tooltip("Minimum lifetime in seconds for each pixel particle.")]
        [SerializeField, Min(0.1f), FormerlySerializedAs("pixelParticleLifetime")]
        private float pixelParticleLifetimeMin = 3f;
        [InspectorName("Pixel Lifetime Max")]
        [Tooltip("Maximum lifetime in seconds for each pixel particle.")]
        [SerializeField, Min(0.1f)] private float pixelParticleLifetimeMax = 4f;
        [SerializeField, Min(0f)] private float pixelExplosionForce = 5f;
        [InspectorName("Pixel Gravity")]
        [Tooltip("Gravity applied to pixel particles in world units per second squared. X and Y control direction and strength; (0, -9.81) is normal downward gravity.")]
        [SerializeField] private Vector2 pixelGravity = new Vector2(0f, -9.81f);
        [SerializeField, Range(0f, 1f)] private float pixelBounciness = 0.35f;
        [SerializeField] private LayerMask pixelCollisionMask = ~0;

        [Header("References")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Collider2D bodyCollider;
        [SerializeField] private Rigidbody2D body;

        [Header("Hit Feedback")]
        [SerializeField] private Shader hitFlashShader;
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.1f;

        [Header("Knockback (regular monsters only)")]
        [Tooltip("Force applied to push the monster away from the player when hit. Bosses (BossRoomProgression) are not affected.")]
        [SerializeField, Min(0f)] private float knockbackForce = 12f;

        [SerializeField] private MonsterDash monsterDash;

        private const float ExplosionShakeAmplitude = 0.1f;
        private const float ExplosionShakeFrequency = 64f;

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int PixelationAmountId = Shader.PropertyToID("_PixelationAmount");
        private static readonly int PixelSizeId = Shader.PropertyToID("_PixelSize");
        private static readonly int PixelOffsetId = Shader.PropertyToID("_PixelOffset");
        private static readonly int MainTexTexelSizeId = Shader.PropertyToID("_MainTex_TexelSize");

        private Material hitFlashMaterial;
        private Material materialBeforeHitFlash;
        private Material pixelDeathMaterial;
        private Tween hitFlashTween;
        private Coroutine deathRoutine;
        private Sprite deathSprite;
        private bool deathFlipX;
        private Color deathColor;
        private bool isHitFlashActive;
        private bool isDead;

        public int MaxHealth => maxHealth;
        public int CurrentHealth { get; private set; }
        public bool IsAlive => !isDead && CurrentHealth > 0;

        public event Action<int, int> HealthChanged;
        public event Action Died;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (body == null) body = GetComponent<Rigidbody2D>();

            CurrentHealth = maxHealth;
        }

        public void TakeDamage(int amount)
        {
            if (!IsAlive || amount <= 0) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            HealthChanged?.Invoke(CurrentHealth, maxHealth);

            bool isBoss = GetComponent<BossRoomProgression>() != null;

            // Every damaging blow gets the flash, including the lethal one.
            PlayHitFlash();

            if (CurrentHealth == 0)
            {
                Die();
            }
            else if (!isBoss)
            {
                // Regular monsters (not bosses) cancel their attack and get pushed back.
                CancelAttackAndKnockback();
            }
        }

        private void PlayHitFlash()
        {
            if (spriteRenderer == null || hitFlashShader == null) return;

            hitFlashTween?.Kill();

            if (!isHitFlashActive)
            {
                materialBeforeHitFlash = spriteRenderer.sharedMaterial;
                isHitFlashActive = true;
            }

            if (hitFlashMaterial == null)
            {
                hitFlashMaterial = materialBeforeHitFlash != null
                    ? new Material(materialBeforeHitFlash)
                    : new Material(hitFlashShader);
                hitFlashMaterial.shader = hitFlashShader;
            }

            spriteRenderer.sharedMaterial = hitFlashMaterial;
            SetHitFlashAmount(1f);

            hitFlashTween = DOVirtual.Float(1f, 0f, hitFlashDuration, SetHitFlashAmount)
                .OnComplete(RestoreMaterialAfterHitFlash);
        }

        private void SetHitFlashAmount(float amount)
        {
            if (hitFlashMaterial != null) hitFlashMaterial.SetFloat(FlashAmountId, amount);
        }

        private void RestoreMaterialAfterHitFlash()
        {
            hitFlashTween = null;

            if (spriteRenderer != null && isHitFlashActive)
                spriteRenderer.sharedMaterial = materialBeforeHitFlash;

            materialBeforeHitFlash = null;
            isHitFlashActive = false;
        }

        /// <summary>Cancels the monster's dash attack and pushes it away from the player.</summary>
        private void CancelAttackAndKnockback()
        {
            // Cancel the dash attack if the monster is mid-dash.
            if (monsterDash == null) monsterDash = GetComponent<MonsterDash>();
            monsterDash?.CancelDash();

            // Push away from the player.
            if (body == null) body = GetComponent<Rigidbody2D>();

            var playerHealth = FindFirstObjectByType<PlatformerPlayerHealth>();
            if (playerHealth != null && body != null)
            {
                Vector2 knockbackDirection = ((Vector2)transform.position - (Vector2)playerHealth.transform.position).normalized;
                body.linearVelocity = knockbackDirection * knockbackForce;
            }
        }

        private void Die()
        {
            if (isDead) return;
            isDead = true;

            CaptureDeathVisual();

            if (bodyCollider != null) bodyCollider.enabled = false;
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.simulated = false;
            }

            Died?.Invoke();

            if (deathRoutine != null)
            {
                StopCoroutine(deathRoutine);
                deathRoutine = null;
            }

            if (spriteRenderer == null || deathSprite == null || pixelationShader == null || pixelParticleShader == null)
            {
                // Keep a safe fallback for assets that have not been configured yet.
                if (destroyOnDeath) Destroy(gameObject);
                else if (spriteRenderer != null) spriteRenderer.enabled = false;
                return;
            }

            deathRoutine = StartCoroutine(PixelateAndExplode());
        }

        private void CaptureDeathVisual()
        {
            if (spriteRenderer == null) return;

            deathSprite = spriteRenderer.sprite;
            deathFlipX = spriteRenderer.flipX;
            deathColor = spriteRenderer.color;

            MonsterAnimation animation = GetComponent<MonsterAnimation>();
            if (animation != null) animation.Pause();
        }

        private IEnumerator PixelateAndExplode()
        {
            // The lethal hit flash must not restore the old material halfway
            // through the pixelation effect.
            hitFlashTween?.Kill();
            RestoreMaterialAfterHitFlash();

            spriteRenderer.enabled = true;
            spriteRenderer.sprite = deathSprite;
            spriteRenderer.flipX = deathFlipX;
            spriteRenderer.color = deathColor;

            Material baseMaterial = spriteRenderer.sharedMaterial;
            pixelDeathMaterial = baseMaterial != null
                ? new Material(baseMaterial)
                : new Material(pixelationShader);
            pixelDeathMaterial.shader = pixelationShader;
            if (deathSprite.texture != null && deathSprite.texture.width > 0 && deathSprite.texture.height > 0)
            {
                // Unity does not reliably populate this built-in uniform on a
                // cloned sprite material. Without it, the shader starts with a
                // single block instead of the sprite's full texel resolution.
                pixelDeathMaterial.SetVector(MainTexTexelSizeId, new Vector4(
                    1f / deathSprite.texture.width,
                    1f / deathSprite.texture.height,
                    0f,
                    0f));
            }
            spriteRenderer.sharedMaterial = pixelDeathMaterial;

            PixelParticleBurst.GetSpriteUVBounds(deathSprite, out Vector2 uvMin, out Vector2 uvMax);
            int gridSize = Mathf.Max(1, pixelGridSize);
            pixelDeathMaterial.SetVector(PixelOffsetId, new Vector4(uvMin.x, uvMin.y, 0f, 0f));
            pixelDeathMaterial.SetVector(PixelSizeId, new Vector4(
                (uvMax.x - uvMin.x) / gridSize,
                (uvMax.y - uvMin.y) / gridSize,
                0f,
                0f));
            pixelDeathMaterial.SetFloat(PixelationAmountId, 0f);
            pixelDeathMaterial.SetFloat(FlashAmountId, 1f);

            Vector3 shakeOrigin = spriteRenderer.transform.localPosition;
            bool shakeApplied = false;
            float pixelationTime = Mathf.Max(0.01f, pixelationDuration);
            float flashDuration = Mathf.Max(0f, hitFlashDuration);
            float elapsed = 0f;
            while (elapsed < pixelationTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / pixelationTime);
                float eased = t * t * (3f - 2f * t);
                float flashT = flashDuration > 0f
                    ? Mathf.Clamp01(elapsed / flashDuration)
                    : 1f;
                pixelDeathMaterial.SetFloat(PixelationAmountId, eased);
                pixelDeathMaterial.SetFloat(FlashAmountId, 1f - flashT);

                // A small ramp-in shake during the last quarter of pixelation.
                if (t > 0.75f)
                {
                    float shakeAmount = ExplosionShakeAmplitude * ((t - 0.75f) / 0.25f);
                    float shakeTime = elapsed * ExplosionShakeFrequency;
                    spriteRenderer.transform.localPosition = shakeOrigin + new Vector3(
                        Mathf.Sin(shakeTime) * shakeAmount,
                        Mathf.Cos(shakeTime * 1.37f) * shakeAmount * 0.5f,
                        0f);
                    shakeApplied = true;
                }
                yield return null;
            }

            pixelDeathMaterial.SetFloat(PixelationAmountId, 1f);
            pixelDeathMaterial.SetFloat(FlashAmountId, 0f);

            // Hold and gently shake the completed pixelated sprite before
            // releasing the pixels. This also gives a zero-delay death a shake
            // during the final part of pixelation.
            float delayElapsed = 0f;
            while (delayElapsed < explosionDelay)
            {
                delayElapsed += Time.deltaTime;
                float shakeTime = (pixelationTime + delayElapsed) * ExplosionShakeFrequency;
                spriteRenderer.transform.localPosition = shakeOrigin + new Vector3(
                    Mathf.Sin(shakeTime) * ExplosionShakeAmplitude,
                    Mathf.Cos(shakeTime * 1.37f) * ExplosionShakeAmplitude * 0.5f,
                    0f);
                shakeApplied = true;
                yield return null;
            }

            if (shakeApplied)
            {
                spriteRenderer.transform.localPosition = shakeOrigin;
            }

            float minimumLifetime = Mathf.Max(0.1f, Mathf.Min(pixelParticleLifetimeMin, pixelParticleLifetimeMax));
            float maximumLifetime = Mathf.Max(minimumLifetime, Mathf.Max(pixelParticleLifetimeMin, pixelParticleLifetimeMax));

            PixelParticleBurst.Create(
                spriteRenderer,
                deathSprite,
                pixelParticleShader,
                gridSize,
                minimumLifetime,
                maximumLifetime,
                pixelExplosionForce,
                pixelGravity,
                pixelBounciness,
                pixelCollisionMask,
                bodyCollider);

            spriteRenderer.enabled = false;
            deathRoutine = null;

            if (destroyOnDeath) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            hitFlashTween?.Kill();
            RestoreMaterialAfterHitFlash();

            if (hitFlashMaterial != null) Destroy(hitFlashMaterial);
            if (pixelDeathMaterial != null) Destroy(pixelDeathMaterial);
        }
    }
}
