using NUnit.Framework;
using UnityEngine;

// ============================================================
// PLATFORM — уровни, скидки, бонусы (ScriptableObject)
// ============================================================
public class PlatformTests
{
    private Platform _platform;

    [SetUp]
    public void SetUp()
    {
        _platform = ScriptableObject.CreateInstance<Platform>();
        _platform.platformName = "TestPlatform";
        _platform.maxLevel = 5;
        _platform.developmentCosts = new[] { 1000, 2000, 4000, 8000, 16000 };
        _platform.productionDiscount = new[] { 0.10f, 0.15f, 0.20f, 0.25f, 0.30f };
        _platform.tuningSpeedBonus = new[] { 0f, 0.05f, 0.10f, 0.15f, 0.20f };
        _platform.winterDemandBonus = new[] { 0f, 0.05f, 0.10f, 0.15f, 0.20f };
        _platform.currentLevel = 0;
    }

    [TearDown]
    public void TearDown()
    {
        if (_platform != null) Object.DestroyImmediate(_platform);
    }

    // ---------- CurrentDiscount ----------

    [Test]
    public void CurrentDiscount_LevelZero_ReturnsZero()
    {
        Assert.AreEqual(0f, _platform.CurrentDiscount);
    }

    [Test]
    public void CurrentDiscount_LevelOne_Returns10Percent()
    {
        _platform.currentLevel = 1;
        Assert.AreEqual(0.10f, _platform.CurrentDiscount, 0.001f);
    }

    [Test]
    public void CurrentDiscount_LevelThree_Returns20Percent()
    {
        _platform.currentLevel = 3;
        Assert.AreEqual(0.20f, _platform.CurrentDiscount, 0.001f);
    }

    [Test]
    public void CurrentDiscount_LevelFive_Returns30Percent()
    {
        _platform.currentLevel = 5;
        Assert.AreEqual(0.30f, _platform.CurrentDiscount, 0.001f);
    }

    [Test]
    public void CurrentDiscount_LevelAboveArrayLength_ReturnsZero()
    {
        // Выход за пределы массива должен возвращать 0 (защита от индекса)
        _platform.currentLevel = 10;
        Assert.AreEqual(0f, _platform.CurrentDiscount, "При выходе за границы — 0");
    }

    // ---------- IsDeveloped ----------

    [Test]
    public void IsDeveloped_LevelZero_False()
    {
        Assert.IsFalse(_platform.isDeveloped);
    }

    [Test]
    public void IsDeveloped_LevelOne_True()
    {
        _platform.currentLevel = 1;
        Assert.IsTrue(_platform.isDeveloped);
    }

    // ---------- NextLevelCost ----------

    [Test]
    public void NextLevelCost_LevelZero_IsFirstCost()
    {
        Assert.AreEqual(1000, _platform.NextLevelCost);
    }

    [Test]
    public void NextLevelCost_LevelFour_IsFifthCost()
    {
        _platform.currentLevel = 4;
        Assert.AreEqual(16000, _platform.NextLevelCost);
    }

    [Test]
    public void NextLevelCost_AtMaxLevel_IsNegativeOne()
    {
        _platform.currentLevel = 5;  // = maxLevel
        Assert.AreEqual(-1, _platform.NextLevelCost,
            "На максимуме следующая цена = -1");
    }

    // ---------- CurrentTuningBonus ----------

    [Test]
    public void CurrentTuningBonus_LevelZero_IsZero()
    {
        Assert.AreEqual(0f, _platform.CurrentTuningBonus, 0.001f);
    }

    [Test]
    public void CurrentTuningBonus_LevelFive_Is20Percent()
    {
        _platform.currentLevel = 5;
        Assert.AreEqual(0.20f, _platform.CurrentTuningBonus, 0.001f);
    }

    // ---------- CurrentWinterBonus ----------

    [Test]
    public void CurrentWinterBonus_LevelThree_Is10Percent()
    {
        _platform.currentLevel = 3;
        Assert.AreEqual(0.10f, _platform.CurrentWinterBonus, 0.001f);
    }
}