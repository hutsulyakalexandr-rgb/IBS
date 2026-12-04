using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

// What the player clicks to aim the skill
public enum SkillTargeting
{
    Enemy,
    Ally,
    Self,
    Cell, // Any cell in range, occupied or not
    AllyOrSelf
}

[CreateAssetMenu(fileName = "New Skill Definition", menuName = "Character/Skill Definition", order = 1)]
public class SkillDefinition : ScriptableObject
{
    // This asset is shared by every character using the skill. Keep runtime state (cooldowns, etc) off of it

    public string Name = "";
    public string Description = ""; // {MIN} and {MAX} are replaced with the magnitude range
    public Sprite Image = null;

    public SkillTargeting Targeting = SkillTargeting.Enemy;

    // Spawned when the skill is used and destroyed when it finishes.
    // Null picks a default: SupportEffect for Self/Ally/AllyOrSelf skills, otherwise DamageEffect
    public SkillEffect EffectPrefab = null;

    // Optional buff/debuff. The default effects put it on every enemy hit (DamageEffect)
    // or every ally/self in the area (SupportEffect)
    public StatusEffectDefinition AppliedStatus = null;

    // What the number means is up to the effect: damage, healing, shield amount, etc
    [FormerlySerializedAs("DamageMin")]
    public int MagnitudeMin = 0;

    [FormerlySerializedAs("DamageMax")]
    public int MagnitudeMax = 0;

    public float CriticalChance = 0.0f; // Skills default to 0% crit chance in case we don't want crits in game

    public float CriticalMult = 1.5f; // Crits by default do 150% damage (50% extra)

    public int CastTime = 0; // In turns. 0 for regular skills, >= 1 for channeled abilities

    public int LifeTime = 1; // In turns 0 for instantaneous skills, >= 1 for persistent/DoT

    [Min(1)]
    public int RepeatCount = 1; // Number of strikes to perform before the action ends

    public int Range = 1; // 1 for most melee attacks, > 1 for ranged attacks

    public bool UnlimitedRange = false;
    public bool FriendlyFire = false;

    [Header("Area")]
    public AreaShape AreaShape = AreaShape.Single;

    public int AreaSize = 1; // Radius for Square/Ring, length for Line, reach for Sweep. See AreaShape

    // targetAtCell is whoever occupies the clicked cell, or null if it is empty
    public bool IsValidTarget(Character caster, Character targetAtCell)
    {
        if (caster == null)
            return false;
        if (Targeting == SkillTargeting.Cell)
            return true;
        if (targetAtCell == null || targetAtCell.IsDefeated)
            return false;

        switch (Targeting)
        {
            case SkillTargeting.Self:
                return targetAtCell == caster;
            case SkillTargeting.Ally:
                return caster.IsAlly(targetAtCell);
            case SkillTargeting.AllyOrSelf:
                return targetAtCell == caster || caster.IsAlly(targetAtCell);
            default:
                return caster.IsEnemy(targetAtCell);
        }
    }

    // IsValidTarget plus any extra conditions from the effect. Use this before spending action points
    public bool CanUseOn(Character caster, Vector2Int targetCell, Character targetAtCell, GridManager gridManager)
    {
        if (!IsValidTarget(caster, targetAtCell))
            return false;

        return EffectPrefab == null || EffectPrefab.CanUse(this, caster, targetCell, targetAtCell, gridManager);
    }

    public bool IsSupportSkill =>
        Targeting == SkillTargeting.Self || Targeting == SkillTargeting.Ally || Targeting == SkillTargeting.AllyOrSelf;

    public bool IsInRange(GridPlayer caster, Vector2Int targetCell)
    {
        if (Targeting == SkillTargeting.Self)
            return caster.GridPosition == targetCell;

        int dx = Mathf.Abs(targetCell.x - caster.gridX);
        int dy = Mathf.Abs(targetCell.y - caster.gridY);

        if (Targeting == SkillTargeting.AllyOrSelf && dx == 0 && dy == 0)
            return true;

        // Diagonal movement counts as one tile. Ranged enemy skills need room to aim,
        // so they cannot target an enemy in an adjacent tile.
        int distance = Mathf.Max(dx, dy);
        int minimumRange = (Targeting == SkillTargeting.Enemy && Range > 1) || AreaShape == global::AreaShape.QueenLines ? 2 : 1;
        bool isQueenLine = AreaShape != global::AreaShape.QueenLines || dx == 0 || dy == 0 || dx == dy;
        return isQueenLine && distance >= minimumRange && (UnlimitedRange || distance <= Range);
    }

    public List<Vector2Int> GetAffectedCells(Vector2Int casterCell, Vector2Int targetCell, GridManager gridManager)
    {
        return SkillArea.GetCells(AreaShape, AreaSize, casterCell, targetCell, gridManager);
    }

    public string GetFormattedDescription()
    {
        return Description
            .Replace("{MIN}", MagnitudeMin.ToString())
            .Replace("{MAX}", MagnitudeMax.ToString());
    }

    // Spawns the effect and plays it out. Callers should yield on this so the turn
    // doesn't continue until the skill has finished.
    // Validation and action point costs are the caller's responsibility.
    public IEnumerator Use(Character caster, Vector2Int targetCell, Character target)
    {
        GridPlayer casterGridPlayer = caster.GetComponent<GridPlayer>();
        GridManager gridManager = casterGridPlayer.gridManager;

        Vector3 spawnPosition = gridManager.GridToWorld(targetCell.x, targetCell.y);
        SkillEffect effect;

        if (EffectPrefab != null)
            effect = Instantiate(EffectPrefab, spawnPosition, Quaternion.identity);
        else if (IsSupportSkill)
            effect = new GameObject($"{Name} (Effect)").AddComponent<SupportEffect>();
        else
            effect = new GameObject($"{Name} (Effect)").AddComponent<DamageEffect>();

        List<Vector2Int> affectedCells = GetAffectedCells(casterGridPlayer.GridPosition, targetCell, gridManager);
        SkillContext context = new SkillContext(this, caster, targetCell, target, affectedCells, gridManager);

        // Run the coroutine on the effect so it isn't tied to the lifetime of whoever used the skill
        yield return effect.StartCoroutine(effect.Run(context));

        if (effect != null && effect.DestroyOnFinish)
            Destroy(effect.gameObject);
    }
}
