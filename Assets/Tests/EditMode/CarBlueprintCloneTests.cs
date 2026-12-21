using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

// ============================================================
// CAR BLUEPRINT — Clone, demand, tuning
// ============================================================
public class CarBlueprintCloneTests
{
    private CarBlueprint MakeCar()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.carName = "TestCar";
        car.basePrice = 1000;
        car.productionCost = 500;
        car.demandMultiplier = 1.5f;
        car.newsMultiplier = 1.2f;
        car.tuningPower = 3;
        car.tuningEconomy = 2;
        car.tuningDesign = 1;
        car.tuningSafety = 4;
        car.currentPower = 2;
        car.currentEconomy = 1;
        car.currentDesign = 0;
        car.currentSafety = 3;
        car.isElectric = true;
        car.currentRange = 300;
        car.maxRange = 500;
        car.bodyColor = new Color(0.5f, 0.3f, 0.2f);
        car.hasTint = true;
        car.selectedTrimName = "Base";
        car.selectedTransmission = "АКПП";
        car.selectedOptionNames = new List<string> { "Кондиционер", "ABS" };
        car.demandHistory = new List<float> { 1.0f, 1.2f, 1.5f };
        car.seasonalDemandMultipliers = new float[]
        {
            0.8f, 0.9f, 1.0f, 1.1f, 1.2f, 1.3f,
            1.4f, 1.3f, 1.2f, 1.1f, 1.0f, 0.9f
        };
        car.newsDemandRanges = new[]
        {
            new DemandRange { min = 0.8f, max = 1.2f }
        };
        return car;
    }

    // ---------- Clone: сезонные множители (баг, который был) ----------

    [Test]
    public void Clone_CopiesSeasonalMultipliers()
    {
        var original = MakeCar();
        var clone = original.Clone();

        Assert.IsNotNull(clone.seasonalDemandMultipliers,
            "Сезонные множители должны быть скопированы, а не null");
        Assert.AreEqual(12, clone.seasonalDemandMultipliers.Length);
        Assert.AreEqual(0.8f, clone.seasonalDemandMultipliers[0], 0.001f);
        Assert.AreEqual(0.9f, clone.seasonalDemandMultipliers[11], 0.001f);
    }

    [Test]
    public void Clone_SeasonalMultipliers_AreIndependentCopies()
    {
        var original = MakeCar();
        var clone = original.Clone();

        clone.seasonalDemandMultipliers[0] = 9.99f;
        Assert.AreEqual(0.8f, original.seasonalDemandMultipliers[0], 0.001f,
            "Изменение клона не должно менять оригинал");
    }

    [Test]
    public void Clone_NullSeasonalMultipliers_InitializesToDefaults()
    {
        var original = MakeCar();
        original.seasonalDemandMultipliers = null;

        var clone = original.Clone();
        Assert.IsNotNull(clone.seasonalDemandMultipliers);
        Assert.AreEqual(12, clone.seasonalDemandMultipliers.Length);
        for (int i = 0; i < 12; i++)
            Assert.AreEqual(1f, clone.seasonalDemandMultipliers[i], 0.001f);
    }

    // ---------- Clone: остальные поля ----------

    [Test]
    public void Clone_CopiesDemandHistory()
    {
        var original = MakeCar();
        var clone = original.Clone();

        Assert.AreEqual(3, clone.demandHistory.Count);
        Assert.AreEqual(1.5f, clone.demandHistory[2], 0.001f);
    }

    [Test]
    public void Clone_CopiesNewsDemandRanges()
    {
        var original = MakeCar();
        var clone = original.Clone();

        Assert.IsNotNull(clone.newsDemandRanges);
        Assert.AreEqual(1, clone.newsDemandRanges.Length);
        Assert.AreEqual(0.8f, clone.newsDemandRanges[0].min, 0.001f);
    }

    [Test]
    public void Clone_CopiesTuningAndCurrentValues()
    {
        var original = MakeCar();
        var clone = original.Clone();

        Assert.AreEqual(3, clone.tuningPower);
        Assert.AreEqual(2, clone.tuningEconomy);
        Assert.AreEqual(1, clone.tuningDesign);
        Assert.AreEqual(4, clone.tuningSafety);
        Assert.AreEqual(2, clone.currentPower);
        Assert.AreEqual(1, clone.currentEconomy);
        Assert.AreEqual(0, clone.currentDesign);
        Assert.AreEqual(3, clone.currentSafety);
    }

    [Test]
    public void Clone_CopiesSelectedConfig()
    {
        var original = MakeCar();
        var clone = original.Clone();

        Assert.AreEqual("Base", clone.selectedTrimName);
        Assert.AreEqual("АКПП", clone.selectedTransmission);
        Assert.AreEqual(2, clone.selectedOptionNames.Count);
        Assert.Contains("Кондиционер", clone.selectedOptionNames);
    }

    [Test]
    public void Clone_PreservesPlatformReference()
    {
        var original = MakeCar();
        var platform = ScriptableObject.CreateInstance<Platform>();
        platform.platformName = "P1";
        original.platform = platform;

        var clone = original.Clone();
        Assert.AreEqual(platform, clone.platform);
    }

    [Test]
    public void Clone_IsSeparateInstance()
    {
        var original = MakeCar();
        var clone = original.Clone();
        Assert.AreNotSame(original, clone);
    }

    // ---------- CurrentDemandMultiplier ----------

    [Test]
    public void CurrentDemandMultiplier_BaseCase()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.demandMultiplier = 1.5f;
        car.newsMultiplier = 1.0f;
        Assert.AreEqual(1.5f, car.CurrentDemandMultiplier, 0.001f);
    }

    [Test]
    public void CurrentDemandMultiplier_WithNewsMultiplier_Scales()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.demandMultiplier = 1.0f;
        car.newsMultiplier = 1.5f;
        Assert.AreEqual(1.5f, car.CurrentDemandMultiplier, 0.001f);
    }

    [Test]
    public void CurrentDemandMultiplier_ClampsInvalidBaseTo1()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.demandMultiplier = 999f;  // "мусорное" значение (например, цена)
        car.newsMultiplier = 1f;

        float result = car.CurrentDemandMultiplier;
        Assert.AreEqual(1f, result, 0.001f,
            "Некорректный demandMultiplier должен сброситься на 1");
    }

    // ---------- Tuning modifiers ----------

    [Test]
    public void GetTuningPriceModifier_ZeroTuning_ReturnsOne()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        Assert.AreEqual(1f, car.GetTuningPriceModifier(), 0.001f);
    }

    [Test]
    public void GetTuningPriceModifier_OnePoint_AddsThreePercent()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.currentPower = 1;
        Assert.AreEqual(1.03f, car.GetTuningPriceModifier(), 0.001f);
    }

    [Test]
    public void GetTuningPriceModifier_FourPoints_AddsTwelvePercent()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.currentPower = 1;
        car.currentEconomy = 1;
        car.currentDesign = 1;
        car.currentSafety = 1;
        Assert.AreEqual(1.12f, car.GetTuningPriceModifier(), 0.001f);
    }

    [Test]
    public void GetTuningDemandModifier_ZeroTuning_ReturnsOne()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        Assert.AreEqual(1f, car.GetTuningDemandModifier(), 0.001f);
    }

    [Test]
    public void GetTuningDemandModifier_CapsAt150Percent()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.currentPower = 100;  // много
        float bonus = car.GetTuningDemandModifier();
        Assert.LessOrEqual(bonus, 1.5f,
            "Бонус к спросу от тюнинга не должен превышать +50%");
    }
}