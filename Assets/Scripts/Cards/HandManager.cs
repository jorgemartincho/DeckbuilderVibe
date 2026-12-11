using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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

    [Header("Gesto de la mano")]
    [SerializeField] private float directionLockPixels = 24f;
    [SerializeField] private float openLift = 120f;
    [SerializeField] private float openScale = 1.45f;
    [SerializeField] private float playCommitPixels = 72f;
    [SerializeField] private float closeDuration = 0.18f;

    private enum HandGestureMode
    {
        Idle,
        Pending,
        Browse,
        Play
    }

    private readonly List<CardUI> _cardsInHand = new List<CardUI>();
    private readonly List<CardUI> _pool = new List<CardUI>();

    private HandGestureMode _gestureMode = HandGestureMode.Idle;
    private CardUI _gestureCard;
    private CardUI _openCard;
    private CardUI _playCard;
    private Vector2 _pressScreen;
    private float _browseAnchorY;
    private bool _gestureResolved;
    private Coroutine _closeRoutine;
    private CardUI _closingCard;
    private Vector3 _closeStartPosition;
    private Quaternion _closeStartRotation;
    private Vector3 _closeStartScale;

    public bool BlocksCardHover => _gestureMode != HandGestureMode.Idle || _closeRoutine != null;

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
        DetachGestureCard(cardUI);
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

            card.HandIndex = i;
            if (card == _playCard)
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

            card.CaptureHandTransform();
        }

        if (_playCard != null)
        {
            _playCard.BringToFront();
        }
        else if (_gestureMode == HandGestureMode.Browse && _openCard != null)
        {
            _openCard.ApplyOpenVisual(openLift, openScale);
        }
    }

    public void OnCardPointerDown(CardUI card, PointerEventData eventData)
    {
        if (card == null || _gestureMode != HandGestureMode.Idle)
        {
            return;
        }

        CancelCloseAndSnap();
        RestoreOtherCards(null);
        card.PrepareForGesture();
        _gestureCard = card;
        _pressScreen = eventData.position;
        _browseAnchorY = eventData.position.y;
        _gestureResolved = false;
        _playCard = null;
        _openCard = null;
        _gestureMode = HandGestureMode.Pending;
    }

    public void OnCardDrag(CardUI card, PointerEventData eventData)
    {
        if (_gestureResolved || card == null || card != _gestureCard)
        {
            return;
        }

        Vector2 delta = eventData.position - _pressScreen;
        if (_gestureMode == HandGestureMode.Pending)
        {
            float lockDistance = directionLockPixels < 1f ? 1f : directionLockPixels;
            if (delta.sqrMagnitude < lockDistance * lockDistance)
            {
                return;
            }

            if (delta.y > 0f && Mathf.Abs(delta.y) >= Mathf.Abs(delta.x))
            {
                BeginPlay(card, eventData);
            }
            else
            {
                _gestureMode = HandGestureMode.Browse;
                _browseAnchorY = _pressScreen.y;
                OpenCard(FindCardNearestToScreen(eventData));
            }

            return;
        }

        if (_gestureMode == HandGestureMode.Browse)
        {
            OpenCard(FindCardNearestToScreen(eventData));
            if (eventData.position.y < _browseAnchorY)
            {
                _browseAnchorY = eventData.position.y;
            }
            else if (eventData.position.y - _browseAnchorY >= playCommitPixels)
            {
                BeginPlay(_openCard != null ? _openCard : card, eventData);
            }

            return;
        }

        if (_gestureMode == HandGestureMode.Play && _playCard != null)
        {
            _playCard.DragToPointer(eventData);
        }
    }

    public void OnCardPointerUp(CardUI card, PointerEventData eventData)
    {
        if (_gestureResolved || card == null || card != _gestureCard)
        {
            return;
        }

        _gestureResolved = true;
        CardUI playCard = _playCard;
        CardUI openCard = _openCard;
        HandGestureMode mode = _gestureMode;
        _playCard = null;
        _openCard = null;
        _gestureCard = null;
        _gestureMode = HandGestureMode.Idle;

        if (mode == HandGestureMode.Play && playCard != null)
        {
            playCard.FinishPlay(eventData);
            return;
        }

        if (mode == HandGestureMode.Browse && openCard != null)
        {
            _closingCard = openCard;
            _closeStartPosition = openCard.transform.localPosition;
            _closeStartRotation = openCard.transform.localRotation;
            _closeStartScale = openCard.transform.localScale;
            _closeRoutine = StartCoroutine(CloseOpenCardRoutine());
        }
    }

    private void BeginPlay(CardUI card, PointerEventData eventData)
    {
        if (card == null)
        {
            return;
        }

        bool keepOpenScale = _openCard == card;
        _openCard = null;
        _playCard = card;
        _gestureMode = HandGestureMode.Play;
        RestoreOtherCards(card);
        card.EnterPlayDrag(keepOpenScale);
        card.DragToPointer(eventData);
    }

    private void OpenCard(CardUI card)
    {
        if (card == null)
        {
            return;
        }

        _openCard = card;
        RestoreOtherCards(card);
        card.ApplyOpenVisual(openLift, openScale);
    }

    private void RestoreOtherCards(CardUI except)
    {
        for (int i = 0; i < _cardsInHand.Count; i++)
        {
            CardUI card = _cardsInHand[i];
            if (card == null || card == except)
            {
                continue;
            }

            card.ApplyHomeVisual();
        }
    }

    private CardUI FindCardNearestToScreen(PointerEventData eventData)
    {
        RectTransform container = handContainer as RectTransform;
        Camera eventCamera = _gestureCard != null ? _gestureCard.GetEventCamera(eventData) : null;
        if (container == null ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                container,
                eventData.position,
                eventCamera,
                out Vector2 localPoint))
        {
            return _gestureCard;
        }

        CardUI nearest = null;
        float nearestDistance = float.MaxValue;
        for (int i = 0; i < _cardsInHand.Count; i++)
        {
            CardUI card = _cardsInHand[i];
            if (card == null)
            {
                continue;
            }

            float dx = card.HomeLocalPosition.x - localPoint.x;
            float distance = dx * dx;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = card;
            }
        }

        return nearest != null ? nearest : _gestureCard;
    }

    private void DetachGestureCard(CardUI card)
    {
        if (card == null)
        {
            return;
        }

        if (_closingCard == card)
        {
            if (_closeRoutine != null)
            {
                StopCoroutine(_closeRoutine);
                _closeRoutine = null;
            }

            _closingCard = null;
        }

        if (_openCard == card)
        {
            _openCard = null;
        }

        if (_playCard == card)
        {
            _playCard = null;
        }

        if (_gestureCard != card)
        {
            return;
        }

        _gestureCard = null;
        _gestureResolved = true;
        _gestureMode = HandGestureMode.Idle;
        if (_openCard != null)
        {
            _openCard.ApplyHomeVisual();
            _openCard = null;
        }
    }

    private void CancelCloseAndSnap()
    {
        if (_closeRoutine != null)
        {
            StopCoroutine(_closeRoutine);
            _closeRoutine = null;
        }

        if (_closingCard != null)
        {
            _closingCard.ApplyHomeVisual();
            _closingCard = null;
        }
    }

    private IEnumerator CloseOpenCardRoutine()
    {
        CardUI card = _closingCard;
        Vector3 startPosition = _closeStartPosition;
        Quaternion startRotation = _closeStartRotation;
        Vector3 startScale = _closeStartScale;
        float duration = closeDuration < 0.01f ? 0.01f : closeDuration;
        float elapsed = 0f;

        if (card != null)
        {
            card.BringToFront();
        }

        while (elapsed < duration)
        {
            if (card == null || !card.gameObject.activeInHierarchy)
            {
                break;
            }

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            RectTransform rect = (RectTransform)card.transform;
            rect.localPosition = Vector3.Lerp(startPosition, card.HomeLocalPosition, eased);
            rect.localRotation = Quaternion.Slerp(startRotation, card.HomeLocalRotation, eased);
            rect.localScale = Vector3.Lerp(startScale, card.HomeLocalScale, eased);
            yield return null;
        }

        if (card != null && card.gameObject.activeInHierarchy && _closingCard == card)
        {
            card.ApplyHomeVisual();
        }

        if (_closingCard == card)
        {
            _closingCard = null;
        }

        _closeRoutine = null;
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
