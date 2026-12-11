using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cierra el turno del jugador: descarta la mano, el enemigo ejecuta su intent y prepara el siguiente.
/// </summary>
public class TurnManager : MonoBehaviour
{
    public enum TurnPhase
    {
        Player,
        Enemy
    }

    [SerializeField] private HandManager handManager;
    [SerializeField] private EnergyManager energyManager;
    [SerializeField] private Button endTurnButton;
    [SerializeField] private EnemyController enemy;
    [SerializeField] private PlayerStats player;

    public TurnPhase Phase { get; private set; } = TurnPhase.Player;

    private void Awake()
    {
        if (endTurnButton != null)
        {
            endTurnButton.onClick.AddListener(EndTurn);
        }
    }

    private void OnDestroy()
    {
        if (endTurnButton != null)
        {
            endTurnButton.onClick.RemoveListener(EndTurn);
        }
    }

    /// <summary>
    /// Botón End Turn. Ignora el click si el turno enemigo todavía está activo.
    /// </summary>
    public void EndTurn()
    {
        if (Phase != TurnPhase.Player)
        {
            return;
        }

        Phase = TurnPhase.Enemy;
        if (endTurnButton != null)
        {
            endTurnButton.interactable = false;
        }

        if (handManager != null)
        {
            handManager.DiscardHand();
        }

        if (energyManager != null)
        {
            energyManager.BeginTurn();
        }

        if (enemy != null)
        {
            enemy.ExecutePreparedAction(player);
            if (player != null && player.CurrentHp <= 0)
            {
                Phase = TurnPhase.Player;
                return;
            }

            enemy.PrepareAction();
        }
        else
        {
            Debug.Log("TurnManager: enemy turn (placeholder).");
        }

        if (handManager != null)
        {
            handManager.BeginPlayerTurn();
        }

        Phase = TurnPhase.Player;
        if (endTurnButton != null)
        {
            endTurnButton.interactable = true;
        }
    }
}
