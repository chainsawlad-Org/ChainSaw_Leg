using System.Collections;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    /// <summary>Cancellable windup attack aimed along the enemy's facing direction.</summary>
    public sealed class BeatEmUpEnemyAttack : MonoBehaviour
    {
        [Header("Attack")]
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0.01f)] private float attackDistance = 1f;
        [SerializeField, Min(0.01f)] private float attackRadius = 0.5f;
        [SerializeField, Min(0f)] private float attackRange = 1.6f;
        [SerializeField, Min(0f)] private float attackWindup = 0.25f;
        [SerializeField, Min(0f)] private float damageCooldown = 1.1f;
        [SerializeField] private LayerMask targetMask = ~0;

        [Header("References")]
        [SerializeField] private BeatEmUpEnemyController controller;
        [SerializeField] private BeatEmUpEnemyHealth health;
        [SerializeField] private BeatEmUpPlayerHealth playerHealth;

        private Coroutine attackRoutine;
        private float nextDamageTime = -Mathf.Infinity;
        private int attackGeneration;

        public bool IsAttacking => attackRoutine != null;

        private void Awake()
        {
            if (controller == null) controller = GetComponent<BeatEmUpEnemyController>();
            if (health == null) health = GetComponent<BeatEmUpEnemyHealth>();
            if (playerHealth == null) playerHealth = FindFirstObjectByType<BeatEmUpPlayerHealth>();
        }

        private void Update()
        {
            if (controller == null || health == null || !health.IsAlive) return;
            if (playerHealth == null || !playerHealth.IsAlive || IsAttacking || Time.time < nextDamageTime) return;
            if (!IsPlayerInRange()) return;

            BeginAttack();
        }

        private void BeginAttack()
        {
            int generation = ++attackGeneration;
            attackRoutine = StartCoroutine(AttackRoutine(generation));
        }

        private IEnumerator AttackRoutine(int generation)
        {
            yield return new WaitForSeconds(attackWindup);
            if (generation != attackGeneration) yield break;

            if (health == null || !health.IsAlive || playerHealth == null || !playerHealth.IsAlive)
            {
                CompleteAttack(generation);
                yield break;
            }

            if (!IsPlayerInRange())
            {
                CompleteAttack(generation);
                yield break;
            }

            // Keep the routine active through hit detection so a hit in this
            // frame can still cancel the attack before it damages the player.
            PerformHitDetection();
            if (generation == attackGeneration) attackRoutine = null;
        }

        private void CompleteAttack(int generation)
        {
            if (generation != attackGeneration) return;

            nextDamageTime = Time.time + damageCooldown;
            attackRoutine = null;
        }

        private bool IsPlayerInRange()
        {
            Vector2 toPlayer = (Vector2)playerHealth.transform.position - (Vector2)transform.position;
            float detectionRange = attackRange + attackRadius;
            return toPlayer.sqrMagnitude <= detectionRange * detectionRange;
        }

        private void PerformHitDetection()
        {
            Vector2 facing = controller.FacingDirection;
            if (facing == Vector2.zero) return;

            nextDamageTime = Time.time + damageCooldown;
            Vector2 center = (Vector2)transform.position + facing * attackDistance;
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, attackRadius, targetMask);

            foreach (Collider2D hit in hits)
            {
                BeatEmUpPlayerHealth player = hit.GetComponentInParent<BeatEmUpPlayerHealth>();
                if (player == null || player != playerHealth) continue;

                player.TakeDamage(damage);
                return;
            }
        }

        /// <summary>Cancels a pending windup and starts the attack cooldown.</summary>
        public void CancelAttack()
        {
            // Invalidate the routine even if it has just finished its wait and
            // is about to perform hit detection.
            attackGeneration++;
            if (attackRoutine != null) StopCoroutine(attackRoutine);
            attackRoutine = null;
            nextDamageTime = Time.time + damageCooldown;
        }

        public void ResetAttack()
        {
            attackGeneration++;
            if (attackRoutine != null)
            {
                StopCoroutine(attackRoutine);
                attackRoutine = null;
            }

            nextDamageTime = -Mathf.Infinity;
        }

        private void OnDisable()
        {
            attackGeneration++;
            if (attackRoutine != null)
            {
                StopCoroutine(attackRoutine);
                attackRoutine = null;
            }
        }
    }
}
