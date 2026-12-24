using NUnit.Framework;
using UnityEngine;

public class EngineDesignTests
{
    private EngineDesign _engine;

    [SetUp]
    public void SetUp()
    {
        _engine = ScriptableObject.CreateInstance<EngineDesign>();
        _engine.engineName = "TestEngine";
        _engine.maxLevel = 5;
        _engine.developmentCosts = new[] { 3000, 8000, 18000, 40000, 80000 };
        _engine.powerBonus = new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.30f };
        _engine.economyBonus = new[] { 0.03f, 0.06f, 0.10f, 0.15f, 0.20f };
        _engine.reliabilityBonus = new[] { 0.02f, 0.04f, 0.06f, 0.10f, 0.15f };
        _engine.baseProductionCost = 50f;
        _engine.currentLevel = 0;
    }

    [TearDown]
    public void TearDown()
    {
        if (_engine != null) Object.DestroyImmediate(_engine);
    }

    [Test] public void IsDeveloped_LevelZero_False() { Assert.IsFalse(_engine.isDeveloped); }
    [Test] public void IsDeveloped_LevelOne_True() { _engine.currentLevel = 1; Assert.IsTrue(_engine.isDeveloped); }

    [Test] public void CurrentPowerBonus_LevelZero_IsZero() { Assert.AreEqual(0f, _engine.CurrentPowerBonus, 0.001f); }
    [Test] public void CurrentPowerBonus_LevelOne_Is5Percent() { _engine.currentLevel = 1; Assert.AreEqual(0.05f, _engine.CurrentPowerBonus, 0.001f); }
    [Test] public void CurrentPowerBonus_LevelFive_Is30Percent() { _engine.currentLevel = 5; Assert.AreEqual(0.30f, _engine.CurrentPowerBonus, 0.001f); }

    [Test] public void CurrentEconomyBonus_LevelZero_IsZero() { Assert.AreEqual(0f, _engine.CurrentEconomyBonus, 0.001f); }
    [Test] public void CurrentReliabilityBonus_LevelZero_IsZero() { Assert.AreEqual(0f, _engine.CurrentReliabilityBonus, 0.001f); }

    [Test] public void NextLevelCost_LevelZero_IsFirstCost() { Assert.AreEqual(3000, _engine.NextLevelCost); }
    [Test] public void NextLevelCost_LevelFour_IsFifthCost() { _engine.currentLevel = 4; Assert.AreEqual(80000, _engine.NextLevelCost); }
    [Test] public void NextLevelCost_AtMax_IsNegative() { _engine.currentLevel = 5; Assert.AreEqual(-1, _engine.NextLevelCost); }

    [Test]
    public void GetPriceBonus_LevelZero_IsZero()
    {
        Assert.AreEqual(0f, _engine.GetPriceBonus(), 0.001f);
    }

    [Test]
    public void GetPriceBonus_Level1_Is0065()
    {
        _engine.currentLevel = 1;
        // 0.05 + 0.03 * 0.5 = 0.065
        Assert.AreEqual(0.065f, _engine.GetPriceBonus(), 0.001f);
    }

    [Test]
    public void GetDemandBonus_LevelZero_IsZero()
    {
        Assert.AreEqual(0f, _engine.GetDemandBonus(), 0.001f);
    }

    [Test]
    public void GetDemandBonus_Level1_Is0049()
    {
        _engine.currentLevel = 1;
        // 0.05*0.5 + 0.02*0.5 + 0.03*0.3 = 0.025 + 0.01 + 0.009 = 0.044
        Assert.AreEqual(0.044f, _engine.GetDemandBonus(), 0.001f);
    }

    [Test]
    public void GetProductionCost_LevelZero_Is50()
    {
        Assert.AreEqual(50f, _engine.GetProductionCost(), 0.001f);
    }

    [Test]
    public void GetProductionCost_LevelFive_Is875()
    {
        _engine.currentLevel = 5;
        // 50 * 1.75 = 87.5
        Assert.AreEqual(87.5f, _engine.GetProductionCost(), 0.01f);
    }
}