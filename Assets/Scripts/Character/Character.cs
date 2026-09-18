using Assets.Scripts;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Character : MonoBehaviour
{
    public string Name = "";
    public Team Team = Team.Unassigned;
    public int Initiative = Constants.BaseInitiative;
    public Sprite portrait = null;
    public ITurnActor Controller { get; private set; }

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
}