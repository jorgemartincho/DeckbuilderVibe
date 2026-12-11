using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

/// <summary>
/// Crea locales, tablas y el botón de idioma. Se puede volver a correr.
/// </summary>
public static class LocalizationSetup
{
    const string Root = "Assets/Localization";

    public static string Setup()
    {
        Directory.CreateDirectory(Root);

        LocalizationSettings settings = LocalizationEditorSettings.ActiveLocalizationSettings;
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<LocalizationSettings>();
            AssetDatabase.CreateAsset(settings, Root + "/Localization Settings.asset");
            LocalizationEditorSettings.ActiveLocalizationSettings = settings;
        }

        Locale english = EnsureLocale("en");
        Locale spanish = EnsureLocale("es");
        Locale portuguese = EnsureLocale("pt");
        SetFallback(spanish, english);
        SetFallback(portuguese, english);

        var selectors = settings.GetStartupLocaleSelectors();
        selectors.Clear();
        selectors.Add(new PlayerPrefLocaleSelector());
        selectors.Add(new SystemLocaleSelector());
        var specific = new SpecificLocaleSelector();
        specific.LocaleId = new LocaleIdentifier("en");
        selectors.Add(specific);

        var settingsObject = new SerializedObject(settings);
        settingsObject.FindProperty("m_InitializeSynchronously").boolValue = true;
        settingsObject.FindProperty("m_ProjectLocaleIdentifier").FindPropertyRelative("m_Code").stringValue = "en";
        settingsObject.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);

        StringTableCollection ui = EnsureCollection("UI");
        Put(ui, "draw", "Draw", "Robo", "Compra", false);
        Put(ui, "discard", "Discard", "Descarte", "Descarte", false);
        Put(ui, "energy", "Energy", "Energía", "Energia", false);
        Put(ui, "block", "Block {0}", "Bloqueo {0}", "Bloqueio {0}", true);
        Put(ui, "end_turn", "End Turn", "Fin de turno", "Fim de turno", false);
        Put(ui, "victory", "Victory", "Victoria", "Vitória", false);
        Put(ui, "defeat", "Defeat", "Derrota", "Derrota", false);
        Put(ui, "continue", "Continue", "Continuar", "Continuar", false);
        Put(ui, "restart", "Restart", "Reiniciar", "Reiniciar", false);

        StringTableCollection content = EnsureCollection("Content");
        Put(content, "card_strike_name", "Strike", "Golpe", "Golpe", false);
        Put(content, "card_strike_description", "Deal {0} damage to the target.", "Inflige {0} de daño al objetivo.", "Causa {0} de dano no alvo.", true);
        Put(content, "card_defend_name", "Defend", "Defensa", "Defesa", false);
        Put(content, "card_defend_description", "Gain {1} Block.", "Gana {1} de bloque.", "Ganha {1} de bloqueio.", true);
        Put(content, "card_iron_wave_name", "Iron Wave", "Ola de hierro", "Onda de ferro", false);
        Put(content, "card_iron_wave_description", "Deal {0} damage. Gain {1} Block.", "Inflige {0} de daño. Gana {1} de bloque.", "Causa {0} de dano. Ganha {1} de bloqueio.", true);
        Put(content, "card_dodge_roll_name", "Dodge Roll", "Esquiva", "Rolamento", false);
        Put(content, "card_dodge_roll_description", "Gain {1} Block.", "Gana {1} de bloque.", "Ganha {1} de bloqueio.", true);
        Put(content, "card_bash_name", "Bash", "Machaque", "Pancada", false);
        Put(content, "card_bash_description", "Deal {0} damage.", "Inflige {0} de daño.", "Causa {0} de dano.", true);
        Put(content, "card_fortify_name", "Fortify", "Fortificar", "Fortificar", false);
        Put(content, "card_fortify_description", "Gain {1} Block.", "Gana {1} de bloque.", "Ganha {1} de bloqueio.", true);
        Put(content, "card_quick_slash_name", "Quick Slash", "Tajo rápido", "Corte rápido", false);
        Put(content, "card_quick_slash_description", "Deal {0} damage.", "Inflige {0} de daño.", "Causa {0} de dano.", true);
        Put(content, "card_heavy_strike_name", "Heavy Strike", "Golpe pesado", "Golpe pesado", false);
        Put(content, "card_heavy_strike_description", "Deal {0} damage.", "Inflige {0} de daño.", "Causa {0} de dano.", true);
        Put(content, "combat_1_name", "Enemy", "Enemigo", "Inimigo", false);
        Put(content, "combat_2_name", "Brute", "Bruto", "Bruto", false);

        int wired = WireKnownLabels();
        bool button = EnsureLocaleButton();
        bool bootstrap = EnsureBootstrap();

        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveOpenScenes();
        return "locales=" + LocalizationEditorSettings.GetLocales().Count
            + " wired=" + wired
            + " button=" + button
            + " bootstrap=" + bootstrap
            + " selectors=" + settings.GetStartupLocaleSelectors().Count;
    }

    static Locale EnsureLocale(string code)
    {
        foreach (Locale locale in LocalizationEditorSettings.GetLocales())
        {
            if (locale != null && locale.Identifier.Code == code)
            {
                return locale;
            }
        }

        Locale created = Locale.CreateLocale(code);
        created.name = code;
        AssetDatabase.CreateAsset(created, Root + "/" + code + ".asset");
        LocalizationEditorSettings.AddLocale(created);
        return created;
    }

    static void SetFallback(Locale locale, Locale fallback)
    {
        FallbackLocale metadata = locale.Metadata.GetMetadata<FallbackLocale>();
        if (metadata == null)
        {
            locale.Metadata.AddMetadata(new FallbackLocale(fallback));
        }
        else
        {
            metadata.Locale = fallback;
        }

        EditorUtility.SetDirty(locale);
    }

    static StringTableCollection EnsureCollection(string name)
    {
        StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(name);
        if (collection != null)
        {
            return collection;
        }

        return LocalizationEditorSettings.CreateStringTableCollection(name, Root);
    }

    static void Put(StringTableCollection collection, string key, string english, string spanish, string portuguese, bool smart)
    {
        SetEntry(collection, "en", key, english, smart);
        SetEntry(collection, "es", key, spanish, smart);
        SetEntry(collection, "pt", key, portuguese, smart);
        EditorUtility.SetDirty(collection.SharedData);
    }

    static void SetEntry(StringTableCollection collection, string code, string key, string value, bool smart)
    {
        var table = collection.GetTable(code) as StringTable;
        if (table == null)
        {
            Debug.LogWarning("LocalizationSetup: falta la tabla " + code + " en " + collection.name);
            return;
        }

        StringTableEntry entry = table.AddEntry(key, value);
        if (entry != null)
        {
            entry.IsSmart = smart;
        }

        EditorUtility.SetDirty(table);
    }

    static int WireKnownLabels()
    {
        int count = 0;
        TextMeshProUGUI[] labels = Resources.FindObjectsOfTypeAll<TextMeshProUGUI>();
        for (int i = 0; i < labels.Length; i++)
        {
            TextMeshProUGUI label = labels[i];
            if (label == null || EditorUtility.IsPersistent(label) || !label.gameObject.scene.IsValid())
            {
                continue;
            }

            string raw = label.text == null ? string.Empty : label.text.Trim();
            string key = null;
            if (raw == "End Turn")
            {
                key = "end_turn";
            }
            else if (raw == "Victory")
            {
                key = "victory";
            }
            else if (raw == "Defeat")
            {
                key = "defeat";
            }
            else if (raw == "Continue")
            {
                key = "continue";
            }
            else if (raw == "Restart")
            {
                key = "restart";
            }

            if (key == null)
            {
                continue;
            }

            Wire(label, key);
            count++;
        }

        return count;
    }

    static void Wire(TextMeshProUGUI label, string key)
    {
        LocalizeStringEvent localize = label.GetComponent<LocalizeStringEvent>();
        if (localize == null)
        {
            localize = label.gameObject.AddComponent<LocalizeStringEvent>();
        }

        localize.StringReference.SetReference("UI", key);
        if (localize.OnUpdateString.GetPersistentEventCount() == 0)
        {
            UnityAction<string> apply = label.SetText;
            UnityEventTools.AddPersistentListener(localize.OnUpdateString, apply);
            localize.OnUpdateString.SetPersistentListenerState(0, UnityEventCallState.EditorAndRuntime);
        }

        EditorUtility.SetDirty(localize);
    }

    static bool EnsureLocaleButton()
    {
        GameObject hud = GameObject.Find("HudSafeArea");
        if (hud == null)
        {
            return false;
        }

        GameObject buttonObject = GameObject.Find("LocaleButton");
        if (buttonObject == null)
        {
            buttonObject = new GameObject("LocaleButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(hud.transform, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(180f, 48f);
            rect.sizeDelta = new Vector2(120f, 48f);

            Image image = buttonObject.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = new Color(0.18f, 0.28f, 0.42f, 1f);

            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(buttonObject.transform, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI version = GameObject.Find("BuildVersion").GetComponent<TextMeshProUGUI>();
            label.font = version.font;
            label.fontSharedMaterial = version.fontSharedMaterial;
            label.fontSize = 28;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.text = "EN";

            LocaleCycleButton cycle = buttonObject.AddComponent<LocaleCycleButton>();
            var serialized = new SerializedObject(cycle);
            serialized.FindProperty("button").objectReferenceValue = buttonObject.GetComponent<Button>();
            serialized.FindProperty("label").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(buttonObject.scene);
        return true;
    }

    static bool EnsureBootstrap()
    {
        GameObject manager = GameObject.Find("GameManager");
        if (manager == null)
        {
            return false;
        }

        if (manager.GetComponent<LocaleBootstrap>() == null)
        {
            manager.AddComponent<LocaleBootstrap>();
        }

        EditorSceneManager.MarkSceneDirty(manager.scene);
        return true;
    }
}
