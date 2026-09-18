using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.TextCore.Text;

public class NpcController: MonoBehaviour, ITurnActor
{
    private Character self = null;
    private TurnManager turnManager = null;

    public void Awake()
    {
        self = GetComponent<Character>();
        turnManager = FindAnyObjectByType<TurnManager>();
    }

    // The actual AI turn logic
    // Override by specific implementations? WarriorNpcController, AggressiveNpcController, etc?
    // Or implement strategies
    public virtual IEnumerator Think()
    {
        Debug.Log("[NpcController]: It is my turn!...");

        // Pretend to think
        const int ThinkCount = 3;
        for (int i = 0; i < ThinkCount; ++i)
        {
            yield return new WaitForSeconds(1.5f / ThinkCount);
            Debug.Log("[NpcController]: Thinking...");
        }        

        // Do nothing, end turn immediately.
        Debug.Log("[NpcController]: Let's do nothing.");
        turnManager.EndTurn(self, false);
    }

    public void BeginTurn(Character character)
    {
        StartCoroutine(Think());
    }
}