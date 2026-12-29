using UnityEngine;
using System.Collections;

namespace ChainSawLeg.Features.Minigames
{
    public class EffectController : MonoBehaviour
    {
        [SerializeField] private Material cameraMat;
        [SerializeField] private float noiseAmount;
        [SerializeField] private float glitchStrength;
        [SerializeField] private float scanLinesStrength;
        [SerializeField] private float intensityChromatic;
        [SerializeField] private float intensityBlendMode;

        [SerializeField] private float timer;

        private void Awake()
        {
            CleanEffect();
        }
        public void ActivateGlitch()
        {
            StartCoroutine(Glitch());
        }

        private void ApplyEffects(float noise, float glitch, float scan, float chromatic, float blend)
        {
            cameraMat.SetFloat("_NoiseAmount", noise);
            cameraMat.SetFloat("_GlitchStrength", glitch);
            cameraMat.SetFloat("_ScanLinesStrength", scan);
            cameraMat.SetFloat("_IntensityChromatic", chromatic);
            cameraMat.SetFloat("_IntensityBlendMode", blend);

            Debug.Log("Apple Effect");
        }

        public void CleanEffect()
        {
            ApplyEffects(0, 0, 1, 0, 0);
            StopAllCoroutines();
        }



        IEnumerator Glitch()
        {
            float time = 0;
            while (time <= timer)
            {
                float smooth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time));

                ApplyEffects(
                    Mathf.Lerp(0f, noiseAmount, smooth),
                    Mathf.Lerp(0f, glitchStrength, smooth),
                    Mathf.Lerp(0f, scanLinesStrength, smooth),
                    Mathf.Lerp(0f, intensityChromatic, smooth),
                    Mathf.Lerp(0f, intensityBlendMode, smooth)
                );

                time += Time.deltaTime;

                yield return null;
            }
        }
    }
}
