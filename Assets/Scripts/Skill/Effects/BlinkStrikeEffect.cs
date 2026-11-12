using System.Collections;
using UnityEngine;

// Teleports the caster to the cell directly behind the target (based on the way the target is facing),
// then attacks like DamageEffect. The skill can't be used if that cell is obstructed or occupied
public class BlinkStrikeEffect : DamageEffect
{
    [SerializeField]
    private float blinkPause = 0.15f;

    public override bool CanUse(SkillDefinition skill, Character caster, Vector2Int targetCell, Character target,
        GridManager gridManager)
    {
        if (caster == null || target == null)
            return false;

        return IsLandingCellFree(gridManager, caster, GetLandingCell(target, targetCell));
    }

    public override IEnumerator Run(SkillContext context)
    {
        GridPlayer casterGridPlayer = context.Caster.GetComponent<GridPlayer>();

        // CanUse was checked before casting, but bail out rather than land somewhere invalid
        if (context.Target == null)
        {
            Debug.Log($"[{context.Caster.Name}]: Blink Strike needs a target!");
            yield break;
        }

        Vector2Int landing = GetLandingCell(context.Target, context.TargetCell);

        if (!IsLandingCellFree(context.GridManager, context.Caster, landing) || !casterGridPlayer.Teleport(landing))
        {
            Debug.Log($"[{context.Caster.Name}]: The cell behind the target is blocked!");
            yield break;
        }

        yield return new WaitForSeconds(blinkPause);
        yield return base.Run(context);
    }

    // The cell behind the target: its backward vector on the XZ plane, snapped to the nearest of the 8 grid directions
    public static Vector2Int GetLandingCell(Character target, Vector2Int targetCell)
    {
        Vector3 back = -target.transform.forward;
        return targetCell + SkillArea.SnapToGridDirection(new Vector2(back.x, back.z));
    }

    private static bool IsLandingCellFree(GridManager gridManager, Character caster, Vector2Int cell)
    {
        return gridManager != null
            && gridManager.IsWalkable(cell.x, cell.y)
            && !gridManager.IsOccupied(cell.x, cell.y, caster);
    }
}
