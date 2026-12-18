using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;

// Частичное дополнение UIManager: конструктор моделей на платформе.
// Требуется, чтобы объявление класса в UIManager.cs было: public partial class UIManager : MonoBehaviour
public partial class UIManager : MonoBehaviour
{
    // ==================== КОНСТРУКТОР МОДЕЛЕЙ ====================
    private VisualElement modelBuilderOverlay;
    private ScrollView modelBuilderContent;
    private DropdownField mbDonorDropdown;
    private DropdownField mbPlatformDropdown;
    private DropdownField mbBodyDropdown;
    private DropdownField mbClassDropdown;
    private TextField mbNameField;
    private Slider mbPowerSlider;
    private Slider mbEconomySlider;
    private Slider mbDesignSlider;
    private Slider mbSafetySlider;
    private Label mbPreviewLabel;

    [Header("Платформы (если из машин список пуст, заполните в инспекторе)")]
    public List<Platform> fallbackPlatforms = new List<Platform>();

    private const float MbModelRegistrationCost = 2000f;
    private const float MbMaxCombinedDiscount = 0.35f;

    private static readonly string[] MbClassNames = { "Эконом", "Комфорт", "Премиум", "Спорт" };
    private static readonly float[] MbClassPriceMult = { 1.00f, 1.25f, 1.60f, 1.40f };
    private static readonly float[] MbClassCostMult = { 1.00f, 1.10f, 1.30f, 1.25f };

    // Скидка масштаба: 1 модель — 0%, 2 — 5%, 3 — 10%, 4 — 15%, 5+ — 20%
    private static float GetScaleDiscount(int modelsCount)
    {
        if (modelsCount >= 5) return 0.20f;
        if (modelsCount <= 1) return 0f;
        return 0.05f * (modelsCount - 1);
    }

    // ---------- Общий каркас оверлея (используется конструктором, производственной линией и салоном) ----------
    // Панель светлая — как у статических окон из UXML, поэтому дефолтные
    // тёмные подписи полей читаются без дополнительных стилей.
    private VisualElement BuildOverlayBase(string title, out ScrollView content)
    {
        content = null;
        var root = uiDoc != null ? uiDoc.rootVisualElement : null;
        if (root == null) return null;

        var overlay = new VisualElement();
        overlay.style.position = Position.Absolute;
        overlay.style.top = 0;
        overlay.style.left = 0;
        overlay.style.right = 0;
        overlay.style.bottom = 0;
        overlay.style.backgroundColor = new Color(0f, 0f, 0f, 0.5f);
        overlay.style.justifyContent = Justify.Center;
        overlay.style.alignItems = Align.Center;
        overlay.style.display = DisplayStyle.None;

        var panel = new VisualElement();
        panel.style.width = 720;
        panel.style.maxHeight = Length.Percent(90);
        panel.style.backgroundColor = new Color(0.94f, 0.94f, 0.94f, 0.98f);
        panel.style.borderTopWidth = 2;
        panel.style.borderBottomWidth = 2;
        panel.style.borderLeftWidth = 2;
        panel.style.borderRightWidth = 2;
        panel.style.borderTopColor = new Color(0.66f, 0.66f, 0.66f);
        panel.style.borderBottomColor = new Color(0.66f, 0.66f, 0.66f);
        panel.style.borderLeftColor = new Color(0.66f, 0.66f, 0.66f);
        panel.style.borderRightColor = new Color(0.66f, 0.66f, 0.66f);
        panel.style.borderTopLeftRadius = 10;
        panel.style.borderTopRightRadius = 10;
        panel.style.borderBottomLeftRadius = 10;
        panel.style.borderBottomRightRadius = 10;
        panel.style.paddingTop = 12;
        panel.style.paddingBottom = 12;
        panel.style.paddingLeft = 16;
        panel.style.paddingRight = 16;

        var header = new VisualElement();
        header.style.flexDirection = FlexDirection.Row;
        header.style.justifyContent = Justify.SpaceBetween;
        header.style.alignItems = Align.Center;
        header.style.marginBottom = 10;

        var titleLabel = new Label(title);
        titleLabel.style.fontSize = 20;
        titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
        titleLabel.style.color = Color.black;
        header.Add(titleLabel);

        var closeBtn = new Button(() => overlay.style.display = DisplayStyle.None) { text = "✕" };
        closeBtn.style.backgroundColor = Color.clear;
        closeBtn.style.borderTopWidth = 0;
        closeBtn.style.borderBottomWidth = 0;
        closeBtn.style.borderLeftWidth = 0;
        closeBtn.style.borderRightWidth = 0;
        closeBtn.style.color = Color.black;
        closeBtn.style.fontSize = 18;
        closeBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        closeBtn.style.flexShrink = 0;
        header.Add(closeBtn);
        panel.Add(header);

        content = new ScrollView();
        content.style.flexGrow = 1;
        content.style.marginTop = 8;
        panel.Add(content);

        overlay.Add(panel);
        root.Add(overlay);
        return overlay;
    }

