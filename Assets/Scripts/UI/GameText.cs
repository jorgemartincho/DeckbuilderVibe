using UnityEngine.Localization.Settings;

/// <summary>
/// Lee las tablas UI y Content. Si la tabla todavía no responde, devuelve la clave.
/// </summary>
public static class GameText
{
    public static string Ui(string key)
    {
        return Get("UI", key);
    }

    public static string Ui(string key, params object[] args)
    {
        return Get("UI", key, args);
    }

    public static string Content(string key, params object[] args)
    {
        return Get("Content", key, args);
    }

    public static string Get(string table, string key, params object[] args)
    {
        if (string.IsNullOrEmpty(key))
        {
            return string.Empty;
        }

        var operation = LocalizationSettings.InitializationOperation;
        if (!operation.IsDone)
        {
            operation.WaitForCompletion();
        }

        string value = args == null || args.Length == 0
            ? LocalizationSettings.StringDatabase.GetLocalizedString(table, key)
            : LocalizationSettings.StringDatabase.GetLocalizedString(table, key, arguments: args);

        if (string.IsNullOrEmpty(value))
        {
            return key;
        }

        return value;
    }
}
