using System;
using System.Collections;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    /// <summary>Health and hit reset behavior for the beat-em-up player.</summary>
    public sealed class BeatEmUpPlayerHealth : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        [SerializeField, Min(1)] private int maxHealth = 5;
        [SerializeField, Min(0f)] private float invulnerabilityDuration = 0.6f;

        [Header("Hit feedback")]
        [SerializeField] private Color hitColor = Color.red;
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.1f;

        [Header("References")]
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Collider2D bodyCollider;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private BeatEmUpPlayerController controller;
        [SerializeField] private BeatEmUpPlayerAttack attack;

        private Color defaultColor;
        private Coroutine flashRoutine;
        private float invulnerableUntil = -Mathf.Infinity;
        private bool isDead;

        public int MaxHealth => maxHealth;
        public int CurrentHealth { get; private set; }
        public bool IsAlive => !isDead && CurrentHealth > 0;
        public bool IsInvulnerable => Time.time < invulnerableUntil;

        public event Action<int, int> HealthChanged;
        public event Action Died;

        private void Awake()
        {
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (controller == null) controller = GetComponent<BeatEmUpPlayerController>();
            if (attack == null) attack = GetComponent<BeatEmUpPlayerAttack>();

            if (visual != null) defaultColor = visual.color;
            CurrentHealth = maxHealth;
        }

        public void TakeDamage(int amount)
        {
            if (!IsAlive || amount <= 0 || IsInvulnerable) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            if (controller != null) controller.ShakeCamera();
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
            PlayHitFlash();

            if (Application.isPlaying) AudioService.Play(AudioId.DamageTaken);

            if (CurrentHealth == 0)
            {
                Die();
                return;
            }

            invulnerableUntil = Time.time + invulnerabilityDuration;
        }

        public void ResetHealth()
        {
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
                flashRoutine = null;
            }

            isDead = false;
            CurrentHealth = maxHealth;
            invulnerableUntil = -Mathf.Infinity;

            if (visual != null)
            {
                visual.enabled = true;
                visual.color = defaultColor;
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

            if (controller != null) controller.enabled = false;
            if (attack != null) attack.enabled = false;
            if (bodyCollider != null) bodyCollider.enabled = false;
            if (body != null) body.simulated = false;
            if (visual != null) visual.enabled = false;

            Died?.Invoke();
        }
    }
}
