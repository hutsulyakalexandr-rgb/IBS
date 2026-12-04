
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum NpcTactic
{
    Melee,
    Archer,
    Hexer,
    Wizard,
    Boss
}

public class NpcController : MonoBehaviour, ITurnActor
{
    [SerializeField] private NpcTactic tactic = NpcTactic.Melee;
    private const float TelegraphTileHeight = 0.065f;
    private static readonly Color WizardTelegraphColor = new Color(1f, 0.12f, 0.08f, 0.78f);

    protected Character self;
    protected TurnManager turnManager;
    protected GridPlayer gridPlayer;
    private List<Vector2Int> pendingWizardCells;
    private Vector2Int pendingWizardAimCell;
    private SkillDefinition pendingWizardSkill;
    private TileOverlay wizardTelegraphOverlay;

    public bool IsBoss => tactic == NpcTactic.Boss;

    // Direct attacks use the first skill; tactical behaviors may use other slots too.
    protected SkillDefinition AttackSkill =>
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

        if ((tactic == NpcTactic.Wizard || tactic == NpcTactic.Boss) && pendingWizardCells != null)
        {
            yield return ResolvePendingWizardArc();
            if (self.IsDefeated)
            {
                EndMyTurn();
                yield break;
            }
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

        if (tactic == NpcTactic.Archer)
        {
            yield return ThinkAsArcher(startTime, target);
            yield break;
        }

        if (tactic == NpcTactic.Hexer)
        {
            yield return ThinkAsHexer(startTime, target);
            yield break;
        }

        if (tactic == NpcTactic.Wizard)
        {
            yield return ThinkAsWizard(startTime);
            yield break;
        }

        if (tactic == NpcTactic.Boss)
        {
            yield return ThinkAsBoss(startTime);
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

    private IEnumerator ThinkAsArcher(float startTime, Character target)
    {
        if (AttackSkill == null)
        {
            Debug.LogWarning($"[NpcController]: {self.Name} has no ranged attack assigned.");
            EndMyTurn();
            yield break;
        }

        if (FindBestRangedPosition(target, AttackSkill, true, out List<Vector2Int> path, out Vector2Int destination))
        {
            yield return MoveAlongPath(path, destination);
        }

        GridPlayer targetGrid = target.GetComponent<GridPlayer>();
        if (targetGrid != null && AttackSkill.IsInRange(gridPlayer, targetGrid.GridPosition))
            yield return AttackTarget(target);

        yield return FinishTacticalTurn(startTime);
    }

    private IEnumerator ThinkAsHexer(float startTime, Character nearestPlayer)
    {
        SkillDefinition hexSkill = self.baseSkills != null && self.baseSkills.Length > 1
            ? self.baseSkills[1]
            : null;
        Character target = hexSkill != null ? FindHighestThreatPlayer(hexSkill.AppliedStatus) : nearestPlayer;
        if (target == null)
        {
            EndMyTurn();
            yield break;
        }

        GridPlayer targetGrid = target.GetComponent<GridPlayer>();
        bool targetAlreadyHexed = hexSkill != null && HasStatus(target, hexSkill.AppliedStatus);

        if (hexSkill != null && !targetAlreadyHexed)
        {
            if (!hexSkill.IsInRange(gridPlayer, targetGrid.GridPosition) &&
                FindBestRangedPosition(target, hexSkill, false, out List<Vector2Int> path, out Vector2Int destination))
            {
                yield return MoveAlongPath(path, destination);
            }

            if (hexSkill.IsInRange(gridPlayer, targetGrid.GridPosition))
            {
                yield return AttackTarget(target, hexSkill);
                yield return FinishTacticalTurn(startTime);
                yield break;
            }
        }

        // If every player is already weakened, punish one who comes within melee reach.
        if (AttackSkill != null && AttackSkill.IsInRange(gridPlayer, targetGrid.GridPosition))
            yield return AttackTarget(target);

        yield return FinishTacticalTurn(startTime);
    }

    private IEnumerator ThinkAsWizard(float startTime)
    {
        if (AttackSkill == null)
        {
            Debug.LogWarning($"[NpcController]: {self.Name} has no wizard attack assigned.");
            EndMyTurn();
            yield break;
        }

        if (FindBestWizardPosition(AttackSkill, out List<Vector2Int> path, out Vector2Int destination,
                out Vector2Int aimCell, out _, out _))
            yield return MoveAlongPath(path, destination);

        Character targetAtAim = gridPlayer.gridManager.GetCharacterAt(aimCell.x, aimCell.y);
        if (AttackSkill.IsInRange(gridPlayer, aimCell) &&
            AttackSkill.CanUseOn(self, aimCell, targetAtAim, gridPlayer.gridManager) &&
            gridPlayer.SpendActionPoint())
        {
            BeginWizardTelegraph(AttackSkill, aimCell, AttackSkill.GetAffectedCells(
                gridPlayer.GridPosition, aimCell, gridPlayer.gridManager));
            Debug.Log($"[{self.Name}]: Charged {AttackSkill.Name}; the marked line will erupt on the Wizard's next turn.");
        }

        yield return FinishTacticalTurn(startTime);
    }

    private IEnumerator ThinkAsBoss(float startTime)
    {
        SkillDefinition smashSkill = AttackSkill;
        SkillDefinition queenArcSkill = self.baseSkills != null && self.baseSkills.Length > 1
            ? self.baseSkills[1]
            : null;
        Character nearestPlayer = FindNearestPlayer();
        if (nearestPlayer == null)
        {
            EndMyTurn();
            yield break;
        }

        List<Vector2Int> smashPath = null;
        Vector2Int smashDestination = gridPlayer.GridPosition;
        Vector2Int smashAimCell = gridPlayer.GridPosition;
        int smashPlayerHits = 0;
        bool canSmash = smashSkill != null && FindBestBossSmashPosition(smashSkill,
            out smashPath, out smashDestination, out smashAimCell, out smashPlayerHits);

        List<Vector2Int> arcPath = null;
        Vector2Int arcDestination = gridPlayer.GridPosition;
        Vector2Int arcAimCell = gridPlayer.GridPosition;
        int arcPlayerHits = 0;
        int arcFriendlyHits = int.MaxValue;
        bool canUseQueenArc = queenArcSkill != null && FindBestWizardPosition(queenArcSkill,
            out arcPath, out arcDestination, out arcAimCell, out arcPlayerHits, out arcFriendlyHits);

        // The delayed arc is worth the warning it gives the players when it can
        // threaten a group without catching the boss's own team in the line.
        bool useQueenArc = canUseQueenArc &&
            ((!canSmash && arcPlayerHits > arcFriendlyHits) ||
             (arcFriendlyHits == 0 && arcPlayerHits >= 2 && arcPlayerHits > smashPlayerHits));

        if (useQueenArc)
        {
            yield return MoveAlongPath(arcPath, arcDestination);

            Character targetAtAim = gridPlayer.gridManager.GetCharacterAt(arcAimCell.x, arcAimCell.y);
            if (queenArcSkill.IsInRange(gridPlayer, arcAimCell) &&
                queenArcSkill.CanUseOn(self, arcAimCell, targetAtAim, gridPlayer.gridManager) &&
                gridPlayer.SpendActionPoint())
            {
                BeginWizardTelegraph(queenArcSkill, arcAimCell, queenArcSkill.GetAffectedCells(
                    gridPlayer.GridPosition, arcAimCell, gridPlayer.gridManager));
                Debug.Log($"[{self.Name}]: Charged {queenArcSkill.Name}; the marked line will erupt on the Boss's next turn.");
            }
        }
        else if (canSmash)
        {
            yield return MoveAlongPath(smashPath, smashDestination);
            Character target = gridPlayer.gridManager.GetCharacterAt(smashAimCell.x, smashAimCell.y);
            if (target != null)
                yield return AttackTarget(target, smashSkill);
        }
        else
        {
            if (FindBestBossApproach(nearestPlayer, out List<Vector2Int> approachPath, out Vector2Int approachDestination))
                yield return MoveAlongPath(approachPath, approachDestination);

            GridPlayer targetGrid = nearestPlayer.GetComponent<GridPlayer>();
            if (smashSkill != null && targetGrid != null && smashSkill.IsInRange(gridPlayer, targetGrid.GridPosition))
                yield return AttackTarget(nearestPlayer, smashSkill);
        }

        yield return FinishTacticalTurn(startTime);
    }

    private bool FindBestBossSmashPosition(SkillDefinition skill, out List<Vector2Int> bestPath,
        out Vector2Int bestDestination, out Vector2Int bestAimCell, out int bestPlayerHits)
    {
        bestPath = null;
        bestDestination = gridPlayer.GridPosition;
        bestAimCell = gridPlayer.GridPosition;
        bestPlayerHits = 0;
        if (gridPlayer.gridManager == null)
            return false;

        Character[] players = FindObjectsByType<Character>()
            .Where(character => character.Team == Team.Player && !character.IsDefeated)
            .ToArray();
        Vector2Int start = gridPlayer.GridPosition;
        Pathfinder pathfinder = new Pathfinder(gridPlayer.gridManager);
        int bestPathLength = int.MaxValue;
        int minimumRange = skill.Range > 1 && skill.Targeting == SkillTargeting.Enemy ? 2 : 1;

        for (int x = 0; x < gridPlayer.gridManager.width; x++)
        {
            for (int y = 0; y < gridPlayer.gridManager.height; y++)
            {
                Vector2Int candidate = new Vector2Int(x, y);
                if (!gridPlayer.gridManager.IsWalkable(x, y) ||
                    gridPlayer.gridManager.IsOccupied(x, y, self))
                    continue;

                List<Vector2Int> candidatePath = candidate == start
                    ? new List<Vector2Int>()
                    : pathfinder.FindPath(start, candidate, self);
                if ((candidate != start && candidatePath.Count == 0) ||
                    candidatePath.Count > gridPlayer.MovementPoints)
                    continue;

                foreach (Character player in players)
                {
                    GridPlayer playerGrid = player.GetComponent<GridPlayer>();
                    if (playerGrid == null)
                        continue;

                    Vector2Int targetCell = playerGrid.GridPosition;
                    int distance = SkillArea.ChebyshevDistance(candidate, targetCell);
                    if (distance < minimumRange || (!skill.UnlimitedRange && distance > skill.Range))
                        continue;
                    if (!skill.CanUseOn(self, targetCell, player, gridPlayer.gridManager))
                        continue;

                    List<Vector2Int> affectedCells = skill.GetAffectedCells(candidate, targetCell, gridPlayer.gridManager);
                    int hits = players.Count(other =>
                    {
                        GridPlayer otherGrid = other.GetComponent<GridPlayer>();
                        return otherGrid != null && affectedCells.Contains(otherGrid.GridPosition);
                    });

                    bool isBetter = hits > bestPlayerHits ||
                        (hits == bestPlayerHits && hits > 0 && candidatePath.Count < bestPathLength);
                    if (!isBetter)
                        continue;

                    bestPath = candidatePath;
                    bestDestination = candidate;
                    bestAimCell = targetCell;
                    bestPlayerHits = hits;
                    bestPathLength = candidatePath.Count;
                }
            }
        }

        return bestPath != null && bestPlayerHits > 0;
    }

    private bool FindBestBossApproach(Character target, out List<Vector2Int> bestPath, out Vector2Int bestDestination)
    {
        bestPath = null;
        bestDestination = gridPlayer.GridPosition;
        GridPlayer targetGrid = target != null ? target.GetComponent<GridPlayer>() : null;
        if (targetGrid == null || gridPlayer.gridManager == null)
            return false;

        Vector2Int start = gridPlayer.GridPosition;
        Pathfinder pathfinder = new Pathfinder(gridPlayer.gridManager);
        int bestDistance = int.MaxValue;
        int bestPathLength = int.MaxValue;

        for (int x = 0; x < gridPlayer.gridManager.width; x++)
        {
            for (int y = 0; y < gridPlayer.gridManager.height; y++)
            {
                Vector2Int candidate = new Vector2Int(x, y);
                if (!gridPlayer.gridManager.IsWalkable(x, y) ||
                    gridPlayer.gridManager.IsOccupied(x, y, self))
                    continue;

                List<Vector2Int> candidatePath = candidate == start
                    ? new List<Vector2Int>()
                    : pathfinder.FindPath(start, candidate, self);
                if ((candidate != start && candidatePath.Count == 0) ||
                    candidatePath.Count > gridPlayer.MovementPoints)
                    continue;

                int distance = SkillArea.ChebyshevDistance(candidate, targetGrid.GridPosition);
                if (distance == 0)
                    continue;

                if (distance < bestDistance || (distance == bestDistance && candidatePath.Count < bestPathLength))
                {
                    bestDistance = distance;
                    bestPathLength = candidatePath.Count;
                    bestPath = candidatePath;
                    bestDestination = candidate;
                }
            }
        }

        return bestPath != null;
    }

    private bool FindBestWizardPosition(SkillDefinition skill, out List<Vector2Int> bestPath,
        out Vector2Int bestDestination, out Vector2Int bestAimCell,
        out int bestPlayerHits, out int bestFriendlyHits)
    {
        bestPath = null;
        bestDestination = gridPlayer.GridPosition;
        bestAimCell = gridPlayer.GridPosition;
        bestPlayerHits = 0;
        bestFriendlyHits = 0;
        if (gridPlayer.gridManager == null)
            return false;

        Vector2Int start = gridPlayer.GridPosition;
        Pathfinder pathfinder = new Pathfinder(gridPlayer.gridManager);
        int lowestFriendlyHits = int.MaxValue;
        int highestPlayerHits = -1;
        int bestPathLength = int.MaxValue;

        for (int x = 0; x < gridPlayer.gridManager.width; x++)
        {
            for (int y = 0; y < gridPlayer.gridManager.height; y++)
            {
                Vector2Int candidate = new Vector2Int(x, y);
                if (!gridPlayer.gridManager.IsWalkable(x, y) ||
                    gridPlayer.gridManager.IsOccupied(x, y, self))
                    continue;

                List<Vector2Int> candidatePath = candidate == start
                    ? new List<Vector2Int>()
                    : pathfinder.FindPath(start, candidate, self);
                if (candidate != start && candidatePath.Count == 0)
                    continue;
                if (candidatePath.Count > gridPlayer.MovementPoints)
                    continue;

                if (!FindBestQueenAim(skill, candidate, out Vector2Int candidateAim,
                        out int playerHits, out int friendlyHits))
                    continue;

                bool isBetter = friendlyHits < lowestFriendlyHits ||
                    (friendlyHits == lowestFriendlyHits && playerHits > highestPlayerHits) ||
                    (friendlyHits == lowestFriendlyHits && playerHits == highestPlayerHits && candidatePath.Count < bestPathLength);
                if (!isBetter)
                    continue;

                lowestFriendlyHits = friendlyHits;
                highestPlayerHits = playerHits;
                bestFriendlyHits = friendlyHits;
                bestPlayerHits = playerHits;
                bestPathLength = candidatePath.Count;
                bestPath = candidatePath;
                bestDestination = candidate;
                bestAimCell = candidateAim;
            }
        }

        return bestPath != null;
    }

    private bool FindBestQueenAim(SkillDefinition skill, Vector2Int origin, out Vector2Int aimCell,
        out int playerHits, out int friendlyHits)
    {
        aimCell = origin;
        playerHits = 0;
        friendlyHits = 0;
        HashSet<Vector2Int> checkedDirections = new HashSet<Vector2Int>();
        Character[] players = FindObjectsByType<Character>()
            .Where(character => character.Team == Team.Player && !character.IsDefeated)
            .OrderBy(character => character.GetComponent<GridPlayer>() != null
                ? SkillArea.ChebyshevDistance(origin, character.GetComponent<GridPlayer>().GridPosition)
                : int.MaxValue)
            .ToArray();

        foreach (Character player in players)
        {
            GridPlayer playerGrid = player.GetComponent<GridPlayer>();
            if (playerGrid == null)
                continue;

            Vector2Int target = playerGrid.GridPosition;
            int dx = Mathf.Abs(target.x - origin.x);
            int dy = Mathf.Abs(target.y - origin.y);
            int distance = Mathf.Max(dx, dy);
            bool aligned = dx == 0 || dy == 0 || dx == dy;
            if (!aligned || distance < 2)
                continue;

            Vector2Int direction = new Vector2Int(
                target.x == origin.x ? 0 : (target.x > origin.x ? 1 : -1),
                target.y == origin.y ? 0 : (target.y > origin.y ? 1 : -1));
            if (!checkedDirections.Add(direction))
                continue;

            int currentPlayerHits = 0;
            int currentFriendlyHits = 0;
            foreach (Vector2Int cell in skill.GetAffectedCells(origin, target, gridPlayer.gridManager))
            {
                Character occupant = gridPlayer.gridManager.GetCharacterAt(cell.x, cell.y);
                if (occupant == null || occupant.IsDefeated)
                    continue;

                if (occupant.Team == Team.Player)
                    currentPlayerHits++;
                else if (occupant.Team == self.Team)
                    currentFriendlyHits++;
            }

            if (currentFriendlyHits < friendlyHits ||
                (currentFriendlyHits == friendlyHits && currentPlayerHits <= playerHits))
                continue;

            aimCell = target;
            playerHits = currentPlayerHits;
            friendlyHits = currentFriendlyHits;
        }

        return playerHits > 0;
    }

    private void BeginWizardTelegraph(SkillDefinition skill, Vector2Int aimCell, List<Vector2Int> cells)
    {
        ClearPendingTelegraph();
        pendingWizardSkill = skill;
        pendingWizardAimCell = aimCell;
        pendingWizardCells = new List<Vector2Int>(cells);
        wizardTelegraphOverlay = TileOverlay.Create("Wizard Attack Telegraph", gridPlayer.gridManager);
        wizardTelegraphOverlay.heightOffset = TelegraphTileHeight;
        wizardTelegraphOverlay.AddTiles(pendingWizardCells, WizardTelegraphColor);
        wizardTelegraphOverlay.Apply();
    }

    private IEnumerator ResolvePendingWizardArc()
    {
        List<Vector2Int> cells = pendingWizardCells;
        Vector2Int aimCell = pendingWizardAimCell;
        SkillDefinition skill = pendingWizardSkill;
        ClearPendingTelegraph();

        if (skill == null || cells == null || cells.Count == 0 || gridPlayer.gridManager == null)
            yield break;

        DamageEffect damageEffect = gameObject.AddComponent<DamageEffect>();
        SkillContext context = new SkillContext(
            skill,
            self,
            aimCell,
            gridPlayer.gridManager.GetCharacterAt(aimCell.x, aimCell.y),
            cells,
            gridPlayer.gridManager);
        yield return damageEffect.Run(context);
        Destroy(damageEffect);
    }

    private void ClearPendingTelegraph()
    {
        pendingWizardCells = null;
        pendingWizardSkill = null;
        if (wizardTelegraphOverlay != null)
            Destroy(wizardTelegraphOverlay.gameObject);
        wizardTelegraphOverlay = null;
    }

    private void OnDisable()
    {
        ClearPendingTelegraph();
    }

    private bool FindBestRangedPosition(Character target, SkillDefinition skill, bool preferCover,
        out List<Vector2Int> bestPath, out Vector2Int bestDestination)
    {
        bestPath = null;
        bestDestination = gridPlayer.GridPosition;
        GridPlayer targetGrid = target != null ? target.GetComponent<GridPlayer>() : null;
        if (targetGrid == null || gridPlayer.gridManager == null)
            return false;

        Vector2Int start = gridPlayer.GridPosition;
        Pathfinder pathfinder = new Pathfinder(gridPlayer.gridManager);
        bool bestHasCover = false;
        int bestDistance = -1;
        int bestPathLength = int.MaxValue;
        int minimumRange = skill.Targeting == SkillTargeting.Enemy && skill.Range > 1 ? 2 : 1;

        for (int x = 0; x < gridPlayer.gridManager.width; x++)
        {
            for (int y = 0; y < gridPlayer.gridManager.height; y++)
            {
                Vector2Int candidate = new Vector2Int(x, y);
                int distance = Mathf.Max(Mathf.Abs(x - targetGrid.gridX), Mathf.Abs(y - targetGrid.gridY));
                if (distance < minimumRange || distance > skill.Range ||
                    !gridPlayer.gridManager.IsWalkable(x, y) ||
                    gridPlayer.gridManager.IsOccupied(x, y, self))
                    continue;

                List<Vector2Int> candidatePath = candidate == start
                    ? new List<Vector2Int>()
                    : pathfinder.FindPath(start, candidate, self);
                if (candidate != start && candidatePath.Count == 0)
                    continue;
                if (candidatePath.Count > gridPlayer.MovementPoints)
                    continue;

                bool hasCover = preferCover && IsBehindAlly(candidate, targetGrid.GridPosition, distance);
                bool isBetter = (preferCover && hasCover != bestHasCover && hasCover) ||
                    (hasCover == bestHasCover && distance > bestDistance) ||
                    (hasCover == bestHasCover && distance == bestDistance && candidatePath.Count < bestPathLength);
                if (!isBetter)
                    continue;

                bestHasCover = hasCover;
                bestDistance = distance;
                bestPathLength = candidatePath.Count;
                bestPath = candidatePath;
                bestDestination = candidate;
            }
        }

        return bestPath != null;
    }

    private bool IsBehindAlly(Vector2Int candidate, Vector2Int targetCell, int candidateDistance)
    {
        foreach (Character ally in FindObjectsByType<Character>())
        {
            if (ally == self || ally.IsDefeated || ally.Team != self.Team)
                continue;

            GridPlayer allyGrid = ally.GetComponent<GridPlayer>();
            if (allyGrid == null)
                continue;

            Vector2Int allyCell = allyGrid.GridPosition;
            int allyDistance = Mathf.Max(Mathf.Abs(allyCell.x - targetCell.x), Mathf.Abs(allyCell.y - targetCell.y));
            int fromCandidate = Mathf.Max(Mathf.Abs(allyCell.x - candidate.x), Mathf.Abs(allyCell.y - candidate.y));
            Vector2Int targetToCandidate = candidate - targetCell;
            Vector2Int targetToAlly = allyCell - targetCell;
            int dot = targetToCandidate.x * targetToAlly.x + targetToCandidate.y * targetToAlly.y;
            int cross = targetToCandidate.x * targetToAlly.y - targetToCandidate.y * targetToAlly.x;

            if (allyDistance < candidateDistance && fromCandidate == 1 && dot > 0 && cross == 0)
                return true;
        }

        return false;
    }

    private Character FindHighestThreatPlayer(StatusEffectDefinition statusToAvoid)
    {
        return FindObjectsByType<Character>()
            .Where(character => character.Team == Team.Player && !character.IsDefeated)
            .OrderBy(character => HasStatus(character, statusToAvoid) ? 1 : 0)
            .ThenByDescending(GetPlayerThreat)
            .ThenBy(character => Vector2Int.Distance(gridPlayer.GridPosition,
                character.GetComponent<GridPlayer>() != null ? character.GetComponent<GridPlayer>().GridPosition : gridPlayer.GridPosition))
            .FirstOrDefault();
    }

    private static float GetPlayerThreat(Character character)
    {
        SkillDefinition firstSkill = character.baseSkills != null && character.baseSkills.Length > 0
            ? character.baseSkills[0]
            : null;
        return firstSkill != null ? firstSkill.MagnitudeMax * firstSkill.CriticalMult : 0f;
    }

    private static bool HasStatus(Character character, StatusEffectDefinition status)
    {
        return character != null && status != null && character.Statuses.Active.Any(active => active.Definition == status);
    }

    private IEnumerator MoveAlongPath(List<Vector2Int> path, Vector2Int destination)
    {
        if (path == null || path.Count == 0 || destination == gridPlayer.GridPosition)
            yield break;

        int steps = Mathf.Min(path.Count, gridPlayer.MovementPoints);
        if (steps <= 0)
            yield break;

        gridPlayer.MoveToGridPosition(path[steps - 1]);
        while (gridPlayer.IsMoving())
            yield return null;
    }

    private IEnumerator FinishTacticalTurn(float startTime)
    {
        float remainingWait = 1.5f - (Time.time - startTime);
        if (remainingWait > 0f)
            yield return new WaitForSeconds(remainingWait);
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

    protected void EndMyTurn()
    {
        if (turnManager != null && self != null)
            turnManager.EndTurn(self, false);
    }

    // Uses the attack skill on the target if possible and waits for it to finish
    protected IEnumerator AttackTarget(Character target, SkillDefinition skillOverride = null)
    {
        SkillDefinition skill = skillOverride != null ? skillOverride : AttackSkill;

        if (skill == null)
        {
            Debug.LogWarning($"[NpcController]: {self.Name} has no attack skill assigned!");
            yield break;
        }
        // Area skills are centered on the target's cell
        Vector2Int targetCell = target.GetComponent<GridPlayer>().GridPosition;

        yield return AttackAtCell(skill, targetCell, target);
    }

    private IEnumerator AttackAtCell(SkillDefinition skill, Vector2Int targetCell, Character target)
    {
        if (skill == null)
            yield break;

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
