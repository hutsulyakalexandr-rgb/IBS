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

    private LayerMask lm;

    private void Awake()
    {
        if (gridManager == null)
            gridManager = FindAnyObjectByType<GridManager>();

        if (reachableTileOverlay == null)
            reachableTileOverlay = FindAnyObjectByType<ReachableTileOverlay>();

        if (reachableTileOverlay == null)
        {
            GameObject overlayObject = new GameObject("Reachable Tile Overlay");
            reachableTileOverlay = overlayObject.AddComponent<ReachableTileOverlay>();
        }

        MeshRenderer overlayRenderer = reachableTileOverlay.GetComponent<MeshRenderer>();
        Renderer highlightRenderer = GetComponent<Renderer>();
        if (overlayRenderer != null && overlayRenderer.sharedMaterial == null && highlightRenderer != null)
            overlayRenderer.sharedMaterial = highlightRenderer.sharedMaterial;

        lm = LayerMask.GetMask("Ground");
    }

    [Header("Skill Preview")]
    public Color offensiveRangeColor = new Color(1f, 0.35f, 0.25f, 0.18f);
    public Color offensiveAreaColor = new Color(1f, 0.2f, 0.15f, 0.6f);
    public Color supportRangeColor = new Color(0.3f, 0.9f, 0.5f, 0.18f);
    public Color supportAreaColor = new Color(0.2f, 1f, 0.45f, 0.6f);
    public Color invalidAreaColor = new Color(0.75f, 0.75f, 0.75f, 0.35f); // Area under the cursor when the skill can't be cast there

    private TileOverlay skillOverlay;
    private SkillPreviewState lastSkillPreviewState;
    private bool hasSkillPreviewState;

    // Everything the skill preview depends on. The overlay mesh is only rebuilt when this changes
    private struct SkillPreviewState : System.IEquatable<SkillPreviewState>
    {
        public SkillDefinition Skill;
        public Vector2Int CasterCell;
        public Vector2Int HoverCell;
        public bool HasHover;
        public bool HoverInRange;
        public bool HoverValid;

        public bool Equals(SkillPreviewState other)
        {
            return Skill == other.Skill
                && CasterCell == other.CasterCell
                && HoverCell == other.HoverCell
                && HasHover == other.HasHover
                && HoverInRange == other.HoverInRange
                && HoverValid == other.HoverValid;
        }
    }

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
    private Character worldHoveredEnemy;
    private HudController hudController;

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
        UpdateWorldCharacterHover();
        if (reachableTileOverlay != null && player != null)
            reachableTileOverlay.Refresh();
        UpdateHighlight();
        UpdateSkillPreview();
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

    private void UpdateWorldCharacterHover()
    {
        if (Mouse.current == null || mainCamera == null || IsPointerOverUI())
        {
            SetWorldHoveredEnemy(null);
            return;
        }

        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit[] hits = Physics.RaycastAll(ray, 1000f);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        Character hoveredCharacter = null;
        foreach (RaycastHit hit in hits)
        {
            Character character = hit.collider.GetComponentInParent<Character>();
            if (character != null)
            {
                hoveredCharacter = character;
                break;
            }
        }

        SetWorldHoveredEnemy(hoveredCharacter != null && hoveredCharacter.Team != Team.Player
            ? hoveredCharacter
            : null);
    }

    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null || Mouse.current == null)
            return false;

        PointerEventData pointerEvent = new PointerEventData(EventSystem.current)
        {
            position = Mouse.current.position.ReadValue()
        };
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerEvent, results);
        return results.Count > 0;
    }

    private void SetWorldHoveredEnemy(Character character)
    {
        if (worldHoveredEnemy == character)
            return;

        worldHoveredEnemy = character;
        if (hudController == null)
            hudController = FindAnyObjectByType<HudController>();
        if (hudController == null)
            return;

        if (worldHoveredEnemy != null)
            hudController.PreviewCharacter(worldHoveredEnemy);
        else
            hudController.ClearCharacterPreview();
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
                    && selectedSkill.CanUseOn(inputCharacter, currentGridPosition, targetCharacter, gridManager)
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
        HideSkillPreview();
    }

    private void OnDestroy()
    {
        if (skillOverlay != null)
            Destroy(skillOverlay.gameObject);
    }

    private bool IsAimingSkill => selectedSkill != null && player != null && !player.IsMoving() && !isUsingSkill;

    // Is the cell a legal place to cast the selected skill right now
    private bool CanCastSelectedSkillAt(Vector2Int cell, out bool inRange)
    {
        inRange = selectedSkill.IsInRange(player, cell);
        if (!inRange)
            return false;

        Character caster = player.GetComponent<Character>();
        Character targetAtCell = gridManager.GetCharacterAt(cell.x, cell.y);
        return selectedSkill.CanUseOn(caster, cell, targetAtCell, gridManager);
    }

    // Tints every cell in range of the selected skill, and the cells it would hit if cast at the hovered cell
    private void UpdateSkillPreview()
    {
        if (!IsAimingSkill || gridManager == null)
        {
            HideSkillPreview();
            return;
        }

        SkillPreviewState state = new SkillPreviewState
        {
            Skill = selectedSkill,
            CasterCell = player.GridPosition,
            HoverCell = currentGridPosition,
            HasHover = hasValidHoverPosition,
        };
        if (state.HasHover)
            state.HoverValid = CanCastSelectedSkillAt(currentGridPosition, out state.HoverInRange);

        if (hasSkillPreviewState && state.Equals(lastSkillPreviewState))
            return;

        hasSkillPreviewState = true;
        lastSkillPreviewState = state;

        if (skillOverlay == null)
            skillOverlay = TileOverlay.Create("Skill Preview Overlay", gridManager);

        bool support = selectedSkill.IsSupportSkill;
        skillOverlay.Clear();

        // Cells the skill can be aimed at
        for (int x = 0; x < gridManager.width; ++x)
        {
            for (int y = 0; y < gridManager.height; ++y)
            {
                Vector2Int cell = new Vector2Int(x, y);
                if (selectedSkill.IsInRange(player, cell))
                    skillOverlay.AddTile(cell, support ? supportRangeColor : offensiveRangeColor);
            }
        }

        // Cells the skill would hit from the hovered cell. Drawn over the range tint
        if (state.HasHover && state.HoverInRange)
        {
            Color areaColor = !state.HoverValid ? invalidAreaColor
                : support ? supportAreaColor
                : offensiveAreaColor;
            skillOverlay.AddTiles(
                selectedSkill.GetAffectedCells(state.CasterCell, currentGridPosition, gridManager), areaColor);
        }

        skillOverlay.Apply();
    }

    private void HideSkillPreview()
    {
        hasSkillPreviewState = false;
        if (skillOverlay != null)
            skillOverlay.Hide();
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
        if (Physics.Raycast(ray, out RaycastHit hit, 100f, lm))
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
            else if (!IsAimingSkill)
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

            // While aiming a skill, clicks cast instead of moving, so drop the movement preview
            // and color the cursor by whether the skill can be cast on this cell
            if (IsAimingSkill && gridManager.IsValidGridPosition(GridPosition.x, GridPosition.y))
            {
                ClearPathPreview();
                currentMovementRangeStatus = MovementRangeStatus.Unreachable;

                bool canCast = CanCastSelectedSkillAt(GridPosition, out _);
                Color castColor = selectedSkill.IsSupportSkill ? supportAreaColor : offensiveAreaColor;
                castColor.a = 1f;
                SetHightlightColor(canCast ? castColor : Color.red);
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

        if (!selectedSkill.CanUseOn(playerCharacter, currentGridPosition, targetCharacter, gridManager))
        {
            Debug.Log($"Can't use {selectedSkill.Name} there!");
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