    public void ShowModelBuilder()
    {
        if (modelBuilderOverlay == null)
        {
            modelBuilderOverlay = BuildOverlayBase("Конструктор моделей", out modelBuilderContent);
            if (modelBuilderOverlay == null) return;
            BuildModelBuilderControls();
        }
        RefreshModelBuilder();
        modelBuilderOverlay.style.display = DisplayStyle.Flex;
    }

    private void BuildModelBuilderControls()
    {
        mbDonorDropdown = new DropdownField("Донор (шаблон)") { index = 0 };
        mbDonorDropdown.RegisterValueChangedCallback(_ => UpdateModelBuilderBodyOptions());
        modelBuilderContent.Add(mbDonorDropdown);

        mbPlatformDropdown = new DropdownField("Платформа") { index = 0 };
        mbPlatformDropdown.RegisterValueChangedCallback(_ =>
        {
            UpdateModelBuilderBodyOptions();
            UpdateModelPreview();
        });
        modelBuilderContent.Add(mbPlatformDropdown);

        mbBodyDropdown = new DropdownField("Тип кузова") { index = 0 };
        mbBodyDropdown.RegisterValueChangedCallback(_ => UpdateModelPreview());
        modelBuilderContent.Add(mbBodyDropdown);

        mbClassDropdown = new DropdownField("Класс") { index = 0 };
        mbClassDropdown.RegisterValueChangedCallback(_ => UpdateModelPreview());
        modelBuilderContent.Add(mbClassDropdown);

        mbNameField = new TextField("Название модели");
        modelBuilderContent.Add(mbNameField);

        mbPowerSlider = new Slider("Мощность", 0, 10) { value = 5 };
        mbEconomySlider = new Slider("Экономичность", 0, 10) { value = 5 };
        mbDesignSlider = new Slider("Дизайн", 0, 10) { value = 5 };
        mbSafetySlider = new Slider("Безопасность", 0, 10) { value = 5 };
        mbPowerSlider.RegisterValueChangedCallback(_ => UpdateModelPreview());
        mbEconomySlider.RegisterValueChangedCallback(_ => UpdateModelPreview());
        mbDesignSlider.RegisterValueChangedCallback(_ => UpdateModelPreview());
        mbSafetySlider.RegisterValueChangedCallback(_ => UpdateModelPreview());
        modelBuilderContent.Add(mbPowerSlider);
        modelBuilderContent.Add(mbEconomySlider);
        modelBuilderContent.Add(mbDesignSlider);
        modelBuilderContent.Add(mbSafetySlider);

        var createBtn = new Button(CreateModelOnPlatform) { text = "Создать модель" };
        createBtn.style.backgroundColor = new Color(0.5f, 0.78f, 0.52f);
        createBtn.style.color = Color.black;
        createBtn.style.unityFontStyleAndWeight = FontStyle.Bold;
        createBtn.style.marginTop = 10;
        createBtn.style.paddingTop = 6;
        createBtn.style.paddingBottom = 6;
        modelBuilderContent.Add(createBtn);

        mbPreviewLabel = new Label();
        mbPreviewLabel.style.whiteSpace = WhiteSpace.Normal;
        mbPreviewLabel.style.marginTop = 8;
        mbPreviewLabel.style.color = new Color(0.15f, 0.15f, 0.18f);
        modelBuilderContent.Add(mbPreviewLabel);
    }

