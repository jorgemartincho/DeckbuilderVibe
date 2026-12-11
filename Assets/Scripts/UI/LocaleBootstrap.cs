using UnityEngine;
using UnityEngine.Localization.Settings;

/// <summary>
/// Termina de cargar los idiomas antes que el HUD pinte sus textos.
/// </summary>
[DefaultExecutionOrder(-500)]
public class LocaleBootstrap : MonoBehaviour
{
    private void Awake()
    {
        var operation = LocalizationSettings.InitializationOperation;
        if (!operation.IsDone)
        {
            operation.WaitForCompletion();
        }
    }
}
