
using UnityEngine;
using UnityEngine.UI;

namespace ChainSawLeg.Features.Minigames
{
    public class SignalWaveRenderer : MaskableGraphic
    {
        [Header("Wave Settings")]
        [SerializeField, Range(0f, 1f)]
        private float initialAmplitude = 0.5f;

        [SerializeField, Range(0.1f, 8f)]
        private float initialFrequency = 2f;

        [SerializeField]
        private float lineThickness = 5f;

        [Header("Animation")]
        [SerializeField]
        private float transitionSpeed = 5f;

        private float currentAmplitude;
        private float currentFrequency;

        private float targetAmplitude;
        private float targetFrequency;

        private float currentThickness;

        public float CurrentAmplitude => currentAmplitude;
        public float CurrentFrequency => currentFrequency;

        public float TargetAmplitude => targetAmplitude;
        public float TargetFrequency => targetFrequency;

        protected override void Awake()
        {
            base.Awake();

            currentAmplitude = initialAmplitude;
            targetAmplitude = initialAmplitude;

            currentFrequency = initialFrequency;
            targetFrequency = initialFrequency;

            currentThickness = lineThickness;

            raycastTarget = false;
        }

        private void Update()
        {
            bool changed = false;

            float newAmplitude = Mathf.MoveTowards(
                currentAmplitude,
                targetAmplitude,
                transitionSpeed * Time.unscaledDeltaTime
            );

            float newFrequency = Mathf.MoveTowards(
                currentFrequency,
                targetFrequency,
                transitionSpeed * Time.unscaledDeltaTime
            );

            if (!Mathf.Approximately(currentAmplitude, newAmplitude))
            {
                currentAmplitude = newAmplitude;
                changed = true;
            }

            if (!Mathf.Approximately(currentFrequency, newFrequency))
            {
                currentFrequency = newFrequency;
                changed = true;
            }

            if (changed)
                SetVerticesDirty();
        }

        public void ChangeAmplitude(float amount)
        {
            targetAmplitude = Mathf.Clamp01(targetAmplitude + amount);
        }

        public void ChangeFrequency(float amount)
        {
            targetFrequency = Mathf.Clamp(
                targetFrequency + amount,
                0.1f,
                8f
            );
        }

        public void SetSuccessPreview()
        {
            currentThickness = lineThickness * 2f;
            SetVerticesDirty();
        }

        public void SetNormalAppearance()
        {
            currentThickness = lineThickness;
            color = Color.cyan;
            SetVerticesDirty();
        }

        public void SetCompletedAppearance()
        {
            currentThickness = lineThickness * 2f;
            color = Color.green;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();

            Rect rect = GetPixelAdjustedRect();

            if (rect.width <= 0f || rect.height <= 0f)
                return;

            const int segments = 200;

            float centerY = rect.center.y;
            float amplitudePixels = currentAmplitude * rect.height * 0.5f;

            Vector2 previousPoint = GetWavePoint(
                rect, 0, segments, centerY, amplitudePixels
            );

            for (int i = 1; i <= segments; i++)
            {
                Vector2 currentPoint = GetWavePoint(
                    rect, i, segments, centerY, amplitudePixels
                );

                AddLineSegment(
                    vertexHelper,
                    previousPoint,
                    currentPoint,
                    currentThickness
                );

                previousPoint = currentPoint;
            }
        }

        private Vector2 GetWavePoint(
            Rect rect,
            int index,
            int segments,
            float centerY,
            float amplitudePixels)
        {
            float progress = (float)index / segments;

            float x = Mathf.Lerp(rect.xMin, rect.xMax, progress);

            float angle = progress * currentFrequency * Mathf.PI * 2f;

            float y = centerY + Mathf.Sin(angle) * amplitudePixels;

            return new Vector2(x, y);
        }

        private void AddLineSegment(
            VertexHelper vertexHelper,
            Vector2 start,
            Vector2 end,
            float thickness)
        {
            Vector2 direction = (end - start).normalized;

            Vector2 normal = new Vector2(-direction.y, direction.x)
                             * thickness * 0.5f;

            int index = vertexHelper.currentVertCount;

            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;

            vertex.position = start - normal;
            vertexHelper.AddVert(vertex);

            vertex.position = start + normal;
            vertexHelper.AddVert(vertex);

            vertex.position = end + normal;
            vertexHelper.AddVert(vertex);

            vertex.position = end - normal;
            vertexHelper.AddVert(vertex);

            vertexHelper.AddTriangle(index, index + 1, index + 2);
            vertexHelper.AddTriangle(index, index + 2, index + 3);
        }
    }
}
