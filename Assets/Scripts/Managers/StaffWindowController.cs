using UnityEngine;
using UnityEngine.UIElements;

public class StaffWindowController : WindowController
{
    private VisualElement _container;
    private Button _refreshBtn;

    protected override void OnBind()
    {
        _container = Q<VisualElement>("StaffContainer");
        _refreshBtn = Q<Button>("RefreshStaffButton");
        if (_refreshBtn != null) _refreshBtn.clicked += Refresh;
    }

    public override void Refresh()
    {
        if (_container == null) return;
        _container.Clear();

        var eco = CarCompanyManager.Instance?.EconomyManager;
        if (eco == null)
        {
            _container.Add(new Label("EconomyManager не найден"));
            return;
        }

        // 🆕 Сводка по зарплате
        int totalSalary = eco.GetTotalMonthlySalary();
        var totalLabel = new Label(
            $"💼 Общая зарплата: ${totalSalary}/мес  (${totalSalary * 12}/год)");
        totalLabel.style.fontSize = 14;
        totalLabel.style.color = new Color(1f, 0.8f, 0.3f);
        totalLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        totalLabel.style.marginBottom = 10;
        _container.Add(totalLabel);

        _container.Add(BuildCard("🎨 Дизайнеры", eco.DesignerCount,
            "Увеличивают рейтинг машин", eco.DesignBonus * 100f,
            () => { eco.HireDesigner(); Refresh(); },
            () => { eco.FireDesigner(); Refresh(); },
            Mathf.RoundToInt((200 + eco.DesignerCount * 100) * eco.CostMultiplier),
            eco.GetMonthlySalaryForDesigner()));

        _container.Add(BuildCard("📢 Маркетологи", eco.MarketerCount,
            "Усиливают эффект рекламы", eco.MarketingBonus * 100f,
            () => { eco.HireMarketer(); Refresh(); },
            () => { eco.FireMarketer(); Refresh(); },
            Mathf.RoundToInt((150 + eco.MarketerCount * 80) * eco.CostMultiplier),
            eco.GetMonthlySalaryForMarketer()));

        _container.Add(BuildCard("👔 Менеджеры", eco.ManagerCount,
            "Автопроизводство деталей", 0f,
            () => { eco.HireManager(); Refresh(); },
            () => { eco.FireManager(); Refresh(); },
            Mathf.RoundToInt((500 + eco.ManagerCount * 300) * eco.CostMultiplier),
            eco.GetMonthlySalaryForManager()));

        _container.Add(BuildCard("🔧 Инженеры", eco.EngineerCount,
            "Пассивный доход + ускорение разработки (3 инж. = −1 мес.)", 0f,
            () => { eco.HireEngineer(); Refresh(); },
            () => { eco.FireEngineer(); Refresh(); },
            Mathf.RoundToInt((40 + eco.EngineerCount * 15) * eco.CostMultiplier),
            eco.GetMonthlySalaryForEngineer()));

        _container.Add(BuildCard("🔬 Учёные", eco.ScientistCount,
            "🔴 ОБЯЗАТЕЛЬНЫ для бесплатной разработки. Каждый учёный: −1 месяц к сроку.", 0f,
            () => { eco.HireScientist(); Refresh(); },
            () => { eco.FireScientist(); Refresh(); },
            Mathf.RoundToInt((400 + eco.ScientistCount * 200) * eco.CostMultiplier),
            eco.GetMonthlySalaryForScientist()));
    }

    private VisualElement BuildCard(string title, int count, string desc,
        float bonusPercent, System.Action onHire, System.Action onFire,
        int hireCost, int monthlySalary)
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

        var header = new VisualElement();
        header.style.flexDirection = FlexDirection.Row;
        header.style.justifyContent = Justify.SpaceBetween;
        header.style.alignItems = Align.Center;
        card.Add(header);

        var titleLabel = new Label(title);
        titleLabel.style.fontSize = 15;
        titleLabel.style.color = IsDarkTheme ? Color.white : Color.black;
        titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        header.Add(titleLabel);

        var countLabel = new Label($"Найм: {count}");
        countLabel.style.fontSize = 14;
        countLabel.style.color = new Color(1f, 0.85f, 0.3f);
        countLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        header.Add(countLabel);

        var descLabel = new Label(desc);
        descLabel.style.fontSize = 12;
        descLabel.style.color = IsDarkTheme ? new Color(0.7f, 0.7f, 0.7f) : new Color(0.35f, 0.35f, 0.35f);
        descLabel.style.whiteSpace = WhiteSpace.Normal;
        descLabel.style.marginTop = 4;
        card.Add(descLabel);

        if (bonusPercent > 0f)
        {
            var bonusLabel = new Label($"Бонус: +{bonusPercent:F0}%");
            bonusLabel.style.fontSize = 12;
            bonusLabel.style.color = new Color(0.5f, 0.9f, 0.5f);
            bonusLabel.style.marginTop = 3;
            card.Add(bonusLabel);
        }

        // 🆕 Зарплата
        var salaryLabel = new Label(
            $"💼 Зарплата: ${monthlySalary}/мес × {count} = ${monthlySalary * count}/мес");
        salaryLabel.style.fontSize = 12;
        salaryLabel.style.color = new Color(1f, 0.7f, 0.3f);
        salaryLabel.style.marginTop = 3;
        card.Add(salaryLabel);

        var actions = new VisualElement();
        actions.style.flexDirection = FlexDirection.Row;
        actions.style.marginTop = 6;

        var hireBtn = new Button(onHire);
        hireBtn.text = $"Нанять (${hireCost})";
        hireBtn.style.marginRight = 6;
        hireBtn.style.backgroundColor = new Color(0.5f, 0.85f, 0.5f);
        hireBtn.style.color = Color.black;
        hireBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        actions.Add(hireBtn);

        var fireBtn = new Button(onFire);
        fireBtn.text = "Уволить";
        fireBtn.style.backgroundColor = new Color(0.7f, 0.3f, 0.3f);
        fireBtn.style.color = Color.white;
        fireBtn.SetEnabled(count > 0);
        actions.Add(fireBtn);

        card.Add(actions);
        return card;
    }
}