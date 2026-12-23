using NUnit.Framework;
using UnityEngine;

// ============================================================
// ECONOMY MANAGER — пересчёт множителей (инфляция, скидки, сложность)
// ============================================================
public class EconomyManagerModifierTests
{
    private GameObject _go;
    private EconomyManager _eco;

    [SetUp]
    public void SetUp()
    {
        _go = new GameObject("EconModifierTest");
        _eco = _go.AddComponent<EconomyManager>();
        _eco.basePriceMultiplier = 1f;
        _eco.TemporaryPriceModifier = 1f;
        _eco.DiscountMultiplier = 1f;
        _eco.DifficultyTechCostMultiplier = 1f;
    }

    [TearDown]
    public void TearDown()
    {
        if (_go != null) Object.DestroyImmediate(_go);
    }

    // ========== RECALCULATEMODIFIERS ==========

    [Test]
    public void RecalculateModifiers_NoMultipliers_AllOne()
    {
        _eco.RecalculateModifiers(null);

        Assert.AreEqual(1f, _eco.TotalPriceModifier, 0.001f);
        Assert.AreEqual(1f, _eco.CostMultiplier, 0.001f);
        Assert.AreEqual(1f, _eco.TechCostMultiplier, 0.001f);
        Assert.AreEqual(1f, _eco.TotalDemandModifier, 0.001f);
    }

    [Test]
    public void RecalculateModifiers_Inflation_AffectsAllThreePrices()
    {
        _eco.basePriceMultiplier = 1.2f;

        _eco.RecalculateModifiers(null);

        Assert.AreEqual(1.2f, _eco.TotalPriceModifier, 0.001f);
        Assert.AreEqual(1.2f, _eco.CostMultiplier, 0.001f);
        Assert.AreEqual(1.2f, _eco.TechCostMultiplier, 0.001f);
        Assert.AreEqual(1f, _eco.TotalDemandModifier, 0.001f);
    }

    [Test]
    public void RecalculateModifiers_Discount_AffectsPrices()
    {
        _eco.DiscountMultiplier = 0.8f;

        _eco.RecalculateModifiers(null);

        Assert.AreEqual(0.8f, _eco.TotalPriceModifier, 0.001f);
        Assert.AreEqual(0.8f, _eco.CostMultiplier, 0.001f);
        Assert.AreEqual(0.8f, _eco.TechCostMultiplier, 0.001f);
    }

    [Test]
    public void RecalculateModifiers_DifficultyTechMultiplier_OnlyTechCost()
    {
        _eco.DifficultyTechCostMultiplier = 2f;

        _eco.RecalculateModifiers(null);

        Assert.AreEqual(1f, _eco.TotalPriceModifier, 0.001f,
            "DifficultyTechCostMultiplier не влияет на цену");
        Assert.AreEqual(1f, _eco.CostMultiplier, 0.001f,
            "DifficultyTechCostMultiplier не влияет на себестоимость");
        Assert.AreEqual(2f, _eco.TechCostMultiplier, 0.001f,
            "DifficultyTechCostMultiplier влияет на цену технологий");
    }

    [Test]
    public void RecalculateModifiers_CombinedMultipliers_Multiplied()
    {
        _eco.basePriceMultiplier = 1.5f;
        _eco.TemporaryPriceModifier = 1.2f;
        _eco.DiscountMultiplier = 0.5f;
        _eco.DifficultyTechCostMultiplier = 1.3f;

        _eco.RecalculateModifiers(null);

        float expectedBase = 1.5f * 1.2f * 0.5f;  // 0.9
        Assert.AreEqual(expectedBase, _eco.TotalPriceModifier, 0.001f);
        Assert.AreEqual(expectedBase, _eco.CostMultiplier, 0.001f);
        Assert.AreEqual(expectedBase * 1.3f, _eco.TechCostMultiplier, 0.001f);
    }

