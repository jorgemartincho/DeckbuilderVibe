using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Genera opciones de recompensa post-victoria y aplica la carta elegida al mazo de la run.
/// </summary>
[DefaultExecutionOrder(75)]
public class RewardManager : MonoBehaviour
{
    private const int RewardOptionCount = 3;

    [SerializeField] private RewardPool rewardPool;
    [SerializeField] private DeckManager deckManager;

    private readonly List<CardData> _currentOptions = new List<CardData>();

    /// <summary>Opciones de recompensa actuales (vacío si aún no se generó o ya se eligió).</summary>
    public IReadOnlyList<CardData> CurrentOptions => _currentOptions;

    /// <summary>Verdadero mientras hay recompensa sin elegir.</summary>
    public bool HasPendingRewards => _currentOptions.Count > 0;

    /// <summary>
    /// Genera tres cartas distintas del pool y las deja listas para elegir.
    /// </summary>
    public void GenerateRewards()
    {
        _currentOptions.Clear();

        if (rewardPool == null)
        {
            Debug.LogWarning("RewardManager: no hay RewardPool asignado.");
            return;
        }

        List<CardData> rolled = rewardPool.GetRandomCards(RewardOptionCount);
        _currentOptions.AddRange(rolled);

        if (_currentOptions.Count < RewardOptionCount)
        {
            Debug.LogWarning(
                $"RewardManager: el pool solo permitió {_currentOptions.Count} carta(s) distinta(s) (se pidieron {RewardOptionCount}).");
        }
    }

    /// <summary>
    /// Añade la carta elegida al mazo de la run y limpia las opciones.
    /// </summary>
    public bool ApplyReward(CardData selected)
    {
        if (selected == null || _currentOptions.Count == 0)
        {
            return false;
        }

        if (!ContainsOption(selected))
        {
            return false;
        }

        if (deckManager != null)
        {
            deckManager.AddCardToRunDeck(selected);
        }
        else
        {
            Debug.LogWarning("RewardManager: no hay DeckManager asignado; la recompensa no se añadió al mazo.");
        }

        _currentOptions.Clear();
        return true;
    }

    /// <summary>Atajo para UI: elige por índice en <see cref="CurrentOptions"/>.</summary>
    public bool ApplyRewardAt(int index)
    {
        if (index < 0 || index >= _currentOptions.Count)
        {
            return false;
        }

        return ApplyReward(_currentOptions[index]);
    }

    private bool ContainsOption(CardData selected)
    {
        for (int i = 0; i < _currentOptions.Count; i++)
        {
            if (_currentOptions[i] == selected)
            {
                return true;
            }
        }

        return false;
    }
}