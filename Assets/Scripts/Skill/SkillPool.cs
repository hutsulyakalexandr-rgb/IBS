using System.Collections.Generic;
using UnityEngine;

// A list of skills to roll from, e.g. every secondary skill for one archetype.
// Set it as a character's secondarySkillPool to give them a random one at level start
[CreateAssetMenu(fileName = "New Skill Pool", menuName = "Character/Skill Pool", order = 3)]
public class SkillPool : ScriptableObject
{
    public Archetype Archetype = Archetype.None; // Informational, for the level designer
    public List<SkillDefinition> Skills = new List<SkillDefinition>();

    public SkillDefinition PickRandom()
    {
        List<SkillDefinition> candidates = Skills.FindAll(skill => skill != null);

        if (candidates.Count == 0)
            return null;

        return candidates[Random.Range(0, candidates.Count)];
    }
}
