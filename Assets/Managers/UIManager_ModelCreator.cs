using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;

// ==================== КОНСТРУКТОР МОДЕЛИ: ДИАЛОГ С ВЫБОРОМ КЛАССА ====================
// Partial-дополнение к UIManager. Диалог создания модели на платформе:
// название, КЛАСС машины (carType), цена продажи, себестоимость.
public partial class UIManager : MonoBehaviour
{
    private VisualElement modelCreatorOverlay;
    private TextField mcNameField;
    private DropdownField mcClassDropdown;
    private IntegerField mcPriceField;
    private IntegerField mcCostField;
    private Label mcErrorLabel;
    private Platform mcCurrentPlatform;
    private Dictionary<string, CarType> mcClassMap = new Dictionary<string, CarType>();

    public void ShowModelCreatorDialog(Platform platform)
    {
        if (platform == null) return;

        // Собираем классы из уже существующих машин игры
        mcClassMap.Clear();
        if (tech != null && tech.AvailableCars != null)
        {
            foreach (var car in tech.AvailableCars)
            {
                if (car == null || car.carType == null) continue;
                if (!mcClassMap.ContainsKey(car.carType.typeName))
                    mcClassMap[car.carType.typeName] = car.carType;
            }
        }

        if (mcClassMap.Count == 0)
        {
            ShowNotification("Не найдено ни одного класса (carType) — добавьте хотя бы одну базовую машину");
            return;
        }

        mcCurrentPlatform = platform;

        if (modelCreatorOverlay == null)
            BuildModelCreatorOverlay();

        mcNameField.value = $"{platform.platformName} — Модель {platform.usedModelsCount + 1}";
        mcClassDropdown.choices = mcClassMap.Keys.OrderBy(k => k).ToList();
        mcClassDropdown.value = mcClassDropdown.choices[0];
        mcPriceField.value = 5000 + platform.currentLevel * 1000;
        mcCostField.value = 2000 + platform.currentLevel * 500;
        if (mcErrorLabel != null) mcErrorLabel.text = "";

        modelCreatorOverlay.style.display = DisplayStyle.Flex;
    }

    public void CloseModelCreatorDialog()
    {
        if (modelCreatorOverlay != null)
            modelCreatorOverlay.style.display = DisplayStyle.None;
        mcCurrentPlatform = null;
    }

    private void BuildModelCreatorOverlay()
    {
        modelCreatorOverlay = new VisualElement();
        modelCreatorOverlay.style.position = Position.Absolute;
        modelCreatorOverlay.style.top = 0;
        modelCreatorOverlay.style.left = 0;
        modelCreatorOverlay.style.right = 0;
        modelCreatorOverlay.style.bottom = 0;
        modelCreatorOverlay.style.backgroundColor = new Color(0f, 0f, 0f, 0.5f);
        modelCreatorOverlay.style.alignItems = Align.Center;
        modelCreatorOverlay.style.justifyContent = Justify.Center;
        modelCreatorOverlay.style.display = DisplayStyle.None;

        var window = new VisualElement();
        window.style.width = 440;
        window.style.backgroundColor = new Color(0.94f, 0.94f, 0.94f);
        window.style.borderTopLeftRadius = 10;
        window.style.borderTopRightRadius = 10;
        window.style.borderBottomLeftRadius = 10;
        window.style.borderBottomRightRadius = 10;
        window.style.borderTopWidth = 2;
        window.style.borderBottomWidth = 2;
        window.style.borderLeftWidth = 2;
        window.style.borderRightWidth = 2;
        window.style.borderTopColor = new Color(0.66f, 0.66f, 0.66f);
        window.style.borderBottomColor = new Color(0.66f, 0.66f, 0.66f);
        window.style.borderLeftColor = new Color(0.66f, 0.66f, 0.66f);
        window.style.borderRightColor = new Color(0.66f, 0.66f, 0.66f);
        window.style.paddingTop = 16;
        window.style.paddingBottom = 16;
        window.style.paddingLeft = 20;
        window.style.paddingRight = 20;

        // Заголовок
        var header = new VisualElement();
        header.style.flexDirection = FlexDirection.Row;
        header.style.justifyContent = Justify.SpaceBetween;
        header.style.marginBottom = 12;
        var title = new Label("🚗 Новая модель на платформе");
        title.style.fontSize = 18;
        title.style.color = Color.black;
        title.style.unityFontStyleAndWeight = FontStyle.Bold;
        var closeBtn = new Button(CloseModelCreatorDialog) { text = "✕" };
        closeBtn.style.backgroundColor = Color.clear;
        closeBtn.style.borderTopWidth = 0;
        closeBtn.style.borderBottomWidth = 0;
        closeBtn.style.borderLeftWidth = 0;
        closeBtn.style.borderRightWidth = 0;
        closeBtn.style.color = Color.black;
        closeBtn.style.fontSize = 18;
        closeBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        header.Add(title);
        header.Add(closeBtn);
        window.Add(header);

        // Название
        mcNameField = new TextField("Название:") { value = "" };
        mcNameField.style.marginBottom = 8;
        window.Add(mcNameField);

        // Класс машины
        mcClassDropdown = new DropdownField("Класс машины:");
        mcClassDropdown.style.marginBottom = 8;
        window.Add(mcClassDropdown);

        var classHint = new Label("Класс определяет спрос, зимний модификатор и позиционирование модели.");
        classHint.style.fontSize = 11;
        classHint.style.color = new Color(0.3f, 0.3f, 0.3f);
        classHint.style.whiteSpace = WhiteSpace.Normal;
        classHint.style.marginBottom = 10;
        window.Add(classHint);

        // Цена и себестоимость
        mcPriceField = new IntegerField("Цена продажи ($):") { value = 5000 };
        mcPriceField.style.marginBottom = 8;
        window.Add(mcPriceField);

        mcCostField = new IntegerField("Себестоимость ($):") { value = 2000 };
        mcCostField.style.marginBottom = 6;
        window.Add(mcCostField);

        mcErrorLabel = new Label("");
        mcErrorLabel.style.color = new Color(0.72f, 0.11f, 0.11f);
        mcErrorLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        mcErrorLabel.style.fontSize = 12;
        mcErrorLabel.style.marginBottom = 8;
        window.Add(mcErrorLabel);

        // Кнопки
        var buttons = new VisualElement();
        buttons.style.flexDirection = FlexDirection.Row;
        buttons.style.justifyContent = Justify.FlexEnd;
        var cancelBtn = new Button(CloseModelCreatorDialog) { text = "Отмена" };
        cancelBtn.style.backgroundColor = new Color(0.8f, 0.8f, 0.8f);
        cancelBtn.style.color = Color.black;
        cancelBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        cancelBtn.style.marginRight = 10;
        var confirmBtn = new Button(OnModelCreatorConfirm) { text = "Создать" };
        confirmBtn.style.backgroundColor = new Color(0.5f, 0.78f, 0.52f);
        confirmBtn.style.color = Color.black;
        confirmBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        buttons.Add(cancelBtn);
        buttons.Add(confirmBtn);
        window.Add(buttons);

        modelCreatorOverlay.Add(window);
        if (root != null) root.Add(modelCreatorOverlay);
    }

