using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Контроллер «Интерактивного просмотра интерьера».
/// Создаёт оверлей программно (не требует правки UXML).
/// </summary>
public class InteriorViewController : WindowController
{
    private VisualElement _overlay;
    private VisualElement _previewContainer;
    private CarBlueprint _currentCar;

    // Визуальные элементы превью
    private VisualElement _dashPanel;
    private VisualElement _seatLeft;
    private VisualElement _seatRight;
    private VisualElement _consolePanel;
    private VisualElement _screenElement;
    private VisualElement _steeringWheel;
    private VisualElement _ambientStrip;

    // Контролы
    private DropdownField _colorDropdown;
    private DropdownField _trimDropdown;
    private DropdownField _dashboardDropdown;
    private Toggle _displayToggle;
    private Toggle _ambientToggle;
    private Toggle _audioToggle;

    // Инфо
    private Label _costDeltaLabel;
    private Label _demandBonusLabel;

    private bool _isBuilt;

    protected override void OnBind()
    {
        BuildOverlay();
    }

    // ------------------------------------------------------------
    // ПОСТРОЕНИЕ ОВЕРЛЕЯ
    // ------------------------------------------------------------

    private void BuildOverlay()
    {
        if (_isBuilt) return;
        _isBuilt = true;

        _overlay = new VisualElement { name = "InteriorViewOverlay" };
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

        // ---- Header ----
        var header = new VisualElement();
        header.style.flexDirection = FlexDirection.Row;
        header.style.justifyContent = Justify.SpaceBetween;
        header.style.alignItems = Align.Center;
        header.style.marginBottom = 16;
        window.Add(header);

        var title = new Label("🚗 Салон автомобиля");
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

        // ---- Body ----
        var body = new VisualElement();
        body.style.flexDirection = FlexDirection.Row;
        body.style.flexGrow = 1;
        window.Add(body);

        // Preview (слева)
        _previewContainer = new VisualElement();
        _previewContainer.style.width = Length.Percent(55);
        _previewContainer.style.backgroundColor = new Color(0.06f, 0.07f, 0.1f);
        _previewContainer.style.borderTopLeftRadius = 10;
        _previewContainer.style.borderTopRightRadius = 10;
        _previewContainer.style.borderBottomLeftRadius = 10;
        _previewContainer.style.borderBottomRightRadius = 10;
        _previewContainer.style.marginRight = 16;
        _previewContainer.style.position = Position.Relative;
        _previewContainer.style.minHeight = 420;
        body.Add(_previewContainer);

        BuildPreviewVisuals();

        // Options (справа)
        var optionsPanel = new VisualElement();
        optionsPanel.style.flexGrow = 1;
        optionsPanel.style.flexDirection = FlexDirection.Column;
        body.Add(optionsPanel);

        BuildOptionsUI(optionsPanel);

        // ---- Footer ----
        var footer = new VisualElement();
        footer.style.flexDirection = FlexDirection.Row;
        footer.style.justifyContent = Justify.SpaceBetween;
        footer.style.alignItems = Align.Center;
        footer.style.marginTop = 14;
        footer.style.paddingTop = 12;
        footer.style.borderTopWidth = 1;
        footer.style.borderTopColor = new Color(0.25f, 0.25f, 0.3f);
        window.Add(footer);

        var infoBox = new VisualElement();
        infoBox.style.flexDirection = FlexDirection.Column;
        footer.Add(infoBox);

        _costDeltaLabel = new Label("Стоимость опций: $0");
        _costDeltaLabel.style.color = new Color(1f, 0.8f, 0.3f);
        _costDeltaLabel.style.fontSize = 14;
        _costDeltaLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        infoBox.Add(_costDeltaLabel);

        _demandBonusLabel = new Label("Бонус к спросу: +0%");
        _demandBonusLabel.style.color = new Color(0.5f, 0.9f, 0.5f);
        _demandBonusLabel.style.fontSize = 14;
        infoBox.Add(_demandBonusLabel);

        var buttonsRow = new VisualElement();
        buttonsRow.style.flexDirection = FlexDirection.Row;
        footer.Add(buttonsRow);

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
        buttonsRow.Add(cancelBtn);

        var applyBtn = new Button(() => ApplyAndClose());
        applyBtn.text = "Применить";
        applyBtn.style.paddingTop = 8; applyBtn.style.paddingBottom = 8;
        applyBtn.style.paddingLeft = 20; applyBtn.style.paddingRight = 20;
        applyBtn.style.backgroundColor = new Color(0.3f, 0.7f, 0.4f);
        applyBtn.style.color = Color.white;
        applyBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        applyBtn.style.borderTopLeftRadius = 6;
        applyBtn.style.borderTopRightRadius = 6;
        applyBtn.style.borderBottomLeftRadius = 6;
        applyBtn.style.borderBottomRightRadius = 6;
        buttonsRow.Add(applyBtn);

        Root.Add(_overlay);
    }

