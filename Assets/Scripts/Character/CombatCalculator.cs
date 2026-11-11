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
    public static CombatRoll RollMagnitude(SkillDefinition skill, float bonusCritChance = 0.0f)
    {
        int amount = Random.Range(skill.MagnitudeMin, skill.MagnitudeMax + 1);
        bool isCritical = Random.value < Mathf.Clamp01(skill.CriticalChance + bonusCritChance);

        if (isCritical)
            amount = Mathf.RoundToInt(amount * skill.CriticalMult);

        return new CombatRoll { Amount = amount, IsCritical = isCritical, Matchup = Matchup.Neutral };
    }

    // Factors in the combat triangle and both sides' status effects
    public static CombatRoll RollDamage(SkillContext context, Character target)
    {
        StatusEffects attackerStatuses = context.Caster.Statuses;
        StatusEffects targetStatuses = target.Statuses;

        CombatRoll roll = RollMagnitude(context.Skill, attackerStatuses.BonusCritChance);

        roll.Matchup = CombatTriangle.GetMatchup(context.Caster, target);

        float factor = CombatTriangle.GetDamageFactor(roll.Matchup);
        if (roll.Matchup == Matchup.Strong)
            factor += attackerStatuses.BonusStrongMatchupFactor;

        factor *= attackerStatuses.OutgoingDamageMultiplier;
        factor *= targetStatuses.IncomingDamageMultiplier;

        // A hit always does at least 1 damage unless the skill itself rolled 0
        roll.Amount = roll.Amount > 0 ? Mathf.Max(1, Mathf.RoundToInt(roll.Amount * factor)) : 0;

        return roll;
    }

    public static CombatRoll RollHeal(SkillContext context)
    {
        return RollMagnitude(context.Skill, context.Caster.Statuses.BonusCritChance);
    }
}
