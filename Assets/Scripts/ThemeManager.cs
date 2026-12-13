using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Управляет сезонными темами оформления (сейчас — новогодняя).
/// Настройка сохраняется в PlayerPrefs и применяется при загрузке.
/// </summary>
public static class ThemeManager
{
    private const string NEW_YEAR_KEY = "NewYearThemeEnabled";

    public static bool IsNewYearEnabled =>
        PlayerPrefs.GetInt(NEW_YEAR_KEY, 0) == 1;

    public static void SetNewYear(bool enabled)
    {
        PlayerPrefs.SetInt(NEW_YEAR_KEY, enabled ? 1 : 0);
        PlayerPrefs.Save();
        ApplyTheme();
    }

    /// <summary>Применяет тему ко всем открытым UIDocument в сцене.</summary>
    public static void ApplyTheme()
    {
        var documents = Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None);
        if (documents == null || documents.Length == 0) return;

        foreach (var doc in documents)
        {
            if (doc == null || doc.rootVisualElement == null) continue;
            try { ApplyTo(doc.rootVisualElement); }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[ThemeManager] ApplyTo failed: {e.Message}");
            }
        }
    }

    /// <summary>Применяет тему к конкретному корневому элементу.</summary>
    public static void ApplyTo(VisualElement root)
    {
        if (root == null) return;

        bool enabled = IsNewYearEnabled;

        if (enabled) root.AddToClassList("new-year-theme");
        else         root.RemoveFromClassList("new-year-theme");

        // Безопасная синхронизация тоггла
        var toggle = root.Q<Toggle>("NewYearThemeToggle");
        if (toggle != null)
        {
            toggle.SetValueWithoutNotify(enabled);
        }
    }
}