    [Test]
    public void RecalculateModifiers_TemporaryPrice_OnlyAffectsPriceAndCost()
    {
        _eco.TemporaryPriceModifier = 1.5f;

        _eco.RecalculateModifiers(null);

        Assert.AreEqual(1.5f, _eco.TotalPriceModifier, 0.001f);
        Assert.AreEqual(1.5f, _eco.CostMultiplier, 0.001f);
        Assert.AreEqual(1.5f, _eco.TechCostMultiplier, 0.001f);
    }

    // ========== UPDATEDISCOUNT (безопасные пути) ==========

    [Test]
    public void UpdateDiscount_InProgress_DecreasesDuration()
    {
        _eco.DiscountMultiplier = 0.8f;
        _eco.DiscountDuration = 5f;

        _eco.UpdateDiscount();

        Assert.AreEqual(4f, _eco.DiscountDuration, 0.001f);
        Assert.AreEqual(0.8f, _eco.DiscountMultiplier, 0.001f,
            "Пока длительность > 0, множитель не меняется");
    }

    [Test]
    public void UpdateDiscount_MultipleTicks_DecreasesCorrectly()
    {
        _eco.DiscountMultiplier = 0.7f;
        _eco.DiscountDuration = 4f;

        _eco.UpdateDiscount();  // → 3
        _eco.UpdateDiscount();  // → 2
        _eco.UpdateDiscount();  // → 1

        Assert.AreEqual(1f, _eco.DiscountDuration, 0.001f);
        Assert.AreEqual(0.7f, _eco.DiscountMultiplier, 0.001f);
    }

    [Test]
    public void UpdateDiscount_ZeroDuration_NoChange()
    {
        _eco.DiscountMultiplier = 0.8f;
        _eco.DiscountDuration = 0f;

        _eco.UpdateDiscount();

        Assert.AreEqual(0f, _eco.DiscountDuration, 0.001f);
        Assert.AreEqual(0.8f, _eco.DiscountMultiplier, 0.001f);
    }

    // ========== APPLYDISCOUNT — только валидация (безопасно без менеджера) ==========

    [Test]
    public void ApplyDiscount_DiscountTooHigh_NoChange()
    {
        _eco.DiscountMultiplier = 0.5f;
        _eco.DiscountDuration = 4f;

        _eco.ApplyDiscount(1.5f, 3);  // invalid: > 1

        Assert.AreEqual(0.5f, _eco.DiscountMultiplier, 0.001f);
        Assert.AreEqual(4f, _eco.DiscountDuration, 0.001f);
    }

    [Test]
    public void ApplyDiscount_NegativeDiscount_NoChange()
    {
        _eco.DiscountMultiplier = 0.5f;
        _eco.DiscountDuration = 4f;

        _eco.ApplyDiscount(-0.1f, 3);

        Assert.AreEqual(0.5f, _eco.DiscountMultiplier, 0.001f);
        Assert.AreEqual(4f, _eco.DiscountDuration, 0.001f);
    }

    [Test]
    public void ApplyDiscount_ZeroMonths_NoChange()
    {
        _eco.DiscountMultiplier = 0.5f;
        _eco.DiscountDuration = 4f;

        _eco.ApplyDiscount(0.2f, 0);

        Assert.AreEqual(0.5f, _eco.DiscountMultiplier, 0.001f);
        Assert.AreEqual(4f, _eco.DiscountDuration, 0.001f);
    }

    // ========== RESETSTATE ОЧИЩАЕТ СКИДКУ ==========

    [Test]
    public void ResetState_ClearsDiscountState()
    {
        _eco.DiscountMultiplier = 0.5f;
        _eco.DiscountDuration = 5f;

        _eco.ResetState();

        Assert.AreEqual(1f, _eco.DiscountMultiplier, 0.001f);
        Assert.AreEqual(0f, _eco.DiscountDuration, 0.001f);
    }
}