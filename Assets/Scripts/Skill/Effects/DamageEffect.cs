using System.Collections;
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
        caster.DoAttack();

        yield return new WaitForSeconds(impactDelay);

        Strike(context);

        while (caster.Attacking)
            yield return null;
    }

    protected static void FaceTargetCell(SkillContext context)
    {
        Character caster = context.Caster;
        Vector3 lookPos = context.GridManager.GridToWorld(context.TargetCell.x, context.TargetCell.y);
        lookPos.y = caster.transform.position.y;
        caster.transform.LookAt(lookPos);
    }

    // Applies the skill to every enemy in the area. No friendly fire; each target gets its own roll
    protected static void Strike(SkillContext context)
    {
        Character caster = context.Caster;
        SkillDefinition skill = context.Skill;
        bool dealsDamage = skill.MagnitudeMax > 0;
        bool hitAnything = false;

        foreach (Character target in context.GetAffectedCharacters())
        {
            if (!caster.IsEnemy(target))
                continue;

            hitAnything = true;

            if (dealsDamage)
            {
                // Roll before spending the target's charges so a shield applies to the hit that uses it up
                CombatRoll roll = CombatCalculator.RollDamage(context, target);
                target.Statuses.OnHitTaken();
                target.TakeDamage(roll.Amount, caster);

                Debug.Log($"[{caster.Name}]: Used {skill.Name} on {target.Name} for {roll.Amount} damage." + (roll.IsCritical ? " Critical hit!" : "") + (roll.Matchup != Matchup.Neutral ? $" ({roll.Matchup} matchup)" : ""));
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
}
