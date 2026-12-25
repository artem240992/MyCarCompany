using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

public class EconomyManager : MonoBehaviour
{
    public double Money = 100;
    public double PassiveIncome = 0;
    public int ConveyorLevel = 0;
    public int EngineerCount = 0;
    public int Reputation = 50;

    public int ScientistCount = 0;
    public float ScientistSpeedBonus => ScientistCount;   // каждый учёный = −1 месяц

    public float CostMultiplier = 1f;
    public float TotalPriceModifier = 1f;
    public float TechCostMultiplier = 1f;
    public float TotalDemandModifier = 1f;

    public float StartMoney = 100;
    public float ProfitMultiplier = 1f;
    public float TemporaryPriceModifier = 1f;

    private double yearlyIncome = 0;
    private double yearlyExpenses = 0;
    private double monthlyIncome = 0;

    public float DiscountMultiplier = 1f;
    public float DiscountDuration = 0f;

    public float inflationRate = 0.0002f;
    public float basePriceMultiplier = 1f;

    public float DifficultyTechCostMultiplier = 1f;

    private int lastTaxYear;

    public List<float> monthlyIncomeHistory = new List<float>();

    private float productionDiscount = 0f;
    private int totalCarsSold = 0;

    public int totalPartsSold;
    public int totalPartsProduced;
    public int totalOfficesOpened;

    private bool evSubsidyActive = false;
    private int evSubsidyMonthsLeft = 0;
    public bool IsEvSubsidyActive => evSubsidyActive;

    public event Action OnMoneyChanged;

    public float DesignSpeedMultiplier => 1f + (DesignerCount * 0.1f);
    public float MarketingEfficiency => 1f + (MarketerCount * 0.15f);

    public int DesignerCount { get; private set; } = 0;
    public int MarketerCount { get; private set; } = 0;
    public int ManagerCount { get; private set; } = 0;

    public float DesignBonus => DesignerCount * 0.05f;
    public float MarketingBonus => MarketerCount * 0.1f;
    public bool HasManager => ManagerCount > 0;

    // ===== Базовые зарплаты (в месяц, до множителя сложности) =====
    [Header("Базовые зарплаты (в месяц)")]
    public int baseDesignerSalary = 30;
    public int baseMarketerSalary = 30;
    public int baseManagerSalary = 60;
    public int baseEngineerSalary = 20;
    public int baseScientistSalary = 120;

    private float SalaryMultiplier
    {
        get
        {
            var dm = CarCompanyManager.Instance?.DifficultyManager;
            return dm != null ? dm.CurrentSalaryMultiplier : 1f;
        }
    }

    // ===== Зарплаты с учётом сложности =====
    public int GetMonthlySalaryForDesigner()  => Mathf.RoundToInt(baseDesignerSalary * SalaryMultiplier);
    public int GetMonthlySalaryForMarketer()  => Mathf.RoundToInt(baseMarketerSalary * SalaryMultiplier);
    public int GetMonthlySalaryForManager()   => Mathf.RoundToInt(baseManagerSalary * SalaryMultiplier);
    public int GetMonthlySalaryForEngineer()  => Mathf.RoundToInt(baseEngineerSalary * SalaryMultiplier);
    public int GetMonthlySalaryForScientist() => Mathf.RoundToInt(baseScientistSalary * SalaryMultiplier);

    /// <summary>Общая сумма зарплат за месяц.</summary>
    public int GetTotalMonthlySalary()
    {
        int total = 0;
        if (DesignerCount > 0)  total += DesignerCount  * GetMonthlySalaryForDesigner();
        if (MarketerCount > 0)  total += MarketerCount  * GetMonthlySalaryForMarketer();
        if (ManagerCount  > 0)  total += ManagerCount   * GetMonthlySalaryForManager();
        if (EngineerCount > 0)  total += EngineerCount  * GetMonthlySalaryForEngineer();
        if (ScientistCount > 0) total += ScientistCount * GetMonthlySalaryForScientist();
        return total;
    }