    private void RefreshModelBuilder()
    {
        if (mbDonorDropdown == null || mbPlatformDropdown == null) return;

        var company = CarCompanyManager.Instance;
        if (company == null || company.TechManager == null) return;

        var cars = company.TechManager.AvailableCars;
        var donorNames = new List<string>();
        if (cars != null)
            foreach (var c in cars)
                if (c != null && !string.IsNullOrEmpty(c.carName) && !donorNames.Contains(c.carName))
                    donorNames.Add(c.carName);

        mbDonorDropdown.choices = donorNames;
        if (donorNames.Count > 0)
            mbDonorDropdown.index = Mathf.Clamp(mbDonorDropdown.index, 0, donorNames.Count - 1);

        var platforms = GetDevelopedPlatformsSafe();
        var platformNames = platforms.Select(p => p.platformName).ToList();
        mbPlatformDropdown.choices = platformNames;
        if (platformNames.Count > 0)
            mbPlatformDropdown.index = Mathf.Clamp(mbPlatformDropdown.index, 0, platformNames.Count - 1);

        UpdateModelBuilderBodyOptions();
        UpdateModelPreview();
    }

    private List<Platform> GetDevelopedPlatformsSafe()
    {
        var result = new List<Platform>();
        var tech = CarCompanyManager.Instance != null ? CarCompanyManager.Instance.TechManager : null;
        if (tech != null && tech.AvailableCars != null)
            foreach (var c in tech.AvailableCars)
                if (c != null && c.platform != null && c.platform.isDeveloped && !result.Contains(c.platform))
                    result.Add(c.platform);

        if (result.Count == 0 && fallbackPlatforms != null)
            foreach (var p in fallbackPlatforms)
                if (p != null && p.isDeveloped && !result.Contains(p))
                    result.Add(p);

        return result;
    }

    private CarBlueprint GetSelectedModelBuilderDonor()
    {
        var tech = CarCompanyManager.Instance != null ? CarCompanyManager.Instance.TechManager : null;
        if (tech == null || tech.AvailableCars == null || mbDonorDropdown == null) return null;
        string donorName = mbDonorDropdown.value;
        return tech.AvailableCars.FirstOrDefault(c => c != null && c.carName == donorName);
    }

    private Platform GetSelectedModelBuilderPlatform()
    {
        if (mbPlatformDropdown == null) return null;
        return GetDevelopedPlatformsSafe().FirstOrDefault(p => p != null && p.platformName == mbPlatformDropdown.value);
    }

    private void UpdateModelBuilderBodyOptions()
    {
        if (mbBodyDropdown == null) return;
        var platform = GetSelectedModelBuilderPlatform();
        if (platform == null)
        {
            mbBodyDropdown.choices = new List<string> { "—" };
            return;
        }

        var types = platform.compatibleTypes;
        mbBodyDropdown.choices = (types != null && types.Length > 0)
            ? types.Select(t => t == null ? "—" : t.ToString()).ToList()
            : new List<string> { "Все типы" };
        mbBodyDropdown.index = 0;
    }

