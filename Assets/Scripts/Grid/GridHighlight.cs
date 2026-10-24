using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GridHighlight : MonoBehaviour
{
    public GridManager gridManager;
    public Camera mainCamera;
    public GridPlayer player;

    public ReachableTileOverlay reachableTileOverlay;

    private Vector2Int currentGridPosition;
    private SkillDefinition selectedSkill;
    private int selectedSkillSlot = -1;
    private TurnManager turnManager;
    private CharacterManager characterManager;
    private Character inputCharacter;
    private bool hasValidHoverPosition;
    private MovementRangeStatus currentMovementRangeStatus;
    private Character timelinePreviewCharacter;
    private bool lastTimelinePreviewState;
    private PathVisualizer activePathVisualizer;

    private bool isUsingSkill = false;

    public int SelectedSkillSlot => selectedSkillSlot;

    public void SelectedSkill(int slotIndex)
    {
        if (player == null)
            return;
        
        Character character = player.GetComponent<Character>();

        if (character == null)
            return;

        SkillDefinition skill = null;

        if (slotIndex >= 0 && slotIndex < 2)
        {
            if (character.baseSkills != null && slotIndex < character.baseSkills.Length)
                skill = character.baseSkills[slotIndex];
        }
        else if (slotIndex == 2)
        {
            skill = character.stolenSkill;
        }

        if (skill == null)
        {
            Debug.LogWarning($"[GridHighlight]: No skill assigned to slot {slotIndex} for character {character.Name}.");
            return;
        }

        selectedSkill = skill;
        selectedSkillSlot = slotIndex;
        Debug.Log("Selected skill:" + selectedSkill.Name);
    }

    private void Update()
    {
        SyncPlayerWithTurn();
        if (reachableTileOverlay != null && player != null)
            reachableTileOverlay.Refresh();
        UpdateHighlight();
        UpdateDoubleActionPreview();

        if (Mouse.current != null)
        {
            if (Mouse.current.rightButton.wasPressedThisFrame)
                DeselectSkill();
            else if (Mouse.current.leftButton.wasPressedThisFrame
                && !IsPointerOverButton())
                SelectTile();
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            DeselectSkill();

        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame)
                SelectedSkill(0);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame)
                SelectedSkill(1);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame)
                SelectedSkill(2);
        }

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && player != null)
            player.UndoMovement();

        if (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
            DeselectSkill();
    }

    private void SyncPlayerWithTurn()
    {
        if (turnManager == null)
            turnManager = FindAnyObjectByType<TurnManager>();
        if (turnManager == null)
            return;

        Character currentCharacter = turnManager.CurrentTurnCharacter;
        if (currentCharacter == inputCharacter)
        {
            if (currentCharacter == null)
                player = null;
            return;
        }

        DeselectSkill();
        ClearPathPreview();
        inputCharacter = currentCharacter;
        timelinePreviewCharacter = null;
        player = currentCharacter != null && currentCharacter.Controller is PlayerController
            ? currentCharacter.GetComponent<GridPlayer>()
            : null;
        activePathVisualizer = player != null ? player.pathVisualizer : null;

        if (reachableTileOverlay != null)
        {
            reachableTileOverlay.Hide();
            if (player != null)
                reachableTileOverlay.Initialize(gridManager, player);
        }
    }

    private void UpdateDoubleActionPreview()
    {
        if (turnManager == null || inputCharacter == null || player == null || gridManager == null)
            return;

        bool previewDoubleAction = player.IsDoubleActionActive;
        if (!previewDoubleAction && hasValidHoverPosition)
        {
            GridPlayer target = null;
            if (characterManager == null)
                characterManager = FindAnyObjectByType<CharacterManager>();

            if (characterManager != null)
            {
                foreach (Character character in characterManager.ActiveCharacters)
                {
                    GridPlayer candidate = character.GetComponent<GridPlayer>();
                    if (candidate != null && candidate != player
                        && candidate.gridX == currentGridPosition.x
                        && candidate.gridY == currentGridPosition.y)
                    {
                        target = candidate;
                        break;
                    }
                }
            }

            if (target != null)
            {
                Character targetCharacter = target.GetComponent<Character>();
                previewDoubleAction = selectedSkill != null
                    && targetCharacter != null
                    && player.ActionPoints <= 0
                    && selectedSkill.IsValidTarget(inputCharacter, targetCharacter)
                    && selectedSkill.IsInRange(player, currentGridPosition);
            }
            else if (gridManager.IsWalkable(currentGridPosition.x, currentGridPosition.y))
            {
                previewDoubleAction = currentMovementRangeStatus == MovementRangeStatus.Borrowed;
            }
        }

        if (timelinePreviewCharacter != inputCharacter || lastTimelinePreviewState != previewDoubleAction)
        {
            turnManager.SetDoubleActionPreview(inputCharacter, previewDoubleAction);
            timelinePreviewCharacter = inputCharacter;
            lastTimelinePreviewState = previewDoubleAction;
        }
    }

    private void DeselectSkill()
    {
        if (selectedSkill == null)
            return;

        Debug.Log($"Deselected skill: {selectedSkill.Name}");
        selectedSkill = null;
        selectedSkillSlot = -1;
    }

    private bool IsPointerOverButton()
    {
        if (EventSystem.current == null || Mouse.current == null)
            return false;

        var pointerEvent = new PointerEventData(EventSystem.current)
        {
            position = Mouse.current.position.ReadValue()
        };
        var raycastResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerEvent, raycastResults);

        foreach (RaycastResult result in raycastResults)
        {
            if (result.gameObject.GetComponentInParent<Button>() != null)
                return true;
        }

        return false;
    }

    private void OnDisable()
    {
        if (reachableTileOverlay != null)
            reachableTileOverlay.Hide();
    }

    private void UpdateHighlight()
    {
        hasValidHoverPosition = false;
        if (Mouse.current == null || mainCamera == null || gridManager == null)
        {
            ClearPathPreview();
            return;
        }

        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            Vector2Int GridPosition = gridManager.WorldToGrid(hit.point);
            Vector3 worldPosition = gridManager.GridToWorld(GridPosition.x, GridPosition.y);
            transform.position = new Vector3(worldPosition.x, 0.02f, worldPosition.z);

            currentMovementRangeStatus = MovementRangeStatus.Unreachable;

            // Checks whatever position is inside grid or not
            if (!gridManager.IsValidGridPosition(GridPosition.x, GridPosition.y)) // If position is outside grid
            {
                SetHightlightColor(Color.red);
                ClearPathPreview();
            }
            else if (!gridManager.IsWalkable(GridPosition.x, GridPosition.y))       // If position is blocked
            {
                SetHightlightColor(Color.red);
                ClearPathPreview();
            }
            else
            {
                List<Vector2Int> previewPath = null;
                currentMovementRangeStatus = player != null && !player.IsMoving()
                    ? player.GetMovementRangeStatus(GridPosition, out previewPath)
                    : MovementRangeStatus.Normal;

                switch (currentMovementRangeStatus)
                {
                    case MovementRangeStatus.Borrowed:
                        SetHightlightColor(new Color(1f, 0.65f, 0f));
                        break;
                    case MovementRangeStatus.BeyondBorrowed:
                    case MovementRangeStatus.Unreachable:
                        SetHightlightColor(new Color(0.3f, 0.55f, 1f));
                        break;
                    default:
                        SetHightlightColor(Color.green);
                        break;
                }

                if (player != null && !player.IsMoving()
                    && (currentMovementRangeStatus == MovementRangeStatus.Normal
                        || currentMovementRangeStatus == MovementRangeStatus.Borrowed))
                {
                    activePathVisualizer?.ShowPreviewPath(
                        player.transform.position, previewPath, player.NormalMovementPointsRemaining);
                }
                else
                {
                    ClearPathPreview();
                }
            }

            currentGridPosition = GridPosition;
            hasValidHoverPosition = gridManager.IsValidGridPosition(GridPosition.x, GridPosition.y);
        }
        else
        {
            ClearPathPreview();
        }
    }

    private void ClearPathPreview()
    {
        if (activePathVisualizer != null)
            activePathVisualizer.ClearPreviewPath();
    }

    // What happens when you select the tile
    private void SelectTile()
    {
        // Check whatever player is still moving/using a skill or selected destination out of grid bounds
        if (player == null || player.IsMoving() || isUsingSkill)
            return;
        if (!gridManager.IsValidGridPosition(currentGridPosition.x, currentGridPosition.y))
            return;

        // With a skill selected, clicks aim the skill. Otherwise they move
        if (selectedSkill != null)
        {
            TryUseSelectedSkill();
            return;
        }

        // Empty tiles allow movement
        if (!gridManager.IsWalkable(currentGridPosition.x, currentGridPosition.y))
            return;
        if (gridManager.IsOccupied(currentGridPosition.x, currentGridPosition.y))
            return;

        player.MoveToGridPosition(currentGridPosition);
    }

    private void TryUseSelectedSkill()
    {
        Character playerCharacter = player.GetComponent<Character>();
        Character targetCharacter = gridManager.GetCharacterAt(currentGridPosition.x, currentGridPosition.y);

        if (playerCharacter == null)
            return;

        if (!selectedSkill.IsValidTarget(playerCharacter, targetCharacter))
        {
            Debug.Log($"Not a valid target for {selectedSkill.Name}!");
            return;
        }

        if (!selectedSkill.IsInRange(player, currentGridPosition))
        {
            Debug.Log("Target is out of range!");
            return;
        }

        // Spend an action point before using the skill.
        if (!player.SpendActionPoint())
        {
            Debug.Log("No action points remaining!");
            return;
        }

        StartCoroutine(UseSkill(selectedSkill, playerCharacter, currentGridPosition, targetCharacter));
        selectedSkill = null;
        selectedSkillSlot = -1;
    }

    private void SetHightlightColor(Color color)
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
            renderer.material.color = color;
    }

    // Blocks input until the skill has finished playing out
    private IEnumerator UseSkill(SkillDefinition skill, Character caster, Vector2Int targetCell, Character target)
    {
        isUsingSkill = true;
        yield return skill.Use(caster, targetCell, target);
        isUsingSkill = false;
    }
}
