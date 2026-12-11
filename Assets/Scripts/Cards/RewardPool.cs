using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pool de cartas elegibles como recompensa. Crear assets desde Create > Deckbuilder > Reward Pool.
/// </summary>
[CreateAssetMenu(fileName = "NewRewardPool", menuName = "Deckbuilder/Reward Pool")]
public class RewardPool : ScriptableObject
{
    [Header("Cartas elegibles")]
    [SerializeField] private List<CardData> availableCards = new List<CardData>();

    [Header("Pesos por rareza (selección ponderada)")]
    [SerializeField] private float commonWeight = 60f;
    [SerializeField] private float uncommonWeight = 25f;
    [SerializeField] private float rareWeight = 12f;
    [SerializeField] private float epicWeight = 3f;

    /// <summary>
    /// Devuelve hasta <paramref name="count"/> cartas distintas del pool, ponderadas por rareza
    /// (o <see cref="CardData.weightOverride"/> si es mayor que 0).
    /// </summary>
    public List<CardData> GetRandomCards(int count)
    {
        var result = new List<CardData>();
        if (count <= 0 || availableCards == null || availableCards.Count == 0)
        {
            return result;
        }

        var candidates = new List<CardData>();
        for (int i = 0; i < availableCards.Count; i++)
        {
            CardData card = availableCards[i];
            if (card != null)
            {
                candidates.Add(card);
            }
        }

        int picks = Mathf.Min(count, candidates.Count);
        for (int p = 0; p < picks; p++)
        {
            CardData picked = PickWeighted(candidates);
            if (picked == null)
            {
                break;
            }

            result.Add(picked);
            candidates.Remove(picked);
        }

        return result;
    }

    private CardData PickWeighted(List<CardData> candidates)
    {
        if (candidates == null || candidates.Count == 0)
        {
            return null;
        }

        float total = 0f;
        for (int i = 0; i < candidates.Count; i++)
        {
            total += ResolveWeight(candidates[i]);
        }

        if (total <= 0f)
        {
            return candidates[Random.Range(0, candidates.Count)];
        }

        float roll = Random.Range(0f, total);
        float cumulative = 0f;
        for (int i = 0; i < candidates.Count; i++)
        {
            cumulative += ResolveWeight(candidates[i]);
            if (roll < cumulative)
            {
                return candidates[i];
            }
        }

        return candidates[candidates.Count - 1];
    }

    private float ResolveWeight(CardData card)
    {
        if (card == null)
        {
            return 0f;
        }

        if (card.weightOverride > 0f)
        {
            return card.weightOverride;
        }

        return GetDefaultWeightForRarity(card.rarity);
    }

    private float GetDefaultWeightForRarity(CardRarity rarity)
    {
        switch (rarity)
        {
            case CardRarity.Uncommon:
                return uncommonWeight;
            case CardRarity.Rare:
                return rareWeight;
            case CardRarity.Epic:
                return epicWeight;
            default:
                return commonWeight;
        }
    }
}