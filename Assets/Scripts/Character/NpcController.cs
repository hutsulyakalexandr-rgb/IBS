
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NpcController : MonoBehaviour, ITurnActor
{
    private Character self;
    private TurnManager turnManager;
    private GridPlayer gridPlayer;

    // NPCs currently always use their first base skill
    private SkillDefinition AttackSkill =>
        self != null && self.baseSkills != null && self.baseSkills.Length > 0 ? self.baseSkills[0] : null;

    private void Awake()
    {
        self = GetComponent<Character>();
        gridPlayer = GetComponent<GridPlayer>();
        turnManager = FindAnyObjectByType<TurnManager>();
    }

    public void BeginTurn(Character character)
    {
        self = character;

        if (turnManager == null)
            turnManager = FindAnyObjectByType<TurnManager>();

        if (gridPlayer == null)
            gridPlayer = GetComponent<GridPlayer>();

        StartCoroutine(Think());
    }

    public virtual IEnumerator Think()
    {
        float startTime = Time.time;
        Debug.Log("[NpcController]: My turn!");

        if (gridPlayer == null || gridPlayer.gridManager == null)
        {
            Debug.LogWarning("[NpcController]: Missing GridPlayer or GridManager.");
            EndMyTurn();
            yield break;
        }

        if (turnManager == null || self == null)
        {
            Debug.LogWarning("[NpcController]: Missing TurnManager or Character.");
            yield break;
        }

        // Refill movement points at the start of the NPC's turn.
        gridPlayer.ResetMovementPoints();

        // A short pause before the NPC acts.
        yield return new WaitForSeconds(0.25f);

        Character target = FindNearestPlayer();

        if (target == null)
        {
            Debug.Log("[NpcController]: No player found.");
            EndMyTurn();
            yield break;
        }

        GridPlayer targetGridPlayer = target.GetComponent<GridPlayer>();

        if (targetGridPlayer == null)
        {
            Debug.LogWarning("[NpcController]: Player has no GridPlayer.");
            EndMyTurn();
            yield break;
        }

        if (AttackSkill != null && AttackSkill.IsInRange(gridPlayer, targetGridPlayer.GridPosition))
        {
            yield return AttackTarget(target);
            EndMyTurn();
            yield break;
        }

        Vector2Int start = new Vector2Int(
            gridPlayer.gridX,
            gridPlayer.gridY
        );

        Vector2Int targetPosition = new Vector2Int(
            targetGridPlayer.gridX,
            targetGridPlayer.gridY
        );

        Pathfinder pathfinder = new Pathfinder(gridPlayer.gridManager);

        // Check the eight tiles surrounding the player.
        Vector2Int[] directions =
        {
            new Vector2Int( 1,  0),
            new Vector2Int(-1,  0),
            new Vector2Int( 0,  1),
            new Vector2Int( 0, -1),
            new Vector2Int( 1,  1),
            new Vector2Int( 1, -1),
            new Vector2Int(-1,  1),
            new Vector2Int(-1, -1)
        };

        List<Vector2Int> bestPath = null;
        Vector2Int bestDestination = start;
        int shortestPathLength = int.MaxValue;

        foreach (Vector2Int direction in directions)
        {
            Vector2Int candidate = targetPosition + direction;

            if (!gridPlayer.gridManager.IsWalkable(
                    candidate.x, candidate.y))
            {
                continue;
            }

            if (gridPlayer.gridManager.IsOccupied(
                    candidate.x, candidate.y, self))
            {
                continue;
            }

            // If already adjacent, no movement is needed.
            if (candidate == start)
            {
                bestPath = new List<Vector2Int>();
                bestDestination = start;
                shortestPathLength = 0;
                break;
            }

            List<Vector2Int> candidatePath =
                pathfinder.FindPath(start, candidate, self);

            // An empty path means this destination is unreachable.
            if (candidatePath.Count == 0)
                continue;

            if (candidatePath.Count < shortestPathLength)
            {
                shortestPathLength = candidatePath.Count;
                bestPath = candidatePath;
                bestDestination = candidate;
            }
        }

        if (bestPath == null)
        {
            Debug.Log("[NpcController]: No reachable tile near player.");
            EndMyTurn();
            yield break;
        }

        // Move only as far as this turn's movement points allow.
        if (bestPath.Count > 0 && gridPlayer.MovementPoints > 0)
        {
            int steps = Mathf.Min(
                bestPath.Count,
                gridPlayer.MovementPoints
            );

            Vector2Int moveDestination = bestPath[steps - 1];

            Debug.Log(
                $"[NpcController]: Moving toward {bestDestination}, " +
                $"stopping at {moveDestination}."
            );

            gridPlayer.MoveToGridPosition(moveDestination);

            // Wait until the GridPlayer finishes its movement.
            while (gridPlayer.IsMoving())
                yield return null;

            yield return AttackTarget(target);
        }
        else
        {
            Debug.Log("[NpcController]: Already near the player or unable to move.");
        }

        // Each AI turn should have a fake wait to give the UI time to update
        float endTime = Time.time;
        float elapsed = endTime - startTime;
        float diff = 1.5f - elapsed;
        if (diff > 0)
        {
            yield return new WaitForSeconds(diff);
        }


        EndMyTurn();
    }

    private Character FindNearestPlayer()
    {
        Character nearest = null;
        float shortestDistance = float.MaxValue;

        Character[] characters = FindObjectsByType<Character>();

        foreach (Character character in characters)
        {
            if (character.Team != Team.Player || character.IsDefeated)
                continue;

            GridPlayer otherGridPlayer =
                character.GetComponent<GridPlayer>();

            if (otherGridPlayer == null)
                continue;

            float distance = Vector2Int.Distance(
                new Vector2Int(gridPlayer.gridX, gridPlayer.gridY),
                new Vector2Int(
                    otherGridPlayer.gridX,
                    otherGridPlayer.gridY
                )
            );

            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                nearest = character;
            }
        }

        return nearest;
    }

    private void EndMyTurn()
    {
        if (turnManager != null && self != null)
            turnManager.EndTurn(self, false);
    }

    // Uses the attack skill on the target if possible and waits for it to finish
    private IEnumerator AttackTarget(Character target)
    {
        SkillDefinition skill = AttackSkill;

        if (skill == null)
        {
            Debug.LogWarning($"[NpcController]: {self.Name} has no attack skill assigned!");
            yield break;
        }
        // Area skills are centered on the target's cell
        Vector2Int targetCell = target.GetComponent<GridPlayer>().GridPosition;

        if (!skill.CanUseOn(self, targetCell, target, gridPlayer.gridManager))
            yield break;

        if (!skill.IsInRange(gridPlayer, targetCell))
            yield break;
        if (!gridPlayer.SpendActionPoint())
        {
            Debug.Log("[NpcController]: No action points remaining!");
            yield break;
        }

        yield return skill.Use(self, targetCell, target);
    }
}
