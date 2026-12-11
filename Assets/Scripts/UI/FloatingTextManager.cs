using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Muestra un número temporal cuando se aplica daño o bloque. El texto sube y se desvanece.
/// Las instancias se reciclan; no se destruyen en cada golpe.
/// </summary>
public class FloatingTextManager : MonoBehaviour
{
    private sealed class FloatEntry
    {
        public RectTransform Rect;
        public TextMeshProUGUI Label;
        public Coroutine Routine;
    }

    [SerializeField] private TextMeshProUGUI floatingTextPrefab;
    [SerializeField] private RectTransform layer;
    [SerializeField] private float duration = 0.8f;
    [SerializeField] private float rise = 120f;
    [SerializeField] private int prewarmCount = 4;

    private readonly List<FloatEntry> _pool = new List<FloatEntry>();
    private readonly Color _damageColor = new Color(1f, 0.35f, 0.3f, 1f);
    private readonly Color _blockColor = new Color(0.55f, 0.82f, 1f, 1f);
    private int _spawnIndex;
    private bool _missingPrefabWarned;

    private void Awake()
    {
        if (layer == null)
        {
            layer = (RectTransform)transform;
        }

        for (int i = 0; i < prewarmCount; i++)
        {
            CreateEntry();
        }
    }

    /// <summary>
    /// Número de daño junto al objetivo, por ejemplo "-6".
    /// </summary>
    public void ShowDamage(RectTransform anchor, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        ShowOnAnchor(anchor, "-" + amount, _damageColor);
    }

    /// <summary>
    /// Número de bloque junto al objetivo, por ejemplo "+5".
    /// </summary>
    public void ShowBlock(RectTransform anchor, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        ShowOnAnchor(anchor, "+" + amount, _blockColor);
    }

    /// <summary>
    /// Coloca el texto en un punto de mundo. En un canvas overlay el punto de un RectTransform sirve igual.
    /// </summary>
    public void ShowAtWorldPoint(Vector3 worldPoint, string text, Color color)
    {
        if (layer == null || string.IsNullOrEmpty(text))
        {
            return;
        }

        Camera camera = CanvasCamera();
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, worldPoint);
        ShowAtScreenPoint(screen, text, color);
    }

    /// <summary>
    /// Coloca el texto en coordenadas de pantalla.
    /// </summary>
    public void ShowAtScreenPoint(Vector2 screenPoint, string text, Color color)
    {
        if (layer == null || string.IsNullOrEmpty(text))
        {
            return;
        }

        Camera camera = CanvasCamera();
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screenPoint, camera, out Vector2 local))
        {
            return;
        }

        Spawn(local, text, color);
    }

    private void ShowOnAnchor(RectTransform anchor, string text, Color color)
    {
        if (anchor == null)
        {
            return;
        }

        Vector3 world = anchor.TransformPoint(anchor.rect.center);
        ShowAtWorldPoint(world, text, color);
    }

    private void Spawn(Vector2 localPoint, string text, Color color)
    {
        FloatEntry entry = Rent();
        if (entry == null)
        {
            return;
        }

        if (entry.Routine != null)
        {
            StopCoroutine(entry.Routine);
            entry.Routine = null;
        }

        float xOffset = (_spawnIndex % 3 - 1) * 28f;
        _spawnIndex++;
        Vector2 start = localPoint + new Vector2(xOffset, 36f);

        entry.Rect.anchoredPosition = start;
        entry.Rect.SetAsLastSibling();
        entry.Label.text = text;
        entry.Label.color = color;
        entry.Rect.gameObject.SetActive(true);
        entry.Routine = StartCoroutine(FloatRoutine(entry, start, color));
    }

    private IEnumerator FloatRoutine(FloatEntry entry, Vector2 start, Color color)
    {
        float elapsed = 0f;
        float length = duration <= 0f ? 0.8f : duration;
        while (elapsed < length)
        {
            float dt = Time.deltaTime;
            if (dt > 0.05f)
            {
                dt = 0.05f;
            }

            elapsed += dt;
            float t = elapsed / length;
            if (t > 1f)
            {
                t = 1f;
            }

            entry.Rect.anchoredPosition = new Vector2(start.x, start.y + rise * t);
            color.a = 1f - t;
            entry.Label.color = color;
            yield return null;
        }

        entry.Routine = null;
        entry.Rect.gameObject.SetActive(false);
    }

    private FloatEntry Rent()
    {
        for (int i = 0; i < _pool.Count; i++)
        {
            FloatEntry entry = _pool[i];
            if (entry.Rect != null && !entry.Rect.gameObject.activeSelf)
            {
                return entry;
            }
        }

        return CreateEntry();
    }

    private FloatEntry CreateEntry()
    {
        if (floatingTextPrefab == null || layer == null)
        {
            if (!_missingPrefabWarned)
            {
                _missingPrefabWarned = true;
                Debug.LogWarning("FloatingTextManager: falta el prefab de texto flotante.");
            }

            return null;
        }

        TextMeshProUGUI label = Instantiate(floatingTextPrefab, layer);
        label.raycastTarget = false;
        label.gameObject.SetActive(false);
        FloatEntry entry = new FloatEntry
        {
            Rect = label.rectTransform,
            Label = label
        };
        _pool.Add(entry);
        return entry;
    }

    private Camera CanvasCamera()
    {
        Canvas canvas = layer.GetComponentInParent<Canvas>();
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            return null;
        }

        return canvas.worldCamera;
    }
}
