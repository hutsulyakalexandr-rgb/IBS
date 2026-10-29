
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NpcController : MonoBehaviour, ITurnActor
{
    private Character self;
    private TurnManager turnManager;
    private GridPlayer gridPlayer;
    [SerializeField] private SkillDefinition attackSkill;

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

        if (IsAdjacentTo(targetGridPlayer))
        {
            AttackTarget(target);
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

            if (IsAdjacentTo(targetGridPlayer) && gridPlayer.ActionPoints > 0)
                AttackTarget(target);
        }
        else
        {
            Debug.Log("[NpcController]: Already near the player or unable to move.");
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

    private void AttackTarget(Character target)
    {
        if (target == null || target.IsDefeated)
            return;
        if (attackSkill == null)
        {
            Debug.LogWarning($"[NpcController]: {self.Name} has no attack skill assigned!");
            return;
        }

        // Check the skill's range, including diagonal distance.
        int dx = Mathf.Abs(gridPlayer.gridX - target.GetComponent<GridPlayer>().gridX);
        int dy = Mathf.Abs(gridPlayer.gridY - target.GetComponent<GridPlayer>().gridY);

        if (Mathf.Max(dx, dy) > attackSkill.Range)
            return;
        if (!gridPlayer.SpendActionPoint())
        {
            Debug.Log("[NpcController]: No action points remaining!");
            return;
        }

        Vector3 lookPos = target.transform.position;
        lookPos.y = 0;
        self.transform.LookAt(lookPos);
        self.DoAttack();

        // Random damage between the minimum and maximum, inclusive.
        int damage = Random.Range(attackSkill.DamageMin, attackSkill.DamageMax + 1);

        // Check whether the attack is a critical hit.
        bool isCritical = Random.value < Mathf.Clamp01(attackSkill.CriticalChance);

        if (isCritical)
            damage = Mathf.RoundToInt(damage * attackSkill.CriticalMult);

        target.TakeDamage(damage, self);

        string criticalText = isCritical ? " CRITICAL!" : "";

        Debug.Log($"[{self.Name}]: Used {attackSkill.Name} on " + $"{target.Name} for {damage} damage.{criticalText}");
        Debug.Log($"[NpcController]: Action points remaining: " + $"{gridPlayer.ActionPoints}");
    }

    private bool IsAdjacentTo(GridPlayer target)
    {
        int dx = Mathf.Abs(gridPlayer.gridX - target.gridX);
        int dy = Mathf.Abs(gridPlayer.gridY - target.gridY);

        return dx <= 1 && dy <= 1 && (dx != 0 || dy != 0);
    }
}
