using TMPro;
using UnityEngine;

/// <summary>
/// Muestra la versión del build (Player Settings / Application.version) en pantalla.
/// Formato: user story, luego el número de build (por ejemplo 1.1.1).
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class BuildVersionLabel : MonoBehaviour
{
    private TextMeshProUGUI _label;

    private void Awake()
    {
        _label = GetComponent<TextMeshProUGUI>();
        _label.raycastTarget = false;
        _label.text = Application.version;
    }
}
