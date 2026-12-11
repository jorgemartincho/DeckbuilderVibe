using UnityEngine;

/// <summary>
/// Encoge este rect al área segura de la pantalla para que el HUD no quede bajo el notch ni la barra de gestos.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaRect : MonoBehaviour
{
    private RectTransform _rect;
    private Rect _appliedSafeArea;
    private int _appliedWidth = -1;
    private int _appliedHeight = -1;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        Apply();
    }

    private void Update()
    {
        Rect safe = Screen.safeArea;
        if (safe == _appliedSafeArea && Screen.width == _appliedWidth && Screen.height == _appliedHeight)
        {
            return;
        }

        Apply();
    }

    private void Apply()
    {
        if (_rect == null)
        {
            _rect = (RectTransform)transform;
        }

        Rect safe = Screen.safeArea;
        _appliedSafeArea = safe;
        _appliedWidth = Screen.width;
        _appliedHeight = Screen.height;
        if (_appliedWidth <= 0 || _appliedHeight <= 0)
        {
            return;
        }

        Vector2 anchorMin = safe.position;
        Vector2 anchorMax = safe.position + safe.size;
        anchorMin.x /= _appliedWidth;
        anchorMin.y /= _appliedHeight;
        anchorMax.x /= _appliedWidth;
        anchorMax.y /= _appliedHeight;
        _rect.anchorMin = anchorMin;
        _rect.anchorMax = anchorMax;
        _rect.offsetMin = Vector2.zero;
        _rect.offsetMax = Vector2.zero;
    }
}
