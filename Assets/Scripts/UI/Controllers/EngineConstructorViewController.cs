using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;

public class EngineConstructorViewController : WindowController
{
    private VisualElement _overlay;
    private TextField _nameField;
    private DropdownField _presetDropdown;

    private Label _previewTitle;
    private VisualElement _powerBar;
    private VisualElement _economyBar;
    private VisualElement _reliabilityBar;
    private Label _powerStat;
    private Label _economyStat;
    private Label _reliabilityStat;
    private Label _costLabel;

    private bool _isBuilt;

    protected override void OnBind() => BuildOverlay();

    private void BuildOverlay()
    {
        if (_isBuilt) return;
        _isBuilt = true;

        _overlay = new VisualElement { name = "EngineConstructorOverlay" };
        _overlay.AddToClassList("overlay");
        _overlay.style.position = Position.Absolute;
        _overlay.style.left = 0; _overlay.style.top = 0;
        _overlay.style.right = 0; _overlay.style.bottom = 0;
        _overlay.style.backgroundColor = new Color(0.04f, 0.07f, 0.12f, 1f);
        _overlay.style.alignItems = Align.Center;
        _overlay.style.justifyContent = Justify.Center;
        _overlay.style.display = DisplayStyle.None;

        var window = new VisualElement();
        window.style.width = 900;
        window.style.maxHeight = Length.Percent(88);
        window.style.backgroundColor = new Color(0.13f, 0.14f, 0.18f);
        window.style.borderTopLeftRadius = 12;
        window.style.borderTopRightRadius = 12;
        window.style.borderBottomLeftRadius = 12;
        window.style.borderBottomRightRadius = 12;
        window.style.paddingTop = 20; window.style.paddingBottom = 20;
        window.style.paddingLeft = 24; window.style.paddingRight = 24;
        window.style.flexDirection = FlexDirection.Column;
        _overlay.Add(window);

        // Header
        var header = new VisualElement();
        header.style.flexDirection = FlexDirection.Row;
        header.style.justifyContent = Justify.SpaceBetween;
        header.style.alignItems = Align.Center;
        header.style.marginBottom = 16;
        window.Add(header);

        var title = new Label("⚙️ Конструктор двигателя");
        title.style.fontSize = 22;
        title.style.color = Color.white;
        title.style.unityFontStyleAndWeight = FontStyle.Bold;
        header.Add(title);

        var closeBtn = new Button(() => Close());
        closeBtn.text = "✕";
        closeBtn.style.width = 32; closeBtn.style.height = 32;
        closeBtn.style.backgroundColor = new Color(0.25f, 0.25f, 0.32f, 0.6f);
        closeBtn.style.color = Color.white;
        closeBtn.style.fontSize = 16;
        closeBtn.style.borderTopLeftRadius = 6;
        closeBtn.style.borderTopRightRadius = 6;
        closeBtn.style.borderBottomLeftRadius = 6;
        closeBtn.style.borderBottomRightRadius = 6;
        header.Add(closeBtn);

        // Body
        var body = new VisualElement();
        body.style.flexDirection = FlexDirection.Row;
        body.style.flexGrow = 1;
        window.Add(body);

        // Preview (left)
        var previewContainer = new VisualElement();
        previewContainer.style.width = Length.Percent(55);
        previewContainer.style.backgroundColor = new Color(0.06f, 0.07f, 0.1f);
        previewContainer.style.borderTopLeftRadius = 10;
        previewContainer.style.borderTopRightRadius = 10;
        previewContainer.style.borderBottomLeftRadius = 10;
        previewContainer.style.borderBottomRightRadius = 10;
        previewContainer.style.marginRight = 16;
        previewContainer.style.paddingTop = 20;
        previewContainer.style.paddingBottom = 20;
        previewContainer.style.paddingLeft = 20;
        previewContainer.style.paddingRight = 20;
        previewContainer.style.minHeight = 400;
        body.Add(previewContainer);

        _previewTitle = new Label("⚙️ Новый двигатель");
        _previewTitle.style.fontSize = 18;
        _previewTitle.style.color = Color.white;
        _previewTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
        _previewTitle.style.marginBottom = 20;
        previewContainer.Add(_previewTitle);

        previewContainer.Add(BuildStatBar("Мощность", out _powerBar, out _powerStat));
        previewContainer.Add(BuildStatBar("Экономия", out _economyBar, out _economyStat));
        previewContainer.Add(BuildStatBar("Надёжность", out _reliabilityBar, out _reliabilityStat));

        _costLabel = new Label("Стоимость: $3000");
        _costLabel.style.fontSize = 14;
        _costLabel.style.color = new Color(1f, 0.8f, 0.3f);
        _costLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        _costLabel.style.marginTop = 20;
        previewContainer.Add(_costLabel);

        // Options (right)
        var optionsPanel = new VisualElement();
        optionsPanel.style.flexGrow = 1;
        optionsPanel.style.flexDirection = FlexDirection.Column;
        body.Add(optionsPanel);

        var nameLabel = new Label("Название двигателя");
        nameLabel.style.color = Color.white;
        nameLabel.style.fontSize = 14;
        nameLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        nameLabel.style.marginBottom = 4;
        optionsPanel.Add(nameLabel);

        _nameField = new TextField();
        _nameField.value = "Мой двигатель";
        _nameField.style.marginBottom = 16;
        _nameField.RegisterValueChangedCallback(evt => RefreshPreview());
        optionsPanel.Add(_nameField);

        var presetLabel = new Label("Шаблон");
        presetLabel.style.color = Color.white;
        presetLabel.style.fontSize = 14;
        presetLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        presetLabel.style.marginBottom = 4;
        optionsPanel.Add(presetLabel);

        _presetDropdown = new DropdownField();
        _presetDropdown.choices = new List<string> { "Эконом", "Стандарт", "Спорт", "Турбо" };
        _presetDropdown.index = 1;
        _presetDropdown.style.marginBottom = 16;
        _presetDropdown.RegisterValueChangedCallback(evt => RefreshPreview());
        optionsPanel.Add(_presetDropdown);

        var hint = new Label("Шаблон определяет базовые бонусы двигателя и стоимость производства. После создания двигатель появится в списке «Двигатели» и его можно будет выбрать в конфигураторе машины.");
        hint.style.fontSize = 12;
        hint.style.color = new Color(0.7f, 0.7f, 0.7f);
        hint.style.whiteSpace = WhiteSpace.Normal;
        optionsPanel.Add(hint);

        // Footer
        var footer = new VisualElement();
        footer.style.flexDirection = FlexDirection.Row;
        footer.style.justifyContent = Justify.FlexEnd;
        footer.style.marginTop = 14;
        footer.style.paddingTop = 12;
        footer.style.borderTopWidth = 1;
        footer.style.borderTopColor = new Color(0.25f, 0.25f, 0.3f);
        window.Add(footer);

        var cancelBtn = new Button(() => Close());
        cancelBtn.text = "Отмена";
        cancelBtn.style.paddingTop = 8; cancelBtn.style.paddingBottom = 8;
        cancelBtn.style.paddingLeft = 20; cancelBtn.style.paddingRight = 20;
        cancelBtn.style.marginRight = 8;
        cancelBtn.style.backgroundColor = new Color(0.3f, 0.3f, 0.36f);
        cancelBtn.style.color = Color.white;
        cancelBtn.style.borderTopLeftRadius = 6;
        cancelBtn.style.borderTopRightRadius = 6;
        cancelBtn.style.borderBottomLeftRadius = 6;
        cancelBtn.style.borderBottomRightRadius = 6;
        footer.Add(cancelBtn);

        var saveBtn = new Button(() => ApplyAndSave());
        saveBtn.text = "⚡ Создать";
        saveBtn.style.paddingTop = 8; saveBtn.style.paddingBottom = 8;
        saveBtn.style.paddingLeft = 20; saveBtn.style.paddingRight = 20;
        saveBtn.style.backgroundColor = new Color(0.3f, 0.7f, 0.4f);
        saveBtn.style.color = Color.white;
        saveBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        saveBtn.style.borderTopLeftRadius = 6;
        saveBtn.style.borderTopRightRadius = 6;
        saveBtn.style.borderBottomLeftRadius = 6;
        saveBtn.style.borderBottomRightRadius = 6;
        footer.Add(saveBtn);

        Root.Add(_overlay);
    }

