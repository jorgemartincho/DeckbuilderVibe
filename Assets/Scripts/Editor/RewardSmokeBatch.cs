#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Batchmode: Unity.exe -batchmode -executeMethod RewardSmokeBatch.RunEditorPool -quit
/// </summary>
public static class RewardSmokeBatch
{
    private const string MarkerEditorOk = "REWARD_SMOKE_EDITOR_POOL_OK";
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

    public static void RunEditorPool()
    {
        if (!RewardSmokeScript.RunEditorPoolTest())
        {
            Debug.LogError("REWARD_SMOKE_EDITOR_POOL_FAILED");
            EditorApplication.Exit(1);
            return;
        }

        if (!RewardSmokeScript.RunSceneRewardFlowEditMode())
        {
            Debug.LogError("REWARD_SMOKE_SCENE_FLOW_FAILED");
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log(MarkerEditorOk);
        EditorApplication.Exit(0);
    }

    public static void RunPlayModeVictory()
    {
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.EnterPlaymode();

        int framesInPlay = 0;
        bool? success = null;

        for (int tick = 0; tick < 240000; tick++)
        {
            EditorApplication.QueuePlayerLoopUpdate();

            if (!EditorApplication.isPlaying)
            {
                continue;
            }

            framesInPlay++;
            if (framesInPlay < 30)
            {
                continue;
            }

            success = RewardSmokeScript.RunPlayModeVictoryTest();
            break;
        }

        if (success == true)
        {
            Debug.Log("REWARD_SMOKE_PLAYMODE_OK");
            EditorApplication.Exit(0);
            return;
        }

        Debug.LogError("REWARD_SMOKE_PLAYMODE_FAILED success=" + success);
        EditorApplication.Exit(1);
    }
}
#endif