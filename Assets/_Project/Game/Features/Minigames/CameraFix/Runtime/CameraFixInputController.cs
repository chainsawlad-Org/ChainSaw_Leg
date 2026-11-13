
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChainSawLeg.Features.Minigames
{
    public class CameraFixInputController : MonoBehaviour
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

            // Включаем первую фазу и выключаем остальные.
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
                return;
            }

            if (!target.IsEmpty && !target.CanBeRemoved)
            {
                Debug.Log(
                    $"[CameraFix] Блок {target.name} нельзя менять.",
                    target);
                return;
            }

            // Занятая клетка переходит в режим редактирования.
            if (!target.IsEmpty)
            {
                editingTarget = target;

                currentState = InteractionState.BlockEditing;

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

            // Показываем новый спрайт, не меняя параметры клетки.
            targetRenderer.sprite = prefabRenderer.sprite;

            currentState = InteractionState.PlacementPreview;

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

            editingTarget = null;

            currentState = InteractionState.Navigation;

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

            // Возвращаемся к выбору блока в инвентаре.
            currentState = InteractionState.InventorySelection;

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

            // Сохраняем новый поворот и остаёмся в редактировании.
            currentState = InteractionState.BlockEditing;

            previewRotationSteps = 0;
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

            editingTarget = null;

            Debug.Log(
                $"[CameraFix] Блок снят. Клетка {target.name} теперь пустая.",
                target);

            CheckVictory();

            if (isPhaseCompleted)
                return;

            // После удаления открываем инвентарь.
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

            SelectBlock(selectedIndex);

            Debug.Log(
                $"[CameraFix] Блок снят. Клетка {block.name} теперь пустая.",
                block);

            CheckVictory();
        }


        private void CheckVictory()
        {
            if (isPhaseCompleted)
                return;

            int totalVoltage = 0;

            // Проверяем каждую клетку на доске.
            foreach (CircuitBlock block in navigationOrder)
            {
                // 1. Проверяем, что клетка существует.
                if (block == null)
                {
                    Debug.LogError("[CameraFix] В NavigationOrder обнаружена пустая ссылка на блок!");
                    return;
                }

                // 2. Проверяем, что клетка заполнена.
                if (block.IsEmpty)
                {
                    Debug.Log("[CameraFix] На доске остались пустые клетки.");
                    return;
                }

                // 3. Проверяем правильность ориентации.
                if (!block.IsCorrectlyRotated())
                {
                    Debug.Log(
                        $"[CameraFix] Неправильная ориентация блока {block.name}. " +
                        $"Текущий угол: {block.transform.localEulerAngles.z}",
                        block
                    );

                    return;
                }

                // 4. Суммируем напряжение блока.
                totalVoltage += block.Voltage;
            }

            // 5. Проверяем итоговое напряжение.
            int targetVoltage = phases[currentPhaseIndex].TargetVoltage;

            if (totalVoltage != targetVoltage)
            {
                Debug.Log(
                    $"[CameraFix] Неправильное напряжение. " +
                    $"Получено: {totalVoltage}, требуется: {targetVoltage}."
                );

                return;
            }

            // Все условия выполнены — фаза пройдена.
            isPhaseCompleted = true;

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

            // Затемняем экран.
            yield return FadeTo(1f);

            // Переключаем карту и инвентарь под чёрным экраном.
            SwitchToNextPhase();

            // Показываем новую фазу.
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
    }
}