    private VisualElement BuildStatBar(string name, out VisualElement fillBar, out Label valueLabel)
    {
        var row = new VisualElement();
        row.style.marginBottom = 10;

        var nameLabel = new Label(name);
        nameLabel.style.fontSize = 13;
        nameLabel.style.color = new Color(0.85f, 0.85f, 0.85f);
        nameLabel.style.marginBottom = 3;
        row.Add(nameLabel);

        var barContainer = new VisualElement();
        barContainer.style.height = 12;
        barContainer.style.backgroundColor = new Color(0.2f, 0.2f, 0.25f);
        barContainer.style.borderTopLeftRadius = 6;
        barContainer.style.borderTopRightRadius = 6;
        barContainer.style.borderBottomLeftRadius = 6;
        barContainer.style.borderBottomRightRadius = 6;
        barContainer.style.overflow = Overflow.Hidden;

        fillBar = new VisualElement();
        fillBar.style.width = Length.Percent(0f);
        fillBar.style.height = Length.Percent(100f);
        fillBar.style.backgroundColor = new Color(0.4f, 0.7f, 0.9f);
        barContainer.Add(fillBar);
        row.Add(barContainer);

        valueLabel = new Label("+0%");
        valueLabel.style.fontSize = 11;
        valueLabel.style.color = new Color(0.7f, 0.7f, 0.7f);
        valueLabel.style.marginTop = 2;
        row.Add(valueLabel);

        return row;
    }

