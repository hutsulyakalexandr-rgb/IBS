using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CharacterManager : MonoBehaviour
{
    public GameObject floatingHealthbarPrefab = null;
    public List<Character> ActiveCharacters { get; private set; } = new();

    private void Awake()
    {
        ActiveCharacters = FindObjectsByType<Character>().ToList();
        Debug.Log("[CharacterManager]: Loaded " + ActiveCharacters.Count + " characters");
        
        SetupFloatingHealthbars();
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

    private void SetupFloatingHealthbars()
    {
        if (floatingHealthbarPrefab == null)
        {
            Debug.LogWarning("[CharacterManager]: Floating healthbar prefab is null");
            return;
        }

        GameObject ssui = GameObject.Find("Screenspace UI");
        if (ssui == null)
        {
            Debug.LogError("[CharacterManager]: Screenspace UI not found");
            return;
        }

        foreach (var c in ActiveCharacters)
        {
            var go = Instantiate(floatingHealthbarPrefab);
            var hpBar = go.GetComponent<Healthbar>();
            var floatingHpBar = go.GetComponent<FloatingHealthbar>();

            hpBar.Owner = c;
            floatingHpBar.Owner = c;

            go.transform.SetParent(ssui.transform, false);
        }
    }

    public void Unregister(Character character)
    {
        ActiveCharacters.Remove(character);

        if (character != null && character.Team != Team.Player)
        {
            TurnManager turnManager = FindAnyObjectByType<TurnManager>();
            if (turnManager != null)
                turnManager.CheckForVictory();
        }
    }
}
