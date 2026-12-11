using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Vigila el fin del combate. Vida del enemigo a 0 abre la victoria; vida del jugador a 0 abre la derrota.
/// </summary>
[DefaultExecutionOrder(100)]
public class GameManager : MonoBehaviour
{
    public enum Outcome
    {
        None,
        Victory,
        Defeat
    }

    public static GameManager Instance { get; private set; }

    [SerializeField] private PlayerStats player;
    [SerializeField] private EnemyController enemy;
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject defeatPanel;
    [SerializeField] private EncounterManager encounters;
    [SerializeField] private RewardManager rewards;
    [FormerlySerializedAs("victoryRestartButton")]
    [SerializeField] private Button victoryContinueButton;
    [SerializeField] private Button defeatRestartButton;

    public Outcome CurrentOutcome { get; private set; } = Outcome.None;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        HidePanels();
        Listen(victoryContinueButton, Continue, true);
        Listen(defeatRestartButton, Restart, true);
    }

    private void OnDestroy()
    {
        Listen(victoryContinueButton, Continue, false);
        Listen(defeatRestartButton, Restart, false);
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void LateUpdate()
    {
        if (CurrentOutcome != Outcome.None)
        {
            return;
        }

        if (player != null && player.CurrentHp <= 0)
        {
            ShowDefeat();
            return;
        }

        if (enemy != null && enemy.CurrentHp <= 0)
        {
            ShowVictory();
        }
    }

    /// <summary>
    /// Cierra la victoria y entra al siguiente encuentro. Si no hay otro, reinicia la run.
    /// </summary>
    public void Continue()
    {
        if (rewards != null && rewards.HasPendingRewards)
        {
            Debug.LogWarning(
                "GameManager: elige una recompensa (RewardManager.ApplyReward) antes de continuar.");
            return;
        }

        CurrentOutcome = Outcome.None;
        HidePanels();
        if (encounters != null && encounters.TryAdvance())
        {
            return;
        }

        Restart();
    }

    /// <summary>
    /// Vuelve a cargar el combate actual.
    /// </summary>
    public void Restart()
    {
        Scene scene = gameObject.scene;
        if (scene.buildIndex >= 0)
        {
            SceneManager.LoadScene(scene.buildIndex);
            return;
        }

        SceneManager.LoadScene(scene.name);
    }

    private void ShowVictory()
    {
        CurrentOutcome = Outcome.Victory;
        HidePanels();
        if (rewards != null)
        {
            rewards.GenerateRewards();
        }

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
    }

    private void ShowDefeat()
    {
        CurrentOutcome = Outcome.Defeat;
        HidePanels();
        if (defeatPanel != null)
        {
            defeatPanel.SetActive(true);
        }
    }

    private void HidePanels()
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }

        if (defeatPanel != null)
        {
            defeatPanel.SetActive(false);
        }
    }

    private void Listen(Button button, UnityEngine.Events.UnityAction action, bool add)
    {
        if (button == null || action == null)
        {
            return;
        }

        if (add)
        {
            button.onClick.AddListener(action);
        }
        else
        {
            button.onClick.RemoveListener(action);
        }
    }
}
