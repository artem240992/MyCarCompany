using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Контроллер окна «Двигатели»: список карточек, разработка и улучшение.
/// </summary>
public class EnginesWindowController : WindowController
{
    private VisualElement _container;
    private Button _refreshButton;

    protected override void OnBind()
    {
        _container = Q<VisualElement>("EnginesListContainer");
        _refreshButton = Q<Button>("RefreshEnginesButton");

        if (_refreshButton != null)
            _refreshButton.clicked += Refresh;
        var createBtn = Q<Button>("CreateEngineButton");
        if (createBtn != null) createBtn.clicked += () => UI?.OpenEngineConstructor();
    }

    public override void Refresh()
    {
        if (_container == null) return;
        _container.Clear();

        var manager = EngineManager.Instance;
        if (manager == null || manager.allEngines == null)
        {
            _container.Add(new Label("EngineManager не найден в сцене."));
            return;
        }

        var list = manager.GetAllEngines();
        foreach (var engine in list)
        {
            if (engine == null) continue;
            _container.Add(BuildEngineCard(engine, manager));
        }

        foreach (var engine in manager.allEngines)
        {
            if (engine == null) continue;
            _container.Add(BuildEngineCard(engine, manager));
        }
    }

    private VisualElement BuildEngineCard(EngineDesign engine, EngineManager manager)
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

        var title = new Label($"{engine.engineName}  (ур. {engine.currentLevel}/{engine.maxLevel})");
        title.style.fontSize = 16;
        title.style.color = IsDarkTheme ? Color.white : Color.black;
        title.style.unityFontStyleAndWeight = FontStyle.Bold;
        card.Add(title);

        if (!string.IsNullOrEmpty(engine.description))
        {
            var desc = new Label(engine.description);
            desc.style.fontSize = 12;
            desc.style.color = IsDarkTheme ? new Color(0.7f, 0.7f, 0.7f) : new Color(0.3f, 0.3f, 0.3f);
            desc.style.marginTop = 2;
            desc.style.whiteSpace = WhiteSpace.Normal;
            card.Add(desc);
        }

        var stats = new Label(
            $"Мощность: +{engine.CurrentPowerBonus * 100:F0}%  |  Экономия: +{engine.CurrentEconomyBonus * 100:F0}%  |  Надёжность: +{engine.CurrentReliabilityBonus * 100:F0}%  |  Производство: ${engine.GetProductionCost():F0}");
        stats.style.fontSize = 12;
        stats.style.color = IsDarkTheme ? new Color(0.85f, 0.85f, 0.85f) : new Color(0.2f, 0.2f, 0.2f);
        stats.style.marginTop = 4;
        card.Add(stats);

        var actions = new VisualElement();
        actions.style.flexDirection = FlexDirection.Row;
        actions.style.marginTop = 6;
        actions.style.flexWrap = Wrap.Wrap;

        var dept = InnovationDepartment.Instance;
        bool inDevelopment = dept != null && dept.IsInDevelopment(engine);
        var proj = dept?.GetProjectForEngine(engine);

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
                accelBtn.style.backgroundColor = new Color(0.9f, 0.6f, 0.2f);
                accelBtn.style.color = Color.black;
                accelBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
                actions.Add(accelBtn);
            }
        }
        else if (engine.currentLevel < engine.maxLevel)
        {
            int cost = engine.NextLevelCost;

            // ⚡ Быстро за деньги (как сейчас)
            var fastBtn = new Button(() =>
            {
                if (manager.TryDevelopEngine(engine)) Refresh();
            });
            fastBtn.text = engine.currentLevel == 0 ? $"⚡ Разработать (${cost})" : $"⚡ Улучшить (${cost})";
            fastBtn.style.marginRight = 6;
            fastBtn.style.marginBottom = 4;
            fastBtn.style.backgroundColor = new Color(0.5f, 0.85f, 0.5f);
            fastBtn.style.color = Color.black;
            fastBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
            actions.Add(fastBtn);

            // 🔬 Медленно (бесплатно)
            if (dept != null)
            {
                int months = engine.GetMonthsForNextLevel();
                var eco = CarCompanyManager.Instance?.EconomyManager;
                if (eco != null && eco.EngineerCount > 0)
                {
                    int red = eco.EngineerCount / Mathf.Max(1, dept.engineersPerMonthDiscount);
                    months = Mathf.Max(1, months - red);
                }
                var slowBtn = new Button(() =>
                {
                    if (dept.TryStartEngineProject(engine)) Refresh();
                });
                slowBtn.text = $"🔬 Разработка ({months} мес.)";
                slowBtn.style.marginBottom = 4;
                slowBtn.style.backgroundColor = new Color(0.4f, 0.6f, 0.9f);
                slowBtn.style.color = Color.white;
                slowBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
                actions.Add(slowBtn);
            }
        }
        else
        {
            var maxLabel = new Label("Максимальный уровень");
            maxLabel.style.fontSize = 12;
            maxLabel.style.color = new Color(0.1f, 0.5f, 0.1f);
            actions.Add(maxLabel);
        }

        card.Add(actions);
        return card;
    }
}