    public void Open()
    {
        _nameField.value = GenerateDefaultName();
        _presetDropdown.index = 1;
        RefreshPreview();
        _overlay.style.display = DisplayStyle.Flex;
    }

    private void Close() => _overlay.style.display = DisplayStyle.None;

    private string GenerateDefaultName()
    {
        var mgr = EngineManager.Instance;
        int count = mgr?.GetAllEngines().Count ?? 0;
        return $"Мой двигатель {count + 1}";
    }

    private void RefreshPreview()
    {
        var preset = (EnginePreset)_presetDropdown.index;
        var stats = GetPresetStats(preset);

        _previewTitle.text = $"⚙️ {_nameField.value}";
        _powerBar.style.width = Length.Percent(Mathf.Min(stats.power * 100f, 100f));
        _economyBar.style.width = Length.Percent(Mathf.Min(stats.economy * 100f, 100f));
        _reliabilityBar.style.width = Length.Percent(Mathf.Min(stats.reliability * 100f, 100f));

        _powerStat.text = $"+{stats.power * 100:F0}%";
        _economyStat.text = $"+{stats.economy * 100:F0}%";
        _reliabilityStat.text = $"+{stats.reliability * 100:F0}%";

        _costLabel.text = $"Стоимость создания: ${stats.creationCost}";
    }

    private (float power, float economy, float reliability, int creationCost) GetPresetStats(EnginePreset p)
    {
        switch (p)
        {
            case EnginePreset.Economy:  return (0.03f, 0.05f, 0.03f, 2000);
            case EnginePreset.Standard: return (0.05f, 0.03f, 0.02f, 3000);
            case EnginePreset.Sport:    return (0.10f, 0.01f, 0.01f, 4000);
            case EnginePreset.Turbo:    return (0.08f, 0.02f, 0.03f, 5000);
            default:                    return (0.05f, 0.03f, 0.02f, 3000);
        }
    }

    private void ApplyAndSave()
    {
        string name = _nameField.value?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            UI?.ShowNotification("Введите название двигателя");
            return;
        }

        var manager = EngineManager.Instance;
        if (manager == null) { UI?.ShowNotification("EngineManager не найден"); return; }

        if (manager.GetAllEngines().Any(e => e != null && e.engineName == name))
        {
            UI?.ShowNotification($"Двигатель с именем «{name}» уже существует");
            return;
        }

        var preset = (EnginePreset)_presetDropdown.index;
        var stats = GetPresetStats(preset);

        var eco = CarCompanyManager.Instance?.EconomyManager;
        if (eco == null || !eco.SpendMoney(stats.creationCost))
        {
            UI?.ShowNotification($"Не хватает денег! Нужно ${stats.creationCost}");
            return;
        }

        var engine = BuildEngineFromPreset(preset, name);
        manager.RegisterCreatedEngine(engine);

        UI?.ShowNotification($"Двигатель «{name}» создан!");
        Close();
    }

    private EngineDesign BuildEngineFromPreset(EnginePreset preset, string name)
    {
        var e = ScriptableObject.CreateInstance<EngineDesign>();
        e.engineName = name;
        e.description = $"Собственный двигатель ({preset})";
        e.maxLevel = 5;
        e.currentLevel = 0;
        e.developmentCosts = new[] { 3000, 8000, 18000, 40000, 80000 };
        e.monthsForLevel = new[] { 4, 6, 9, 12, 18 };

        switch (preset)
        {
            case EnginePreset.Economy:
                e.powerBonus = new[] { 0.03f, 0.06f, 0.09f, 0.12f, 0.15f };
                e.economyBonus = new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.25f };
                e.reliabilityBonus = new[] { 0.03f, 0.06f, 0.09f, 0.12f, 0.15f };
                e.baseProductionCost = 40f;
                break;
            case EnginePreset.Standard:
                e.powerBonus = new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.30f };
                e.economyBonus = new[] { 0.03f, 0.06f, 0.10f, 0.15f, 0.20f };
                e.reliabilityBonus = new[] { 0.02f, 0.04f, 0.06f, 0.10f, 0.15f };
                e.baseProductionCost = 50f;
                break;
            case EnginePreset.Sport:
                e.powerBonus = new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.55f };
                e.economyBonus = new[] { 0.01f, 0.03f, 0.05f, 0.08f, 0.12f };
                e.reliabilityBonus = new[] { 0.01f, 0.02f, 0.04f, 0.06f, 0.10f };
                e.baseProductionCost = 70f;
                break;
            case EnginePreset.Turbo:
                e.powerBonus = new[] { 0.08f, 0.16f, 0.24f, 0.32f, 0.45f };
                e.economyBonus = new[] { 0.02f, 0.04f, 0.07f, 0.10f, 0.15f };
                e.reliabilityBonus = new[] { 0.03f, 0.06f, 0.09f, 0.13f, 0.20f };
                e.baseProductionCost = 60f;
                break;
        }
        return e;
    }
}

public enum EnginePreset { Economy = 0, Standard = 1, Sport = 2, Turbo = 3 }