using System.Collections.Generic;
using UnityEngine;

namespace ChainSawLeg.Features.Minigames
{
    /// <summary>
    /// Temporarily swaps the existing VRshow gameplay roots for the separate
    /// beat-em-up root. Debug and input roots stay alive so the debug panel can
    /// return to the original scene content without deleting it.
    /// </summary>
    public sealed class VRshowBeatEmUpSectionController : MonoBehaviour
    {
        [SerializeField] private GameObject beatEmUpSectionRoot;

        private readonly Dictionary<GameObject, bool> rootActiveStates = new Dictionary<GameObject, bool>();

        public bool IsActive { get; private set; }

        public void Enter()
        {
            if (beatEmUpSectionRoot == null)
            {
                Debug.LogWarning("VRshowBeatEmUpSectionController: beatEmUpSectionRoot is not assigned.", this);
                return;
            }

            if (IsActive) return;

            PlatformerPlayerHealthUI healthUI = FindPlayerHealthUI();
            CaptureAndDisableGameplayRoots();
            beatEmUpSectionRoot.SetActive(true);
            ResetSection();

            BeatEmUpPlayerHealth playerHealth = beatEmUpSectionRoot.GetComponentInChildren<BeatEmUpPlayerHealth>(true);
            if (healthUI != null && playerHealth != null) healthUI.ShowBeatEmUpHealth(playerHealth);
            IsActive = true;
        }

        public void Exit()
        {
            if (!IsActive) return;

            if (beatEmUpSectionRoot != null) beatEmUpSectionRoot.SetActive(false);
            RestoreGameplayRoots();
            IsActive = false;

            PlatformerPlayerHealthUI healthUI = FindPlayerHealthUI();
            if (healthUI != null) healthUI.ShowPlatformerHealth();
        }

        private void CaptureAndDisableGameplayRoots()
        {
            rootActiveStates.Clear();

            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                if (root == gameObject || root == beatEmUpSectionRoot || IsPersistentRoot(root)) continue;

                rootActiveStates.Add(root, root.activeSelf);
                root.SetActive(false);
            }
        }

        private void RestoreGameplayRoots()
        {
            foreach (KeyValuePair<GameObject, bool> pair in rootActiveStates)
            {
                if (pair.Key != null) pair.Key.SetActive(pair.Value);
            }

            rootActiveStates.Clear();
        }

        private PlatformerPlayerHealthUI FindPlayerHealthUI()
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                PlatformerPlayerHealthUI ui = root.GetComponentInChildren<PlatformerPlayerHealthUI>(true);
                if (ui != null) return ui;
            }

            return null;
        }

        private bool IsPersistentRoot(GameObject root)
        {
            return root.name == "DebugSheetCanvas"
                   || root.name == "Canvas"
                   || root.name == "EventSystem"
                   || root.name == "Global Light 2D";
        }

        private void ResetSection()
        {
            BeatEmUpPlayerHealth playerHealth = beatEmUpSectionRoot.GetComponentInChildren<BeatEmUpPlayerHealth>(true);
            if (playerHealth != null) playerHealth.ResetHealth();

            BeatEmUpPlayerController playerController = beatEmUpSectionRoot.GetComponentInChildren<BeatEmUpPlayerController>(true);
            if (playerController != null) playerController.ResetToSpawn();

            BeatEmUpPlayerAttack playerAttack = beatEmUpSectionRoot.GetComponentInChildren<BeatEmUpPlayerAttack>(true);
            if (playerAttack != null) playerAttack.ResetAttack();

            foreach (BeatEmUpEnemyHealth enemyHealth in beatEmUpSectionRoot.GetComponentsInChildren<BeatEmUpEnemyHealth>(true))
                enemyHealth.ResetHealth();

            foreach (BeatEmUpEnemyController enemyController in beatEmUpSectionRoot.GetComponentsInChildren<BeatEmUpEnemyController>(true))
                enemyController.ResetToSpawn();

            foreach (BeatEmUpEnemyAttack enemyAttack in beatEmUpSectionRoot.GetComponentsInChildren<BeatEmUpEnemyAttack>(true))
                enemyAttack.ResetAttack();
        }
    }
}
