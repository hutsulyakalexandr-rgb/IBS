using System.Collections;
using UnityEngine;

// Teleports the caster to the cell behind the target (relative to where the caster was standing),
// then attacks like DamageEffect. Falls back to the closest free cell around the target, and if
// the target is completely surrounded the caster attacks from where they are if close enough
public class BlinkStrikeEffect : DamageEffect
{
    [SerializeField]
    private float blinkPause = 0.15f;

    public override IEnumerator Run(SkillContext context)
    {
        GridPlayer casterGridPlayer = context.Caster.GetComponent<GridPlayer>();

        if (TryFindLandingCell(context, casterGridPlayer.GridPosition, out Vector2Int landing))
        {
            casterGridPlayer.Teleport(landing);
            yield return new WaitForSeconds(blinkPause);
        }
        else if (SkillArea.ChebyshevDistance(casterGridPlayer.GridPosition, context.TargetCell) > 1)
        {
            Debug.Log($"[{context.Caster.Name}]: Nowhere to blink to around the target!");
            yield break;
        }

        yield return base.Run(context);
    }

    private static bool TryFindLandingCell(SkillContext context, Vector2Int casterCell, out Vector2Int landing)
    {
        Vector2Int target = context.TargetCell;
        Vector2Int behind = SkillArea.GetDirection(casterCell, target);
        Vector2Int behindCell = target + behind;

        landing = casterCell;
        float bestScore = float.MaxValue;
        bool found = false;

        // Score every free neighbour of the target by how far it is from "directly behind"
        for (int dx = -1; dx <= 1; ++dx)
        {
            for (int dy = -1; dy <= 1; ++dy)
            {
                Vector2Int cell = target + new Vector2Int(dx, dy);

                if (cell == target)
                    continue;
                if (!context.GridManager.IsWalkable(cell.x, cell.y))
                    continue;
                if (context.GridManager.IsOccupied(cell.x, cell.y, context.Caster))
                    continue;

                float score = Vector2Int.Distance(cell, behindCell);

                if (score < bestScore)
                {
                    bestScore = score;
                    landing = cell;
                    found = true;
                }
            }
        }

        return found;
    }
}