    // ------------------------------------------------------------
    // 2D-ВИЗУАЛИЗАЦИЯ САЛОНА (вид сверху)
    // ------------------------------------------------------------

    private void BuildPreviewVisuals()
    {
        // Приборная панель (верх)
        _dashPanel = new VisualElement();
        _dashPanel.style.position = Position.Absolute;
        _dashPanel.style.top = 8; _dashPanel.style.left = 8;
        _dashPanel.style.right = 8;
        _dashPanel.style.height = 70;
        _dashPanel.style.borderTopLeftRadius = 8;
        _dashPanel.style.borderTopRightRadius = 8;
        _dashPanel.style.borderBottomLeftRadius = 8;
        _dashPanel.style.borderBottomRightRadius = 8;
        _previewContainer.Add(_dashPanel);

        // Мультимедиа-дисплей на панели
        _screenElement = new VisualElement();
        _screenElement.style.position = Position.Absolute;
        _screenElement.style.top = 18; _screenElement.style.left = 70; _screenElement.style.right = 70;
        _screenElement.style.height = 40;
        _screenElement.style.backgroundColor = new Color(0.15f, 0.3f, 0.5f);
        _screenElement.style.borderTopLeftRadius = 4;
        _screenElement.style.borderTopRightRadius = 4;
        _screenElement.style.borderBottomLeftRadius = 4;
        _screenElement.style.borderBottomRightRadius = 4;
        _screenElement.style.display = DisplayStyle.None;
        _dashPanel.Add(_screenElement);

        // Руль
        _steeringWheel = new VisualElement();
        _steeringWheel.style.position = Position.Absolute;
        _steeringWheel.style.top = 85; _steeringWheel.style.left = 35;
        _steeringWheel.style.width = 60; _steeringWheel.style.height = 60;
        _steeringWheel.style.borderTopLeftRadius = 30;
        _steeringWheel.style.borderTopRightRadius = 30;
        _steeringWheel.style.borderBottomLeftRadius = 30;
        _steeringWheel.style.borderBottomRightRadius = 30;
        _steeringWheel.style.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
        _steeringWheel.style.borderTopWidth = 4;
        _steeringWheel.style.borderBottomWidth = 4;
        _steeringWheel.style.borderLeftWidth = 4;
        _steeringWheel.style.borderRightWidth = 4;
        _steeringWheel.style.borderTopColor = new Color(0.28f, 0.28f, 0.3f);
        _steeringWheel.style.borderBottomColor = new Color(0.28f, 0.28f, 0.3f);
        _steeringWheel.style.borderLeftColor = new Color(0.28f, 0.28f, 0.3f);
        _steeringWheel.style.borderRightColor = new Color(0.28f, 0.28f, 0.3f);
        _previewContainer.Add(_steeringWheel);

        // Ambient-подсветка (полоса под панелью)
        _ambientStrip = new VisualElement();
        _ambientStrip.style.position = Position.Absolute;
        _ambientStrip.style.top = 80;
        _ambientStrip.style.left = 8;
        _ambientStrip.style.right = 8;
        _ambientStrip.style.height = 4;
        _ambientStrip.style.backgroundColor = new Color(0.3f, 0.6f, 1f, 0.9f);
        _ambientStrip.style.display = DisplayStyle.None;
        _previewContainer.Add(_ambientStrip);

        // Центральная консоль
        _consolePanel = new VisualElement();
        _consolePanel.style.position = Position.Absolute;
        _consolePanel.style.top = 160;
        _consolePanel.style.left = Length.Percent(42);
        _consolePanel.style.right = Length.Percent(42);
        _consolePanel.style.height = 130;
        _consolePanel.style.borderTopLeftRadius = 6;
        _consolePanel.style.borderTopRightRadius = 6;
        _consolePanel.style.borderBottomLeftRadius = 6;
        _consolePanel.style.borderBottomRightRadius = 6;
        _previewContainer.Add(_consolePanel);

        // Сиденье водителя (слева)
        _seatLeft = new VisualElement();
        _seatLeft.style.position = Position.Absolute;
        _seatLeft.style.bottom = 30;
        _seatLeft.style.left = 30;
        _seatLeft.style.width = 120;
        _seatLeft.style.height = 150;
        _seatLeft.style.borderTopLeftRadius = 12;
        _seatLeft.style.borderTopRightRadius = 12;
        _seatLeft.style.borderBottomLeftRadius = 12;
        _seatLeft.style.borderBottomRightRadius = 12;
        _previewContainer.Add(_seatLeft);

        var driverLabel = new Label("Водитель");
        driverLabel.style.position = Position.Absolute;
        driverLabel.style.bottom = 100;
        driverLabel.style.left = 70;
        driverLabel.style.fontSize = 11;
        driverLabel.style.color = new Color(1, 1, 1, 0.55f);
        _previewContainer.Add(driverLabel);

        // Сиденье пассажира (справа)
        _seatRight = new VisualElement();
        _seatRight.style.position = Position.Absolute;
        _seatRight.style.bottom = 30;
        _seatRight.style.right = 30;
        _seatRight.style.width = 120;
        _seatRight.style.height = 150;
        _seatRight.style.borderTopLeftRadius = 12;
        _seatRight.style.borderTopRightRadius = 12;
        _seatRight.style.borderBottomLeftRadius = 12;
        _seatRight.style.borderBottomRightRadius = 12;
        _previewContainer.Add(_seatRight);

        var passengerLabel = new Label("Пассажир");
        passengerLabel.style.position = Position.Absolute;
        passengerLabel.style.bottom = 100;
        passengerLabel.style.right = 65;
        passengerLabel.style.fontSize = 11;
        passengerLabel.style.color = new Color(1, 1, 1, 0.55f);
        _previewContainer.Add(passengerLabel);
    }

