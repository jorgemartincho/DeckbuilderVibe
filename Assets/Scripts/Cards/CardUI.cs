using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Vista táctil de una carta: pinta datos y gestiona drag-and-drop en EventSystem.
/// No usa OnMouseDown/Drag/Up (incompatibles con Android).
/// </summary>
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class CardUI : MonoBehaviour,
    IPointerDownHandler,
    IBeginDragHandler,
    IDragHandler,
    IPointerUpHandler,
    IEndDragHandler,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("Bindings UI")]
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI energyCostText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private Image cardImage;

    [Header("Feedback de arrastre")]
    [SerializeField] private float dragScale = 1.12f;
    [SerializeField] private float hoverScale = 1.06f;
    [SerializeField] private float returnDuration = 0.18f;
    [SerializeField, Range(0.2f, 0.9f)]
    [Tooltip("Fracción de la altura de pantalla. Soltar por encima juega la carta.")]
    private float playZoneNormalizedY = 0.45f;
    [SerializeField] private Image playZoneBackground;
    [SerializeField] private Color playZoneRestColor = new Color(0.72f, 0.86f, 1f, 0.06f);
    [SerializeField] private Color playZoneActiveColor = new Color(0.45f, 0.9f, 0.62f, 0.3f);

    private CardData _data;
    private HandManager _hand;
    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;
    private Canvas _canvas;

    private Vector3 _originalLocalPosition;
    private Quaternion _originalLocalRotation;
    private Vector3 _originalLocalScale;
    private int _originalSiblingIndex;

    private bool _isDragging;
    private bool _dropResolved;
    private bool _playZoneLit;
    private Coroutine _returnRoutine;
    private static Image _sharedPlayZone;

    public CardData Data => _data;
    public int HandIndex { get; set; }
    public Vector3 HomeLocalPosition => _originalLocalPosition;
    public Quaternion HomeLocalRotation => _originalLocalRotation;
    public Vector3 HomeLocalScale => _originalLocalScale;

    private void Awake()
    {
        _rectTransform = (RectTransform)transform;
        _canvasGroup = GetComponent<CanvasGroup>();
        _canvas = GetComponentInParent<Canvas>();
        _originalLocalScale = _rectTransform.localScale;
    }

    public void Initialize(CardData data, HandManager hand)
    {
        _data = data;
        _hand = hand;
        BindVisuals();
    }

    private static string LocalizedOrFallback(string key, string fallback, params object[] args)
    {
        string value = GameText.Content(key, args);
        if (string.IsNullOrEmpty(value) || value == key)
        {
            return fallback;
        }

        return value;
    }

    public void BindVisuals()
    {
        if (_data == null)
        {
            return;
        }

        if (nameText != null)
        {
            nameText.text = LocalizedOrFallback(_data.id + "_name", _data.cardName);
        }

        if (energyCostText != null)
        {
            energyCostText.text = _data.energyCost.ToString();
        }

        if (descriptionText != null)
        {
            descriptionText.text = LocalizedOrFallback(
                _data.id + "_description",
                _data.description,
                _data.damageValue,
                _data.blockValue);
        }

        if (cardImage != null)
        {
            cardImage.sprite = _data.cardImage;
            cardImage.enabled = _data.cardImage != null;
        }
    }

    /// <summary>
    /// El HandManager llama esto tras recolocar el abanico.
    /// </summary>
    public void CaptureHandTransform()
    {
        _originalLocalPosition = _rectTransform.localPosition;
        _originalLocalRotation = _rectTransform.localRotation;
        _originalLocalScale = Vector3.one;
        _originalSiblingIndex = _rectTransform.GetSiblingIndex();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_hand != null)
        {
            _hand.OnCardPointerDown(this, eventData);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_hand != null)
        {
            _hand.OnCardDrag(this, eventData);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_hand != null)
        {
            _hand.OnCardDrag(this, eventData);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (_hand != null)
        {
            _hand.OnCardPointerUp(this, eventData);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (_hand != null)
        {
            _hand.OnCardPointerUp(this, eventData);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_isDragging || _returnRoutine != null || (_hand != null && _hand.BlocksCardHover))
        {
            return;
        }

        _rectTransform.localScale = Vector3.one * hoverScale;
        _rectTransform.SetAsLastSibling();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_isDragging || _returnRoutine != null || (_hand != null && _hand.BlocksCardHover))
        {
            return;
        }

        _rectTransform.localScale = _originalLocalScale;
        _rectTransform.SetSiblingIndex(_originalSiblingIndex);
    }

    /// <summary>
    /// Carta abierta en el recorrido: más grande, sin rotación y siempre delante.
    /// </summary>
    public void ApplyOpenVisual(float lift, float scale)
    {
        StopReturnIfRunning();
        _rectTransform.localPosition = _originalLocalPosition + new Vector3(0f, lift, 0f);
        _rectTransform.localRotation = Quaternion.identity;
        _rectTransform.localScale = new Vector3(scale, scale, 1f);
        _rectTransform.SetAsLastSibling();
    }

    public void ApplyHomeVisual()
    {
        _rectTransform.localPosition = _originalLocalPosition;
        _rectTransform.localRotation = _originalLocalRotation;
        _rectTransform.localScale = _originalLocalScale;
        _rectTransform.SetSiblingIndex(_originalSiblingIndex);
    }

    public void BringToFront()
    {
        _rectTransform.SetAsLastSibling();
    }

    /// <summary>
    /// El gesto hacia arriba confirmó que esta carta se agarra para jugarla.
    /// </summary>
    public void EnterPlayDrag(bool keepOpenScale)
    {
        _isDragging = true;
        _dropResolved = false;
        StopReturnIfRunning();
        CacheHomeIfNeeded();

        _canvasGroup.blocksRaycasts = false;
        _rectTransform.SetAsLastSibling();
        _rectTransform.localRotation = Quaternion.identity;
        if (!keepOpenScale)
        {
            _rectTransform.localScale = Vector3.one * dragScale;
        }
    }

    public void DragToPointer(PointerEventData eventData)
    {
        if (!_isDragging)
        {
            return;
        }

        _rectTransform.SetAsLastSibling();
        Camera eventCamera = ResolveEventCamera(eventData);
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                _rectTransform.parent as RectTransform,
                eventData.position,
                eventCamera,
                out Vector3 worldPoint))
        {
            _rectTransform.position = worldPoint;
        }

        UpdatePlayZoneHighlight(eventData.position.y);
    }

    public void FinishPlay(PointerEventData eventData)
    {
        TryResolveDrop(eventData);
    }

    public Camera GetEventCamera(PointerEventData eventData)
    {
        return ResolveEventCamera(eventData);
    }

    public void PrepareForGesture()
    {
        StopReturnIfRunning();
        CacheHomeIfNeeded();
    }

    private void TryResolveDrop(PointerEventData eventData)
    {
        if (_dropResolved)
        {
            return;
        }

        // Tap sin arrastre: no hay drop que resolver.
        if (!_isDragging)
        {
            RestoreRaycasts();
            return;
        }

        _dropResolved = true;
        _isDragging = false;
        ClearPlayZoneHighlight();

        if (IsInPlayZone(eventData.position.y))
        {
            if (_hand != null && _hand.TryPlayCard(this))
            {
                return;
            }

            if (_hand == null)
            {
                DiscardPlayedCard();
                return;
            }

            _returnRoutine = StartCoroutine(ReturnToHandRoutine());
            return;
        }

        _returnRoutine = StartCoroutine(ReturnToHandRoutine());
    }

    private bool IsInPlayZone(float screenY)
    {
        return screenY >= Screen.height * playZoneNormalizedY;
    }

    private void UpdatePlayZoneHighlight(float screenY)
    {
        bool inside = IsInPlayZone(screenY);
        if (inside == _playZoneLit)
        {
            return;
        }

        Image zone = ResolvePlayZone();
        if (zone == null)
        {
            return;
        }

        zone.color = inside ? playZoneActiveColor : playZoneRestColor;
        _playZoneLit = inside;
    }

    private void ClearPlayZoneHighlight()
    {
        if (!_playZoneLit)
        {
            return;
        }

        Image zone = ResolvePlayZone();
        if (zone != null)
        {
            zone.color = playZoneRestColor;
        }

        _playZoneLit = false;
    }

    private Image ResolvePlayZone()
    {
        if (playZoneBackground != null)
        {
            return playZoneBackground;
        }

        if (_sharedPlayZone != null)
        {
            return _sharedPlayZone;
        }

        GameObject found = GameObject.Find("PlayZone");
        if (found == null)
        {
            return null;
        }

        _sharedPlayZone = found.GetComponent<Image>();
        return _sharedPlayZone;
    }

    private void OnDisable()
    {
        ClearPlayZoneHighlight();
    }

    private void DiscardPlayedCard()
    {
        RestoreRaycasts();

        if (_hand != null)
        {
            _hand.RemoveCardFromHand(this);
            return;
        }

        gameObject.SetActive(false);
    }

    /// <summary>
    /// Deja la vista lista para volver al pool. No destruye el objeto.
    /// </summary>
    public void PrepareForPool()
    {
        StopReturnIfRunning();
        ClearPlayZoneHighlight();
        _isDragging = false;
        _dropResolved = false;
        _data = null;
        RestoreRaycasts();
        if (_rectTransform != null)
        {
            _rectTransform.localRotation = Quaternion.identity;
            _rectTransform.localScale = Vector3.one;
        }
    }

    private IEnumerator ReturnToHandRoutine()
    {
        Vector3 startPos = _rectTransform.localPosition;
        Quaternion startRot = _rectTransform.localRotation;
        Vector3 startScale = _rectTransform.localScale;
        float elapsed = 0f;

        while (elapsed < returnDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / returnDuration);
            float eased = t * t * (3f - 2f * t);

            _rectTransform.localPosition = Vector3.Lerp(startPos, _originalLocalPosition, eased);
            _rectTransform.localRotation = Quaternion.Slerp(startRot, _originalLocalRotation, eased);
            _rectTransform.localScale = Vector3.Lerp(startScale, _originalLocalScale, eased);
            yield return null;
        }

        _rectTransform.localPosition = _originalLocalPosition;
        _rectTransform.localRotation = _originalLocalRotation;
        _rectTransform.localScale = _originalLocalScale;
        _rectTransform.SetSiblingIndex(_originalSiblingIndex);
        RestoreRaycasts();
        _returnRoutine = null;
    }

    private void CacheHomeIfNeeded()
    {
        // Si el layout aún no capturó pose, usa la actual como origen.
        if (_originalLocalScale == Vector3.zero)
        {
            CaptureHandTransform();
        }
    }

    private void StopReturnIfRunning()
    {
        if (_returnRoutine == null)
        {
            return;
        }

        StopCoroutine(_returnRoutine);
         _returnRoutine = null;
    }

    private void RestoreRaycasts()
    {
        _canvasGroup.blocksRaycasts = true;
    }

    private Camera ResolveEventCamera(PointerEventData eventData)
    {
        if (eventData.pressEventCamera != null)
        {
            return eventData.pressEventCamera;
        }

        if (_canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            return _canvas.worldCamera;
        }

        return null;
    }
}
