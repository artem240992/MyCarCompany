using NUnit.Framework;
using UnityEngine;

// ============================================================
// ЭКОНОМИКА — базовые тесты (без CarCompanyManager.Instance)
// ============================================================
// Покрытие: SpendMoney, AddReputation, Hire/Fire сотрудников,
// ResetState, ApplyProductionDiscount, GetProductionCostWithLevel.
//
// НЕ тестируется напрямую (требует CarCompanyManager.Instance):
//   - AddMoney (использует AchievementManager)
//   - HireEngineer / BuyConveyorUpgrade (используют UIManager)
//   - ApplyDiscount (использует CompetitorManager)
//   - GetTaxRate (использует DifficultyManager)
// Эти методы покрываются интеграционными тестами (PlayMode).
public class EconomyManagerCoreTests
{
    private EconomyManager _economy;
    private GameObject _go;

    [SetUp]
    public void SetUp()
    {
        _go = new GameObject("EconomyTest");
        _economy = _go.AddComponent<EconomyManager>();
        _economy.Money = 0;
        _economy.Reputation = 50;
        _economy.ConveyorLevel = 0;
        _economy.EngineerCount = 0;
        _economy.CostMultiplier = 1f;
        _economy.basePriceMultiplier = 1f;
        _economy.TotalPriceModifier = 1f;
        _economy.TechCostMultiplier = 1f;
    }

    [TearDown]
    public void TearDown()
    {
        if (_go != null) Object.DestroyImmediate(_go);
    }

    // ---------- SpendMoney ----------

    [Test]
    public void SpendMoney_SufficientFunds_DeductsAndReturnsTrue()
    {
        _economy.Money = 100;
        bool result = _economy.SpendMoney(40);
        Assert.IsTrue(result, "SpendMoney при достаточных средствах должен вернуть true");
        Assert.AreEqual(60, _economy.Money, 0.001);
    }

    [Test]
    public void SpendMoney_ExactlyEnough_DeductsToZero()
    {
        _economy.Money = 100;
        bool result = _economy.SpendMoney(100);
        Assert.IsTrue(result);
        Assert.AreEqual(0, _economy.Money, 0.001);
    }

    [Test]
    public void SpendMoney_InsufficientFunds_ReturnsFalse_AndDoesNotChange()
    {
        _economy.Money = 50;
        bool result = _economy.SpendMoney(100);
        Assert.IsFalse(result);
        Assert.AreEqual(50, _economy.Money, 0.001,
            "Баланс не должен меняться при неуспехе");
    }

    [Test]
    public void SpendMoney_ZeroAmount_ReturnsTrue()
    {
        _economy.Money = 100;
        bool result = _economy.SpendMoney(0);
        Assert.IsTrue(result);
        Assert.AreEqual(100, _economy.Money, 0.001);
    }

    // ---------- AddReputation ----------

    [Test]
    public void AddReputation_Positive_Increases()
    {
        _economy.Reputation = 50;
        _economy.AddReputation(20);
        Assert.AreEqual(70, _economy.Reputation);
    }

    [Test]
    public void AddReputation_Negative_Decreases()
    {
        _economy.Reputation = 50;
        _economy.AddReputation(-30);
        Assert.AreEqual(20, _economy.Reputation);
    }

    [Test]
    public void AddReputation_ClampsToZero()
    {
        _economy.Reputation = 10;
        _economy.AddReputation(-100);
        Assert.AreEqual(0, _economy.Reputation,
            "Репутация не должна уходить в минус");
    }

    // ---------- Hire / Fire (безопасные пути) ----------

    [Test]
    public void HireDesigner_WithMoney_IncreasesCountAndDeductsMoney()
    {
        _economy.Money = 1000;
        _economy.HireDesigner();

        Assert.AreEqual(1, _economy.DesignerCount);
        Assert.Less(_economy.Money, 1000, "Деньги должны списаться");
    }

    [Test]
    public void HireDesigner_NoMoney_NoChange()
    {
        _economy.Money = 0;
        _economy.HireDesigner();
        Assert.AreEqual(0, _economy.DesignerCount);
    }

    [Test]
    public void FireDesigner_DecreasesCount()
    {
        _economy.Money = 10000;
        _economy.HireDesigner();
        _economy.HireDesigner();
        Assert.AreEqual(2, _economy.DesignerCount);

        _economy.FireDesigner();
        Assert.AreEqual(1, _economy.DesignerCount);
    }

    [Test]
    public void FireDesigner_AtZero_NoNegative()
    {
        _economy.FireDesigner();
        Assert.AreEqual(0, _economy.DesignerCount);
    }

    [Test]
    public void HireMarketer_WithMoney_IncreasesCount()
    {
        _economy.Money = 1000;
        _economy.HireMarketer();
        Assert.AreEqual(1, _economy.MarketerCount);
    }

    [Test]
    public void FireMarketer_AtZero_NoNegative()
    {
        _economy.FireMarketer();
        Assert.AreEqual(0, _economy.MarketerCount);
    }

    [Test]
    public void HireManager_SetsHasManager()
    {
        _economy.Money = 10000;
        Assert.IsFalse(_economy.HasManager);
        _economy.HireManager();
        Assert.IsTrue(_economy.HasManager);
    }

    [Test]
    public void FireManager_ClearsHasManager()
    {
        _economy.Money = 10000;
        _economy.HireManager();
        Assert.IsTrue(_economy.HasManager);
        _economy.FireManager();
        Assert.IsFalse(_economy.HasManager);
    }

