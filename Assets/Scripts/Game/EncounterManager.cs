using UnityEngine;

/// <summary>
/// Pasa del combate actual al siguiente: otro enemigo y el mazo otra vez barajado.
/// </summary>
[DefaultExecutionOrder(50)]
public class EncounterManager : MonoBehaviour
{
    [SerializeField] private EnemyData[] encounters;
    [SerializeField] private EnemyController enemy;
    [SerializeField] private DeckManager deck;
    [SerializeField] private HandManager hand;
    [SerializeField] private PlayerStats player;

    public int EncounterIndex { get; private set; }
    public int EncounterCount => encounters == null ? 0 : encounters.Length;

    private void Start()
    {
        ApplyCurrentEncounter();
    }

    /// <summary>
    /// Avanza al siguiente encuentro. Falso cuando ya no queda ninguno.
    /// </summary>
    public bool TryAdvance()
    {
        if (encounters == null || EncounterIndex + 1 >= encounters.Length)
        {
            return false;
        }

        EncounterIndex++;
        if (player != null)
        {
            player.ClearBlock();
        }

        if (hand != null)
        {
            hand.DiscardHand();
        }

        if (deck != null)
        {
            deck.ResetCombatDeck();
        }

        ApplyCurrentEncounter();

        if (hand != null)
        {
            hand.BeginPlayerTurn();
        }

        return true;
    }

    private void ApplyCurrentEncounter()
    {
        if (enemy == null || encounters == null || encounters.Length == 0)
        {
            return;
        }

        if (EncounterIndex < 0 || EncounterIndex >= encounters.Length)
        {
            return;
        }

        enemy.LoadEncounter(encounters[EncounterIndex]);
    }
}
