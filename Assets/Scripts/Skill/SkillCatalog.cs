using UnityEngine;

[CreateAssetMenu(fileName = "Skill Catalog", menuName = "Character/Skill Catalog")]
public class SkillCatalog : ScriptableObject
{
    [SerializeField] private SkillDefinition[] skills;

    public SkillDefinition Find(string skillName)
    {
        if (skills == null)
            return null;

        foreach (SkillDefinition skill in skills)
            if (skill != null && skill.Name == skillName)
                return skill;
        return null;
    }
}
