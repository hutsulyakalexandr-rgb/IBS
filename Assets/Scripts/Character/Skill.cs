using System.Collections;
using UnityEngine;

public class Skill : MonoBehaviour
{
    [SerializeField]
    public SkillDefinition SkillDefinition = null;

    public int remainingCooldown; // in turns
    public int remainingChannelTime; // in turns


    // Use this for initialization
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
}