using NUnit.Framework;
using UnityEngine;
using NUnitRange = NUnit.Framework.RangeAttribute;

public class EconomyCostConsistencyTests
{
    EconomyManager _economy;

    [SetUp]
    public void SetUp()
    {
        var go = new GameObject("TestEconomy");
        _economy = go.AddComponent<EconomyManager>();
        FinancialAudit.Reset();
    }

    [TearDown]
    public void TearDown()
    {
        if (_economy != null) UnityEngine.Object.DestroyImmediate(_economy.gameObject);
        FinancialAudit.Reset();
    }

    // ---------- Помощники ----------

    static int Money(EconomyManager econ) => (int)econ.Money;

    static void SetMoney(EconomyManager econ, int value) => econ.Money = value;

    void CheckSpendMatchesDisplay(int displayed, string opName)
    {
        int before = Money(_economy);
        bool ok = _economy.SpendMoney(displayed);
        Assert.IsTrue(ok, $"{opName}: списание ${displayed} не прошло при достаточном балансе");
        int spent = before - Money(_economy);
        Assert.AreEqual(displayed, spent,
            $"{opName}: на кнопке ${displayed}, а списано ${spent}");
        Assert.IsTrue(FinancialAudit.HasSpend, $"{opName}: SpendMoney не проставила FinancialAudit");
        Assert.AreEqual((double)displayed, FinancialAudit.LastSpend,
            $"{opName}: FinancialAudit.LastSpend не совпал с фактическим списанием");
    }

    // ---------- Конвейер ----------

    [Test]
    public void Conveyor_UpgradeCost_Method_MatchesSpend_AtAnyLevel(
        [NUnitRange(0, 4)] int level,
        [Values(1f, 1.2f, 0.8f)] float costMult,
        [Values(1f, 1.1f)] float basePrice)
    {
        var f = typeof(EconomyManager).GetField("ConveyorLevel",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?? typeof(EconomyManager).GetField("conveyorLevel",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.That(f, Is.Not.Null, "Не найдено поле ConveyorLevel/conveyorLevel в EconomyManager");
        f.SetValue(_economy, level);

        var cm = typeof(EconomyManager).GetField("CostMultiplier",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var bp = typeof(EconomyManager).GetField("basePriceMultiplier",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (cm != null) cm.SetValue(_economy, costMult);
        if (bp != null) bp.SetValue(_economy, basePrice);

        SetMoney(_economy, 10_000_000);
        int displayed = _economy.GetConveyorUpgradeCost();

        CheckSpendMatchesDisplay(displayed, $"Конвейер (ур. {level}, mult {costMult}/{basePrice})");
    }

    [Test]
    public void Conveyor_AfterBuy_NextLevelPriceGrows()
    {
        SetMoney(_economy, 10_000_000);
        int c1 = _economy.GetConveyorUpgradeCost();
        _economy.BuyConveyorUpgrade();
        int c2 = _economy.GetConveyorUpgradeCost();
        Assert.Greater(c2, c1, "Цена следующего уровня должна быть выше текущей");
    }

    // ---------- Детали ----------

    [Test]
    public void Parts_Cost_Method_MatchesSpend()
    {
        SetMoney(_economy, 10_000_000);
        int displayed = _economy.GetBuyPartsCost();
        CheckSpendMatchesDisplay(displayed, "Детали");
    }

    // ---------- Лесенки цен: ловим несовпадение индексов ----------

    [Test]
    public void Engine_NextLevelCost_IndexIsCurrentLevel()
    {
        var e = ScriptableObject.CreateInstance<EngineDesign>();
        e.currentLevel = 2;
        e.developmentCosts = new[] { 1000, 2000, 4000, 8000, 16000 };
        Assert.AreEqual(4000, e.NextLevelCost, "NextLevelCost должен брать costs[currentLevel]");
        e.currentLevel = e.maxLevel;
        Assert.AreEqual(-1, e.NextLevelCost, "На максимуме — маркер «нет цены»");
    }

    [Test]
    public void Platform_NextLevelCost_IndexIsCurrentLevel()
    {
        var p = ScriptableObject.CreateInstance<Platform>();
        p.currentLevel = 1;
        p.developmentCosts = new[] { 5000, 12000, 25000, 50000, 100000 };
        Assert.AreEqual(12000, p.NextLevelCost);
        p.currentLevel = p.maxLevel;
        Assert.AreEqual(-1, p.NextLevelCost);
    }
}
