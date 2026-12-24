using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Контроллер окна платформ: список карточек, разработка/улучшение (быстро/медленно),
/// создание моделей.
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

        var dept = InnovationDepartment.Instance;
        bool inDevelopment = dept != null && dept.IsInDevelopment(platform);
        var proj = dept?.GetProjectForPlatform(platform);

        if (inDevelopment && proj != null)
        {
            // 🔬 В разработке — прогресс + ускорение
            var statusLabel = new Label($"🔬 В разработке: {proj.monthsRemaining} мес. (из {proj.totalMonths})");
            statusLabel.style.color = new Color(1f, 0.85f, 0.3f);
            statusLabel.style.fontSize = 13;
            statusLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            statusLabel.style.marginRight = 10;
            actions.Add(statusLabel);

            int accelCost = dept.GetAccelerationCost(proj);
            if (accelCost > 0)
            {
                var accelBtn = new Button(() =>
                {
                    if (dept.TryAccelerateProject(proj)) Refresh();
                });
                accelBtn.text = $"⚡ Ускорить (${accelCost})";
                accelBtn.style.marginRight = 6;
                accelBtn.style.marginBottom = 4;
                accelBtn.style.backgroundColor = new Color(0.9f, 0.6f, 0.2f);
                accelBtn.style.color = Color.black;
                accelBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
                actions.Add(accelBtn);
            }
        }
                else if (platform.currentLevel < platform.maxLevel)
        {
            bool techUnlocked = manager.IsPlatformTechUnlocked(platform);

            if (!techUnlocked)
            {
                var lockLabel = new Label($"🔒 Требуется технология «Разработка {platform.platformName}»");
                lockLabel.style.fontSize = 12;
                lockLabel.style.color = new Color(0.8f, 0.6f, 0.2f);
                lockLabel.style.marginRight = 10;
                lockLabel.style.marginBottom = 4;
                actions.Add(lockLabel);
            }
            else
            {
                int cost = platform.NextLevelCost;

                // ⚡ Быстро за деньги
                var fastBtn = new Button(() =>
                {
                    if (manager.TryDevelopPlatform(platform)) Refresh();
                });
                fastBtn.text = platform.currentLevel == 0
                    ? $"⚡ Разработать (${cost})"
                    : $"⚡ Улучшить (${cost})";
                fastBtn.style.marginRight = 6;
                fastBtn.style.marginBottom = 4;
                fastBtn.style.backgroundColor = new Color(0.5f, 0.85f, 0.5f);
                fastBtn.style.color = Color.black;
                fastBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
                actions.Add(fastBtn);

                // 🔬 Медленно (бесплатно)
                if (dept != null)
                {
                    int months = platform.GetMonthsForNextLevel();
                    var eco = CarCompanyManager.Instance?.EconomyManager;
                    if (eco != null && eco.EngineerCount > 0)
                    {
                        int red = eco.EngineerCount / Mathf.Max(1, dept.engineersPerMonthDiscount);
                        months = Mathf.Max(1, months - red);
                    }
                    var slowBtn = new Button(() =>
                    {
                        if (dept.TryStartPlatformProject(platform)) Refresh();
                    });
                    slowBtn.text = $"🔬 Разработка ({months} мес.)";
                    slowBtn.style.marginBottom = 4;
                    slowBtn.style.backgroundColor = new Color(0.4f, 0.6f, 0.9f);
                    slowBtn.style.color = Color.white;
                    slowBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
                    actions.Add(slowBtn);
                }
            }
        }

        else
        {
            var maxLabel = new Label("Максимальный уровень");
            maxLabel.style.fontSize = 12;
            maxLabel.style.color = new Color(0.1f, 0.5f, 0.1f);
            actions.Add(maxLabel);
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