    // ------------------------------------------------------------
    // КОНТРОЛЫ
    // ------------------------------------------------------------

    private void BuildOptionsUI(VisualElement panel)
    {
        // Цвет салона
        var colorLabel = new Label("Цвет салона");
        colorLabel.style.color = Color.white;
        colorLabel.style.fontSize = 14;
        colorLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        colorLabel.style.marginBottom = 4;
        panel.Add(colorLabel);

        _colorDropdown = new DropdownField();
        _colorDropdown.choices = new System.Collections.Generic.List<string>(InteriorConfig.ColorNames);
        _colorDropdown.index = 0;
        _colorDropdown.style.marginBottom = 12;
        _colorDropdown.RegisterValueChangedCallback(evt => RefreshPreview());
        panel.Add(_colorDropdown);

        // Обивка
        var trimLabel = new Label("Обивка");
        trimLabel.style.color = Color.white;
        trimLabel.style.fontSize = 14;
        trimLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        trimLabel.style.marginBottom = 4;
        panel.Add(trimLabel);

        _trimDropdown = new DropdownField();
        _trimDropdown.choices = new System.Collections.Generic.List<string>(InteriorConfig.TrimNames);
        _trimDropdown.index = 0;
        _trimDropdown.style.marginBottom = 12;
        _trimDropdown.RegisterValueChangedCallback(evt => RefreshPreview());
        panel.Add(_trimDropdown);

        // Приборная панель
        var dashLabel = new Label("Приборная панель");
        dashLabel.style.color = Color.white;
        dashLabel.style.fontSize = 14;
        dashLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        dashLabel.style.marginBottom = 4;
        panel.Add(dashLabel);

        _dashboardDropdown = new DropdownField();
        _dashboardDropdown.choices = new System.Collections.Generic.List<string>(InteriorConfig.DashboardNames);
        _dashboardDropdown.index = 0;
        _dashboardDropdown.style.marginBottom = 12;
        _dashboardDropdown.RegisterValueChangedCallback(evt => RefreshPreview());
        panel.Add(_dashboardDropdown);

        // Опции
        var featuresLabel = new Label("Оснащение");
        featuresLabel.style.color = Color.white;
        featuresLabel.style.fontSize = 14;
        featuresLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        featuresLabel.style.marginTop = 8;
        featuresLabel.style.marginBottom = 6;
        panel.Add(featuresLabel);

        _displayToggle = new Toggle("Мультимедиа дисплей (+$300)");
        _displayToggle.style.color = Color.white;
        _displayToggle.style.marginBottom = 4;
        _displayToggle.RegisterValueChangedCallback(evt => RefreshPreview());
        panel.Add(_displayToggle);

        _ambientToggle = new Toggle("Ambient-подсветка (+$200)");
        _ambientToggle.style.color = Color.white;
        _ambientToggle.style.marginBottom = 4;
        _ambientToggle.RegisterValueChangedCallback(evt => RefreshPreview());
        panel.Add(_ambientToggle);

        _audioToggle = new Toggle("Премиум-аудио (+$400)");
        _audioToggle.style.color = Color.white;
        _audioToggle.RegisterValueChangedCallback(evt => RefreshPreview());
        panel.Add(_audioToggle);
    }

    // ------------------------------------------------------------
    // ПУБЛИЧНЫЕ МЕТОДЫ
    // ------------------------------------------------------------

