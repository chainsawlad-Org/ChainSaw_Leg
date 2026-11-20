
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChainSawLeg.Features.Minigames
{
    public class SignalInputController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SignalWaveRenderer playerWave;
        [SerializeField] private SignalWaveRenderer referenceWave;

        [Header("Input Settings")]
        [SerializeField] private float amplitudeStep = 0.05f;
        [SerializeField] private float frequencyStep = 0.1f;

        [SerializeField] private float initialRepeatDelay = 0.3f;
        [SerializeField] private float repeatInterval = 0.08f;

        [Header("Matching Settings")]
        [SerializeField] private float amplitudeTolerance = 0.025f;
        [SerializeField] private float frequencyTolerance = 0.05f;
        [SerializeField] private float successDelay = 2f;

        private float leftTimer;
        private float rightTimer;
        private float upTimer;
        private float downTimer;

        private float successTimer;

        private bool isMatching;
        private bool isCompleted;

        private void Update()
        {
            if (isCompleted)
                return;

            if (Keyboard.current == null)
                return;

            HandleInput();

            CheckWaveMatch();
        }

        private void HandleInput()
        {
            HandleKey(
                Keyboard.current.leftArrowKey,
                ref leftTimer,
                () => playerWave.ChangeFrequency(-amplitudeStep)
            );

            HandleKey(
                Keyboard.current.rightArrowKey,
                ref rightTimer,
                () => playerWave.ChangeFrequency(amplitudeStep)
            );

            HandleKey(
                Keyboard.current.upArrowKey,
                ref upTimer,
                () => playerWave.ChangeAmplitude(frequencyStep)
            );

            HandleKey(
                Keyboard.current.downArrowKey,
                ref downTimer,
                () => playerWave.ChangeAmplitude(-frequencyStep)
            );
        }

        private void HandleKey(
            UnityEngine.InputSystem.Controls.KeyControl key,
            ref float timer,
            System.Action action)
        {
            if (key.wasPressedThisFrame)
            {
                action();
                timer = initialRepeatDelay;
                return;
            }

            if (!key.isPressed)
            {
                timer = 0f;
                return;
            }

            timer -= Time.unscaledDeltaTime;

            if (timer <= 0f)
            {
                action();
                timer = repeatInterval;
            }
        }

        private void CheckWaveMatch()
        {
            bool amplitudeMatches =
                Mathf.Abs(
                    playerWave.CurrentAmplitude -
                    referenceWave.CurrentAmplitude
                ) <= amplitudeTolerance;

            bool frequencyMatches =
                Mathf.Abs(
                    playerWave.CurrentFrequency -
                    referenceWave.CurrentFrequency
                ) <= frequencyTolerance;

            bool wavesMatch = amplitudeMatches && frequencyMatches;

            if (!wavesMatch)
            {
                if (isMatching)
                {
                    isMatching = false;
                    successTimer = 0f;

                    playerWave.SetNormalAppearance();
                }

                return;
            }

            if (!isMatching)
            {
                isMatching = true;
                successTimer = 0f;

                playerWave.SetSuccessPreview();

                Debug.Log("Signal matched! Confirming...");
            }

            successTimer += Time.unscaledDeltaTime;

            if (successTimer >= successDelay)
            {
                CompleteMinigame();
            }
        }

        private void CompleteMinigame()
        {
            isCompleted = true;

            playerWave.SetCompletedAppearance();

            Debug.Log("Signal successfully calibrated!");
        }
    }
}
