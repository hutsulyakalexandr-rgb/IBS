using UnityEngine;

public struct CombatRoll
{
    public int Amount;
    public bool IsCritical;
    public Matchup Matchup;
}

// All combat number crunching lives here so characters and skill effects don't roll their own.
// Skill effects decide *when* something happens; this decides *how much*.
public static class CombatCalculator
{
    public static CombatRoll RollMagnitude(SkillDefinition skill)
    {
        int amount = Random.Range(skill.MagnitudeMin, skill.MagnitudeMax + 1);
        bool isCritical = Random.value < Mathf.Clamp01(skill.CriticalChance);

        if (isCritical)
            amount = Mathf.RoundToInt(amount * skill.CriticalMult);

        return new CombatRoll { Amount = amount, IsCritical = isCritical, Matchup = Matchup.Neutral };
    }

    // Caster stats, target defense, shields, etc. would be factored in here
    public static CombatRoll RollDamage(SkillContext context, Character target)
    {
        CombatRoll roll = RollMagnitude(context.Skill);

        roll.Matchup = CombatTriangle.GetMatchup(context.Caster, target);
        roll.Amount = Mathf.RoundToInt(roll.Amount * CombatTriangle.GetDamageFactor(roll.Matchup));

        return roll;
    }
}
