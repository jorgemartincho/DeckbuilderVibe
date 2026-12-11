using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// Vida y bloque del jugador. Se inicializan al empezar el combate, no en cada turno.
/// </summary>
public class PlayerStats : MonoBehaviour
{
    [SerializeField] private int maxHp = 80;
    [SerializeField] private TextMeshProUGUI statsLabel;

    private FloatingTextManager _floatingText;

    public int CurrentHp { get; private set; }
    public int MaxHp => maxHp;
    public int Block { get; private set; }

    private void Start()
    {
        BeginCombat();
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
    /// Empieza el combate con la vida al máximo y sin bloque.
    /// </summary>
    public void BeginCombat()
    {
        CurrentHp = maxHp;
        Block = 0;
        RefreshLabel();
    }

    /// <summary>
    /// El siguiente encuentro empieza sin bloque. La vida se conserva.
    /// </summary>
    public void ClearBlock()
    {
        Block = 0;
        RefreshLabel();
    }

    /// <summary>
    /// El bloque absorbe primero. La vida no baja de 0. Un daño de 0 o menos no cambia nada.
    /// </summary>
    public void TakeDamage(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        int absorbed = amount < Block ? amount : Block;
        Block -= absorbed;
        int remaining = amount - absorbed;
        CurrentHp -= remaining;
        if (CurrentHp < 0)
        {
            CurrentHp = 0;
        }

        RefreshLabel();
        ShowCombatText(true, amount);
    }

    /// <summary>
    /// Suma bloque. Una cantidad de 0 o menos no cambia nada.
    /// </summary>
    public void GainBlock(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        Block += amount;
        RefreshLabel();
        ShowCombatText(false, amount);
    }

    private void ShowCombatText(bool damage, int amount)
    {
        if (statsLabel == null)
        {
            return;
        }

        if (_floatingText == null)
        {
            _floatingText = FindAnyObjectByType<FloatingTextManager>();
        }

        if (_floatingText == null)
        {
            return;
        }

        if (damage)
        {
            _floatingText.ShowDamage(statsLabel.rectTransform, amount);
        }
        else
        {
            _floatingText.ShowBlock(statsLabel.rectTransform, amount);
        }
    }

    private void RefreshLabel()
    {
        if (statsLabel == null)
        {
            return;
        }

        statsLabel.text = CurrentHp + "/" + maxHp + "\n" + GameText.Ui("block", Block);
    }
}
