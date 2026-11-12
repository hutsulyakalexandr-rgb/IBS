using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkillContext
{
    public SkillDefinition Skill { get; }
    public Character Caster { get; }
    public Vector2Int TargetCell { get; }
    public Character Target { get; } // Null when a cell-targeted skill was aimed at an empty cell
    public IReadOnlyList<Vector2Int> AffectedCells { get; }
    public GridManager GridManager { get; }

    public SkillContext(SkillDefinition skill, Character caster, Vector2Int targetCell, Character target,
        IReadOnlyList<Vector2Int> affectedCells, GridManager gridManager)
    {
        Skill = skill;
        Caster = caster;
        TargetCell = targetCell;
        Target = target;
        AffectedCells = affectedCells;
        GridManager = gridManager;
    }

    // Everyone standing in the skill's area, including the caster if they are in it
    public List<Character> GetAffectedCharacters()
    {
        List<Character> characters = new List<Character>();

        foreach (Vector2Int cell in AffectedCells)
        {
            Character character = GridManager.GetCharacterAt(cell.x, cell.y);

            if (character != null)
                characters.Add(character);
        }

        return characters;
    }
}

// Base for the prefabs referenced by SkillDefinition.EffectPrefab.
// An effect is spawned at the target cell when its skill is used, does its thing in the world, then is destroyed.
public abstract class SkillEffect : MonoBehaviour
{
    // Override to return false for effects that persist (DoTs, shields, etc) and manage their own lifetime
    public virtual bool DestroyOnFinish => true;

    // Extra conditions the effect needs before the skill can be cast (a free landing cell, etc).
    // Called on the prefab before anything is spent, so it must not touch instance state.
    // Targeting and range are already checked by SkillDefinition
    public virtual bool CanUse(SkillDefinition skill, Character caster, Vector2Int targetCell, Character target,
        GridManager gridManager)
    {
        return true;
    }

    // Plays out the skill. The turn does not continue until this finishes
    public abstract IEnumerator Run(SkillContext context);
}
