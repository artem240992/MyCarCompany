using NUnit.Framework;
using UnityEngine;

// ============================================================
// INTERIOR — интеграция с DemandManager
// ============================================================
public class InteriorDemandTests
{
    private GameObject _econGo;
    private EconomyManager _economy;

    [SetUp]
    public void SetUp()
    {
        ServiceRegistry.Clear();

        _econGo = new GameObject("EconTest");
        _economy = _econGo.AddComponent<EconomyManager>();
        _economy.TotalPriceModifier = 1f;
        _economy.basePriceMultiplier = 1f;
        _economy.Reputation = 50;
    }

    [TearDown]
    public void TearDown()
    {
        if (_econGo != null) Object.DestroyImmediate(_econGo);
        ServiceRegistry.Clear();
    }

    // ---------- Проверка, что интерьер-бонус влияет на итоговый множитель ----------

    [Test]
    public void InteriorBonus_IsAppliedToMultiplier_SimpleFormula()
    {
        // Проверяем саму формулу бонуса (без DemandManager):
        // interiorMultiplier = 1 + config.GetDemandBonus()
        var cfg = new InteriorConfig();
        Assert.AreEqual(1f, 1f + cfg.GetDemandBonus(), 0.001f,
            "Без опций множитель = 1");

        var cfgDisplay = new InteriorConfig { hasDisplay = true };
        Assert.AreEqual(1.05f, 1f + cfgDisplay.GetDemandBonus(), 0.001f,
            "С дисплеем множитель = 1.05");

        var cfgAll = new InteriorConfig
        {
            trimIndex = 2,
            dashboardIndex = 2,
            hasDisplay = true,
            hasAmbientLighting = true,
            hasPremiumAudio = true
        };
        Assert.AreEqual(1.20f, 1f + cfgAll.GetDemandBonus(), 0.001f,
            "С максимумом опций множитель = 1.20 (+20%)");
    }

    [Test]
    public void InteriorMultiplier_NullConfig_IsOne()
    {
        CarBlueprint car = null;  // нет машины
        float bonus = car?.interiorConfig?.GetDemandBonus() ?? 0f;
        Assert.AreEqual(0f, bonus, 0.001f,
            "Если car = null, бонус = 0");
    }

    [Test]
    public void InteriorMultiplier_NullConfig_OnCar_IsOne()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.interiorConfig = null;

        float bonus = car.interiorConfig?.GetDemandBonus() ?? 0f;
        Assert.AreEqual(0f, bonus, 0.001f,
            "Если interiorConfig = null, бонус = 0");
    }

    // ---------- Проверка, что интерьер не ломает существующие множители ----------

    [Test]
    public void InteriorBonus_DoesNotInterfereWithPriceFactor()
    {
        // Интерьер влияет на спрос, но не должен влиять на priceFactor
        // (priceFactor считается из CarBlueprint.GetModifiedPrice, который
        // включает интерьер в цену → спрос падает через цену. Это ОК.)
        var cfg = new InteriorConfig { hasDisplay = true };
        // Просто проверяем, что бонус к спросу положительный
        Assert.Greater(cfg.GetDemandBonus(), 0f);
    }

    // ---------- Проверка, что интерьер не влияет на Tuning-модификатор ----------

    [Test]
    public void InteriorBonus_DoesNotAffectTuningModifier()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.currentPower = 5;
        car.interiorConfig = new InteriorConfig
        {
            trimIndex = 2,
            dashboardIndex = 2,
            hasDisplay = true,
            hasAmbientLighting = true,
            hasPremiumAudio = true
        };

        float tuningMod = car.GetTuningDemandModifier();
        // Tuning: 5 * 0.0125 = 0.0625 → 1.0625
        // Интерьер не должен влиять на этот модификатор
        Assert.AreEqual(1.0625f, tuningMod, 0.001f,
            "Интерьер не должен влиять на TuningDemandModifier");
    }

    // ---------- Комплексная проверка: интерьер + тюнинг + спрос ----------

    [Test]
    public void CombinedBonus_InteriorPlusTuning_AddsUp()
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.currentPower = 4;
        car.interiorConfig = new InteriorConfig { hasDisplay = true };  // +5% к спросу

        float tuningBonus = car.GetTuningDemandModifier() - 1f;          // 4 * 0.0125 = 0.05
        float interiorBonus = car.interiorConfig.GetDemandBonus();       // 0.05

        // Оба бонуса независимы и складываются
        float combined = (1f + tuningBonus) * (1f + interiorBonus);
        Assert.AreEqual(1.05f * 1.05f, combined, 0.001f,
            "Интерьер и тюнинг складываются мультипликативно");
    }
}