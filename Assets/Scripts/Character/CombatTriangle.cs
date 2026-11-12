using Assets.Scripts;

public enum Archetype
{
    None, // Outside the triangle; always neutral
    Dagger,
    Archer,
    Polearm,
    Support // Outside the triangle like None, but marks the healer/buffer class
}

public enum Matchup
{
    Neutral,
    Strong, // Attacker has the advantage
    Weak    // Attacker is at a disadvantage
}

// The archetype rock-paper-scissors rule:
//   Dagger beats Archer, Archer beats Polearm, Polearm beats Dagger.
// Used by CombatCalculator for damage, and meant for AI to weigh targets and avoid threats.
public static class CombatTriangle
{
    // The archetype that the given archetype is strong against
    public static Archetype GetStrongAgainst(Archetype archetype)
    {
        switch (archetype)
        {
            case Archetype.Dagger: return Archetype.Archer;
            case Archetype.Archer: return Archetype.Polearm;
            case Archetype.Polearm: return Archetype.Dagger;
            default: return Archetype.None;
        }
    }

    public static Matchup GetMatchup(Archetype attacker, Archetype defender)
    {
        if (attacker == Archetype.None || defender == Archetype.None)
            return Matchup.Neutral;
        if (GetStrongAgainst(attacker) == defender)
            return Matchup.Strong;
        if (GetStrongAgainst(defender) == attacker)
            return Matchup.Weak;

        return Matchup.Neutral;
    }

    public static Matchup GetMatchup(Character attacker, Character defender)
    {
        return GetMatchup(attacker.Archetype, defender.Archetype);
    }

    public static float GetDamageFactor(Matchup matchup)
    {
        switch (matchup)
        {
            case Matchup.Strong: return Constants.StrongMatchupDamageFactor;
            case Matchup.Weak: return Constants.WeakMatchupDamageFactor;
            default: return 1.0f;
        }
    }
}
