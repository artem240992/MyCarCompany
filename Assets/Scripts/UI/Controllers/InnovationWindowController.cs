using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Окно «Отдел инноваций»: список активных проектов с прогрессом.</summary>
public class InnovationWindowController : WindowController
{
    private VisualElement _container;
    private Button _refreshBtn;

    protected override void OnBind()
    {
        _container = Q<VisualElement>("InnovationListContainer");
        _refreshBtn = Q<Button>("RefreshInnovationButton");

        if (_refreshBtn != null) _refreshBtn.clicked += Refresh;
    }

    public override void Refresh()
    {
        if (_container == null) return;
        _container.Clear();

        var dept = InnovationDepartment.Instance;
        if (dept == null)
        {
            _container.Add(new Label("Отдел инноваций не найден в сцене."));
            return;
        }

        // Сводка по слотам
        var info = new Label(
            $"Проектов: {dept.GetSlotsUsed()} / {dept.maxConcurrentProjects}  |  Свободно слотов: {dept.GetSlotsFree()}");
        info.style.fontSize = 13;
        info.style.color = new Color(1f, 0.85f, 0.3f);
        info.style.unityFontStyleAndWeight = FontStyle.Bold;
        info.style.marginBottom = 10;
        _container.Add(info);

        var projects = dept.GetActiveProjects();
        if (projects.Count == 0)
        {
            var empty = new Label("Нет активных проектов. Откройте «Двигатели» или «Платформы», чтобы запустить разработку.");
            empty.style.color = new Color(0.7f, 0.7f, 0.7f);
            empty.style.fontSize = 13;
            empty.style.whiteSpace = WhiteSpace.Normal;
            _container.Add(empty);
            return;
        }

        foreach (var proj in projects)
            _container.Add(BuildProjectCard(proj, dept));
    }

    private VisualElement BuildProjectCard(InnovationProject proj, InnovationDepartment dept)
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

        string icon = proj.type == InnovationProjectType.Engine ? "⚙️" : "🏭";
        string typeName = proj.type == InnovationProjectType.Engine ? "Двигатель" : "Платформа";

        var title = new Label($"{icon} {typeName}: {proj.targetName} → ур. {proj.targetLevel}");
        title.style.fontSize = 15;
        title.style.color = IsDarkTheme ? Color.white : Color.black;
        title.style.unityFontStyleAndWeight = FontStyle.Bold;
        card.Add(title);

        var status = new Label($"Осталось: {proj.monthsRemaining} мес. из {proj.totalMonths}");
        status.style.fontSize = 12;
        status.style.color = IsDarkTheme ? new Color(0.85f, 0.85f, 0.85f) : new Color(0.35f, 0.35f, 0.35f);
        status.style.marginTop = 3;
        card.Add(status);

        // Прогресс-бар
        var progressContainer = new VisualElement();
        progressContainer.style.height = 8;
        progressContainer.style.backgroundColor = new Color(0.25f, 0.25f, 0.25f, 0.5f);
        progressContainer.style.borderTopLeftRadius = 4;
        progressContainer.style.borderTopRightRadius = 4;
        progressContainer.style.borderBottomLeftRadius = 4;
        progressContainer.style.borderBottomRightRadius = 4;
        progressContainer.style.marginTop = 6;
        progressContainer.style.overflow = Overflow.Hidden;

        var fill = new VisualElement();
        fill.style.width = Length.Percent(proj.Progress * 100f);
        fill.style.height = Length.Percent(100f);
        fill.style.backgroundColor = new Color(0.4f, 0.75f, 0.4f);
        progressContainer.Add(fill);
        card.Add(progressContainer);

        // Кнопки
        var actions = new VisualElement();
        actions.style.flexDirection = FlexDirection.Row;
        actions.style.marginTop = 8;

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

        var cancelBtn = new Button(() =>
        {
            if (dept.CancelProject(proj)) Refresh();
        });
        cancelBtn.text = "❌ Отменить";
        cancelBtn.style.backgroundColor = new Color(0.7f, 0.3f, 0.3f);
        cancelBtn.style.color = Color.white;
        actions.Add(cancelBtn);

        card.Add(actions);
        return card;
    }
}