    private void UpdateModelPreview()
    {
        if (mbPreviewLabel == null) return;
        var donor = GetSelectedModelBuilderDonor();
        var platform = GetSelectedModelBuilderPlatform();
        if (donor == null || platform == null)
        {
            mbPreviewLabel.text = "Выберите донора и платформу.";
            return;
        }

        int classIdx = Mathf.Clamp(mbClassDropdown.index, 0, MbClassNames.Length - 1);
        int price = Mathf.RoundToInt(donor.basePrice * MbClassPriceMult[classIdx]);
        int cost = Mathf.RoundToInt(donor.productionCost * MbClassCostMult[classIdx]);

        float scale = GetScaleDiscount(platform.usedModelsCount);
        float discount = Mathf.Min(platform.CurrentDiscount + scale, MbMaxCombinedDiscount);
        int finalCost = Mathf.RoundToInt(cost * (1f - discount));

        mbPreviewLabel.text =
            $"Платформа: {platform.platformName} (ур. {platform.currentLevel})\n" +
            $"Скидка уровня: {platform.CurrentDiscount:P0} · Скидка масштаба: {scale:P0}\n" +
            $"Цена: ${price:N0} · Себестоимость: ${finalCost:N0} · Маржа: ${price - finalCost:N0}\n" +
            $"Экономия на одной машине: ${cost - finalCost:N0}";
    }

    private void CreateModelOnPlatform()
    {
        var company = CarCompanyManager.Instance;
        if (company == null) return;

        var donor = GetSelectedModelBuilderDonor();
        var platform = GetSelectedModelBuilderPlatform();
        if (donor == null || platform == null)
        {
            ShowNotification("Выберите донора и платформу");
            return;
        }

        string name = (mbNameField.value ?? "").Trim();
        if (string.IsNullOrEmpty(name))
        {
            ShowNotification("Введите название модели");
            return;
        }

        var existing = company.TechManager != null ? company.TechManager.AvailableCars : null;
        if (existing != null && existing.Any(c => c != null && c.carName == name))
        {
            ShowNotification("Модель с таким названием уже есть");
            return;
        }

        if (!PlatformManager.Instance.IsPlatformTechUnlocked(platform))
        {
            ShowNotification($"Технология платформы «{platform.platformName}» не изучена");
            return;
        }

        var economy = company.EconomyManager;
        int regCost = Mathf.RoundToInt(MbModelRegistrationCost * economy.CostMultiplier);
        if (economy.Money < regCost)
        {
            ShowNotification($"Не хватает денег: нужно ${regCost:N0}");
            return;
        }
        economy.SpendMoney(regCost);

        int classIdx = Mathf.Clamp(mbClassDropdown.index, 0, MbClassNames.Length - 1);

        // Тип кузова берём по индексу дропдауна напрямую из compatibleTypes.
        // CarType — класс, а не enum, поэтому Enum.TryParse здесь неприменим (CS0453).
        CarType bodyType = donor.carType;
        var compatibleTypes = platform.compatibleTypes;
        bool hasCompatibleList = compatibleTypes != null && compatibleTypes.Length > 0;
        if (mbBodyDropdown != null && hasCompatibleList)
        {
            int typeIdx = Mathf.Clamp(mbBodyDropdown.index, 0, compatibleTypes.Length - 1);
            if (compatibleTypes[typeIdx] != null)
                bodyType = compatibleTypes[typeIdx];
        }

        CarBlueprint model = donor.Clone();
        model.carName = name;
        model.carType = bodyType;
        model.platform = platform;
        model.recipe = donor.recipe;
        model.currentLevel = 0;
        model.currentPrice = Mathf.RoundToInt(donor.basePrice * MbClassPriceMult[classIdx]);
        model.basePrice = model.currentPrice;
        model.productionCost = Mathf.RoundToInt(donor.productionCost * MbClassCostMult[classIdx]);
        model.tuningPower = Mathf.RoundToInt(mbPowerSlider.value);
        model.tuningEconomy = Mathf.RoundToInt(mbEconomySlider.value);
        model.tuningDesign = Mathf.RoundToInt(mbDesignSlider.value);
        model.tuningSafety = Mathf.RoundToInt(mbSafetySlider.value);

        company.TechManager.RegisterCustomCar(model);
        PlatformManager.Instance.RegisterModelOnPlatform(model);
        company.DemandManager.UpdateDemand();
        CreateCarCards(company.TechManager.AvailableCars);

        ShowNotification($"Модель «{name}» создана на платформе «{platform.platformName}» (-${regCost:N0})");
        RefreshModelBuilder();
    }
}