    [Test]
    public void FireEngineer_UpdatesPassiveIncome()
    {
        _economy.ConveyorLevel = 2;   // 2 * 0.5 = 1.0
        _economy.EngineerCount = 3;   // 3 * 0.3 = 0.9 → всего 1.9
        // PassiveIncome обновится при FireEngineer
        _economy.FireEngineer();

        // После увольнения: EngineerCount = 2 → PassiveIncome = 1.0 + 0.6 = 1.6
        Assert.AreEqual(2, _economy.EngineerCount);
        Assert.AreEqual(1.6, _economy.PassiveIncome, 0.001);
    }

    // ---------- ResetState ----------

    [Test]
    public void ResetState_ResetsAllCoreFields()
    {
        _economy.StartMoney = 100f;
        _economy.Money = 999;
        _economy.ConveyorLevel = 5;
        _economy.EngineerCount = 3;
        _economy.Reputation = 90;
        _economy.PassiveIncome = 50;
        _economy.basePriceMultiplier = 2f;
        _economy.DiscountMultiplier = 0.5f;
        _economy.DiscountDuration = 5;

        _economy.ResetState();

        Assert.AreEqual(100, _economy.Money, 0.001);
        Assert.AreEqual(0, _economy.ConveyorLevel);
        Assert.AreEqual(0, _economy.EngineerCount);
        Assert.AreEqual(50, _economy.Reputation);
        Assert.AreEqual(0, _economy.PassiveIncome, 0.001);
        Assert.AreEqual(1f, _economy.basePriceMultiplier, 0.001);
        Assert.AreEqual(1f, _economy.DiscountMultiplier, 0.001);
        Assert.AreEqual(0, _economy.DiscountDuration, 0.001);
    }

    // ---------- ApplyProductionDiscount ----------

    [Test]
    public void ApplyProductionDiscount_ClampsAtMax30Percent()
    {
        _economy.ApplyProductionDiscount(0.8f);  // превышает 0.3

        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.productionCost = 1000;
        car.recipe = null;

        int cost = _economy.GetProductionCostWithLevel(car);
        // 1000 * (1 - 0.3) = 700
        Assert.AreEqual(700, cost, "Скидка должна обрезаться до 30%");
    }

    [Test]
    public void ApplyProductionDiscount_Negative_ClampsAtZero()
    {
        _economy.ApplyProductionDiscount(-0.5f);

        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.productionCost = 1000;
        car.recipe = null;

        int cost = _economy.GetProductionCostWithLevel(car);
        Assert.AreEqual(1000, cost, "Отрицательная скидка = нет скидки");
    }

    // ---------- GetProductionCostWithLevel ----------

    [Test]
    public void GetProductionCostWithLevel_NoDiscount_ReturnsBaseCost()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.productionCost = 500;
        int cost = _economy.GetProductionCostWithLevel(car);
        Assert.AreEqual(500, cost);
    }

    [Test]
    public void GetProductionCostWithLevel_WithDiscount_ReducesCost()
    {
        _economy.ApplyProductionDiscount(0.2f);  // −20%

        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.productionCost = 1000;

        int cost = _economy.GetProductionCostWithLevel(car);
        Assert.AreEqual(800, cost);
    }

    [Test]
    public void GetProductionCostWithLevel_NullCar_ReturnsDefault50()
    {
        int cost = _economy.GetProductionCostWithLevel(null);
        Assert.AreEqual(50, cost, "Для null машины возвращается 50");
    }

    // ---------- RegisterCarSold ----------

    [Test]
    public void RegisterCarSold_PositiveCount_NoThrow()
    {
        // RegisterCarSold использует CarCompanyManager.Instance?.AchievementManager?
        // → безопасно при null
        Assert.DoesNotThrow(() => _economy.RegisterCarSold(5));
    }

    [Test]
    public void RegisterCarSold_ZeroOrNegative_NoThrow()
    {
        Assert.DoesNotThrow(() => _economy.RegisterCarSold(0));
        Assert.DoesNotThrow(() => _economy.RegisterCarSold(-3));
    }

    // ---------- Свойства сотрудников ----------

    [Test]
    public void DesignBonus_GrowsWithDesigners()
    {
        _economy.Money = 100000;
        Assert.AreEqual(0f, _economy.DesignBonus, 0.001f);
        _economy.HireDesigner();
        Assert.AreEqual(0.05f, _economy.DesignBonus, 0.001f);
        _economy.HireDesigner();
        Assert.AreEqual(0.10f, _economy.DesignBonus, 0.001f);
    }

    [Test]
    public void MarketingBonus_GrowsWithMarketers()
    {
        _economy.Money = 100000;
        Assert.AreEqual(0f, _economy.MarketingBonus, 0.001f);
        _economy.HireMarketer();
        Assert.AreEqual(0.10f, _economy.MarketingBonus, 0.001f);
    }

    [Test]
    public void DesignSpeedMultiplier_GrowsWithDesigners()
    {
        _economy.Money = 100000;
        Assert.AreEqual(1f, _economy.DesignSpeedMultiplier, 0.001f);
        _economy.HireDesigner();
        Assert.AreEqual(1.1f, _economy.DesignSpeedMultiplier, 0.001f);
    }

    [Test]
    public void MarketingEfficiency_GrowsWithMarketers()
    {
        _economy.Money = 100000;
        Assert.AreEqual(1f, _economy.MarketingEfficiency, 0.001f);
        _economy.HireMarketer();
        Assert.AreEqual(1.15f, _economy.MarketingEfficiency, 0.001f);
    }
}