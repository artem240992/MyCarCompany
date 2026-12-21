using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Контроллер окна настроек: сложность, музыка, тема, новогоднее оформление.
/// </summary>
public class SettingsWindowController : WindowController
{
    private Toggle _musicToggle;
    private Toggle _themeToggle;
    private Toggle _newYearToggle;

    protected override void OnBind()
    {
        _musicToggle = Q<Toggle>("MusicToggle");
        _themeToggle = Q<Toggle>("ThemeToggle");
        _newYearToggle = Q<Toggle>("NewYearThemeToggle");

        // Музыка
        if (_musicToggle != null)
        {
            _musicToggle.value = PlayerPrefs.GetInt("MusicMuted", 0) == 0;
            _musicToggle.RegisterValueChangedCallback(evt =>
            {
                if (MusicManager.Instance != null)
                    MusicManager.Instance.SetMute(!evt.newValue);
            });
        }

        // Тёмная тема
        if (_themeToggle != null)
        {
            bool isDark = PlayerPrefs.GetInt("DarkTheme", 0) == 1;
            _themeToggle.value = isDark;
            _themeToggle.RegisterValueChangedCallback(evt => UI.ApplyThemePublic(evt.newValue));
        }

        // 🎄 Новогодняя тема
        if (_newYearToggle != null)
        {
            _newYearToggle.SetValueWithoutNotify(ThemeManager.IsNewYearEnabled);
            _newYearToggle.RegisterValueChangedCallback(evt => ThemeManager.SetNewYear(evt.newValue));
            Debug.Log("[SettingsController] NewYearThemeToggle привязан");
        }

        // Кнопки сложности
        Subscribe("EasyButton", () => { UI.SetDifficultyFromController(UIManager.Difficulty.Easy); UI.CloseSettingsFromController(); });
        Subscribe("NormalButton", () => { UI.SetDifficultyFromController(UIManager.Difficulty.Normal); UI.CloseSettingsFromController(); });
        Subscribe("HardButton", () => { UI.SetDifficultyFromController(UIManager.Difficulty.Hard); UI.CloseSettingsFromController(); });
        Subscribe("CloseSettingsButton", () => UI.CloseSettingsFromController());
    }

    public override void Refresh()
    {
        if (_newYearToggle != null)
            _newYearToggle.SetValueWithoutNotify(ThemeManager.IsNewYearEnabled);
    }
}