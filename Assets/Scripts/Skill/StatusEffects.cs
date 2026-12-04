using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// One status effect currently on a character
public class ActiveStatus
{
    public StatusEffectDefinition Definition { get; }
    public Character Source { get; } // Who applied it. Used as the attacker for damage over time
    public int RemainingTurns { get; set; }
    public int RemainingCharges { get; set; }

    public bool IsExpired =>
        (Definition.Duration > 0 && RemainingTurns <= 0) ||
        (Definition.Charges > 0 && RemainingCharges <= 0);

    public ActiveStatus(StatusEffectDefinition definition, Character source)
    {
        Definition = definition;
        Source = source;
        Refresh();
    }

    public void Refresh()
    {
        RemainingTurns = Definition.Duration;
        RemainingCharges = Definition.Charges;
    }
}

// The buffs and debuffs on a single character, and the combined effect of all of them
public class StatusEffects
{
    private readonly Character owner;
    private readonly List<ActiveStatus> active = new List<ActiveStatus>();

    public IReadOnlyList<ActiveStatus> Active => active;
    public bool HasCriticalCounter => active.Any(s => s.Definition.CounterOnCritical);

    public StatusEffects(Character owner)
    {
        this.owner = owner;
    }

    // Reapplying a status that is already active refreshes it instead of stacking
    public void Apply(StatusEffectDefinition definition, Character source)
    {
        if (definition == null || owner.IsDefeated)
            return;

        if (definition.Duration <= 0 && definition.Charges <= 0)
            Debug.LogWarning($"[StatusEffects]: {definition.Name} has no Duration or Charges and will never wear off.");

        ActiveStatus existing = active.FirstOrDefault(s => s.Definition == definition);

        if (existing != null)
            existing.Refresh();
        else
            active.Add(new ActiveStatus(definition, source));

        // Let a speed boost be used on the turn it was cast
        if (definition.BonusMovementPoints != 0 && existing == null)
            owner.GetComponent<GridPlayer>()?.AddMovementPoints(definition.BonusMovementPoints);

        Debug.Log($"[{owner.Name}] is affected by {definition.Name}.");
    }

    public void Clear()
    {
        active.Clear();
    }

    // Called by the TurnManager at the start of the owner's turn, before they act
    public void OnTurnStarted()
    {
        // Copy, since damage over time can defeat the owner and clear the list
        foreach (ActiveStatus status in active.ToList())
        {
            if (owner.IsDefeated)
                break;

            if (status.Definition.HealPerTurn > 0)
                owner.Heal(status.Definition.HealPerTurn);

            if (status.Definition.DamagePerTurn > 0)
            {
                Debug.Log($"[{owner.Name}] suffers {status.Definition.DamagePerTurn} damage from {status.Definition.Name}.");
                owner.TakeDamage(status.Definition.DamagePerTurn, status.Source);
            }

            if (status.Definition.Duration > 0)
                status.RemainingTurns--;
        }

        RemoveExpired();
    }

    // The owner just made an attack that hit something
    public void OnAttackMade()
    {
        SpendCharges(s => s.Definition.HasOutgoingModifiers);
    }

    // The owner was just hit by an attack
    public void OnHitTaken()
    {
        SpendCharges(s => s.Definition.HasIncomingModifiers);
    }

    public float OutgoingDamageMultiplier => active.Aggregate(1.0f, (total, s) => total * s.Definition.DamageMultiplier);
    public float IncomingDamageMultiplier => active.Aggregate(1.0f, (total, s) => total * s.Definition.DamageTakenMultiplier);
    public float BonusCritChance => active.Sum(s => s.Definition.BonusCritChance);
    public float BonusStrongMatchupFactor => active.Sum(s => s.Definition.BonusStrongMatchupFactor);
    public int BonusMovementPoints => active.Sum(s => s.Definition.BonusMovementPoints);

    private void SpendCharges(System.Func<ActiveStatus, bool> appliesTo)
    {
        foreach (ActiveStatus status in active)
        {
            if (status.Definition.Charges > 0 && appliesTo(status))
                status.RemainingCharges--;
        }

        RemoveExpired();
    }

    private void RemoveExpired()
    {
        foreach (ActiveStatus status in active.Where(s => s.IsExpired))
            Debug.Log($"[{owner.Name}]: {status.Definition.Name} wore off.");

        active.RemoveAll(s => s.IsExpired);
    }
}
