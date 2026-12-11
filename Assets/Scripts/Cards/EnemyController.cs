using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

/// <summary>
/// Enemigo de combate: vida, bloque, y la acción que prepara para el turno que viene.
/// </summary>
public class EnemyController : MonoBehaviour
{
    public enum EnemyIntent
    {
        Attack,
        Defend
    }

    [Header("Estadísticas")]
    [SerializeField] private int maxHp = 40;

    [Header("Acciones")]
    [SerializeField] private int attackDamage = 6;
    [SerializeField] private int defendBlock = 5;

    [Header("Vista")]
    [SerializeField] private TextMeshProUGUI nameLabel;
    [SerializeField] private TextMeshProUGUI hpLabel;
    [SerializeField] private Image intentIcon;
    [SerializeField] private TextMeshProUGUI intentValueLabel;
    [SerializeField] private Sprite attackIntentSprite;
    [SerializeField] private Sprite defendIntentSprite;
    [SerializeField] private string displayName = "Enemy";

    private int _preparedCount;
    private FloatingTextManager _floatingText;
    private string _contentId;

    public int CurrentHp { get; private set; }
    public int MaxHp => maxHp;
    public int Block { get; private set; }
    public EnemyIntent Intent { get; private set; }
    public int IntentValue { get; private set; }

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
        RefreshView();
    }

    /// <summary>
    /// Empieza el combate con vida al máximo, sin bloque, y la primera acción ya preparada.
    /// </summary>
    public void BeginCombat()
    {
        CurrentHp = maxHp;
        Block = 0;
        _preparedCount = 0;
        PrepareAction();
    }

    /// <summary>
    /// Carga otro encuentro y empieza ese combate con vida llena.
    /// </summary>
    public void LoadEncounter(EnemyData data)
    {
        if (data == null)
        {
            return;
        }

        maxHp = data.maxHp;
        attackDamage = data.attackDamage;
        defendBlock = data.defendBlock;
        _contentId = data.id;
        displayName = data.displayName;
        BeginCombat();
    }

    /// <summary>
    /// Calcula la próxima acción y la muestra encima del enemigo.
    /// Alterna ataque y defensa. No la ejecuta.
    /// </summary>
    public void PrepareAction()
    {
        if (_preparedCount % 2 == 0)
        {
            Intent = EnemyIntent.Attack;
            IntentValue = attackDamage;
        }
        else
        {
            Intent = EnemyIntent.Defend;
            IntentValue = defendBlock;
        }

        _preparedCount++;
        RefreshView();
    }

    /// <summary>
    /// Ejecuta la acción ya mostrada: el ataque pega al jugador y la defensa suma bloque.
    /// </summary>
    public void ExecutePreparedAction(PlayerStats player)
    {
        if (Intent == EnemyIntent.Attack)
        {
            if (player != null)
            {
                player.TakeDamage(IntentValue);
            }

            return;
        }

        GainBlock(IntentValue);
    }

    /// <summary>
    /// El bloque absorbe primero. La vida no baja de 0.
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

        RefreshView();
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
        RefreshView();
        ShowCombatText(false, amount);
    }

    private void ShowCombatText(bool damage, int amount)
    {
        if (hpLabel == null)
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
            _floatingText.ShowDamage(hpLabel.rectTransform, amount);
        }
        else
        {
            _floatingText.ShowBlock(hpLabel.rectTransform, amount);
        }
    }

    private void RefreshView()
    {
        if (nameLabel != null)
        {
            nameLabel.text = LocalizedName();
        }

        if (hpLabel != null)
        {
            hpLabel.text = CurrentHp + "/" + maxHp + "\n" + GameText.Ui("block", Block);
        }

        bool attacking = Intent == EnemyIntent.Attack;
        if (intentIcon != null)
        {
            intentIcon.sprite = attacking ? attackIntentSprite : defendIntentSprite;
            intentIcon.enabled = intentIcon.sprite != null;
        }

        if (intentValueLabel != null)
        {
            intentValueLabel.text = IntentValue.ToString();
            intentValueLabel.color = attacking
                ? new Color(1f, 0.45f, 0.38f, 1f)
                : new Color(0.55f, 0.82f, 1f, 1f);
        }
    }

    private string LocalizedName()
    {
        if (string.IsNullOrEmpty(_contentId))
        {
            return displayName;
        }

        string value = GameText.Content(_contentId + "_name");
        if (string.IsNullOrEmpty(value) || value == _contentId + "_name")
        {
            return displayName;
        }

        return value;
    }
}
