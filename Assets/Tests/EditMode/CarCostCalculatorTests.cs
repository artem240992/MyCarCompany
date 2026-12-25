using NUnit.Framework; 
using UnityEngine;

// ============================================================
// CARCOSTCALCULATOR — единый расчёт себестоимости
// ============================================================
public class CarCostCalculatorTests
{
    private CarCostCalculator _calc;
    private EconomyManager _economy;
    private GameObject _econGo;

    [SetUp]
    public void SetUp()
    {
        ServiceRegistry.Clear();

        _econGo = new GameObject("EconTest");
        _economy = _econGo.AddComponent<EconomyManager>();
        _economy.TotalPriceModifier = 1f;
        _economy.basePriceMultiplier = 1f;

        // Конструктор только с EconomyManager — PlatformManager резолвится лениво
        _calc = new CarCostCalculator(_economy);
    }

    [TearDown]
    public void TearDown()
    {
        if (_econGo != null) Object.DestroyImmediate(_econGo);
        ServiceRegistry.Clear();
    }

    private static CarBlueprint MakeCar(int productionCost = 1000, int basePrice = 2000)
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.carName = "TestCar";
        car.productionCost = productionCost;
        car.basePrice = basePrice;
        car.currentPrice = 0;      // цена не назначена → работает автоцена basePrice × 1.2
        car.demandMultiplier = 1f;
        car.newsMultiplier = 1f;
        return car;
    }

    [Test]
    public void GetModifiedPrice_PlayerSetPrice_KeepsPriceWithoutMargin()
    {
        var car = MakeCar(basePrice: 1000);
        car.currentPrice = 1000; // игрок назначил цену вручную
        _economy.TotalPriceModifier = 1f;
        int price = _calc.GetModifiedPrice(car);
        Assert.AreEqual(1000, price); // маржа не добавляется к цене игрока
    }



    // ---------- GetBaseCost ----------

    [Test]
    public void GetBaseCost_LevelZero_ReturnsProductionCost()
    {
        var car = MakeCar(1000);
        Assert.AreEqual(1000, _calc.GetBaseCost(car), 0.001f);
    }

    [Test]
    public void GetBaseCost_LevelThree_AppliesLevelBonus()
    {
        var car = MakeCar(1000);
        car.currentLevel = 3;
        Assert.AreEqual(1300, _calc.GetBaseCost(car), 0.001f);
    }

    [Test]
    public void GetBaseCost_WithLevelData_UsesLevelProductionCost()
    {
        var car = MakeCar(1000);
        car.currentLevel = 2;
        car.levels = new[]
        {
            new LevelData { productionCost = 900 },
            new LevelData { productionCost = 1200 }
        };
        Assert.AreEqual(1440, _calc.GetBaseCost(car), 0.001f);
    }

    [Test]
    public void GetBaseCost_Null_ReturnsZero()
    {
        Assert.AreEqual(0, _calc.GetBaseCost(null));
    }

    // ---------- GetPartCost ----------

    [Test]
    public void GetPartCost_NullCar_ReturnsZero()
    {
        Assert.AreEqual(0, _calc.GetPartCost(null), 0.001f);
    }

    [Test]
    public void GetPartCost_NullRecipe_ReturnsZero()
    {
        var car = MakeCar();
        car.recipe = null;
        Assert.AreEqual(0, _calc.GetPartCost(car), 0.001f);
    }

    [Test]
    public void GetPartCost_NoPartsMarket_ReturnsZeroSafely()
    {
        var car = MakeCar();
        car.recipe = ScriptableObject.CreateInstance<CarRecipe>();
        car.recipe.engineRequired = 2;
        car.recipe.enginePrice = 50;

        float cost = _calc.GetPartCost(car);
        Assert.GreaterOrEqual(cost, 0f);
    }

    // ---------- GetOptionsCost ----------

    [Test]
    public void GetOptionsCost_NullRecipe_ReturnsZeroAndMultiplier1()
    {
        var car = MakeCar();
        car.recipe = null;
        float mult;
        float cost = _calc.GetOptionsCost(car, out mult);
        Assert.AreEqual(0, cost, 0.001f);
        Assert.AreEqual(1f, mult, 0.001f);
    }

    // ---------- GetProductionCost ----------

    [Test]
    public void GetProductionCost_NullCar_ReturnsZero()
    {
        Assert.AreEqual(0, _calc.GetProductionCost(null), 0.001f);
    }

    [Test]
    public void GetProductionCost_BasicCar_IncludesBaseCost()
    {
        var car = MakeCar(1000);
        car.recipe = ScriptableObject.CreateInstance<CarRecipe>();
        float cost = _calc.GetProductionCost(car);
        Assert.AreEqual(1000, cost, 0.001f);
    }

    // ---------- GetModifiedPrice ----------

    [Test]
    public void GetModifiedPrice_NullCar_ReturnsZero()
    {
        Assert.AreEqual(0, _calc.GetModifiedPrice(null));
    }

    [Test]
    public void GetModifiedPrice_BaseCase_ReturnsRoundedPrice()
    {
        var car = MakeCar(productionCost: 500, basePrice: 1000);
        _economy.TotalPriceModifier = 1f;
        int price = _calc.GetModifiedPrice(car);
        Assert.AreEqual(1200, price);
    }

    [Test]
    public void GetModifiedPrice_WithPriceModifier_ScalesPrice()
    {
        var car = MakeCar(basePrice: 1000);
        _economy.TotalPriceModifier = 1.5f;
        int price = _calc.GetModifiedPrice(car);
        Assert.AreEqual(1800, price);
    }

    // ---------- GetStats ----------

    [Test]
    public void GetStats_ReturnsConsistentTuple()
    {
        var car = MakeCar(productionCost: 500, basePrice: 1000);
        _economy.TotalPriceModifier = 1f;

        var stats = _calc.GetStats(car);
        Assert.GreaterOrEqual(stats.cost, 0f);
        Assert.Greater(stats.price, 0);
        Assert.IsFalse(float.IsNaN(stats.profit));
    }
}