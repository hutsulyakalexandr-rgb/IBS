using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Default skill effect for offensive skills: face the target cell, play the attack slide, and on impact
// damage every enemy of the caster in the skill's area and apply the skill's status to them.
// A skill with 0 magnitude only applies its status (pure debuffs)
public class DamageEffect : SkillEffect
{
    // Time from the start of the attack animation until damage is applied.
    // Defaults to the end of the forward slide in Character.PlayAttackAnim
    [SerializeField]
    private float impactDelay = 0.2f;

    public override IEnumerator Run(SkillContext context)
    {
        Character caster = context.Caster;

        FaceTargetCell(context);
        int repeatCount = Mathf.Max(1, context.Skill.RepeatCount);
        for (int i = 0; i < repeatCount; i++)
        {
            if (caster.IsDefeated)
                yield break;

            caster.DoAttack();
            yield return new WaitForSeconds(impactDelay);
            yield return Strike(context);

            while (caster.Attacking)
                yield return null;
        }
    }

    protected static void FaceTargetCell(SkillContext context)
    {
        Character caster = context.Caster;
        Vector3 lookPos = context.GridManager.GridToWorld(context.TargetCell.x, context.TargetCell.y);
        lookPos.y = caster.transform.position.y;
        caster.transform.LookAt(lookPos);
    }

    // Applies the skill to every enemy in the area. No friendly fire; each target gets its own roll
    protected static IEnumerator Strike(SkillContext context)
    {
        Character caster = context.Caster;
        SkillDefinition skill = context.Skill;
        bool dealsDamage = skill.MagnitudeMax > 0;
        bool hitAnything = false;

        foreach (Character target in context.GetAffectedCharacters())
        {
            if (target == null || target.IsDefeated || (!skill.FriendlyFire && !caster.IsEnemy(target)))
                continue;

            hitAnything = true;

            if (dealsDamage)
            {
                // Roll before spending the target's charges so a shield applies to the hit that uses it up
                CombatRoll roll = CombatCalculator.RollDamage(context, target);
                target.Statuses.OnHitTaken();
                target.TakeDamage(roll.Amount, caster);

                Debug.Log($"[{caster.Name}]: Used {skill.Name} on {target.Name} for {roll.Amount} damage." + (roll.IsCritical ? " Critical hit!" : "") + (roll.Matchup != Matchup.Neutral ? $" ({roll.Matchup} matchup)" : ""));

                if (!target.IsDefeated && target.Statuses.HasCriticalCounter)
                    yield return TryCriticalCounter(context, caster, target);
            }
            else
            {
                Debug.Log($"[{caster.Name}]: Used {skill.Name} on {target.Name}.");
            }

            if (skill.AppliedStatus != null && !target.IsDefeated)
                target.Statuses.Apply(skill.AppliedStatus, caster);
        }

        // Spend "next X attacks" buffs once per attack, however many targets it hit
        if (hitAnything && dealsDamage)
            caster.Statuses.OnAttackMade();
    }

    private static IEnumerator TryCriticalCounter(SkillContext incomingContext, Character attacker, Character defender)
    {
        SkillDefinition counterSkill = defender.baseSkills != null && defender.baseSkills.Length > 0
            ? defender.baseSkills[0]
            : null;
        if (counterSkill == null || attacker.IsDefeated)
            yield break;

        GridPlayer defenderGrid = defender.GetComponent<GridPlayer>();
        GridPlayer attackerGrid = attacker.GetComponent<GridPlayer>();
        if (defenderGrid == null || attackerGrid == null)
            yield break;

        Vector2Int defenderCell = defenderGrid.GridPosition;
        Vector2Int attackerCell = attackerGrid.GridPosition;
        SkillContext counterContext = new SkillContext(
            counterSkill, defender, attackerCell, attacker,
            new List<Vector2Int> { attackerCell }, incomingContext.GridManager);
        CombatRoll counterRoll = CombatCalculator.RollDamage(counterContext, attacker);

        // The first skill's critical chance and multiplier determine whether the stance counters.
        if (!counterRoll.IsCritical)
            yield break;

        FaceTargetCell(new SkillContext(counterSkill, defender, attackerCell, attacker,
            new List<Vector2Int> { attackerCell }, incomingContext.GridManager));
        defender.DoAttack();
        yield return new WaitForSeconds(0.2f);
        attacker.Statuses.OnHitTaken();
        attacker.TakeDamage(counterRoll.Amount, defender);
        defender.Statuses.OnAttackMade();
        Debug.Log($"[{defender.Name}]: Critical counter with {counterSkill.Name} against {attacker.Name} for {counterRoll.Amount} damage!");

        while (defender.Attacking)
            yield return null;
    }
}
