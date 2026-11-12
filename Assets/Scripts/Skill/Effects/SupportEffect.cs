using System.Collections;
using UnityEngine;

// Default skill effect for Self/Ally/AllyOrSelf skills: heals every ally (and the caster)
// in the area by the skill's magnitude and applies the skill's status to them.
// A skill with 0 magnitude only applies its status (pure buffs)
public class SupportEffect : SkillEffect
{
    [SerializeField]
    private float castDuration = 0.3f;

    public override IEnumerator Run(SkillContext context)
    {
        Character caster = context.Caster;
        SkillDefinition skill = context.Skill;

        if (context.TargetCell != caster.GetComponent<GridPlayer>().GridPosition)
        {
            Vector3 lookPos = context.GridManager.GridToWorld(context.TargetCell.x, context.TargetCell.y);
            lookPos.y = caster.transform.position.y;
            caster.transform.LookAt(lookPos);
        }

        // Placeholder until there are cast animations/VFX
        yield return new WaitForSeconds(castDuration);

        foreach (Character target in context.GetAffectedCharacters())
        {
            if (target != caster && !caster.IsAlly(target))
                continue;

            if (skill.MagnitudeMax > 0)
            {
                CombatRoll roll = CombatCalculator.RollHeal(context);
                target.Heal(roll.Amount);
                Debug.Log($"[{caster.Name}]: Used {skill.Name} on {target.Name}, restoring up to {roll.Amount} HP." + (roll.IsCritical ? " Critical!" : ""));
            }
            else
            {
                Debug.Log($"[{caster.Name}]: Used {skill.Name} on {target.Name}.");
            }

            if (skill.AppliedStatus != null)
                target.Statuses.Apply(skill.AppliedStatus, caster);
        }
    }
}
