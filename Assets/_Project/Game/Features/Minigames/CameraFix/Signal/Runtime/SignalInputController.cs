
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ChainSawLeg.Features.Minigames
{
    public class SignalInputController : MonoBehaviour, IMiniGameCompletionSource
    {
        [Header("References")]
        [SerializeField] private SignalWaveRenderer playerWave;
        [SerializeField] private SignalWaveRenderer referenceWave;

        [Header("Input Settings")]
        [SerializeField] private float amplitudeStep = 0.025f;
        [SerializeField] private float frequencyStep = 0.05f;

        [SerializeField] private float initialRepeatDelay = 0.3f;
        [SerializeField] private float repeatInterval = 0.08f;

        [Header("Matching Settings")]
        [SerializeField] private float amplitudeTolerance = 0.06f;
        [SerializeField] private float frequencyTolerance = 0.15f;
        [SerializeField] private float successDelay = 2f;

        private float leftTimer;
        private float rightTimer;
        private float upTimer;
        private float downTimer;

        private float successTimer;

        private bool isMatching;
        private bool isCompleted;

        public event Action Completed;

        private void Update()
        {
            if (isCompleted)
                return;

            if (Keyboard.current == null)
                return;

            if (playerWave == null || referenceWave == null)
                return;

            HandleInput();
            CheckWaveMatch();
        }

        private void HandleInput()
        {
            HandleKey(
                Keyboard.current.leftArrowKey,
                ref leftTimer,
                () => playerWave.ChangeFrequency(-frequencyStep)
            );

            HandleKey(
                Keyboard.current.rightArrowKey,
                ref rightTimer,
                () => playerWave.ChangeFrequency(frequencyStep)
            );

            HandleKey(
                Keyboard.current.upArrowKey,
                ref upTimer,
                () => playerWave.ChangeAmplitude(amplitudeStep)
            );

            HandleKey(
                Keyboard.current.downArrowKey,
                ref downTimer,
                () => playerWave.ChangeAmplitude(-amplitudeStep)
            );
        }

        private void HandleKey(
            KeyControl key,
            ref float timer,
            Action action)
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
                    playerWave.TargetAmplitude -
                    referenceWave.TargetAmplitude
                ) <= amplitudeTolerance;

            bool frequencyMatches =
                Mathf.Abs(
                    playerWave.TargetFrequency -
                    referenceWave.TargetFrequency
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

                Debug.Log("[Signal] Волны совпали! Подтверждение...");
            }

            successTimer += Time.unscaledDeltaTime;

            if (successTimer >= successDelay)
                CompleteMinigame();
        }

        private void CompleteMinigame()
        {
            if (isCompleted)
                return;

            isCompleted = true;

            playerWave.SetCompletedAppearance();

            Debug.Log("[Signal] Сигнал успешно настроен!");

            Completed?.Invoke();
        }
    }
}
