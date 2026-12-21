using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Контроллер окна платформ: список карточек, улучшение, создание моделей.
/// </summary>
public class PlatformsWindowController : WindowController
{
    private VisualElement _container;
    private Button _refreshButton;

    protected override void OnBind()
    {
        _container = Q<VisualElement>("PlatformsListContainer");
        _refreshButton = Q<Button>("RefreshPlatformsButton");

        if (_refreshButton != null)
            _refreshButton.clicked += Refresh;

        // Если в UXML ещё старый ListView — скрываем
        var legacyList = Q<ListView>("PlatformsList");
        if (legacyList != null) legacyList.style.display = DisplayStyle.None;
    }

    public override void Refresh()
    {
        if (_container == null) return;
        _container.Clear();

        var manager = Platforms;
        if (manager == null || manager.allPlatforms == null)
        {
            _container.Add(new Label("PlatformManager не найден в сцене."));
            return;
        }

        foreach (var platform in manager.allPlatforms)
        {
            if (platform == null) continue;
            _container.Add(BuildPlatformCard(platform, manager));
        }
    }

    private VisualElement BuildPlatformCard(Platform platform, PlatformManager manager)
    {
        var card = new VisualElement();
        card.style.backgroundColor = IsDarkTheme ? new Color(0.18f, 0.18f, 0.18f) : new Color(0.95f, 0.95f, 0.95f);
        card.style.borderTopLeftRadius = 8; card.style.borderTopRightRadius = 8;
        card.style.borderBottomLeftRadius = 8; card.style.borderBottomRightRadius = 8;
        card.style.paddingTop = 10; card.style.paddingBottom = 10;
        card.style.paddingLeft = 12; card.style.paddingRight = 12;
        card.style.marginBottom = 8;
        card.style.borderTopWidth = 1; card.style.borderBottomWidth = 1;
        card.style.borderLeftWidth = 1; card.style.borderRightWidth = 1;
        card.style.borderTopColor = new Color(0.7f, 0.7f, 0.7f);
        card.style.borderBottomColor = new Color(0.7f, 0.7f, 0.7f);
        card.style.borderLeftColor = new Color(0.7f, 0.7f, 0.7f);
        card.style.borderRightColor = new Color(0.7f, 0.7f, 0.7f);

        var title = new Label($"{platform.platformName}  (ур. {platform.currentLevel}/{platform.maxLevel})");
        title.style.fontSize = 16;
        title.style.color = IsDarkTheme ? Color.white : Color.black;
        title.style.unityFontStyleAndWeight = FontStyle.Bold;
        card.Add(title);

        int modelCount = manager.GetModelCount(platform);
        var stats = new Label($"Скидка: −{platform.CurrentDiscount * 100:F0}%  |  Моделей: {modelCount}  |  Тюнинг: +{platform.CurrentTuningBonus * 100:F0}%");
        stats.style.fontSize = 12;
        stats.style.color = IsDarkTheme ? new Color(0.85f, 0.85f, 0.85f) : new Color(0.2f, 0.2f, 0.2f);
        stats.style.marginTop = 4;
        card.Add(stats);

        var actions = new VisualElement();
        actions.style.flexDirection = FlexDirection.Row;
        actions.style.marginTop = 6;
        actions.style.flexWrap = Wrap.Wrap;

        if (platform.currentLevel < platform.maxLevel)
        {
            int cost = platform.NextLevelCost;
            var improveBtn = new Button(() =>
            {
                if (manager.TryDevelopPlatform(platform))
                    Refresh();
            });
            improveBtn.text = platform.currentLevel == 0
                ? $"Разработать (${cost})"
                : $"Улучшить до ур. {platform.currentLevel + 1} (${cost})";
            improveBtn.style.marginRight = 6;
            improveBtn.style.marginBottom = 4;
            improveBtn.style.backgroundColor = new Color(0.5f, 0.85f, 0.5f);
            improveBtn.style.color = Color.black;
            improveBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
            actions.Add(improveBtn);
        }

        if (platform.isDeveloped)
        {
            var createBtn = new Button(() => OnCreateModelClicked(platform));
            createBtn.text = "🚗 Создать модель";
            createBtn.style.marginBottom = 4;
            createBtn.style.backgroundColor = new Color(0.4f, 0.7f, 0.95f);
            createBtn.style.color = Color.black;
            createBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
            actions.Add(createBtn);
        }

        card.Add(actions);
        return card;
    }

    private void OnCreateModelClicked(Platform platform)
    {
        string modelName = $"{platform.platformName} — Модель {platform.usedModelsCount + 1}";
        int basePrice = 5000 + platform.currentLevel * 1000;
        int productionCost = 2000 + platform.currentLevel * 500;

        var car = Platforms?.CreateModelOnPlatform(platform, modelName, null, basePrice, productionCost);
        if (car != null)
        {
            Refresh();
            UI.RefreshCarListFromController();
        }
    }
}