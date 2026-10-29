using Assets.Scripts;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Rendering.DebugUI;

public class Character : MonoBehaviour
{
    public string Name = "";
    public Team Team = Team.Unassigned;
    public int Initiative = Constants.BaseInitiative;
    public Sprite portrait = null;
    public ITurnActor Controller { get; private set; }
    public bool IsDefeated => CurrentHP <= 0;

    // The character has a set of SkillDefinitions.
    // Using a skill should instantiate a Skill monobehavior that has a ref to the def
    // The monobehavior is responsible for determining what entities are in range and assigning damage
    // We need an additional data structure or loose ints to hold cooldown/cast time progress

    [Header("Base Skills")]
    public SkillDefinition[] baseSkills = new SkillDefinition[2];

    [Header("Stolen Skill")]
    public SkillDefinition stolenSkill;

    ["Skill Dropped On Defeat"]
    punlic SkillDefinition stealableSkill;

    public int CurrentHP
    {
        set
        {
            currentHP = Mathf.Clamp(value, 0, maxHP);
        }
        get
        {
            return Mathf.Clamp(currentHP, 0, maxHP);
        }
    }

    public int MaxHP
    {
        set
        {
            maxHP = Mathf.Max(1, value);
        }
        get
        {
            return Mathf.Max(1, maxHP);
        }
    }

    [SerializeField]
    private int currentHP = 10;

    [SerializeField]
    private int maxHP = 10;

    private void Awake()
    {
        Controller = GetComponent<ITurnActor>();
    }

    public bool IsAlly(Character other)
    {
        return other != this && other.Team == this.Team;
    }

    public bool IsEnemy(Character other)
    {
        return other != this && !IsAlly(other);
    }

    public void ResetInitiative(bool exhausted = false)
    {
        int cost = exhausted ? Constants.ExhaustedInitiative : Constants.BaseInitiative;
        Initiative = cost;
    }

    // Advance towards zero by an amount, prevents going below 0
    public void AdvanceInitiative(int amount)
    {
        Initiative = Mathf.Max(0, Initiative - amount);
    }

    public void TakeDamage(int damage)
    {
        if (IsDefeated || damage <= 0)
            return;
        
        CurrentHP -= damage;

        Debug.Log($"[{name}] took {damage} damage. HP: {CurrentHP}/{MaxHP}");

        if (IsDefeated)
        {
            if (attacker != null && attacker.Team == Team.Player && Team != Team.Player && stealableSkill != null)
            {
                attacker.stolenSkill = stealableSkill;
                Debug.Log($"[{attacker.name}] stole {stealableSkill.Name} from [{name}]!");
            }

            CharacterManager manager = FindAnyObjectByType<CharacterManager>();

            if (manager != null)
                manager.Unregister(this);
            if (Controller is MonoBehaviour controllerBehavior)
                controllerBehavior.enabled = false;

            Debug.Log($"[Character]: {Name} has been defeated!");
        }
    }
}