    private void OnModelCreatorConfirm()
    {
        if (mcCurrentPlatform == null) return;

        // Гейт технологий: модель можно создать только на платформе,
        // технология которой изучена (как и в конструкторе моделей).
        if (PlatformManager.Instance != null && !PlatformManager.Instance.IsPlatformTechUnlocked(mcCurrentPlatform))
        {
            if (mcErrorLabel != null)
                mcErrorLabel.text = $"Технология платформы «{mcCurrentPlatform.platformName}» не изучена";
            return;
        }

        // Регистрация модели стоит денег — как и в конструкторе моделей ($2000)
        var economy = CarCompanyManager.Instance != null ? CarCompanyManager.Instance.EconomyManager : null;
        int regCost = 2000;
        if (economy != null)
        {
            regCost = Mathf.RoundToInt(2000f * economy.CostMultiplier);
            if (economy.Money < regCost)
            {
                if (mcErrorLabel != null) mcErrorLabel.text = $"Не хватает денег на регистрацию: нужно ${regCost:N0}";
                return;
            }
            economy.SpendMoney(regCost);
        }

        string modelName = (mcNameField.value ?? "").Trim();
        if (string.IsNullOrEmpty(modelName))
            modelName = $"{mcCurrentPlatform.platformName} — Модель {mcCurrentPlatform.usedModelsCount + 1}";

        CarType selectedType = null;
        if (!string.IsNullOrEmpty(mcClassDropdown.value))
            mcClassMap.TryGetValue(mcClassDropdown.value, out selectedType);

        if (selectedType == null)
        {
            // Деньги за регистрацию не списываем — ошибка до создания
            if (mcErrorLabel != null) mcErrorLabel.text = "Выберите класс модели";
            return;
        }

        int basePrice = Mathf.Max(100, mcPriceField.value);
        int productionCost = Mathf.Max(0, mcCostField.value);

        var car = PlatformManager.Instance != null
            ? PlatformManager.Instance.CreateModelOnPlatform(mcCurrentPlatform, modelName, selectedType, basePrice, productionCost)
            : null;

        if (car != null)
        {
            ShowNotification($"Модель «{modelName}» создана (-${regCost:N0}). Класс: {selectedType.typeName}");
            CloseModelCreatorDialog();
            RefreshPlatformsUI();
            RefreshCarList();
            UpdateCarCards();
        }
        else
        {
            if (mcErrorLabel != null) mcErrorLabel.text = "Не удалось создать модель — проверьте консоль";
        }
    }
}
