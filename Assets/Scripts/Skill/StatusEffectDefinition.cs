using UnityEngine;

// A buff or debuff that sits on a character for a while. Skills apply these through
// SkillDefinition.AppliedStatus. Like SkillDefinition, this asset is shared, so the
// per-character state (turns/charges left) lives in ActiveStatus instead.
//
// Duration and Charges together decide when it wears off:
//   Duration > 0, Charges = 0 -> lasts that many of the owner's turns
//   Duration = 0, Charges > 0 -> lasts until it has been triggered that many times
//   both > 0                  -> whichever runs out first
[CreateAssetMenu(fileName = "New Status Effect", menuName = "Character/Status Effect", order = 2)]
public class StatusEffectDefinition : ScriptableObject
{
    public string Name = "";
    public string Description = "";
    public Sprite Icon = null;

    // Counted at the start of the owner's turns. 1 = until the start of the owner's next turn
    public int Duration = 1;

    // Offensive modifiers spend a charge per attack the owner makes,
    // defensive modifiers spend a charge per hit the owner takes
    public int Charges = 0;

    [Header("Outgoing damage (owner attacking)")]
    public float DamageMultiplier = 1.0f; // 1.5 = +50% damage, 0.7 = -30% damage
    public float BonusCritChance = 0.0f;  // Added to the skill's crit chance. 0.25 = +25%
    public float BonusStrongMatchupFactor = 0.0f; // Added to the strong matchup multiplier. 0.25 makes 1.25x into 1.5x

    [Header("Incoming damage (owner being hit)")]
    public float DamageTakenMultiplier = 1.0f; // 0.5 = takes half damage, 1.25 = takes 25% more
    public bool CounterOnCritical = false; // While active, a critical counter roll triggers a basic attack

    [Header("Movement")]
    public int BonusMovementPoints = 0; // Granted immediately and at the start of each of the owner's turns while active

    [Header("Per turn (start of the owner's turn)")]
    public int DamagePerTurn = 0; // Poison, bleed, etc
    public int HealPerTurn = 0;   // Regeneration

    public bool HasOutgoingModifiers =>
        !Mathf.Approximately(DamageMultiplier, 1.0f) || BonusCritChance != 0.0f || BonusStrongMatchupFactor != 0.0f;

    public bool HasIncomingModifiers => !Mathf.Approximately(DamageTakenMultiplier, 1.0f);
}
