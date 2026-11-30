using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class Cheats : MonoBehaviour
{
    public CharacterManager characters;

    public void Start()
    {
        characters = GetComponent<CharacterManager>();
    }

    public void Update()
    {
        if (characters == null) {
            return;
        }

        if (Keyboard.current.f7Key.wasPressedThisFrame)
        {
            HealTeam(Team.Player);
        }

        if (Keyboard.current.f8Key.wasPressedThisFrame)
        {
            KillTeam(Team.Npc);
        }
    }
    
    public void HealTeam(Team t)
    {
        foreach (var c in characters.GetAlliesOf(t))
        {
            c.Heal(50);
        }
    }

    public void KillTeam(Team t)
    {
        foreach (var c in characters.GetAlliesOf(t))
        {
            c.TakeDamage(50);
        }
    }
}
