using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChainSawLeg.Features.Minigames
{
    /// <summary>Attack in the player's current cardinal facing direction.</summary>
    public sealed class BeatEmUpPlayerAttack : MonoBehaviour
    {
        [Header("Attack")]
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0.01f)] private float attackDistance = 1f;
        [SerializeField, Min(0.01f)] private float attackRadius = 0.65f;
        [SerializeField, Min(0f)] private float attackDuration = 0.25f;
        [SerializeField, Min(0f)] private float attackCooldown = 0.45f;
        [SerializeField] private LayerMask targetMask = ~0;

        [Header("References")]
        [SerializeField] private BeatEmUpPlayerController controller;
        [SerializeField] private BeatEmUpPlayerHealth health;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite attackSprite;

        private readonly HashSet<BeatEmUpEnemyHealth> damagedTargets = new HashSet<BeatEmUpEnemyHealth>();
        private readonly Dictionary<BeatEmUpEnemyHealth, int> hitCounts = new Dictionary<BeatEmUpEnemyHealth, int>();
        private Sprite defaultSprite;
        private Coroutine attackRoutine;
        private float nextAttackTime = -Mathf.Infinity;
        private bool isAttacking;

        public bool IsAttacking => isAttacking;

        private void Awake()
        {
            if (controller == null) controller = GetComponent<BeatEmUpPlayerController>();
            if (health == null) health = GetComponent<BeatEmUpPlayerHealth>();
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (visual != null) defaultSprite = visual.sprite;
        }

        private void Update()
        {
            if (health != null && !health.IsAlive) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.enterKey.wasPressedThisFrame) return;
            if (isAttacking || Time.time < nextAttackTime) return;

            BeginAttack();
        }

        public void ResetAttack()
        {
            if (attackRoutine != null)
            {
                StopCoroutine(attackRoutine);
                attackRoutine = null;
            }

            isAttacking = false;
            nextAttackTime = -Mathf.Infinity;
            damagedTargets.Clear();
            hitCounts.Clear();

            if (visual != null && defaultSprite != null) visual.sprite = defaultSprite;
        }

        private void BeginAttack()
        {
            if (controller == null) return;

            controller.TurnToFaceBehindEnemy();
            controller.StopMovement();
            isAttacking = true;
            nextAttackTime = Time.time + attackCooldown;
            damagedTargets.Clear();

            if (attackRoutine != null) StopCoroutine(attackRoutine);
            attackRoutine = StartCoroutine(AttackRoutine());
            AudioService.Play(AudioId.Swing);
        }

        private IEnumerator AttackRoutine()
        {
            if (visual != null && attackSprite != null) visual.sprite = attackSprite;

            PerformHitDetection();
            yield return new WaitForSeconds(attackDuration);

            if (visual != null && defaultSprite != null) visual.sprite = defaultSprite;
            attackRoutine = null;
            isAttacking = false;
        }

        private void PerformHitDetection()
        {
            Vector2 facing = controller.FacingDirection;
            if (facing == Vector2.zero) facing = Vector2.right;

            Vector2 center = (Vector2)transform.position + facing * attackDistance;
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, attackRadius, targetMask);

            foreach (Collider2D hit in hits)
            {
                if (hit.transform.IsChildOf(transform)) continue;

                BeatEmUpEnemyHealth enemy = hit.GetComponentInParent<BeatEmUpEnemyHealth>();
                if (enemy == null || !enemy.IsAlive || !damagedTargets.Add(enemy)) continue;

                hitCounts.TryGetValue(enemy, out int hitCount);
                hitCount++;
                hitCounts[enemy] = hitCount;

                bool lethalHit = enemy.CurrentHealth <= damage;
                if (hitCount % 3 == 0 || lethalHit)
                {
                    Vector2 knockbackDirection = (Vector2)enemy.transform.position - (Vector2)transform.position;
                    if (knockbackDirection.sqrMagnitude < 0.0001f) knockbackDirection = -facing;
                    knockbackDirection.Normalize();

                    BeatEmUpEnemyController enemyController = enemy.GetComponent<BeatEmUpEnemyController>();
                    if (enemyController != null) enemyController.ApplyKnockback(knockbackDirection);
                }

                enemy.TakeDamage(damage);
            }
        }

        private void OnDisable()
        {
            ResetAttack();
        }
    }
}
