using UnityEngine;

public enum GameEvent
{
    LifeGain,
    LifeLoss,
    CharacterTurnCompleted
}

public struct LifeModifiedEvent
{
    public GameEvent eventType;
    public Character subject; // Whose life is changing
    public int changeValue; // The delta value for the event
    public int newValue; // The new subject's total value
}

public struct CharacterTurnCompleted
{
    public Character subject;
}