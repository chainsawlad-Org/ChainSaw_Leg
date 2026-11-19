using TMPro;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    public class CameraFixHUD : MonoBehaviour
    {
        [Header("Voltage")]
        [SerializeField] private TMP_Text currentVoltageText;
        [SerializeField] private TMP_Text targetVoltageText;

        [Header("Messages")]
        [SerializeField] private TMP_Text statusMessageText;

        [Header("Controls")]
        [SerializeField] private TMP_Text controlHintsText;

        private void Awake()
        {
            ValidateReferences();
        }

        private void ValidateReferences()
        {
            if (currentVoltageText == null)
                Debug.LogError("CameraFixHUD: Current Voltage Text is not assigned.");

            if (targetVoltageText == null)
                Debug.LogError("CameraFixHUD: Target Voltage Text is not assigned.");

            if (statusMessageText == null)
                Debug.LogError("CameraFixHUD: Status Message Text is not assigned.");

            if (controlHintsText == null)
                Debug.LogError("CameraFixHUD: Control Hints Text is not assigned.");
        }

        public void UpdateVoltage(int current, int target)
        {
            if (currentVoltageText != null)
                currentVoltageText.text = $"Current Voltage: {current}";

            if (targetVoltageText != null)
                targetVoltageText.text = $"Target Voltage: {target}";
        }

        public void ShowMessage(string message)
        {
            if (statusMessageText != null)
                statusMessageText.text = message;
        }

        public void ClearMessage()
        {
            ShowMessage(string.Empty);
        }

        public void SetControls(string controls)
        {
            if (controlHintsText != null)
                controlHintsText.text = controls;
        }
    }
}