    public void Open(CarBlueprint car)
    {
        if (car == null) return;
        _currentCar = car;

        if (car.interiorConfig == null)
            car.interiorConfig = new InteriorConfig();

        var cfg = car.interiorConfig;
        _colorDropdown.index = cfg.colorIndex;
        _trimDropdown.index = cfg.trimIndex;
        _dashboardDropdown.index = cfg.dashboardIndex;
        _displayToggle.value = cfg.hasDisplay;
        _ambientToggle.value = cfg.hasAmbientLighting;
        _audioToggle.value = cfg.hasPremiumAudio;

        RefreshPreview();
        _overlay.style.display = DisplayStyle.Flex;
    }

    private void Close()
    {
        _overlay.style.display = DisplayStyle.None;
        _currentCar = null;
    }

    private void ApplyAndClose()
    {
        if (_currentCar == null) return;

        if (_currentCar.interiorConfig == null)
            _currentCar.interiorConfig = new InteriorConfig();

        _currentCar.interiorConfig.colorIndex = _colorDropdown.index;
        _currentCar.interiorConfig.trimIndex = _trimDropdown.index;
        _currentCar.interiorConfig.dashboardIndex = _dashboardDropdown.index;
        _currentCar.interiorConfig.hasDisplay = _displayToggle.value;
        _currentCar.interiorConfig.hasAmbientLighting = _ambientToggle.value;
        _currentCar.interiorConfig.hasPremiumAudio = _audioToggle.value;

        UI?.ShowNotification($"Салон «{_currentCar.GetDisplayName()}» обновлён");
        UI?.UpdateCarCards();
        Close();
    }

    // ------------------------------------------------------------
    // ПРЕВЬЮ
    // ------------------------------------------------------------

    private void RefreshPreview()
    {
        if (_currentCar == null) return;

        var preview = new InteriorConfig
        {
            colorIndex = _colorDropdown.index,
            trimIndex = _trimDropdown.index,
            dashboardIndex = _dashboardDropdown.index,
            hasDisplay = _displayToggle.value,
            hasAmbientLighting = _ambientToggle.value,
            hasPremiumAudio = _audioToggle.value
        };

        // Сиденья
        var seatColor = GetSeatColor(preview);
        _seatLeft.style.backgroundColor = seatColor;
        _seatRight.style.backgroundColor = seatColor;

        // Панель
        _dashPanel.style.backgroundColor = GetDashboardColor(preview);

        // Консоль
        _consolePanel.style.backgroundColor = GetConsoleColor(preview);

        // Опции
        _screenElement.style.display = preview.hasDisplay ? DisplayStyle.Flex : DisplayStyle.None;
        _ambientStrip.style.display = preview.hasAmbientLighting ? DisplayStyle.Flex : DisplayStyle.None;

        // Инфо
        float totalCost = preview.GetTotalCost();
        _costDeltaLabel.text = $"Стоимость опций: ${totalCost:F0}";

        float demandBonus = preview.GetDemandBonus();
        _demandBonusLabel.text = $"Бонус к спросу: +{demandBonus * 100:F0}%";
    }

    private Color GetSeatColor(InteriorConfig cfg)
    {
        Color baseColor = cfg.colorIndex switch
        {
            0 => new Color(0.12f, 0.12f, 0.14f),  // чёрный
            1 => new Color(0.72f, 0.65f, 0.5f),   // бежевый
            2 => new Color(0.4f, 0.4f, 0.42f),    // серый
            3 => new Color(0.35f, 0.22f, 0.12f),  // коричневый
            _ => new Color(0.12f, 0.12f, 0.14f)
        };

        return cfg.trimIndex switch
        {
            0 => baseColor,                                                  // ткань
            1 => baseColor * 1.2f,                                           // кожа — чуть светлее
            2 => new Color(Mathf.Min(baseColor.r * 1.35f, 1f),
                          Mathf.Min(baseColor.g * 1.35f, 1f),
                          Mathf.Min(baseColor.b * 1.35f, 1f), 1f),           // премиум
            _ => baseColor
        };
    }

    private Color GetDashboardColor(InteriorConfig cfg)
    {
        return cfg.dashboardIndex switch
        {
            0 => new Color(0.18f, 0.18f, 0.2f),   // базовая
            1 => new Color(0.28f, 0.22f, 0.16f),  // комфорт (дерево)
            2 => new Color(0.1f, 0.1f, 0.12f),    // спорт
            _ => new Color(0.18f, 0.18f, 0.2f)
        };
    }

    private Color GetConsoleColor(InteriorConfig cfg)
    {
        return cfg.dashboardIndex switch
        {
            0 => new Color(0.2f, 0.2f, 0.22f),
            1 => new Color(0.32f, 0.26f, 0.18f),
            2 => new Color(0.14f, 0.14f, 0.16f),
            _ => new Color(0.2f, 0.2f, 0.22f)
        };
    }
}