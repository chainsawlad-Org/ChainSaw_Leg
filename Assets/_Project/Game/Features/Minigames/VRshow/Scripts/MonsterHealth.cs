using System;
using DG.Tweening;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public sealed class MonsterHealth : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        [SerializeField, Min(1)] private int maxHealth = 3;

        [Header("Death")]
        [SerializeField] private bool destroyOnDeath = true;
        [SerializeField] private float deathDuration = 0.25f;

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

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

        private Material hitFlashMaterial;
        private Material materialBeforeHitFlash;
        private Tween hitFlashTween;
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
            isDead = true;

            // Keep the lethal hit flash running during the death animation.
            if (bodyCollider != null) bodyCollider.enabled = false;
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.simulated = false;
            }

            Died?.Invoke();

            if (!destroyOnDeath) return;

            if (spriteRenderer != null) spriteRenderer.DOKill();

            transform.DOScale(Vector3.zero, deathDuration)
                .SetEase(Ease.InBack)
                .OnComplete(() => Destroy(gameObject));
        }

        private void OnDestroy()
        {
            hitFlashTween?.Kill();
            RestoreMaterialAfterHitFlash();

            if (hitFlashMaterial != null) Destroy(hitFlashMaterial);
        }
    }
}
