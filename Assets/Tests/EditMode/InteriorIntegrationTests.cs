using NUnit.Framework;
using UnityEngine;

// ============================================================
// INTERIOR CONFIG — интеграция с CarBlueprint и CarCostCalculator
// ============================================================
public class InteriorIntegrationTests
{
    private GameObject _econGo;
    private EconomyManager _economy;
    private CarCostCalculator _calc;

    [SetUp]
    public void SetUp()
    {
        ServiceRegistry.Clear();

        _econGo = new GameObject("EconTest");
        _economy = _econGo.AddComponent<EconomyManager>();
        _economy.TotalPriceModifier = 1f;
        _economy.basePriceMultiplier = 1f;

        _calc = new CarCostCalculator(_economy);
        ServiceRegistry.Register(_calc);   // 🆕 CarBlueprint теперь тоже видит этот калькулятор
    }



    [TearDown]
    public void TearDown()
    {
        if (_econGo != null) Object.DestroyImmediate(_econGo);
        ServiceRegistry.Clear();
    }

        private CarBlueprint MakeCar(int basePrice = 1000, int productionCost = 500)
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.carName = "TestCar";
        car.basePrice = basePrice;
        car.currentPrice = 0;      // цена не назначена → работает автоцена basePrice × 1.2
        car.productionCost = productionCost;
        car.demandMultiplier = 1f;
        car.newsMultiplier = 1f;
        // По умолчанию интерьер — пустой (0 опций)
        car.interiorConfig = new InteriorConfig();
        return car;
    }


    // ---------- CarBlueprint.GetModifiedPrice: наценка на интерьер ----------

    [Test]
    public void GetModifiedPrice_NoInterior_MatchesBaseline()
    {
        var car = MakeCar(basePrice: 1000);
        car.interiorConfig = new InteriorConfig();  // 0 опций

        // DemandMult = 1 → GetDemandPriceModifier = 0.8 + 0.4 * 1 = 1.2
        // finalPrice = 1000 * 1 * 1 * 1.2 = 1200
        int price = car.GetModifiedPrice(1f);
        Assert.AreEqual(1200, price,
            "Без опций интерьера цена не должна меняться");
    }

    [Test]
    public void GetModifiedPrice_WithDisplay_AddsMarkupOf450()
    {
        var car = MakeCar(basePrice: 1000);
        car.interiorConfig = new InteriorConfig { hasDisplay = true };  // cost = 300, markup = 450

        int price = car.GetModifiedPrice(1f);
        // Базовая цена без интерьера: 1200
        // С интерьером: 1200 + 300 * 1.5 = 1650
        Assert.AreEqual(1650, price);
    }

    [Test]
    public void GetModifiedPrice_WithMaxInterior_AddsMarkupOf2400()
    {
        var car = MakeCar(basePrice: 1000);
        car.interiorConfig = new InteriorConfig
        {
            trimIndex = 2,           // 300
            dashboardIndex = 2,      // 400
            hasDisplay = true,       // 300
            hasAmbientLighting = true, // 200
            hasPremiumAudio = true   // 400
            // Итого: 1600 → markua 2400
        };

        int price = car.GetModifiedPrice(1f);
        // 1200 + 1600 * 1.5 = 1200 + 2400 = 3600
        Assert.AreEqual(3600, price);
    }

    [Test]
    public void GetModifiedPrice_NullInterior_DoesNotThrow()
    {
        var car = MakeCar(basePrice: 1000);
        car.interiorConfig = null;

        Assert.DoesNotThrow(() => car.GetModifiedPrice(1f));
    }

    [Test]
    public void GetModifiedPrice_NullInterior_MatchesBaseline()
    {
        var car = MakeCar(basePrice: 1000);
        car.interiorConfig = null;

        int price = car.GetModifiedPrice(1f);
        Assert.AreEqual(1200, price,
            "Null интерьер = базовая цена");
    }

    // ---------- CarCostCalculator.GetProductionCost: интерьер в себестоимости ----------

    [Test]
    public void GetProductionCost_NoInterior_DoesNotAddCost()
    {
        var car = MakeCar(productionCost: 500);
        car.interiorConfig = new InteriorConfig();  // 0 опций

        float cost = _calc.GetProductionCost(car, includeOptions: false);
        Assert.AreEqual(500f, cost, 0.001f);
    }

    [Test]
    public void GetProductionCost_WithDisplay_Adds300()
    {
        var car = MakeCar(productionCost: 500);
        car.interiorConfig = new InteriorConfig { hasDisplay = true };

        float cost = _calc.GetProductionCost(car, includeOptions: false);
        Assert.AreEqual(800f, cost, 0.001f,
            "500 + 300 = 800");
    }

    [Test]
    public void GetProductionCost_WithMaxInterior_Adds1600()
    {
        var car = MakeCar(productionCost: 500);
        car.interiorConfig = new InteriorConfig
        {
            trimIndex = 2,
            dashboardIndex = 2,
            hasDisplay = true,
            hasAmbientLighting = true,
            hasPremiumAudio = true
        };

        float cost = _calc.GetProductionCost(car, includeOptions: false);
        Assert.AreEqual(2100f, cost, 0.001f,
            "500 + 1600 = 2100");
    }

    [Test]
    public void GetProductionCost_NullInterior_DoesNotThrow()
    {
        var car = MakeCar(productionCost: 500);
        car.interiorConfig = null;

        Assert.DoesNotThrow(() => _calc.GetProductionCost(car, includeOptions: false));
    }

    [Test]
    public void GetProductionCost_NullInterior_MatchesBaseline()
    {
        var car = MakeCar(productionCost: 500);
        car.interiorConfig = null;

        float cost = _calc.GetProductionCost(car, includeOptions: false);
        Assert.AreEqual(500f, cost, 0.001f);
    }

    // ---------- CarCostCalculator.GetModifiedPrice: синхронно с CarBlueprint ----------

    [Test]
    public void CalculatorPrice_WithDisplay_MatchesBlueprintPrice()
    {
        var car = MakeCar(basePrice: 1000, productionCost: 500);
        car.interiorConfig = new InteriorConfig { hasDisplay = true };

        int fromCalc = _calc.GetModifiedPrice(car);
        int fromBlueprint = car.GetModifiedPrice(1f);

        Assert.AreEqual(fromBlueprint, fromCalc,
            "Цена должна совпадать между калькулятором и CarBlueprint");
    }

    [Test]
    public void CalculatorPrice_WithMaxInterior_MatchesBlueprintPrice()
    {
        var car = MakeCar(basePrice: 1000, productionCost: 500);
        car.interiorConfig = new InteriorConfig
        {
            trimIndex = 2,
            dashboardIndex = 2,
            hasDisplay = true,
            hasAmbientLighting = true,
            hasPremiumAudio = true
        };

        int fromCalc = _calc.GetModifiedPrice(car);
        int fromBlueprint = car.GetModifiedPrice(1f);
        Assert.AreEqual(fromBlueprint, fromCalc);
    }

    // ---------- CarBlueprint.Clone: интерьер копируется независимо ----------

    [Test]
    public void Clone_CopiesInteriorConfig()
    {
        var original = MakeCar();
        original.interiorConfig = new InteriorConfig
        {
            colorIndex = 2,
            trimIndex = 1,
            dashboardIndex = 2,
            hasDisplay = true,
            hasAmbientLighting = true
        };

        var clone = original.Clone();

        Assert.IsNotNull(clone.interiorConfig, "Интерьер должен быть скопирован");
        Assert.AreEqual(2, clone.interiorConfig.colorIndex);
        Assert.AreEqual(1, clone.interiorConfig.trimIndex);
        Assert.AreEqual(2, clone.interiorConfig.dashboardIndex);
        Assert.IsTrue(clone.interiorConfig.hasDisplay);
        Assert.IsTrue(clone.interiorConfig.hasAmbientLighting);
    }

    [Test]
    public void Clone_InteriorConfigIsIndependentCopy()
    {
        var original = MakeCar();
        original.interiorConfig = new InteriorConfig { trimIndex = 1, hasDisplay = true };

        var clone = original.Clone();
        clone.interiorConfig.trimIndex = 2;
        clone.interiorConfig.hasDisplay = false;

        Assert.AreEqual(1, original.interiorConfig.trimIndex,
            "Изменение клона не должно менять оригинал");
        Assert.IsTrue(original.interiorConfig.hasDisplay);
    }

    [Test]
    public void Clone_NullInterior_CreatesEmptyConfig()
    {
        var original = MakeCar();
        original.interiorConfig = null;

        var clone = original.Clone();

        Assert.IsNotNull(clone.interiorConfig,
            "Clone должен создать пустой InteriorConfig, если в оригинале null");
        Assert.AreEqual(0f, clone.interiorConfig.GetTotalCost(), 0.001f);
        Assert.AreEqual(0f, clone.interiorConfig.GetDemandBonus(), 0.001f);
    }

    // ---------- Комплексный тест: влияние на прибыль ----------

    [Test]
    public void Profit_WithPremiumInterior_IsHigherThanWithout()
    {
        var carBasic = MakeCar(basePrice: 1000, productionCost: 500);
        carBasic.interiorConfig = new InteriorConfig();

        var carPremium = MakeCar(basePrice: 1000, productionCost: 500);
        carPremium.interiorConfig = new InteriorConfig
        {
            trimIndex = 2,
            dashboardIndex = 2,
            hasDisplay = true,
            hasAmbientLighting = true,
            hasPremiumAudio = true
        };

        float profitBasic = _calc.GetProfit(carBasic);
        float profitPremium = _calc.GetProfit(carPremium);

        // Премиум-интерьер добавляет и к себестоимости (+1600),
        // и к цене (+2400). Чистая разница до налогов: +800.
        // С учётом налогов (5% по умолчанию) — около +760.
        Assert.Greater(profitPremium, profitBasic,
            "Премиум-интерьер должен увеличивать прибыль (цена растёт быстрее себестоимости)");
    }

    [Test]
    public void ProfitDelta_PremiumInterior_IsAbout760()
    {
        var carBasic = MakeCar(basePrice: 1000, productionCost: 500);
        carBasic.interiorConfig = new InteriorConfig();

        var carPremium = MakeCar(basePrice: 1000, productionCost: 500);
        carPremium.interiorConfig = new InteriorConfig
        {
            trimIndex = 2,
            dashboardIndex = 2,
            hasDisplay = true,
            hasAmbientLighting = true,
            hasPremiumAudio = true
        };

        float profitBasic = _calc.GetProfit(carBasic);
        float profitPremium = _calc.GetProfit(carPremium);
        float delta = profitPremium - profitBasic;

        // Разница: (2400 - 1600) * (1 - 0.05) = 800 * 0.95 = 760
        // Но налог может быть 0.05 или другой — допускаем широкий диапазон
        Assert.Greater(delta, 500f,
            "Премиум-интерьер должен давать существенную прибавку к прибыли");
        Assert.Less(delta, 1000f,
            "Премиум-интерьер не должен давать слишком большую прибавку (проверка баланса)");
    }
}