using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChainSawLeg.Features.Minigames
{
    public class CameraFixInputController : MonoBehaviour, IMiniGameCompletionSource
    {
        [Header("Phases")]
        [SerializeField] private List<CameraFixPhaseSetup> phases = new();

        [Header("Transition")]
        [SerializeField] private CanvasGroup transitionCanvasGroup;
        [SerializeField] private float fadeDuration = 0.15f;

        [Header("Selection Frame")]
        [SerializeField] private GameObject selectionFramePrefab;

        [Header("Block Visuals")]
        [SerializeField] private Sprite emptySlotSprite;

        [Header("HUD")]
        [SerializeField] private CameraFixHUD hud;

        private readonly List<CircuitBlock> navigationOrder = new();
        private readonly List<CircuitBlock> availableBlockPrefabs = new();
        private readonly List<CircuitBlock> inventoryDisplayBlocks = new();

        private readonly Dictionary<CircuitBlock, Sprite> originalSprites = new();

        private GameObject selectionFrameInstance;
        private SpriteRenderer selectionFrameRenderer;

        private int currentPhaseIndex;
        private int selectedIndex = -1;
        private int selectedInventoryIndex;

        // Placement preview
        private CircuitBlock previewTarget;
        private CircuitBlock previewPrefab;

        private Sprite previewOriginalSprite;
        private Quaternion previewOriginalRotation;

        private int previewRotationSteps;

        // Block editing
        private CircuitBlock editingTarget;
        private Quaternion editingOriginalRotation;

        // Inventory
        private InteractionState inventoryReturnState =
            InteractionState.Navigation;

        private enum InteractionState
        {
            Navigation,
            InventorySelection,
            PlacementPreview,
            BlockEditing,
            RotationPreview
        }

        private InteractionState currentState =
            InteractionState.Navigation;

        private bool isTransitioning;
        private bool isPhaseCompleted;

        public event Action Completed;

        private void Start()
        {
            if (phases == null || phases.Count == 0)
            {
                Debug.LogError("[CameraFix] Список фаз пуст!", this);
                return;
            }

            for (int i = 0; i < phases.Count; i++)
            {
                if (phases[i] == null)
                {
                    Debug.LogError(
                        $"[CameraFix] Фаза с индексом {i} не назначена!",
                        this);
                    return;
                }
            }

            CreateSelectionFrame();

            if (selectionFrameInstance == null)
                return;

            for (int i = 0; i < phases.Count; i++)
            {
                phases[i].SetPhaseActive(i == 0);
            }

            currentPhaseIndex = 0;

            if (transitionCanvasGroup != null)
            {
                transitionCanvasGroup.alpha = 0f;
                transitionCanvasGroup.blocksRaycasts = false;
                transitionCanvasGroup.interactable = false;
            }

            InitializeCurrentPhase();
        }

        private void Update()
        {
            if (isTransitioning || isPhaseCompleted)
                return;

            UpdateHUD();

            if (Keyboard.current == null)
                return;

            if (navigationOrder.Count == 0)
                return;

            switch (currentState)
            {
                case InteractionState.Navigation:
                    HandleNavigation();

                    if (IsEnterPressed())
                        HandleEnter();

                    if (Keyboard.current.backspaceKey.wasPressedThisFrame)
                        RemoveSelectedBlock();

                    break;

                case InteractionState.InventorySelection:
                    HandleInventoryInput();
                    break;

                case InteractionState.PlacementPreview:
                    HandlePlacementPreviewInput();
                    break;

                case InteractionState.BlockEditing:
                    HandleBlockEditingInput();
                    break;

                case InteractionState.RotationPreview:
                    HandleRotationPreviewInput();
                    break;
            }
        }

        private bool IsEnterPressed()
        {
            return Keyboard.current.enterKey.wasPressedThisFrame ||
                   Keyboard.current.numpadEnterKey.wasPressedThisFrame;
        }

        #region HUD

        private void UpdateHUD()
        {
            if (hud == null || currentPhaseIndex >= phases.Count)
                return;

            int currentVoltage = 0;

            foreach (CircuitBlock block in navigationOrder)
            {
                if (block != null && !block.IsEmpty)
                    currentVoltage += block.Voltage;
            }

            int targetVoltage = phases[currentPhaseIndex].TargetVoltage;

            hud.UpdateVoltage(currentVoltage, targetVoltage);

            switch (currentState)
            {
                case InteractionState.Navigation:
                    hud.SetControls(
                        "↑ ↓ ← → — Выбрать клетку\n" +
                        "Enter — Выбрать / изменить блок\n" +
                        "Backspace — Удалить блок"
                    );
                    break;

                case InteractionState.InventorySelection:
                    hud.SetControls(
                        "↑ ↓ — Выбрать блок\n" +
                        "Enter — Подтвердить выбор\n" +
                        "Esc — Назад"
                    );
                    break;

                case InteractionState.PlacementPreview:
                    hud.SetControls(
                        "Q / E — Повернуть блок\n" +
                        "Enter — Установить\n" +
                        "Esc — Отмена"
                    );
                    break;

                case InteractionState.BlockEditing:
                    hud.SetControls(
                        "Enter — Заменить блок\n" +
                        "Q / E — Повернуть блок\n" +
                        "Backspace — Удалить блок\n" +
                        "Esc — Назад"
                    );
                    break;

                case InteractionState.RotationPreview:
                    hud.SetControls(
                        "Q / E — Повернуть блок\n" +
                        "Enter — Подтвердить поворот\n" +
                        "Esc — Отменить поворот"
                    );
                    break;
            }
        }

        private void ShowHUDMessage(string message)
        {
            if (hud != null)
                hud.ShowMessage(message);
        }

        #endregion

        private void InitializeCurrentPhase()
        {
            CameraFixPhaseSetup setup = phases[currentPhaseIndex];

            navigationOrder.Clear();
            availableBlockPrefabs.Clear();
            inventoryDisplayBlocks.Clear();
            originalSprites.Clear();

            selectedIndex = -1;
            selectedInventoryIndex = 0;

            currentState = InteractionState.Navigation;
            inventoryReturnState = InteractionState.Navigation;

            editingTarget = null;
            previewTarget = null;
            previewPrefab = null;
            previewRotationSteps = 0;

            isPhaseCompleted = false;

            navigationOrder.AddRange(setup.NavigationOrder);
            availableBlockPrefabs.AddRange(setup.AvailableBlockPrefabs);
            inventoryDisplayBlocks.AddRange(setup.InventoryDisplayBlocks);

            UpdateElectricityVisuals();

            if (navigationOrder.Count == 0)
            {
                Debug.LogError(
                    $"[CameraFix] У фазы {currentPhaseIndex + 1} пустой Navigation Order!",
                    setup);
                return;
            }

            if (availableBlockPrefabs.Count != inventoryDisplayBlocks.Count)
            {
                Debug.LogError(
                    $"[CameraFix] Фаза {currentPhaseIndex + 1}: " +
                    "количество префабов и отображаемых блоков не совпадает!",
                    setup);
                return;
            }

            foreach (CircuitBlock block in navigationOrder)
            {
                if (block == null)
                {
                    Debug.LogError(
                        "[CameraFix] В Navigation Order есть пустой элемент!",
                        setup);
                    continue;
                }

                SpriteRenderer renderer =
                    block.GetComponent<SpriteRenderer>();

                if (renderer == null)
                {
                    Debug.LogError(
                        $"[CameraFix] У блока {block.name} отсутствует SpriteRenderer!",
                        block);
                    continue;
                }

                originalSprites[block] = renderer.sprite;
            }

            Debug.Log(
                $"[CameraFix] Активирована фаза {currentPhaseIndex + 1}. " +
                $"Целевое напряжение: {setup.TargetVoltage}.",
                setup);

            SelectFirstEmptySlot();

            ShowHUDMessage(
                "Соберите цепь, чтобы получить необходимое напряжение."
            );

            UpdateHUD();
        }

        private void CreateSelectionFrame()
        {
            if (selectionFramePrefab == null)
            {
                Debug.LogError(
                    "[CameraFix] Не назначен Selection Frame Prefab!",
                    this);
                return;
            }

            selectionFrameInstance = Instantiate(selectionFramePrefab);
            selectionFrameInstance.name = "SelectionFrame_Runtime";

            selectionFrameRenderer =
                selectionFrameInstance.GetComponent<SpriteRenderer>();

            if (selectionFrameRenderer == null)
            {
                Debug.LogError(
                    "[CameraFix] У префаба рамки отсутствует SpriteRenderer!",
                    selectionFrameInstance);

                Destroy(selectionFrameInstance);
                selectionFrameInstance = null;
                return;
            }

            selectionFrameInstance.SetActive(false);
        }

        private void SelectFirstEmptySlot()
        {
            for (int i = 0; i < navigationOrder.Count; i++)
            {
                CircuitBlock block = navigationOrder[i];

                if (block != null && block.IsEmpty)
                {
                    SelectBlock(i);
                    return;
                }
            }

            SelectBlock(0);
        }

        private void HandleNavigation()
        {
            int direction = 0;

            if (Keyboard.current.rightArrowKey.wasPressedThisFrame ||
                Keyboard.current.downArrowKey.wasPressedThisFrame)
            {
                direction = 1;
            }
            else if (Keyboard.current.leftArrowKey.wasPressedThisFrame ||
                     Keyboard.current.upArrowKey.wasPressedThisFrame)
            {
                direction = -1;
            }

            if (direction == 0)
                return;

            int nextIndex = selectedIndex + direction;

            if (nextIndex < 0 || nextIndex >= navigationOrder.Count)
                return;

            SelectBlock(nextIndex);
        }

        private void SelectBlock(int index)
        {
            if (index < 0 || index >= navigationOrder.Count)
                return;

            CircuitBlock block = navigationOrder[index];

            if (block == null)
                return;

            selectedIndex = index;
            MoveSelectionFrameTo(block);
        }

        private void HandleEnter()
        {
            if (selectedIndex < 0 ||
                selectedIndex >= navigationOrder.Count)
                return;

            CircuitBlock target = navigationOrder[selectedIndex];

            if (target == null)
                return;

            if (target.IsFixed && !target.IsEmpty)
            {
                Debug.Log(
                    $"[CameraFix] Блок {target.name} нельзя менять.",
                    target);

                ShowHUDMessage("Этот блок нельзя изменить.");
                return;
            }

            if (!target.IsEmpty && !target.CanBeRemoved)
            {
                Debug.Log(
                    $"[CameraFix] Блок {target.name} нельзя менять.",
                    target);

                ShowHUDMessage("Этот блок нельзя изменить.");
                return;
            }

            if (!target.IsEmpty)
            {
                editingTarget = target;

                currentState = InteractionState.BlockEditing;

                ShowHUDMessage("Режим редактирования блока.");

                Debug.Log(
                    $"[CameraFix] Режим редактирования блока {target.name}.",
                    target);

                return;
            }

            OpenInventory(InteractionState.Navigation);
        }

        private void OpenInventory(InteractionState returnState)
        {
            if (availableBlockPrefabs.Count == 0 ||
                inventoryDisplayBlocks.Count != availableBlockPrefabs.Count)
            {
                Debug.LogError(
                    "[CameraFix] Инвентарь текущей фазы настроен неправильно!",
                    this);
                return;
            }

            inventoryReturnState = returnState;

            selectedInventoryIndex = 0;

            currentState = InteractionState.InventorySelection;

            ShowHUDMessage("Выберите блок из инвентаря.");

            SelectInventoryBlock(selectedInventoryIndex);
        }

        private void HandleInventoryInput()
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ReturnFromInventory();
                return;
            }

            if (Keyboard.current.upArrowKey.wasPressedThisFrame)
            {
                if (selectedInventoryIndex > 0)
                {
                    SelectInventoryBlock(selectedInventoryIndex - 1);
                }
            }
            else if (Keyboard.current.downArrowKey.wasPressedThisFrame)
            {
                if (selectedInventoryIndex < inventoryDisplayBlocks.Count - 1)
                {
                    SelectInventoryBlock(selectedInventoryIndex + 1);
                }
            }

            if (IsEnterPressed())
            {
                InstallSelectedBlock();
            }
        }

        private void ReturnFromInventory()
        {
            currentState = inventoryReturnState;

            if (currentState == InteractionState.BlockEditing &&
                editingTarget != null)
            {
                SelectBlock(selectedIndex);
            }
            else
            {
                currentState = InteractionState.Navigation;
                SelectBlock(selectedIndex);
            }

            ShowHUDMessage("Вы вернулись к доске.");
        }

        private void SelectInventoryBlock(int index)
        {
            if (index < 0 || index >= inventoryDisplayBlocks.Count)
                return;

            CircuitBlock displayBlock = inventoryDisplayBlocks[index];

            if (displayBlock == null)
            {
                Debug.LogError(
                    $"[CameraFix] Не назначен блок инвентаря {index}!",
                    this);
                return;
            }

            selectedInventoryIndex = index;

            MoveSelectionFrameTo(displayBlock);
        }

        private void InstallSelectedBlock()
        {
            if (selectedIndex < 0 ||
                selectedIndex >= navigationOrder.Count ||
                selectedInventoryIndex < 0 ||
                selectedInventoryIndex >= availableBlockPrefabs.Count)
                return;

            CircuitBlock target = navigationOrder[selectedIndex];
            CircuitBlock prefab = availableBlockPrefabs[selectedInventoryIndex];

            if (target == null || prefab == null)
                return;

            if (target.IsFixed && !target.IsEmpty)
                return;

            if (!target.IsEmpty && !target.CanBeRemoved)
                return;

            SpriteRenderer targetRenderer =
                target.GetComponent<SpriteRenderer>();

            SpriteRenderer prefabRenderer =
                prefab.GetComponent<SpriteRenderer>();

            if (targetRenderer == null || prefabRenderer == null)
            {
                Debug.LogError(
                    "[CameraFix] У блока или префаба отсутствует SpriteRenderer!",
                    this);
                return;
            }

            previewTarget = target;
            previewPrefab = prefab;

            previewOriginalSprite = targetRenderer.sprite;
            previewOriginalRotation = target.transform.localRotation;

            previewRotationSteps = 0;

            targetRenderer.sprite = prefabRenderer.sprite;

            currentState = InteractionState.PlacementPreview;

            ShowHUDMessage(
                "Выберите положение блока и подтвердите установку."
            );

            SelectBlock(selectedIndex);

            Debug.Log(
                $"[CameraFix] Предпросмотр блока {prefab.name}. " +
                "Enter — установить, Q/E — повернуть, Esc — вернуться в инвентарь.",
                target);
        }

        private void HandlePlacementPreviewInput()
        {
            if (Keyboard.current.qKey.wasPressedThisFrame)
            {
                RotatePlacementPreview(-1);
            }
            else if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                RotatePlacementPreview(1);
            }
            else if (IsEnterPressed())
            {
                ConfirmPlacementPreview();
            }
            else if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CancelPlacementPreview();
            }
        }

        private void RotatePlacementPreview(int direction)
        {
            if (previewTarget == null)
                return;

            previewRotationSteps += direction;

            previewTarget.transform.localRotation =
                previewOriginalRotation *
                Quaternion.Euler(
                    0f,
                    0f,
                    previewRotationSteps * 90f);
        }

        private void ConfirmPlacementPreview()
        {
            if (previewTarget == null || previewPrefab == null)
                return;

            CircuitBlock target = previewTarget;
            CircuitBlock prefab = previewPrefab;

            target.SetBlock(
                prefab.Type,
                prefab.Voltage,
                prefab.IsFixed,
                prefab.CanBeRemoved);

            Debug.Log(
                $"[CameraFix] Блок {prefab.name} установлен. " +
                $"Напряжение: {target.Voltage}",
                target);

            ClearPlacementPreview();

            UpdateElectricityVisuals();

            editingTarget = null;

            currentState = InteractionState.Navigation;

            ShowHUDMessage("Блок установлен.");

            SelectBlock(selectedIndex);

            CheckVictory();
        }

        private void CancelPlacementPreview()
        {
            if (previewTarget == null)
                return;

            SpriteRenderer renderer =
                previewTarget.GetComponent<SpriteRenderer>();

            if (renderer != null)
                renderer.sprite = previewOriginalSprite;

            previewTarget.transform.localRotation =
                previewOriginalRotation;

            ClearPlacementPreview();

            currentState = InteractionState.InventorySelection;

            ShowHUDMessage("Установка отменена.");

            SelectInventoryBlock(selectedInventoryIndex);

            Debug.Log(
                "[CameraFix] Предпросмотр отменён. Возврат в инвентарь.");
        }

        private void ClearPlacementPreview()
        {
            previewTarget = null;
            previewPrefab = null;
            previewOriginalSprite = null;

            previewRotationSteps = 0;
        }

        private void HandleBlockEditingInput()
        {
            if (editingTarget == null)
            {
                currentState = InteractionState.Navigation;
                return;
            }

            if (IsEnterPressed())
            {
                OpenInventory(InteractionState.BlockEditing);
            }
            else if (Keyboard.current.backspaceKey.wasPressedThisFrame)
            {
                RemoveEditingBlock();
            }
            else if (Keyboard.current.qKey.wasPressedThisFrame)
            {
                StartRotationPreview(-1);
            }
            else if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                StartRotationPreview(1);
            }
            else if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                editingTarget = null;

                currentState = InteractionState.Navigation;

                ShowHUDMessage("Режим редактирования закрыт.");

                SelectBlock(selectedIndex);
            }
        }

        private void StartRotationPreview(int direction)
        {
            if (editingTarget == null)
                return;

            editingOriginalRotation =
                editingTarget.transform.localRotation;

            previewRotationSteps = 0;

            currentState = InteractionState.RotationPreview;

            RotateEditingBlock(direction);

            ShowHUDMessage("Предпросмотр поворота блока.");

            Debug.Log(
                $"[CameraFix] Предпросмотр вращения блока {editingTarget.name}.",
                editingTarget);
        }

        private void HandleRotationPreviewInput()
        {
            if (editingTarget == null)
            {
                currentState = InteractionState.Navigation;
                return;
            }

            if (Keyboard.current.qKey.wasPressedThisFrame)
            {
                RotateEditingBlock(-1);
            }
            else if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                RotateEditingBlock(1);
            }
            else if (IsEnterPressed())
            {
                ConfirmRotationPreview();
            }
            else if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CancelRotationPreview();
            }
        }

        private void RotateEditingBlock(int direction)
        {
            if (editingTarget == null)
                return;

            previewRotationSteps += direction;

            editingTarget.transform.localRotation =
                editingOriginalRotation *
                Quaternion.Euler(
                    0f,
                    0f,
                    previewRotationSteps * 90f);
        }

        private void ConfirmRotationPreview()
        {
            if (editingTarget == null)
                return;

            Debug.Log(
                $"[CameraFix] Поворот блока {editingTarget.name} подтверждён.",
                editingTarget);

            currentState = InteractionState.BlockEditing;

            previewRotationSteps = 0;

            ShowHUDMessage("Поворот блока подтверждён.");

            CheckVictory();
        }

        private void CancelRotationPreview()
        {
            if (editingTarget == null)
                return;

            editingTarget.transform.localRotation =
                editingOriginalRotation;

            Debug.Log(
                $"[CameraFix] Поворот блока {editingTarget.name} отменён.",
                editingTarget);

            currentState = InteractionState.BlockEditing;

            previewRotationSteps = 0;

            ShowHUDMessage("Поворот отменён.");
        }

        private void RemoveEditingBlock()
        {
            if (editingTarget == null)
                return;

            CircuitBlock target = editingTarget;

            if (target.IsFixed || !target.CanBeRemoved)
            {
                Debug.Log(
                    $"[CameraFix] Блок {target.name} нельзя удалить.",
                    target);

                ShowHUDMessage("Этот блок нельзя удалить.");
                return;
            }

            if (emptySlotSprite == null)
            {
                Debug.LogError(
                    "[CameraFix] Не назначен Empty Slot Sprite!",
                    this);
                return;
            }

            SpriteRenderer renderer =
                target.GetComponent<SpriteRenderer>();

            if (renderer == null)
            {
                Debug.LogError(
                    $"[CameraFix] У блока {target.name} отсутствует SpriteRenderer!",
                    target);
                return;
            }

            renderer.sprite = emptySlotSprite;

            target.SetBlock(
                CircuitBlockType.Empty,
                0,
                false,
                false);

            UpdateElectricityVisuals();

            editingTarget = null;

            Debug.Log(
                $"[CameraFix] Блок снят. Клетка {target.name} теперь пустая.",
                target);

            ShowHUDMessage("Блок удалён.");

            CheckVictory();

            if (isPhaseCompleted)
                return;

            OpenInventory(InteractionState.Navigation);
        }

        private void RemoveSelectedBlock()
        {
            if (selectedIndex < 0 ||
                selectedIndex >= navigationOrder.Count)
                return;

            CircuitBlock block = navigationOrder[selectedIndex];

            if (block == null || block.IsEmpty)
                return;

            if (block.IsFixed || !block.CanBeRemoved)
            {
                Debug.Log(
                    $"[CameraFix] Блок {block.name} нельзя удалить.",
                    block);

                ShowHUDMessage("Этот блок нельзя удалить.");
                return;
            }

            if (emptySlotSprite == null)
            {
                Debug.LogError(
                    "[CameraFix] Не назначен Empty Slot Sprite!",
                    this);
                return;
            }

            SpriteRenderer renderer =
                block.GetComponent<SpriteRenderer>();

            if (renderer == null)
            {
                Debug.LogError(
                    $"[CameraFix] У блока {block.name} отсутствует SpriteRenderer!",
                    block);
                return;
            }

            renderer.sprite = emptySlotSprite;

            block.SetBlock(
                CircuitBlockType.Empty,
                0,
                false,
                false);

            UpdateElectricityVisuals();

            SelectBlock(selectedIndex);

            Debug.Log(
                $"[CameraFix] Блок снят. Клетка {block.name} теперь пустая.",
                block);

            ShowHUDMessage("Блок удалён.");

            CheckVictory();
        }

        private void CheckVictory()
        {
            if (isPhaseCompleted)
                return;

            int totalVoltage = 0;

            foreach (CircuitBlock block in navigationOrder)
            {
                if (block == null)
                {
                    Debug.LogError(
                        "[CameraFix] В NavigationOrder обнаружена пустая ссылка на блок!");

                    ShowHUDMessage("Ошибка конфигурации доски.");
                    return;
                }

                if (block.IsEmpty)
                {
                    Debug.Log("[CameraFix] На доске остались пустые клетки.");

                    ShowHUDMessage("На доске остались пустые клетки.");
                    return;
                }

                if (!block.IsCorrectlyRotated())
                {
                    Debug.Log(
                        $"[CameraFix] Неправильная ориентация блока {block.name}. " +
                        $"Текущий угол: {block.transform.localEulerAngles.z}",
                        block);

                    ShowHUDMessage("Некоторые блоки повёрнуты неправильно.");
                    return;
                }

                totalVoltage += block.Voltage;
            }

            int targetVoltage = phases[currentPhaseIndex].TargetVoltage;

            if (totalVoltage != targetVoltage)
            {
                Debug.Log(
                    $"[CameraFix] Неправильное напряжение. " +
                    $"Получено: {totalVoltage}, требуется: {targetVoltage}."
                );

                ShowHUDMessage(
                    $"Неправильное напряжение: {totalVoltage} / {targetVoltage}."
                );

                return;
            }

            isPhaseCompleted = true;

            ShowHUDMessage("Цепь успешно собрана!");

            Debug.Log(
                $"[CameraFix] Фаза {currentPhaseIndex + 1} успешно пройдена! " +
                $"Напряжение: {totalVoltage}."
            );

            if (currentPhaseIndex < phases.Count - 1)
            {
                StartCoroutine(TransitionToNextPhase());
            }
            else
            {
                Debug.Log("[CameraFix] Все фазы успешно завершены!");
                Completed?.Invoke();
            }
        }

        private IEnumerator TransitionToNextPhase()
        {
            isTransitioning = true;
            currentState = InteractionState.Navigation;

            if (transitionCanvasGroup == null)
            {
                Debug.LogError(
                    "[CameraFix] Не назначен Transition Canvas Group!",
                    this);

                SwitchToNextPhase();

                isTransitioning = false;
                yield break;
            }

            transitionCanvasGroup.blocksRaycasts = true;

            yield return FadeTo(1f);

            SwitchToNextPhase();

            yield return FadeTo(0f);

            transitionCanvasGroup.blocksRaycasts = false;
            isTransitioning = false;
        }

        private void SwitchToNextPhase()
        {
            phases[currentPhaseIndex].SetPhaseActive(false);

            currentPhaseIndex++;

            phases[currentPhaseIndex].SetPhaseActive(true);

            InitializeCurrentPhase();

            Debug.Log(
                $"[CameraFix] Переход на фазу {currentPhaseIndex + 1}.",
                this);
        }

        private IEnumerator FadeTo(float targetAlpha)
        {
            if (transitionCanvasGroup == null)
                yield break;

            float startAlpha = transitionCanvasGroup.alpha;

            if (fadeDuration <= 0f)
            {
                transitionCanvasGroup.alpha = targetAlpha;
                yield break;
            }

            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                float progress =
                    Mathf.Clamp01(elapsed / fadeDuration);

                transitionCanvasGroup.alpha =
                    Mathf.Lerp(startAlpha, targetAlpha, progress);

                yield return null;
            }

            transitionCanvasGroup.alpha = targetAlpha;
        }

        private void MoveSelectionFrameTo(CircuitBlock block)
        {
            if (block == null ||
                selectionFrameInstance == null ||
                selectionFrameRenderer == null)
                return;

            SpriteRenderer blockRenderer =
                block.GetComponent<SpriteRenderer>();

            if (blockRenderer == null)
                return;

            Sprite frameSprite = selectionFrameRenderer.sprite;

            if (frameSprite == null)
                return;

            Bounds bounds = blockRenderer.bounds;
            Vector3 spriteSize = frameSprite.bounds.size;

            if (spriteSize.x <= 0f || spriteSize.y <= 0f)
                return;

            selectionFrameInstance.transform.position = new Vector3(
                bounds.center.x,
                bounds.center.y,
                block.transform.position.z - 0.1f);

            selectionFrameInstance.transform.localScale = new Vector3(
                bounds.size.x / spriteSize.x,
                bounds.size.y / spriteSize.y,
                1f);

            selectionFrameInstance.SetActive(true);
        }

        private void UpdateElectricityVisuals()
        {
            bool electricityFlowing = true;

            foreach (CircuitBlock block in navigationOrder)
            {
                if (block == null)
                    continue;

                if (block.IsEmpty)
                {
                    block.SetElectricityActive(false);
                    electricityFlowing = false;
                    continue;
                }

                block.SetElectricityActive(electricityFlowing);
            }
        }
    }
}