using System.Collections;
using UnityEngine;

// Default skill effect: face the target cell, play the attack slide, and on impact
// damage every enemy of the caster in the skill's area
public class DamageEffect : SkillEffect
{
    // Time from the start of the attack animation until damage is applied.
    // Defaults to the end of the forward slide in Character.PlayAttackAnim
    [SerializeField]
    private float impactDelay = 0.2f;

    public override IEnumerator Run(SkillContext context)
    {
        Character caster = context.Caster;

        Vector3 lookPos = context.GridManager.GridToWorld(context.TargetCell.x, context.TargetCell.y);
        lookPos.y = caster.transform.position.y;
        caster.transform.LookAt(lookPos);
        caster.DoAttack();

        yield return new WaitForSeconds(impactDelay);

        // No friendly fire; each target gets its own roll
        foreach (Character target in context.GetAffectedCharacters())
        {
            if (!caster.IsEnemy(target))
                continue;

            CombatRoll roll = CombatCalculator.RollDamage(context, target);
            target.TakeDamage(roll.Amount, caster);

            Debug.Log($"[{caster.Name}]: Used {context.Skill.Name} on {target.Name} for {roll.Amount} damage." + (roll.IsCritical ? " Critical hit!" : "") + (roll.Matchup != Matchup.Neutral ? $" ({roll.Matchup} matchup)" : ""));
        }

        while (caster.Attacking)
            yield return null;
    }
}