    // ===== Регистраторы статистики для ачивок =====
    // Вызываются из мест событий: продажа деталей — из PartsMarketManager/склада,
    // производство — из метода производства, офисы — из InternationalManager.

    /// <summary>Продано деталей. Вызывать из метода продажи партии.</summary>
    public void RegisterPartsSold(int count)
    {
        if (count <= 0) return;
        totalPartsSold += count;
        CarCompanyManager.Instance?.AchievementManager?.UpdateProgress("partsSold", totalPartsSold);
    }

    /// <summary>Произведено деталей. Вызывать из метода производства.</summary>
    public void RegisterPartsProduced(int count)
    {
        if (count <= 0) return;
        totalPartsProduced += count;
        CarCompanyManager.Instance?.AchievementManager?.UpdateProgress("partsProduced", totalPartsProduced);
    }

    /// <summary>Открыт офис. Вызывать из обработчика покупки офиса в InternationalManager.</summary>
    public void RegisterOfficeOpened()
    {
        totalOfficesOpened++;
        CarCompanyManager.Instance?.AchievementManager?.UpdateProgress("officesOpened", totalOfficesOpened);
    }

    public void HireDesigner()
    {
        int cost = Mathf.RoundToInt((200 + DesignerCount * 100) * CostMultiplier);
        if (Money >= cost)
        {
            Money -= cost;
            DesignerCount++;
            OnMoneyChanged?.Invoke();
        }
    }

    public void HireMarketer()
    {
        int cost = Mathf.RoundToInt((150 + MarketerCount * 80) * CostMultiplier);
        if (Money >= cost)
        {
            Money -= cost;
            MarketerCount++;
            OnMoneyChanged?.Invoke();
        }
    }

    public void HireManager()
    {
        int cost = Mathf.RoundToInt((500 + ManagerCount * 300) * CostMultiplier);
        if (Money >= cost)
        {
            Money -= cost;
            ManagerCount++;
            OnMoneyChanged?.Invoke();
        }
    }

    public void FireDesigner()
    {
        if (DesignerCount > 0) { DesignerCount--; OnMoneyChanged?.Invoke(); }
    }

    public void FireMarketer()
    {
        if (MarketerCount > 0) { MarketerCount--; OnMoneyChanged?.Invoke(); }
    }

    public void FireManager()
    {
        if (ManagerCount > 0) { ManagerCount--; OnMoneyChanged?.Invoke(); }
    }

    public void FireEngineer()
    {
        if (EngineerCount > 0)
        {
            EngineerCount--;
            UpdatePassiveIncome();
            OnMoneyChanged?.Invoke();
        }
    }

    public void RewardContract(ContractData contract)
    {
        if (contract == null) return;
        AddMoney(contract.rewardMoney);
        AddReputation(Mathf.RoundToInt(contract.rewardReputation));
    }

