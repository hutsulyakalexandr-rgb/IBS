using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CharacterManager : MonoBehaviour
{
    public List<Character> ActiveCharacters { get; private set; } = new();

    private void Awake()
    {
        ActiveCharacters = FindObjectsByType<Character>().ToList();
        Debug.Log("[CharacterManager]: Loaded " + ActiveCharacters.Count + " characters");
    }

    public List<Character> GetAlliesOf(Team team, Character excludeSelf = null)
    {
        return ActiveCharacters
            .Where(c => c.Team == team && c != excludeSelf)
            .ToList();
    }

    public List<Character> GetEnemiesOf(Team team)
    {
        return ActiveCharacters
            .Where(c => c.Team != team)
            .ToList();
    }

    public void Unregister(Character character)
    {
        ActiveCharacters.Remove(character);
    }
}