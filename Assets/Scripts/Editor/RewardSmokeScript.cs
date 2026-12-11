#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Entry points for unity command run_script (reward smoke tests).
/// </summary>
public static class RewardSmokeScript
{
    private const string PoolPath = "Assets/Data/DefaultRewardPool.asset";
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

    public static bool RunEditorPoolTest()
    {
        var pool = AssetDatabase.LoadAssetAtPath<RewardPool>(PoolPath);
        if (pool == null)
        {
            Debug.LogError("RewardSmoke: missing pool at " + PoolPath);
            return false;
        }

        for (int trial = 0; trial < 50; trial++)
        {
            List<CardData> cards = pool.GetRandomCards(3);
            if (cards.Count != 3 || cards.Distinct().Count() != 3)
            {
                Debug.LogError("RewardSmoke: invalid pick at trial " + trial);
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Edit Mode: scene wiring + GenerateRewards/ApplyReward (no Play Mode).
    /// </summary>
    public static bool RunSceneRewardFlowEditMode()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var rewards = Object.FindAnyObjectByType<RewardManager>();
        var deck = Object.FindAnyObjectByType<DeckManager>();
        if (rewards == null || deck == null)
        {
            Debug.LogError("RewardSmoke: RewardManager or DeckManager missing on SampleScene");
            return false;
        }

        rewards.GenerateRewards();
        if (!rewards.HasPendingRewards || rewards.CurrentOptions.Count != 3)
        {
            Debug.LogError("RewardSmoke: scene GenerateRewards did not produce 3 options");
            return false;
        }

        int before = deck.RunDeckCardCount;
        if (!rewards.ApplyRewardAt(0))
        {
            Debug.LogError("RewardSmoke: scene ApplyRewardAt failed");
            return false;
        }

        if (deck.RunDeckCardCount != before + 1)
        {
            Debug.LogError("RewardSmoke: scene deck size not incremented");
            return false;
        }

        Debug.Log("REWARD_SMOKE_SCENE_FLOW_OK");
        return true;
    }

    public static bool RunPlayModeVictoryTest()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("RewardSmoke: Play Mode not running");
            return false;
        }

        var enemy = Object.FindAnyObjectByType<EnemyController>();
        var rewards = Object.FindAnyObjectByType<RewardManager>();
        var deck = Object.FindAnyObjectByType<DeckManager>();
        if (enemy == null || rewards == null || deck == null)
        {
            Debug.LogError("RewardSmoke: missing scene references");
            return false;
        }

        int deckBefore = deck.RunDeckCardCount;
        enemy.TakeDamage(99999);
        for (int i = 0; i < 8; i++)
        {
            EditorApplication.QueuePlayerLoopUpdate();
        }

        if (!rewards.HasPendingRewards || rewards.CurrentOptions.Count != 3)
        {
            Debug.LogError("RewardSmoke: expected 3 rewards, got " + rewards.CurrentOptions.Count);
            return false;
        }

        string names = string.Join(", ", rewards.CurrentOptions.Select(c => c.cardName));
        Debug.Log("RewardSmoke options: " + names);

        if (!rewards.ApplyRewardAt(0))
        {
            Debug.LogError("RewardSmoke: ApplyRewardAt failed");
            return false;
        }

        if (deck.RunDeckCardCount != deckBefore + 1)
        {
            Debug.LogError("RewardSmoke: run deck size mismatch");
            return false;
        }

        GameManager game = GameManager.Instance;
        if (game == null || game.CurrentOutcome != GameManager.Outcome.Victory)
        {
            Debug.LogError("RewardSmoke: expected Victory outcome before Continue");
            return false;
        }

        game.Continue();
        if (game.CurrentOutcome != GameManager.Outcome.None)
        {
            Debug.LogError("RewardSmoke: Continue did not clear outcome");
            return false;
        }

        Debug.Log("REWARD_SMOKE_PLAYMODE_OK deck=" + deck.RunDeckCardCount);
        return true;
    }
}
#endif