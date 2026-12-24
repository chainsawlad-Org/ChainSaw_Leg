using System;
using System.Collections;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    /// <summary>Health, death, and reset behavior for grounded beat-em-up enemies.</summary>
    public sealed class BeatEmUpEnemyHealth : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        [SerializeField, Min(1)] private int maxHealth = 8;

        [Header("Hit feedback")]
        [SerializeField] private Color hitColor = Color.red;
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.1f;

        [Header("Death")]
        [SerializeField] private Sprite deadSprite;

        [Header("References")]
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Collider2D bodyCollider;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private BeatEmUpEnemyController controller;
        [SerializeField] private BeatEmUpEnemyAttack attack;
        [SerializeField] private BeatEmUpPlayerController playerController;

        private Color defaultColor;
        private Sprite defaultSprite;
        private Coroutine flashRoutine;
        private Coroutine deathRoutine;
        private bool isDead;

        public int MaxHealth => maxHealth;
        public int CurrentHealth { get; private set; }
        public bool IsAlive => !isDead && CurrentHealth > 0;
        public bool IsDead => isDead;

        public event Action<int, int> HealthChanged;
        public event Action Died;

        private void Awake()
        {
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (controller == null) controller = GetComponent<BeatEmUpEnemyController>();
            if (attack == null) attack = GetComponent<BeatEmUpEnemyAttack>();
            if (playerController == null) playerController = FindFirstObjectByType<BeatEmUpPlayerController>();

            if (visual != null)
            {
                defaultColor = visual.color;
                defaultSprite = visual.sprite;
            }

            CurrentHealth = maxHealth;
        }

        public void TakeDamage(int amount)
        {
            if (!IsAlive || amount <= 0) return;

            if (attack != null) attack.CancelAttack();
            if (controller != null) controller.NotifyHit();
            if (playerController == null) playerController = FindFirstObjectByType<BeatEmUpPlayerController>();
            if (playerController != null) playerController.ShakeCamera();

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
            PlayHitFlash();

            if (CurrentHealth == 0) Die();
        }

        public void ResetHealth()
        {
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
                flashRoutine = null;
            }

            if (deathRoutine != null)
            {
                StopCoroutine(deathRoutine);
                deathRoutine = null;
            }

            isDead = false;
            CurrentHealth = maxHealth;

            if (visual != null)
            {
                visual.enabled = true;
                visual.color = defaultColor;
                visual.sprite = defaultSprite;
            }

            if (bodyCollider != null) bodyCollider.enabled = true;
            if (body != null) body.simulated = true;
            if (controller != null) controller.enabled = true;
            if (attack != null) attack.enabled = true;

            HealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        private void PlayHitFlash()
        {
            if (visual == null) return;

            if (flashRoutine != null) StopCoroutine(flashRoutine);
            visual.color = hitColor;
            flashRoutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            yield return new WaitForSeconds(hitFlashDuration);
            if (visual != null && IsAlive) visual.color = defaultColor;
            flashRoutine = null;
        }

        private void Die()
        {
            isDead = true;

            // Let a lethal hit's knockback finish before disabling the enemy.
            if (controller != null && controller.IsKnockbackActive)
            {
                deathRoutine = StartCoroutine(CompleteDeathAfterKnockback());
                return;
            }

            DisableAfterDeath();
            Died?.Invoke();
        }

        private IEnumerator CompleteDeathAfterKnockback()
        {
            while (controller != null && controller.IsKnockbackActive)
                yield return null;

            deathRoutine = null;
            DisableAfterDeath();
            Died?.Invoke();
        }

        private void DisableAfterDeath()
        {
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
                flashRoutine = null;
            }

            if (controller != null) controller.enabled = false;
            if (attack != null) attack.enabled = false;
            if (bodyCollider != null) bodyCollider.enabled = false;
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.simulated = false;
            }

            // Keep the enemy in the scene and show its dead sprite.
            if (visual != null)
            {
                visual.enabled = true;
                visual.color = defaultColor;
                if (deadSprite != null) visual.sprite = deadSprite;
            }
        }
    }
}