    public void PenalizeContract(ContractData contract)
    {
        if (contract == null) return;

        double amount = contract.penaltyMoney;
        double actualDeduction = Math.Min(Money, amount);

        Money -= actualDeduction;
        if (Money < 0) Money = 0;

        yearlyExpenses += actualDeduction;
        OnMoneyChanged?.Invoke();

        if (actualDeduction < amount)
        {
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"⚠️ Штраф ${amount:F0} превысил баланс. Списано ${actualDeduction:F0}, остаток $0.");
        }
    }

    public void Initialize(float startMoney, float profitMultiplier)
    {
        Money = startMoney;
        StartMoney = startMoney;
        ProfitMultiplier = profitMultiplier;
        Reputation = 50;
        ConveyorLevel = 0;
        EngineerCount = 0;
        DesignerCount = 0;
        MarketerCount = 0;
        ManagerCount = 0;
        ScientistCount = 0;
        PassiveIncome = 0;
        basePriceMultiplier = 1f;
        TemporaryPriceModifier = 1f;
        DiscountMultiplier = 1f;
        DiscountDuration = 0f;
        DifficultyTechCostMultiplier = 1f;
        productionDiscount = 0f;
        monthlyIncomeHistory.Clear();
        totalCarsSold = 0;
        monthlyIncome = 0;
        totalPartsSold = 0;        // 🆕 статистика с нуля в новой партии
        totalPartsProduced = 0;
        totalOfficesOpened = 0;
        lastTaxYear = GameTimeManager.Instance != null ? GameTimeManager.Instance.currentYear : 2025;
        UpdatePassiveIncome();
        yearlyIncome = 0;
        yearlyExpenses = 0;
        ApplyDifficultySettings(true);
        OnMoneyChanged?.Invoke();
    }

    public void ActivateEvSubsidy(int months)
    {
        if (months <= 0) return;
        evSubsidyActive = true;
        evSubsidyMonthsLeft = Mathf.Max(evSubsidyMonthsLeft, months);
    }

    public void AddMoney(double amount)
    {
        Money += amount;
        yearlyIncome += amount;
        monthlyIncome += amount;
        OnMoneyChanged?.Invoke();
        var achManager = CarCompanyManager.Instance?.AchievementManager;
        if (achManager != null)
            achManager.UpdateProgress("money", (int)Money);
    }

    public bool SpendMoney(double amount)
    {
        if (Money < amount) return false;
        Money -= amount;
        yearlyExpenses += amount;

        // Хук аудита для автотестов: фиксируем фактическое списание
        FinancialAudit.LastSpend = amount;
        FinancialAudit.HasSpend = true;

        OnMoneyChanged?.Invoke();
        return true;
    }

    public void AddReputation(int amount)
    {
        Reputation = Mathf.Max(0, Reputation + amount);
    }

    public void LoseEngineer()
    {
        EngineerCount = Mathf.Max(0, EngineerCount - 1);
        UpdatePassiveIncome();
    }

    public void AddEngineer()
    {
        EngineerCount++;
        UpdatePassiveIncome();
    }

    public void AddPassiveIncome(double amount)
    {
        PassiveIncome += amount;
    }

    private void UpdatePassiveIncome()
    {
        PassiveIncome = (ConveyorLevel * 0.5f) + (EngineerCount * 0.3f);
    }

    /// <summary>
    /// Единая цена улучшения конвейера. Используется и в UI, и при списании —
    /// чтобы надпись на кнопке и реальное списание никогда не расходились.
    /// </summary>
    public int GetConveyorUpgradeCost()
    {
        return Mathf.RoundToInt((15 + ConveyorLevel * 8) * CostMultiplier * basePriceMultiplier);
    }

    /// <summary>Единая цена пакета деталей.</summary>
    public int GetBuyPartsCost()
    {
        return Mathf.RoundToInt(100 * CostMultiplier * basePriceMultiplier);
    }

    public void BuyConveyorUpgrade()
    {
        int cost = GetConveyorUpgradeCost();
        if (SpendMoney(cost))
        {
            ConveyorLevel++;
            UpdatePassiveIncome();
            CarCompanyManager.Instance?.UIManager?.UpdateUpgradeUI();
            CarCompanyManager.Instance?.UIManager?.ShowNotification($"Конвейер улучшен до уровня {ConveyorLevel}");
        }
        else
        {
            CarCompanyManager.Instance?.UIManager?.ShowNotification($"Не хватает денег для улучшения конвейера (нужно ${cost})");
        }
    }

    public void HireScientist()
    {
        int cost = Mathf.RoundToInt((400 + ScientistCount * 200) * CostMultiplier * basePriceMultiplier);
        if (SpendMoney(cost))
        {
            ScientistCount++;
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"Нанят учёный (всего: {ScientistCount})");
        }
        else
        {
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"Не хватает денег! Нужно ${cost}");
        }
    }

    public void FireScientist()
    {
        if (ScientistCount > 0)
        {
            ScientistCount--;
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"Уволен учёный (осталось: {ScientistCount})");
        }
    }

    public void HireEngineer()
    {
        int cost = Mathf.RoundToInt((40 + EngineerCount * 15) * CostMultiplier * basePriceMultiplier);
        if (SpendMoney(cost))
        {
            EngineerCount++;
            UpdatePassiveIncome();
            CarCompanyManager.Instance?.UIManager?.UpdateUpgradeUI();
            CarCompanyManager.Instance?.UIManager?.ShowNotification($"Нанят инженер (всего: {EngineerCount})");
        }
        else
        {
            CarCompanyManager.Instance?.UIManager?.ShowNotification($"Не хватает денег для найма инженера (нужно ${cost})");
        }
    }

    public void RecalculateModifiers(Technology[] technologies)
    {
        // TODO: бонусы технологий (цена/стоимость/исследования) пока не входят в формулу —
        // если они работали раньше, эффекты переехали в другое место; проверить при чистке.
        float priceMod = 1f;
        float costMod = 1f;
        float techCostMod = 1f;

        // Сложность — часть формулы, а не отдельный писатель поверх неё.
        // Так RecalculateModifiers и ApplyDifficultySettings больше не воюют.
        var dm = CarCompanyManager.Instance?.DifficultyManager;
        float diffPrice = dm != null ? dm.CurrentPriceModifier : 1f;
        float diffProdCost = dm != null ? dm.CurrentProductionCostModifier : 1f;
        float diffTechCost = dm != null ? dm.CurrentResearchCostModifier : 1f;

        TotalPriceModifier = priceMod * diffPrice * basePriceMultiplier * TemporaryPriceModifier * DiscountMultiplier;
        CostMultiplier = costMod * diffProdCost * basePriceMultiplier * TemporaryPriceModifier * DiscountMultiplier;
        TechCostMultiplier = techCostMod * diffTechCost * basePriceMultiplier * TemporaryPriceModifier * DiscountMultiplier * DifficultyTechCostMultiplier;
        TotalDemandModifier = 1f;
    }

    public void ApplyDiscount(float discount, int months)
    {
        if (discount < 0f || discount > 1f || months <= 0)
        {
            Debug.LogWarning($"Некорректные параметры скидки: {discount}, {months}");
            return;
        }
        DiscountMultiplier = 1f - discount;
        DiscountDuration = months;
        RecalculateModifiers(null);
        CarCompanyManager.Instance?.CompetitorManager?.OnPlayerAppliesDiscount(discount);
        CarCompanyManager.Instance?.UIManager?.UpdateMoneyLabels();
        CarCompanyManager.Instance?.UIManager?.ShowNotification($"Скидка {discount * 100:F0}% на все машины на {months} мес.");
    }

    public void UpdateDiscount()
    {
        if (DiscountDuration > 0)
        {
            DiscountDuration -= 1f;
            if (DiscountDuration <= 0)
            {
                DiscountMultiplier = 1f;
                RecalculateModifiers(null);
                CarCompanyManager.Instance?.UIManager?.UpdateMoneyLabels();
                CarCompanyManager.Instance?.UIManager?.ShowNotification("Скидка закончилась.");
            }
        }
    }

    public void ApplyProductionDiscount(float discount)
    {
        productionDiscount = Mathf.Clamp(discount, 0f, 0.3f);
    }

    public int GetProductionCostWithLevel(CarBlueprint car)
    {
        if (car == null) return 50;

        // Базо-стоимость: из уровня (если есть) или из productionCost
        float baseCost = (car.levels != null && car.currentLevel > 0 && car.currentLevel - 1 < car.levels.Length && car.levels[car.currentLevel - 1] != null)
            ? car.levels[car.currentLevel - 1].productionCost
            : car.productionCost;

        float finalCost = baseCost * (1f - productionDiscount);
        return Mathf.RoundToInt(finalCost);
    }

    public float GetSeasonalDemandModifier()
    {
        if (GameTimeManager.Instance == null) return 1f;
        int month = GameTimeManager.Instance.currentMonth;
        float angle = ((month - 1) / 12f) * Mathf.PI * 2f;
        return 0.8f + 0.4f * (0.5f + 0.5f * Mathf.Sin(angle));
    }

    // ==========================================
    // ЗИМНИЙ ЦЕНОВОЙ МОДИФИКАТОР
    // ==========================================

    /// <summary>
    /// Зимняя наценка на цены (декабрь–январь). Используется для отображения в UI.
    /// </summary>
    public float GetWinterPriceModifier()
    {
        int month = GameTimeManager.Instance != null ? GameTimeManager.Instance.currentMonth : 1;
        return (month == 12 || month == 1) ? 1.05f : 1f;
    }

    /// <summary>
    /// Название зимнего сезона для UI (например, "❄ Зима").
    /// </summary>
    public string GetWinterSeasonName()
    {
        int month = GameTimeManager.Instance != null ? GameTimeManager.Instance.currentMonth : 1;
        return (month == 12 || month == 1) ? "❄ Зима" : "";
    }

    public float GetTaxRate(CarBlueprint car)
    {
        float baseTax = 0f;
        var difficulty = CarCompanyManager.Instance.DifficultyManager.CurrentDifficulty;
        switch (difficulty)
        {
            case DifficultyManager.DifficultyLevel.Easy:   baseTax = 0.05f; break;
            case DifficultyManager.DifficultyLevel.Normal: baseTax = 0.05f; break;
            case DifficultyManager.DifficultyLevel.Hard:   baseTax = 0.15f; break;
        }
        float levelBonus = car.currentLevel * 0.1f;
        int totalTuning = car.currentPower + car.currentEconomy + car.currentDesign + car.currentSafety;
        float tuningBonus = totalTuning * 0.02f;
        return Mathf.Min(baseTax + levelBonus + tuningBonus, 0.5f);
    }

    public float GetPartCostForCar(CarBlueprint car)
    {
        if (car == null || car.recipe == null) return 0f;
        var recipe = car.recipe;
        var partsMarket = CarCompanyManager.Instance.PartsMarketManager;
        float total = 0f;

        total += (recipe.enginePrice >= 0 ? recipe.enginePrice : partsMarket.GetPartPrice(PartType.Engine)) * recipe.engineRequired;
        total += (recipe.bodyPrice >= 0 ? recipe.bodyPrice : partsMarket.GetPartPrice(PartType.Body)) * recipe.bodyRequired;
        total += (recipe.wheelsPrice >= 0 ? recipe.wheelsPrice : partsMarket.GetPartPrice(PartType.Wheels)) * recipe.wheelsRequired;
        total += (recipe.electronicsPrice >= 0 ? recipe.electronicsPrice : partsMarket.GetPartPrice(PartType.Electronics)) * recipe.electronicsRequired;

        // ==== ПЛАТФОРМА: уникальный бонус PartsCostDiscount ====
        if (car.platform != null && car.platform.isDeveloped &&
            car.platform.bonusType == PlatformBonusType.PartsCostDiscount)
        {
            total *= 1f - Mathf.Clamp(car.platform.bonusValue, 0f, 0.5f);
        }

        return total;
    }

    public void FillSaveData(SaveData data)
    {
        data.money = Money;
        data.conveyorLevel = ConveyorLevel;
        data.engineerCount = EngineerCount;
        data.reputation = Reputation;
        data.passiveIncome = PassiveIncome;
        data.basePriceMultiplier = basePriceMultiplier;
        data.lastTaxYear = lastTaxYear;
        data.discountMultiplier = DiscountMultiplier;
        data.discountDuration = DiscountDuration;
        data.monthlyIncomeHistory = monthlyIncomeHistory;
        data.totalCarsSold = totalCarsSold;
        data.designerCount = DesignerCount;
        data.marketerCount = MarketerCount;
        data.managerCount = ManagerCount;
        data.evSubsidyActive = evSubsidyActive;
        data.evSubsidyMonthsLeft = evSubsidyMonthsLeft;
        data.scientistCount = ScientistCount;

        // Накопленные годовые суммы — без них налоги после загрузки посчитаются от нуля
        data.yearlyIncome = yearlyIncome;
        data.yearlyExpenses = yearlyExpenses;

        // Статистика для достижений
        data.totalPartsSold = totalPartsSold;
        data.totalPartsProduced = totalPartsProduced;
        data.totalOfficesOpened = totalOfficesOpened;
    }

    public void LoadFromSave(SaveData data)
    {
        Money = data.money;
        ConveyorLevel = data.conveyorLevel;
        EngineerCount = data.engineerCount;
        Reputation = data.reputation;
        PassiveIncome = data.passiveIncome;
        basePriceMultiplier = data.basePriceMultiplier;
        lastTaxYear = data.lastTaxYear;
        DiscountMultiplier = data.discountMultiplier;
        DiscountDuration = data.discountDuration;
        monthlyIncomeHistory = data.monthlyIncomeHistory ?? new List<float>();
        totalCarsSold = data.totalCarsSold;
        DesignerCount = data.designerCount;
        MarketerCount = data.marketerCount;
        ManagerCount = data.managerCount;
        evSubsidyActive = data.evSubsidyActive;
        evSubsidyMonthsLeft = data.evSubsidyMonthsLeft;
        ScientistCount = data.scientistCount;

        yearlyIncome = data.yearlyIncome;
        yearlyExpenses = data.yearlyExpenses;

        totalPartsSold = data.totalPartsSold;
        totalPartsProduced = data.totalPartsProduced;
        totalOfficesOpened = data.totalOfficesOpened;

        monthlyIncome = 0;
        OnMoneyChanged?.Invoke();
    }

    public void ResetState()
    {
        Money = StartMoney;
        ConveyorLevel = 0;
        EngineerCount = 0;
        DesignerCount = 0;
        MarketerCount = 0;
        ManagerCount = 0;
        ScientistCount = 0;
        Reputation = 50;
        PassiveIncome = 0;
        basePriceMultiplier = 1f;
        TemporaryPriceModifier = 1f;
        DiscountMultiplier = 1f;
        DiscountDuration = 0f;
        DifficultyTechCostMultiplier = 1f;
        productionDiscount = 0f;
        monthlyIncomeHistory.Clear();
        totalCarsSold = 0;
        monthlyIncome = 0;
        totalPartsSold = 0;        // 🆕 статистика с нуля в новой партии
        totalPartsProduced = 0;
        totalOfficesOpened = 0;
        if (GameTimeManager.Instance != null)
            lastTaxYear = GameTimeManager.Instance.currentYear;
        evSubsidyActive = false;
        evSubsidyMonthsLeft = 0;
        OnMoneyChanged?.Invoke();
    }

    public IEnumerator PassiveIncomeLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(1f);
            if (PassiveIncome > 0)
            {
                AddMoney(PassiveIncome);
            }
        }
    }

    public void RegisterCarSold(int count)
    {
        if (count <= 0) return;
        totalCarsSold += count;
        CarCompanyManager.Instance?.AchievementManager?.UpdateProgress("carsProduced", totalCarsSold);
    }

    public void ApplyDifficultySettings(bool isNewGame = false)
    {
        var dm = CarCompanyManager.Instance?.DifficultyManager;
        if (dm == null) return;

        inflationRate = dm.CurrentInflationRate;
        StartMoney = dm.CurrentStartMoney;

        // Ценовые и стоимостные модификаторы считает RecalculateModifiers —
        // здесь им место не нужно, иначе два писателя дают разные значения.
        RecalculateModifiers(null);

        if (isNewGame)
        {
            Money = StartMoney;
            OnMoneyChanged?.Invoke();
        }
    }

    private void Awake()
    {
        if (GameTimeManager.Instance != null)
            GameTimeManager.Instance.OnMonthChanged += OnMonthChanged;
    }

    private void OnDestroy()
    {
        if (GameTimeManager.Instance != null)
            GameTimeManager.Instance.OnMonthChanged -= OnMonthChanged;
    }

    /// <summary>
    /// Выплачивает зарплату персоналу в начале каждого месяца.
    /// При нехватке денег — платит что есть и увольняет одного случайного сотрудника.
    /// </summary>
    private void PayMonthlySalary()
    {
        int total = GetTotalMonthlySalary();
        if (total <= 0) return;

        double paid;
        bool shortfall = false;

        if (Money >= total)
        {
            Money -= total;
            paid = total;
            yearlyExpenses += total;
        }
        else
        {
            paid = Money;
            Money = 0;
            yearlyExpenses += paid;
            shortfall = true;
        }

        OnMoneyChanged?.Invoke();

        if (shortfall)
        {
            bool fired = FireRandomEmployee();
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"⚠️ Не хватило на зарплату (${total})! Уплачено ${paid:F0}." +
                (fired ? " Один сотрудник уволен." : ""));
        }
        else
        {
            CarCompanyManager.Instance?.UIManager?.ShowNotification(
                $"💼 Зарплата персоналу: ${total}");
        }
    }

    /// <summary>Увольняет одного случайного сотрудника (при нехватке на зарплату).</summary>
    private bool FireRandomEmployee()
    {
        var types = new List<int>();
        if (DesignerCount > 0)  types.Add(0);
        if (MarketerCount > 0)  types.Add(1);
        if (ManagerCount > 0)   types.Add(2);
        if (EngineerCount > 0)  types.Add(3);
        if (ScientistCount > 0) types.Add(4);
        if (types.Count == 0) return false;

        int pick = types[UnityEngine.Random.Range(0, types.Count)];
        switch (pick)
        {
            case 0: DesignerCount--;  break;
            case 1: MarketerCount--;  break;
            case 2: ManagerCount--;   break;
            case 3: EngineerCount--;  UpdatePassiveIncome(); break;
            case 4: ScientistCount--; break;
        }
        return true;
    }

    private void OnMonthChanged()
    {
        if (evSubsidyActive)
        {
            evSubsidyMonthsLeft--;
            if (evSubsidyMonthsLeft <= 0)
            {
                evSubsidyActive = false;
                evSubsidyMonthsLeft = 0;
                CarCompanyManager.Instance?.UIManager?.ShowNotification("Государственная субсидия на электромобили закончилась.");
            }
        }

        basePriceMultiplier *= (1f + inflationRate);
        UpdateDiscount();
        RecalculateModifiers(null);

        monthlyIncomeHistory.Add((float)monthlyIncome);
        if (monthlyIncomeHistory.Count > 12)
            monthlyIncomeHistory.RemoveAt(0);
        monthlyIncome = 0;

        // Зарплата персоналу — ДО расчёта налога,
        // чтобы декабрьская зарплата попала в годовой расход
        PayMonthlySalary();

        if (GameTimeManager.Instance != null)
        {
            int month = GameTimeManager.Instance.currentMonth;
            int year = GameTimeManager.Instance.currentYear;

            // Уведомление о начале/конце зимы
            if (month == 12)
                CarCompanyManager.Instance?.UIManager?.ShowNotification("❄ Началась зима! Внедорожники +15%, спорткары −10%");
            else if (month == 2)
                CarCompanyManager.Instance?.UIManager?.ShowNotification("Зима закончилась. Сезонные модификаторы спроса сняты.");

            if (month == 1 && year > lastTaxYear)
            {
                double yearlyProfit = yearlyIncome - yearlyExpenses;
                float taxRate = CarCompanyManager.Instance.DifficultyManager.GetYearlyTaxRate();
                double taxAmount = 0;

                if (yearlyProfit > 0)
                {
                    taxAmount = yearlyProfit * taxRate;
                    Money -= taxAmount;
                    if (Money < 0) Money = 0;
                }

                yearlyIncome = 0;
                yearlyExpenses = 0;
                lastTaxYear = year;
                CarCompanyManager.Instance?.DemandManager?.UpdateDemand();
                CarCompanyManager.Instance?.UIManager?.ShowNotification(
                    $"Годовой налог: ${taxAmount:F0} ({(taxRate * 100):F0}% от прибыли ${yearlyProfit:F0})"
                );
                OnMoneyChanged?.Invoke();
            }
        }
        CarReviewManager.Instance?.OnMonthChanged();
        CarCompanyManager.Instance?.UIManager?.UpdateDateTimeDisplay();
        CarCompanyManager.Instance?.DemandManager?.UpdateDemand();
    }
}
