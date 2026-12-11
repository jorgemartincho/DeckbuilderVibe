using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

/// <summary>
/// Mantiene la versión del player como {user story}.{build}.
/// Cada build de player sube el número de build para poder correlacionar el binario.
/// </summary>
public class IncrementBuildNumber : IPreprocessBuildWithReport
{
    public const string UserStory = "5.1";

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        Apply(CurrentBuildNumber() + 1);
    }

    public static int CurrentBuildNumber()
    {
        string version = PlayerSettings.bundleVersion;
        string prefix = UserStory + ".";
        if (string.IsNullOrEmpty(version) || !version.StartsWith(prefix))
        {
            return 0;
        }

        string suffix = version.Substring(prefix.Length);
        if (suffix.IndexOf('.') >= 0)
        {
            return 0;
        }

        if (int.TryParse(suffix, out int number) && number > 0)
        {
            return number;
        }

        return 0;
    }

    public static void Apply(int buildNumber)
    {
        PlayerSettings.bundleVersion = UserStory + "." + buildNumber;
        PlayerSettings.Android.bundleVersionCode = buildNumber;
    }
}
