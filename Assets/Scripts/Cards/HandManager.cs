using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// Controla la mano: saca vistas de un pool y las coloca en abanico.
/// Las cartas se crean al arrancar y se desactivan al salir de la mano.
/// </summary>
public class HandManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform handContainer;
    [SerializeField] private GameObject cardUIPrefab;
    [SerializeField] private DeckManager deckManager;
    [SerializeField] private EnergyManager energyManager;
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private EnemyController enemy;
    [SerializeField] private int cardsDrawnPerTurn = 5;
    [SerializeField] private int poolSize = 12;

    [Header("Layout en abanico")]
    [SerializeField] private float maxHorizontalSpacing = 140f;
    [SerializeField] private float minHorizontalSpacing = 70f;
    [SerializeField] private float maxFanAngle = 12f;
    [SerializeField] private float arcHeight = 28f;
    [SerializeField] private int maxCardsForFullSpread = 5;

    private readonly List<CardUI> _cardsInHand = new List<CardUI>();
    private readonly List<CardUI> _pool = new List<CardUI>();

    public int HandCount => _cardsInHand.Count;
    public int PoolCount => _pool.Count;

    private void Awake()
    {
        WarmPool();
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
        for (int i = 0; i < _cardsInHand.Count; i++)
        {
            CardUI card = _cardsInHand[i];
            if (card != null)
            {
                card.BindVisuals();
            }
        }
    }

    private void Start()
    {
        BeginPlayerTurn();
    }

    /// <summary>
    /// Inicio de turno: roba <see cref="cardsDrawnPerTurn"/> cartas del draw pile e instancia su CardUI.
    /// Si el draw pile se acaba, DeckManager recicla el discard pile antes de seguir.
    /// </summary>
    public void BeginPlayerTurn()
    {
        if (energyManager != null)
        {
            energyManager.BeginTurn();
        }

        if (deckManager == null)
        {
            Debug.LogWarning("HandManager: no hay DeckManager asignado; la mano no se reparte.");
            return;
        }

        int drawCount = cardsDrawnPerTurn;
        for (int i = 0; i < drawCount; i++)
        {
            CardData card = deckManager.DrawCard();
            if (card == null)
            {
                return;
            }

            AddCardToHand(card);
        }
    }

    /// <summary>
    /// Juega la carta si hay energía para su coste. Si no, la deja en la mano.
    /// </summary>
    public bool TryPlayCard(CardUI cardUI)
    {
        if (cardUI == null || cardUI.Data == null)
        {
            return false;
        }

        if (energyManager == null)
        {
            Debug.LogWarning("HandManager: no hay EnergyManager; la jugada se rechaza.");
            return false;
        }

        if (!energyManager.TrySpend(cardUI.Data.energyCost))
        {
            return false;
        }

        ResolveCardEffects(cardUI.Data);
        RemoveCardFromHand(cardUI);
        return true;
    }

    /// <summary>
    /// Aplica el daño al enemigo y el bloque al jugador. Un valor de 0 no cambia esa estadística.
    /// </summary>
    private void ResolveCardEffects(CardData data)
    {
        if (data.damageValue > 0)
        {
            if (enemy != null)
            {
                enemy.TakeDamage(data.damageValue);
            }
            else
            {
                Debug.LogWarning("HandManager: no hay enemigo; el daño no se aplica.");
            }
        }

        if (data.blockValue > 0)
        {
            if (playerStats != null)
            {
                playerStats.GainBlock(data.blockValue);
            }
            else
            {
                Debug.LogWarning("HandManager: no hay PlayerStats; el bloque no se aplica.");
            }
        }
    }

    public void AddCardToHand(CardData data)
    {
        if (data == null || cardUIPrefab == null || handContainer == null)
        {
            Debug.LogWarning("HandManager: faltan referencias o CardData nulo.");
            return;
        }

        CardUI cardUI = RentCard();
        if (cardUI == null)
        {
            return;
        }

        cardUI.Initialize(data, this);
        _cardsInHand.Add(cardUI);
        UpdateHandLayout();
    }

    public void RemoveCardFromHand(CardUI cardUI)
    {
        if (cardUI == null)
        {
            return;
        }

        CardData data = cardUI.Data;
        _cardsInHand.Remove(cardUI);
        if (deckManager != null)
        {
            deckManager.Discard(data);
        }

        ReleaseCard(cardUI);
        UpdateHandLayout();
    }

    /// <summary>
    /// Manda toda la mano al discard pile y devuelve las vistas al pool.
    /// </summary>
    public void DiscardHand()
    {
        if (_cardsInHand.Count == 0)
        {
            return;
        }

        var snapshot = new List<CardUI>(_cardsInHand);
        for (int i = 0; i < snapshot.Count; i++)
        {
            RemoveCardFromHand(snapshot[i]);
        }
    }

    /// <summary>
    /// Recalcula posición, rotación y sibling index según el recuento actual.
    /// </summary>
    public void UpdateHandLayout()
    {
        int count = _cardsInHand.Count;
        if (count == 0)
        {
            return;
        }

        float spacing = CalculateSpacing(count);
        float middleIndex = (count - 1) * 0.5f;

        for (int i = 0; i < count; i++)
        {
            CardUI card = _cardsInHand[i];
            if (card == null)
            {
                continue;
            }

            float offsetFromCenter = i - middleIndex;
            float x = offsetFromCenter * spacing;
            float normalized = count == 1 ? 0f : offsetFromCenter / middleIndex;
            float y = -normalized * normalized * arcHeight;
            float zRotation = count == 1 ? 0f : Mathf.Lerp(maxFanAngle, -maxFanAngle, i / (float)(count - 1));

            RectTransform rect = (RectTransform)card.transform;
            rect.localPosition = new Vector3(x, y, 0f);
            rect.localRotation = Quaternion.Euler(0f, 0f, zRotation);
            rect.localScale = Vector3.one;
            rect.SetSiblingIndex(i);

            card.HandIndex = i;
            card.CaptureHandTransform();
        }
    }

    private void WarmPool()
    {
        if (cardUIPrefab == null || handContainer == null)
        {
            Debug.LogWarning("HandManager: no se puede crear el pool sin prefab o contenedor.");
            return;
        }

        int count = poolSize < 1 ? 1 : poolSize;
        for (int i = 0; i < count; i++)
        {
            CardUI card = CreatePooledCard();
            if (card == null)
            {
                return;
            }

            _pool.Add(card);
        }
    }

    private CardUI RentCard()
    {
        for (int i = 0; i < _pool.Count; i++)
        {
            CardUI card = _pool[i];
            if (card != null && !card.gameObject.activeSelf)
            {
                card.gameObject.SetActive(true);
                return card;
            }
        }

        CardUI created = CreatePooledCard();
        if (created == null)
        {
            return null;
        }

        _pool.Add(created);
        created.gameObject.SetActive(true);
        return created;
    }

    private void ReleaseCard(CardUI card)
    {
        if (card == null)
        {
            return;
        }

        card.PrepareForPool();
        card.gameObject.SetActive(false);
    }

    private CardUI CreatePooledCard()
    {
        GameObject instance = Instantiate(cardUIPrefab, handContainer);
        CardUI card = instance.GetComponent<CardUI>();
        if (card == null)
        {
            Debug.LogError("HandManager: el prefab no tiene CardUI.");
            Destroy(instance);
            return null;
        }

        instance.SetActive(false);
        return card;
    }

    private float CalculateSpacing(int count)
    {
        if (count <= 1)
        {
            return 0f;
        }

        float t = Mathf.InverseLerp(2f, maxCardsForFullSpread, count);
        return Mathf.Lerp(maxHorizontalSpacing, minHorizontalSpacing, t);
    }
}
