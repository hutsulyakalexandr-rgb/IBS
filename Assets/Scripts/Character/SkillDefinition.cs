using System.Collections;
using UnityEngine;
using UnityEngine.UI;


[CreateAssetMenu(fileName = "New Skill Definition", menuName = "Character/Skill Definition", order = 1)]
public class SkillDefinition : ScriptableObject
{
    public string Name = "";
    public string Description = "";
    public Sprite Image = null;

    public int DamageMin = 0;

    public int DamageMax = 0;

    public float CriticalChance = 0.0f; // Skills default to 0% crit chance in case we don't want crits in game

    public float CriticalMult = 1.5f; // Crits by default do 150% damage (50% extra)

    public int CastTime = 0; // In turns. 0 for regular skills, >= 1 for channeled abilities

    public int LifeTime = 1; // In turns 0 for instantaneous skills, >= 1 for persistent/DoT

    public int Range = 1; // 1 for most melee attacks, > 1 for ranged attacks

    //public bool Pattern
    // How to support line attacks? deep straight lines and sweeps? 3x3 AoE? etc?
}