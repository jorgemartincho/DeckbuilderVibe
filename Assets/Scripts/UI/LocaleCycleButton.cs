using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

/// <summary>
/// Cicla EN, ES y PT y guarda la elección en el mismo PlayerPrefs que usa el arranque.
/// </summary>
public class LocaleCycleButton : MonoBehaviour
{
    public const string PreferenceKey = "selected-locale";

    static readonly string[] Codes = { "en", "es", "pt" };

    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI label;

    private void Awake()
    {
        if (button != null)
        {
            button.onClick.AddListener(Cycle);
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(Cycle);
        }
    }

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
        RefreshLabel();
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    public void Cycle()
    {
        string current = CurrentCode();
        int index = 0;
        for (int i = 0; i < Codes.Length; i++)
        {
            if (Codes[i] == current)
            {
                index = i;
                break;
            }
        }

        Apply(Codes[(index + 1) % Codes.Length]);
    }

    public void Apply(string code)
    {
        Locale locale = LocalizationSettings.AvailableLocales.GetLocale(code);
        if (locale == null)
        {
            return;
        }

        LocalizationSettings.SelectedLocale = locale;
        PlayerPrefs.SetString(PreferenceKey, locale.Identifier.Code);
        PlayerPrefs.Save();
        RefreshLabel();
    }

    private void OnLocaleChanged(Locale locale)
    {
        RefreshLabel();
    }

    private void RefreshLabel()
    {
        if (label == null)
        {
            return;
        }

        label.text = CurrentCode().ToUpperInvariant();
    }

    private static string CurrentCode()
    {
        Locale locale = LocalizationSettings.SelectedLocale;
        if (locale == null || string.IsNullOrEmpty(locale.Identifier.Code))
        {
            return Codes[0];
        }

        return locale.Identifier.Code;
    }
}
