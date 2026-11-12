using Assets.Scripts;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEngine.Rendering.DebugUI;

public class Character : MonoBehaviour
{
    public string Name = "";
    public Team Team = Team.Unassigned;
    public Archetype Archetype = Archetype.None;
    public int Initiative = Constants.BaseInitiative;
    public Sprite portrait = null;
    public ITurnActor Controller { get; private set; }
    public bool IsDefeated => CurrentHP <= 0;

    // Active buffs and debuffs. See StatusEffectDefinition
    public StatusEffects Statuses { get; private set; }

    private Animator animationController = null;

    // The character has a set of SkillDefinitions.
    // Using a skill should instantiate a Skill monobehavior that has a ref to the def
    // The monobehavior is responsible for determining what entities are in range and assigning damage
    // We need an additional data structure or loose ints to hold cooldown/cast time progress

    [Header("Base Skills")]
    public SkillDefinition[] baseSkills = new SkillDefinition[2];

    // Leave the second base skill empty and set a pool to roll it at random when the level starts.
    // Assign the second base skill directly to hand pick it instead
    [Header("Random Secondary Skill")]
    public SkillPool secondarySkillPool;

    [Header("Stolen Skill")]
    public SkillDefinition stolenSkill;

    [Header("Skill Dropped On Defeat")]
    public SkillDefinition stealableSkill;

    // The attack animation moves the character. This should be checked that it is
    // false before attempting a legitimate move otherwise issues may occur
    public bool Attacking { get; private set; } = false;

    public int CurrentHP
    {
        set
        {
            currentHP = Mathf.Clamp(value, 0, maxHP);
            if (currentHP == 0)
            {
                StartCoroutine(Die());
            }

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
        animationController = GetComponentInChildren<Animator>();
        Statuses = new StatusEffects(this);

        AssignRandomSecondarySkill();
    }

    private void AssignRandomSecondarySkill()
    {
        if (secondarySkillPool == null)
            return;

        if (baseSkills == null || baseSkills.Length < 2)
            System.Array.Resize(ref baseSkills, 2);

        if (baseSkills[1] != null)
            return;

        baseSkills[1] = secondarySkillPool.PickRandom();

        if (baseSkills[1] != null)
            Debug.Log($"[Character]: {Name} rolled {baseSkills[1].Name} as their secondary skill.");
    }

    public void Heal(int amount)
    {
        if (IsDefeated || amount <= 0)
            return;

        int before = CurrentHP;
        CurrentHP += amount;

        Debug.Log($"[{name}] healed {CurrentHP - before}. HP: {CurrentHP}/{MaxHP}");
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

    public void TakeDamage(int damage, Character attacker = null)
    {
        if (IsDefeated || damage <= 0)
            return;
        
        CurrentHP -= damage;

        Debug.Log($"[{name}] took {damage} damage. HP: {CurrentHP}/{MaxHP}");

        if (IsDefeated)
        {
            Statuses.Clear();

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

    public void DoAttack()
    {
        StartCoroutine(PlayAttackAnim());
    }

    private IEnumerator PlayAttackAnim()
    {
        // Prevent double attacks which could introduce position drift if
        // the second attacks startpos is midway through the first
        if (Attacking)
        {
            yield break;
        }

        Attacking = true;

        const float AttackDuration = 0.2f;
        const float AttackDistance = 0.5f; // half a unit distance

        Vector3 startPos = transform.position;
        Vector3 destinationPos = startPos + (transform.forward * AttackDistance);
        
        yield return StartCoroutine(AttackSlideAnim(startPos, destinationPos, AttackDuration));
        yield return StartCoroutine(AttackSlideAnim(destinationPos, startPos, AttackDuration));

        Attacking = false;
    }

    private IEnumerator AttackSlideAnim(Vector3 from, Vector3 to, float duration)
    {
        float timeAccrued = 0f;

        // slide for some time
        while (true)
        {
            timeAccrued += Time.deltaTime;
            transform.position = Vector3.Lerp(from, to, timeAccrued / duration);
            if (timeAccrued >= duration)
            {
                break;
            }
            yield return new WaitForFixedUpdate();
        }
    }

    public IEnumerator Die()
    {
        animationController?.SetBool("dead", true);

        Renderer[] renderers = GetComponentsInChildren<Renderer>();

        yield return new WaitForSeconds(5f);

        float percentComplete = 0.0f;

        Vector3 startScale = transform.localScale;

        const float DeathTimeSeconds = 5.0f;
        const int CallsPerSecond = 10; // Higher number for smoother transitions
        const int TotalCalls = (int)(CallsPerSecond * DeathTimeSeconds);

        Material fadeMaterial = null;
        foreach (Renderer renderer in renderers)
        {
            if (renderer != null && renderer.materials.Length > 0)
            {
                fadeMaterial = renderer.materials[0];
                break;
            }
        }

        for (int i = 0; i < TotalCalls && fadeMaterial != null; ++i)
        {
            percentComplete += 1.0f / TotalCalls;

            Color c = fadeMaterial.color;
            c.a = Mathf.Lerp(1, 0, percentComplete);

            foreach (Renderer renderer in renderers)
            {
                if (renderer == null)
                    continue;

                foreach (Material material in renderer.materials)
                {
                    if (material != null)
                        material.color = c;
                }
            }
            //transform.localScale = Vector3.Lerp(startScale, Vector3.zero, percentComplete);

            yield return new WaitForSeconds(1.0f / CallsPerSecond);
        }

        // Don't destroy the gameobject in case we need it? example, to select a skill to steal?
        gameObject.SetActive(false);
    }
}
