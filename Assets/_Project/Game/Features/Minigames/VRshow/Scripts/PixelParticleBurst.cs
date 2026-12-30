using System.Collections.Generic;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    /// <summary>
    /// Renders a sprite as a grid of colored particles and moves those particles
    /// with a small 2D physics simulation. The burst is intentionally not parented
    /// to the dead monster, so it survives the monster being destroyed.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class PixelParticleBurst : MonoBehaviour
    {
        private const int CollisionBufferSize = 16;
        private const int MaxBounces = 3;
        private const float MinBounceSpeed = 0.5f;
        private const float CollisionSkin = 0.001f;
        private const float MaxShrinkDuration = 0.5f;

        private ParticleSystem particleSystemComponent;
        private ParticleSystemRenderer particleRenderer;
        private Material runtimeMaterial;
        private ParticleSystem.Particle[] particles = new ParticleSystem.Particle[0];
        private List<Vector4> customData = new List<Vector4>();
        private Collider2D ignoredCollider;
        private Vector2 gravity;
        private float bounciness;
        private float pixelRadius;
        private ContactFilter2D contactFilter;
        private readonly RaycastHit2D[] raycastHits = new RaycastHit2D[CollisionBufferSize];
        private readonly Collider2D[] overlapHits = new Collider2D[CollisionBufferSize];
        private float[] initialParticleSizes = new float[0];
        private int[] bounceCounts = new int[0];
        private bool[] restingParticles = new bool[0];
        private bool initialized;

        public int ParticleCount => particles.Length;

        public static PixelParticleBurst Create(
            SpriteRenderer source,
            Sprite sprite,
            Shader particleShader,
            int gridSize,
            float minLifetime,
            float maxLifetime,
            float explosionForce,
            Vector2 gravity,
            float bounciness,
            LayerMask collisionMask,
            Collider2D ignoredCollider)
        {
            if (source == null || sprite == null || particleShader == null) return null;

            // Do not parent this object to source: MonsterHealth destroys itself
            // as soon as the pixelation phase has completed.
            GameObject burstObject = new GameObject(source.name + "_PixelBurst");
            burstObject.layer = source.gameObject.layer;

            PixelParticleBurst burst = burstObject.AddComponent<PixelParticleBurst>();
            burst.ignoredCollider = ignoredCollider;
            burst.gravity = gravity;
            burst.bounciness = Mathf.Clamp01(bounciness);

            if (!burst.Initialize(source, sprite, particleShader, gridSize, minLifetime, maxLifetime, explosionForce, collisionMask))
            {
                Destroy(burstObject);
                return null;
            }

            return burst;
        }

        private bool Initialize(
            SpriteRenderer source,
            Sprite sprite,
            Shader particleShader,
            int gridSize,
            float minLifetime,
            float maxLifetime,
            float explosionForce,
            LayerMask collisionMask)
        {
            particleSystemComponent = GetComponent<ParticleSystem>();
            // A newly required ParticleSystem can already be playing. Stop and
            // clear it before changing duration, which Unity only allows while stopped.
            particleSystemComponent.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particleRenderer = GetComponent<ParticleSystemRenderer>();
            if (particleRenderer == null) particleRenderer = gameObject.AddComponent<ParticleSystemRenderer>();

            float firstLifetime = Mathf.Max(0.1f, minLifetime);
            float secondLifetime = Mathf.Max(0.1f, maxLifetime);
            minLifetime = Mathf.Min(firstLifetime, secondLifetime);
            maxLifetime = Mathf.Max(firstLifetime, secondLifetime);
            gridSize = Mathf.Max(1, gridSize);

            runtimeMaterial = new Material(particleShader);
            runtimeMaterial.SetTexture("_MainTex", sprite.texture);
            particleRenderer.material = runtimeMaterial;
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.sortMode = ParticleSystemSortMode.Distance;
            particleRenderer.sortingLayerID = source.sortingLayerID;
            particleRenderer.sortingOrder = source.sortingOrder + 1;
            particleRenderer.alignment = ParticleSystemRenderSpace.View;
            particleRenderer.lengthScale = 0f;
            particleRenderer.velocityScale = 0f;
            // The custom UV shader uses the regular particle vertex path.
            particleRenderer.enableGPUInstancing = false;

            ParticleSystem.MainModule main = particleSystemComponent.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = maxLifetime;
            main.startLifetime = maxLifetime;
            main.startSpeed = 0f;
            main.startSize = 1f;
            main.startColor = Color.white;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = gridSize * gridSize;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.stopAction = ParticleSystemStopAction.None;

            ParticleSystem.EmissionModule emission = particleSystemComponent.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particleSystemComponent.shape;
            shape.enabled = false;

            ParticleSystem.CustomDataModule customDataModule = particleSystemComponent.customData;
            customDataModule.enabled = true;
            customDataModule.SetMode(ParticleSystemCustomData.Custom1, ParticleSystemCustomDataMode.Vector);
            customDataModule.SetVectorComponentCount(ParticleSystemCustomData.Custom1, 4);

            particleRenderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position,
                ParticleSystemVertexStream.Normal,
                ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV,
                ParticleSystemVertexStream.Custom1XYZW
            });

            contactFilter = new ContactFilter2D();
            contactFilter.useLayerMask = true;
            contactFilter.layerMask = collisionMask;
            contactFilter.useTriggers = false;

            if (!BuildParticles(source, sprite, gridSize, minLifetime, maxLifetime, explosionForce)) return false;

            // ParticleSystem owns rendering and lifetime storage. Simulation is
            // paused so Update can apply 2D gravity and collisions deterministically.
            main.simulationSpeed = 1f;
            particleSystemComponent.Play();
            particleSystemComponent.SetParticles(particles);
            particleSystemComponent.SetCustomParticleData(customData, ParticleSystemCustomData.Custom1);
            main.simulationSpeed = 0f;

            initialized = true;
            Destroy(gameObject, maxLifetime + 0.5f);
            return true;
        }

        private bool BuildParticles(
            SpriteRenderer source,
            Sprite sprite,
            int gridSize,
            float minLifetime,
            float maxLifetime,
            float explosionForce)
        {
            GetSpriteUVBounds(sprite, out Vector2 uvMin, out Vector2 uvMax);

            Vector2[] vertices = sprite.vertices;
            Vector2[] uvs = sprite.uv;
            ushort[] triangles = sprite.triangles;
            bool hasMesh = vertices != null && uvs != null && triangles != null
                && vertices.Length >= 3 && uvs.Length == vertices.Length && triangles.Length >= 3;

            Vector3 lossyScale = source.transform.lossyScale;
            float scale = Mathf.Max(0.0001f, Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y)));
            float pixelSize = Mathf.Max(
                0.001f,
                Mathf.Lerp(sprite.bounds.size.x / gridSize, sprite.bounds.size.y / gridSize, 0.5f) * scale);
            pixelRadius = pixelSize * 0.5f;

            List<ParticleSystem.Particle> builtParticles = new List<ParticleSystem.Particle>();
            List<Vector4> builtCustomData = new List<Vector4>();
            Vector2 center = source.bounds.center;
            Color32 sourceColor = source.color;

            for (int y = 0; y < gridSize; y++)
            {
                for (int x = 0; x < gridSize; x++)
                {
                    Vector2 uv = new Vector2(
                        Mathf.Lerp(uvMin.x, uvMax.x, (x + 0.5f) / gridSize),
                        Mathf.Lerp(uvMin.y, uvMax.y, (y + 0.5f) / gridSize));

                    Vector2 localPosition;
                    if (hasMesh)
                    {
                        // A cell outside the tight sprite mesh is transparent and
                        // does not need a particle.
                        if (!TryInterpolateSpritePosition(vertices, uvs, triangles, uv, source.flipX, out localPosition))
                            continue;
                    }
                    else
                    {
                        localPosition = new Vector2(
                            Mathf.Lerp(sprite.bounds.min.x, sprite.bounds.max.x, (x + 0.5f) / gridSize),
                            Mathf.Lerp(sprite.bounds.min.y, sprite.bounds.max.y, (y + 0.5f) / gridSize));
                        if (source.flipX) localPosition.x = -localPosition.x;
                    }

                    Vector3 worldPosition = source.transform.TransformPoint(new Vector3(localPosition.x, localPosition.y, 0f));
                    Vector2 radial = (Vector2)worldPosition - center;
                    if (radial.sqrMagnitude < 0.0001f)
                        radial = Random.insideUnitCircle;
                    else
                        radial.Normalize();

                    float speed = explosionForce * Random.Range(0.35f, 1f);
                    Vector3 velocity = new Vector3(
                        radial.x * speed,
                        radial.y * speed + explosionForce * 0.35f,
                        0f);
                    float particleLifetime = Random.Range(minLifetime, maxLifetime);

                    ParticleSystem.Particle particle = new ParticleSystem.Particle
                    {
                        position = worldPosition,
                        velocity = velocity,
                        startLifetime = particleLifetime,
                        remainingLifetime = particleLifetime,
                        startColor = sourceColor,
                        startSize = pixelSize,
                        rotation = Random.Range(0f, 360f),
                        angularVelocity = Random.Range(-90f, 90f)
                    };

                    builtParticles.Add(particle);
                    builtCustomData.Add(new Vector4(uv.x, uv.y, 0f, 1f));
                }
            }

            if (builtParticles.Count == 0) return false;

            particles = builtParticles.ToArray();
            customData = builtCustomData;
            initialParticleSizes = new float[particles.Length];
            bounceCounts = new int[particles.Length];
            restingParticles = new bool[particles.Length];
            for (int i = 0; i < particles.Length; i++)
            {
                initialParticleSizes[i] = particles[i].startSize;
            }
            return true;
        }

        public static void GetSpriteUVBounds(Sprite sprite, out Vector2 min, out Vector2 max)
        {
            min = Vector2.zero;
            max = Vector2.one;
            if (sprite == null) return;

            Vector2[] uvs = sprite.uv;
            if (uvs != null && uvs.Length > 0)
            {
                min = uvs[0];
                max = uvs[0];
                for (int i = 1; i < uvs.Length; i++)
                {
                    min = Vector2.Min(min, uvs[i]);
                    max = Vector2.Max(max, uvs[i]);
                }
            }
            else if (sprite.texture != null && sprite.texture.width > 0 && sprite.texture.height > 0)
            {
                Rect rect = sprite.textureRect;
                min = new Vector2(rect.x / sprite.texture.width, rect.y / sprite.texture.height);
                max = new Vector2((rect.x + rect.width) / sprite.texture.width, (rect.y + rect.height) / sprite.texture.height);
            }

            if (max.x - min.x < 0.000001f) max.x = min.x + 0.000001f;
            if (max.y - min.y < 0.000001f) max.y = min.y + 0.000001f;
        }

        private static bool TryInterpolateSpritePosition(
            Vector2[] vertices,
            Vector2[] uvs,
            ushort[] triangles,
            Vector2 uv,
            bool flipX,
            out Vector2 position)
        {
            const float epsilon = -0.0001f;

            for (int i = 0; i < triangles.Length; i += 3)
            {
                int i0 = triangles[i];
                int i1 = triangles[i + 1];
                int i2 = triangles[i + 2];
                Vector2 uv0 = uvs[i0];
                Vector2 uv1 = uvs[i1];
                Vector2 uv2 = uvs[i2];

                float denominator = (uv1.y - uv2.y) * (uv0.x - uv2.x)
                    + (uv2.x - uv1.x) * (uv0.y - uv2.y);
                if (Mathf.Abs(denominator) < 0.00000001f) continue;

                float a = ((uv1.y - uv2.y) * (uv.x - uv2.x)
                    + (uv2.x - uv1.x) * (uv.y - uv2.y)) / denominator;
                float b = ((uv2.y - uv0.y) * (uv.x - uv2.x)
                    + (uv0.x - uv2.x) * (uv.y - uv2.y)) / denominator;
                float c = 1f - a - b;

                if (a < epsilon || b < epsilon || c < epsilon) continue;

                position = vertices[i0] * a + vertices[i1] * b + vertices[i2] * c;
                if (flipX) position.x = -position.x;
                return true;
            }

            position = Vector2.zero;
            return false;
        }

        private void Update()
        {
            if (!initialized || particles.Length == 0) return;

            float deltaTime = Mathf.Min(Time.deltaTime, 0.05f);
            if (deltaTime <= 0f) return;

            Vector3 gravityStep = new Vector3(gravity.x, gravity.y, 0f) * deltaTime;
            for (int i = 0; i < particles.Length; i++)
            {
                ParticleSystem.Particle particle = particles[i];
                particle.remainingLifetime = Mathf.Max(0f, particle.remainingLifetime - deltaTime);

                if (particle.remainingLifetime <= 0f)
                {
                    particle.startSize = 0f;
                    particle.velocity = Vector3.zero;
                    restingParticles[i] = true;
                    particles[i] = particle;
                    continue;
                }

                if (!restingParticles[i])
                {
                    Vector3 velocity = particle.velocity + gravityStep;
                    Vector3 current = particle.position;
                    Vector3 next = current + velocity * deltaTime;
                    next = MoveWithCollisions(current, next, ref velocity, i);

                    particle.position = next;
                    particle.velocity = velocity;
                    particle.rotation += particle.angularVelocity * deltaTime;
                }

                particle.startSize = CalculateParticleSize(i, particle);
                particles[i] = particle;
            }

            particleSystemComponent.SetParticles(particles);
        }

        private float CalculateParticleSize(int particleIndex, ParticleSystem.Particle particle)
        {
            float initialSize = particleIndex < initialParticleSizes.Length
                ? initialParticleSizes[particleIndex]
                : particle.startSize;
            float particleShrinkDuration = Mathf.Min(MaxShrinkDuration, particle.startLifetime * 0.25f);
            if (particle.remainingLifetime <= 0f || particleShrinkDuration <= 0f) return 0f;

            // Shrink during each particle's final quarter of life, capped at
            // half a second, so different lifetimes still disappear smoothly.
            float t = Mathf.Clamp01(particle.remainingLifetime / particleShrinkDuration);
            float smooth = t * t * (3f - 2f * t);
            return initialSize * smooth;
        }

        private Vector3 MoveWithCollisions(Vector3 current, Vector3 next, ref Vector3 velocity, int particleIndex)
        {
            Vector2 start = current;
            Vector2 delta = next - current;
            float distance = delta.magnitude;

            if (distance > 0.0001f)
            {
                Vector2 direction = delta / distance;
                int hitCount = Physics2D.Raycast(start, direction, contactFilter, raycastHits, distance + pixelRadius);
                float closestDistance = float.PositiveInfinity;
                RaycastHit2D closestHit = default;

                for (int i = 0; i < hitCount; i++)
                {
                    RaycastHit2D hit = raycastHits[i];
                    if (!IsCollisionValid(hit.collider) || hit.distance >= closestDistance) continue;
                    closestDistance = hit.distance;
                    closestHit = hit;
                }

                if (closestHit.collider != null)
                {
                    Vector2 normal = closestHit.normal;
                    if (normal.sqrMagnitude < 0.0001f) normal = -direction;
                    else normal.Normalize();

                    ResolveCollision(normal, ref velocity, particleIndex);
                    Vector2 position = closestHit.point + normal * (pixelRadius + CollisionSkin);
                    return new Vector3(position.x, position.y, current.z);
                }
            }

            // Raycasts handle fast-moving pixels. This overlap pass also catches
            // a pixel spawned inside a collider or resting against a surface.
            int overlapCount = Physics2D.OverlapCircle(next, pixelRadius, contactFilter, overlapHits);
            for (int i = 0; i < overlapCount; i++)
            {
                Collider2D collider = overlapHits[i];
                if (!IsCollisionValid(collider)) continue;

                Vector2 closestPoint = collider.ClosestPoint(next);
                Vector2 normal = (Vector2)next - closestPoint;
                bool centerInside = normal.sqrMagnitude < 0.000001f;
                if (centerInside)
                {
                    // ClosestPoint returns the input point for a center inside a
                    // collider. Use the previous outside position to find the
                    // outward normal instead of pushing the pixel into the floor.
                    Vector2 currentClosestPoint = collider.ClosestPoint(current);
                    Vector2 currentNormal = (Vector2)current - currentClosestPoint;
                    if (currentNormal.sqrMagnitude > 0.000001f)
                    {
                        closestPoint = currentClosestPoint;
                        normal = currentNormal.normalized;
                        centerInside = false;
                    }
                    else
                    {
                        normal = delta.sqrMagnitude > 0.0001f ? -delta.normalized : Vector2.up;
                    }
                }
                else
                {
                    normal.Normalize();
                }

                ResolveCollision(normal, ref velocity, particleIndex);
                Vector2 position = centerInside
                    ? (Vector2)next + normal * (pixelRadius + CollisionSkin)
                    : closestPoint + normal * (pixelRadius + CollisionSkin);
                return new Vector3(position.x, position.y, current.z);
            }

            return next;
        }

        private void ResolveCollision(Vector2 normal, ref Vector3 velocity, int particleIndex)
        {
            float normalSpeed = Vector2.Dot((Vector2)velocity, normal);
            if (normalSpeed >= 0f) return;

            float impactSpeed = -normalSpeed;
            if (bounciness > 0f && impactSpeed >= MinBounceSpeed && bounceCounts[particleIndex] < MaxBounces)
            {
                velocity = Vector2.Reflect((Vector2)velocity, normal) * bounciness;
                bounceCounts[particleIndex]++;
                return;
            }

            // Once a pixel has bounced enough or lost enough energy, let it rest
            // on the surface. Gravity must not keep re-launching it every frame.
            velocity = Vector3.zero;
            restingParticles[particleIndex] = true;
        }

        private bool IsCollisionValid(Collider2D collider)
        {
            if (collider == null || collider == ignoredCollider || !collider.enabled || !collider.gameObject.activeInHierarchy)
                return false;

            // Pixels are visual debris, not physics bodies. In particular, do
            // not let the player's collider push them through the ground.
            if (collider.GetComponentInParent<PlatformerPlayerHealth>() != null) return false;
            return !collider.CompareTag("Player") && !collider.transform.root.CompareTag("Player");
        }

        private void OnDestroy()
        {
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }
    }
}
