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
        lastTaxYear = GameTimeManager.Instance != null ? GameTimeManager.Instance.currentYear : 2025;
        UpdatePassiveIncome();
        OnMoneyChanged?.Invoke();
        yearlyIncome = 0;
        yearlyExpenses = 0;
        ApplyDifficultySettings(true);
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

        // 🆕 Хук аудита для автотестов: фиксируем фактическое списание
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
        float priceMod = 1f;
        float costMod = 1f;
        float techCostMod = 1f;
        TotalPriceModifier = priceMod * basePriceMultiplier * TemporaryPriceModifier * DiscountMultiplier;
        CostMultiplier = costMod * basePriceMultiplier * TemporaryPriceModifier * DiscountMultiplier;
        TechCostMultiplier = techCostMod * basePriceMultiplier * TemporaryPriceModifier * DiscountMultiplier * DifficultyTechCostMultiplier;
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
    // 🎄 ЗИМНИЙ ЦЕНОВОЙ МОДИФИКАТОР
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
        data.managerCount  = ManagerCount;
        data.evSubsidyActive = evSubsidyActive;
        data.evSubsidyMonthsLeft = evSubsidyMonthsLeft;
        data.scientistCount = ScientistCount;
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
        monthlyIncome = 0;
        OnMoneyChanged?.Invoke();
        DesignerCount = data.designerCount;
        MarketerCount = data.marketerCount;
        ManagerCount  = data.managerCount;
        evSubsidyActive = data.evSubsidyActive;
        evSubsidyMonthsLeft = data.evSubsidyMonthsLeft;
        ScientistCount = data.scientistCount;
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

        TotalPriceModifier = dm.CurrentPriceModifier;
        CostMultiplier = dm.CurrentProductionCostModifier;
        TechCostMultiplier = dm.CurrentResearchCostModifier;
        inflationRate = dm.CurrentInflationRate;
        StartMoney = dm.CurrentStartMoney;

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

        if (GameTimeManager.Instance != null)
        {
            int month = GameTimeManager.Instance.currentMonth;
            int year = GameTimeManager.Instance.currentYear;

            // 🎄 Уведомление о начале/конце зимы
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

        CarCompanyManager.Instance?.UIManager?.UpdateDateTimeDisplay();
        CarCompanyManager.Instance?.DemandManager?.UpdateDemand();
    }
}
