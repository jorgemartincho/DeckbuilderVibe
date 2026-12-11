using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// Mazo de combate en runtime: draw pile barajado y discard pile.
/// Guarda referencias a <see cref="CardData"/> (assets). No instancia vistas.
/// </summary>
[DefaultExecutionOrder(-100)]
public class DeckManager : MonoBehaviour
{
    [Header("Mazo inicial")]
    [Tooltip("Cartas del mazo al empezar el combate. El orden del inspector no se conserva: se copia y se baraja.")]
    [SerializeField] private List<CardData> startingDeck = new List<CardData>();

    [Header("Contadores")]
    [SerializeField] private TextMeshProUGUI drawCountLabel;
    [SerializeField] private TextMeshProUGUI discardCountLabel;

    // El tope del draw pile es el último índice (pop O(1) en un paso posterior).
    private readonly List<CardData> _drawPile = new List<CardData>();
    private readonly List<CardData> _discardPile = new List<CardData>();

    public IReadOnlyList<CardData> DrawPile => _drawPile;
    public IReadOnlyList<CardData> DiscardPile => _discardPile;
    public int DrawCount => _drawPile.Count;
    public int DiscardCount => _discardPile.Count;
    public int RunDeckCardCount => startingDeck.Count;

    private void Start()
    {
        ResetCombatDeck();
    }

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    private void OnLocaleChanged(Locale locale)
    {
        RefreshPileLabels();
    }

    /// <summary>
    /// Baraja de nuevo el mazo inicial y vacía el discard pile.
    /// </summary>
    public void ResetCombatDeck()
    {
        InitializeCombatDeck(startingDeck);
    }

    /// <summary>
    /// Añade una carta al mazo de la run (persiste entre encuentros hasta reiniciar la escena).
    /// </summary>
    public void AddCardToRunDeck(CardData card)
    {
        if (card == null)
        {
            return;
        }

        startingDeck.Add(card);
    }

    /// <summary>
    /// Prepara el combate: copia el mazo a un draw pile barajado (Fisher-Yates) y vacía el discard.
    /// Se puede llamar de nuevo para reiniciar el combate. No modifica la lista de entrada.
    /// </summary>
    public void InitializeCombatDeck(IReadOnlyList<CardData> cards)
    {
        _drawPile.Clear();
        _discardPile.Clear();

        if (cards == null || cards.Count == 0)
        {
            RefreshPileLabels();
            return;
        }

        if (_drawPile.Capacity < cards.Count)
        {
            _drawPile.Capacity = cards.Count;
        }

        int skipped = 0;
        for (int i = 0; i < cards.Count; i++)
        {
            CardData card = cards[i];
            if (card == null)
            {
                skipped++;
                continue;
            }

            _drawPile.Add(card);
        }

        if (skipped > 0)
        {
            Debug.LogWarning($"DeckManager: se omitieron {skipped} cartas nulas al armar el draw pile.");
        }

        RefreshPileLabels();

        ShuffleFisherYates(_drawPile, new System.Random(CreateSessionSeed()));
    }

    /// <summary>
    /// Mete una carta jugada en el discard pile. Ignora null.
    /// </summary>
    public void Discard(CardData card)
    {
        if (card == null)
        {
            return;
        }

        _discardPile.Add(card);
        RefreshPileLabels();
    }

    /// <summary>
    /// Saca la carta del tope del draw pile (último índice).
    /// Si el draw pile está vacío, baraja el discard pile de vuelta antes de robar.
    /// Null solo cuando ambos piles están vacíos.
    /// </summary>
    public CardData DrawCard()
    {
        if (_drawPile.Count == 0)
        {
            RecycleDiscardIntoDraw();
        }

        if (_drawPile.Count == 0)
        {
            RefreshPileLabels();
            return null;
        }

        int top = _drawPile.Count - 1;
        CardData card = _drawPile[top];
        _drawPile.RemoveAt(top);
        RefreshPileLabels();
        return card;
    }

    /// <summary>
    /// Pasa todo el discard pile al draw pile y lo baraja. No toca cartas que ya estaban en el draw pile.
    /// </summary>
    private void RecycleDiscardIntoDraw()
    {
        int count = _discardPile.Count;
        if (count == 0)
        {
            return;
        }

        if (_drawPile.Capacity < count)
        {
            _drawPile.Capacity = count;
        }

        for (int i = 0; i < count; i++)
        {
            _drawPile.Add(_discardPile[i]);
        }

        _discardPile.Clear();
        ShuffleFisherYates(_drawPile, new System.Random(CreateSessionSeed()));
    }

    /// <summary>
    /// Semilla distinta en cada inicio de combate. No usa <see cref="UnityEngine.Random"/>,
    /// que vive en memoria nativa y se repite entre sesiones del Editor.
    /// </summary>
    private static int CreateSessionSeed()
    {
        return Guid.NewGuid().GetHashCode() ^ Environment.TickCount;
    }

    /// <summary>
    /// Fisher-Yates in-place. <see cref="System.Random.Next(int, int)"/> excluye el máximo.
    /// </summary>
    private static void ShuffleFisherYates(List<CardData> pile, System.Random rng)
    {
        for (int i = pile.Count - 1; i > 0; i--)
        {
            int j = rng.Next(0, i + 1);
            CardData swap = pile[i];
            pile[i] = pile[j];
            pile[j] = swap;
        }
    }

    private void RefreshPileLabels()
    {
        if (drawCountLabel != null)
        {
            drawCountLabel.text = "<size=28>" + GameText.Ui("draw") + "</size>\n" + _drawPile.Count;
        }

        if (discardCountLabel != null)
        {
            discardCountLabel.text = "<size=28>" + GameText.Ui("discard") + "</size>\n" + _discardPile.Count;
        }
    }
}
