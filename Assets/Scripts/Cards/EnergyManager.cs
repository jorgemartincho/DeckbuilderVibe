using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// Energía del turno. Empieza en el máximo y solo baja cuando una carta se puede pagar.
/// </summary>
public class EnergyManager : MonoBehaviour
{
    [SerializeField] private int maxEnergy = 3;
    [SerializeField] private TextMeshProUGUI energyLabel;

    public int Current { get; private set; }
    public int MaxEnergy => maxEnergy;

    private void Awake()
    {
        Current = maxEnergy;
        RefreshLabel();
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
        RefreshLabel();
    }

    /// <summary>
    /// Restaura la energía al máximo al empezar el turno.
    /// </summary>
    public void BeginTurn()
    {
        Current = maxEnergy;
        RefreshLabel();
    }

    /// <summary>
    /// Resta el coste si alcanza. No cambia la energía cuando devuelve false.
    /// </summary>
    public bool TrySpend(int cost)
    {
        if (cost < 0 || Current < cost)
        {
            return false;
        }

        Current -= cost;
        RefreshLabel();
        return true;
    }

    private void RefreshLabel()
    {
        if (energyLabel == null)
        {
            return;
        }

        energyLabel.text = "<size=36>" + GameText.Ui("energy") + "</size>\n" + Current;
    }
}
