using NUnit.Framework;
using UnityEngine;

// ============================================================
// PLATFORM MANAGER — прямые тесты скидок (без CarCompanyManager)
// ============================================================
public class PlatformDirectTests
{
    private GameObject _go;
    private PlatformManager _pm;
    private Platform _platform;

    [SetUp]
    public void SetUp()
    {
        _go = new GameObject("PMDirectTest");
        _pm = _go.AddComponent<PlatformManager>();
        _pm.allPlatforms = new Platform[0];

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
        if (_go != null) Object.DestroyImmediate(_go);
    }

    private CarBlueprint MakeCar(Platform platform = null)
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.carName = "TestCar";
        car.platform = platform;
        return car;
    }

    // ========== GetPlatformDiscount ==========

    [Test]
    public void GetPlatformDiscount_NullCar_Zero()
    {
        Assert.AreEqual(0f, _pm.GetPlatformDiscount(null));
    }

    [Test]
    public void GetPlatformDiscount_NullPlatform_Zero()
    {
        var car = MakeCar(null);
        Assert.AreEqual(0f, _pm.GetPlatformDiscount(car));
    }

    [Test]
    public void GetPlatformDiscount_LevelZero_Zero()
    {
        var car = MakeCar(_platform);
        Assert.AreEqual(0f, _pm.GetPlatformDiscount(car));
    }

    [Test]
    public void GetPlatformDiscount_Level1_Returns10Percent()
    {
        _platform.currentLevel = 1;
        var car = MakeCar(_platform);
        Assert.AreEqual(0.10f, _pm.GetPlatformDiscount(car), 0.001f);
    }

    [Test]
    public void GetPlatformDiscount_Level5_Returns30Percent()
    {
        _platform.currentLevel = 5;
        var car = MakeCar(_platform);
        Assert.AreEqual(0.30f, _pm.GetPlatformDiscount(car), 0.001f);
    }

    // ========== GetModelLineupDiscount (без моделей) ==========

    [Test]
    public void GetModelLineupDiscount_NullPlatform_Zero()
    {
        Assert.AreEqual(0f, _pm.GetModelLineupDiscount(null));
    }

    [Test]
    public void GetModelLineupDiscount_NoModels_Zero()
    {
        // В EditMode CarCompanyManager.Instance == null → GetModelsOnPlatform вернёт пусто
        Assert.AreEqual(0f, _pm.GetModelLineupDiscount(_platform));
    }

    // ========== GetTotalProductionDiscount ==========

    [Test]
    public void GetTotalProductionDiscount_NullCar_Zero()
    {
        Assert.AreEqual(0f, _pm.GetTotalProductionDiscount(null));
    }

    [Test]
    public void GetTotalProductionDiscount_NullPlatform_Zero()
    {
        var car = MakeCar(null);
        Assert.AreEqual(0f, _pm.GetTotalProductionDiscount(car));
    }

    [Test]
    public void GetTotalProductionDiscount_Level0_Zero()
    {
        var car = MakeCar(_platform);
        Assert.AreEqual(0f, _pm.GetTotalProductionDiscount(car));
    }

    [Test]
    public void GetTotalProductionDiscount_Level3_Returns20Percent()
    {
        _platform.currentLevel = 3;
        var car = MakeCar(_platform);
        // Моделей 0 → lineup discount 0, total = 0.20
        Assert.AreEqual(0.20f, _pm.GetTotalProductionDiscount(car), 0.001f);
    }

    [Test]
    public void GetTotalProductionDiscount_Level5_ClampedAt50Percent()
    {
        _platform.currentLevel = 5;
        // Уровень 30% + lineup 0% = 30% (в пределах 50%)
        var car = MakeCar(_platform);
        float discount = _pm.GetTotalProductionDiscount(car);
        Assert.LessOrEqual(discount, 0.50f, "Не должна превышать 50%");
        Assert.AreEqual(0.30f, discount, 0.001f);
    }

    // ========== GetModelsOnPlatform / GetModelCount ==========

    [Test]
    public void GetModelsOnPlatform_NullPlatform_EmptyList()
    {
        var list = _pm.GetModelsOnPlatform(null);
        Assert.IsNotNull(list);
        Assert.AreEqual(0, list.Count);
    }

    [Test]
    public void GetModelCount_NullPlatform_Zero()
    {
        Assert.AreEqual(0, _pm.GetModelCount(null));
    }

    [Test]
    public void GetModelCount_NoManagerRegistered_Zero()
    {
        // CarCompanyManager.Instance == null → пусто
        Assert.AreEqual(0, _pm.GetModelCount(_platform));
    }

    // ========== GetPlatformByName ==========

    [Test]
    public void GetPlatformByName_NotFound_Null()
    {
        _pm.allPlatforms = new[] { _platform };
        Assert.IsNull(_pm.GetPlatformByName("Несуществующая"));
    }

    [Test]
    public void GetPlatformByName_EmptyString_Null()
    {
        _pm.allPlatforms = new[] { _platform };
        Assert.IsNull(_pm.GetPlatformByName(""));
        Assert.IsNull(_pm.GetPlatformByName(null));
    }

    [Test]
    public void GetPlatformByName_Found_ReturnsPlatform()
    {
        _pm.allPlatforms = new[] { _platform };
        Assert.AreEqual(_platform, _pm.GetPlatformByName("TestPlatform"));
    }

    // ========== ResetPlatforms ==========

    [Test]
    public void ResetPlatforms_ResetsAllLevelsAndCounters()
    {
        _platform.currentLevel = 3;
        _platform.usedModelsCount = 5;
        _pm.allPlatforms = new[] { _platform };

        _pm.ResetPlatforms();

        Assert.AreEqual(0, _platform.currentLevel);
        Assert.AreEqual(0, _platform.usedModelsCount);
    }

    [Test]
    public void ResetPlatforms_NullArray_DoesNotThrow()
    {
        _pm.allPlatforms = null;
        Assert.DoesNotThrow(() => _pm.ResetPlatforms());
    }
}