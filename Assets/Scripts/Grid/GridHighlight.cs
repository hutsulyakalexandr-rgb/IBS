using UnityEngine;
using UnityEngine.InputSystem;

public class GridHighlight : MonoBehaviour
{
    public GridManager gridManager;
    public Camera mainCamera;

    public GridPlayer player;

    private Vector2Int currentGridPosition;

    private void Update()
    {

        UpdateHighlight();

        if (Mouse.current.leftButton.wasPressedThisFrame)
            SelectTile();
    }

    private void UpdateHighlight()
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();

        Ray ray = mainCamera.ScreenPointToRay(mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            Vector2Int GridPosition = gridManager.WorldToGrid(hit.point);
            Vector3 worldPosition = gridManager.GridToWorld(GridPosition.x, GridPosition.y);
            transform.position = new Vector3(worldPosition.x, 0.02f, worldPosition.z);

            // Checks whatever position is inside grid or not
            if (!gridManager.IsValidGridPosition(GridPosition.x, GridPosition.y)) // If position is outside grid
                SetHightlightColor(Color.red);
            else if (!gridManager.IsWalkable(GridPosition.x, GridPosition.y))       // If position is blocked
                SetHightlightColor(Color.red);
            else
                SetHightlightColor(Color.green);

            currentGridPosition = GridPosition;
        }
    }

    // What happens when you select the tile
    private void SelectTile()
    {
        // Check whatever player is still moving or selected destination out of grid bounds
        if (player == null || player.IsMoving())
            return;
        if (!gridManager.IsValidGridPosition(currentGridPosition.x, currentGridPosition.y))
            return;

        // Look for a character occupying the selected tile
        GridPlayer[] characters = FindObjectsByType<GridPlayer>();

        foreach (GridPlayer target in characters)
        {
            if (target == player)
                continue;
            if (target.gridX != currentGridPosition.x || target.gridY != currentGridPosition.y)
                continue;

            Character targetCharacter = target.GetComponent<Character>();
            Character playerCharacter = player.GetComponent<Character>();

            if (targetCharacter == null || playerCharacter == null)
                return;

            // Only attacks enemies.
            if (targetCharacter.Team == playerCharacter.Team)
                return;

            SkillDefinition attackSkill = playerCharacter.baseSkills[0];

            if (attackSkill == null)
            {
                Debug.LogWarning("No skill assigned to the first base skill slot!");
                return;
            }

            if (!IsInAttackRange(target, attackSkill.Range))
            {
                Debug.Log("Target is out of range!");
                return;
            }

            // Spend an action point before dealing damage.
            if (!player.SpendActionPoint())
            {
                Debug.Log("No action points remaining!");
                return;
            }

            int damage = Random.Range(attackSkill.DamageMin, attackSkill.DamageMax + 1);
            bool isCritical = Random.value < attackSkill.CriticalChance;

            if (isCritical)
                damage = Mathf.RoundToInt(damage * attackSkill.CriticalMult);

            targetCharacter.TakeDamage(damage);
            Debug.Log("Used " + attackSkill.Name + " on " + targetCharacter.Name + " for " + damage + " damage." + (isCritical ? " Critical hit!" : ""));
            return;
        }

        // If no character occupies this tile, then attemps movement.
        if (!gridManager.IsWalkable(currentGridPosition.x, currentGridPosition.y))
            return;

        player.MoveToGridPosition(currentGridPosition);
    }

    private void SetHightlightColor(Color color)
    {
        Renderer renderer = GetComponent<Renderer>();
        renderer.material.color = color;
    }

    private bool IsInAttackRange(GridPlayer target, int range)
    {
        int dx = Mathf.Abs(target.gridX - player.gridX);
        int dy = Mathf.Abs(target.gridY - player.gridY);

        // Diagonal movement counst as one tile.
        return Mathf.Max(dx, dy) <= range && (dx != 0 || dy != 0);
    }
}
