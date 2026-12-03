
using System.Collections;
using UnityEngine;
using Zenject;

namespace ChainSawLeg.Application
{
    public sealed class IntroSequenceController : MonoBehaviour
    {
        private IntroSequenceService introSequenceService;

        [Inject]
        public void Construct(IntroSequenceService service)
        {
            introSequenceService = service;

            Debug.Log(
                "[IntroSequenceController] IntroSequenceService injected.",
                this);
        }

        [Header("UI")]
        [SerializeField] private GameObject introText;

        [Header("Timing")]
        [SerializeField] private float textDuration = 10f;

        private void Start()
        {
            if (introSequenceService == null)
            {
                Debug.LogError(
                    "[IntroSequenceController] IntroSequenceService was not injected.",
                    this);
                return;
            }

            StartCoroutine(PlaySequence());
        }

        private IEnumerator PlaySequence()
        {
            if (introText == null)
            {
                Debug.LogError(
                    "[IntroSequenceController] IntroText reference is missing.",
                    this);
                yield break;
            }

            introText.SetActive(true);

            yield return new WaitForSeconds(textDuration);

            introText.SetActive(false);

            Debug.Log("[IntroSequenceController] Intro completed.", this);

            introSequenceService.Complete();
        }
    }
}
