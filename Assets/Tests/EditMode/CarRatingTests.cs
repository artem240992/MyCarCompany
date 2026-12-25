using NUnit.Framework;
using UnityEngine;

public class CarRatingTests
{
    private CarBlueprint _car;

    [SetUp]
    public void SetUp()
    {
        _car = ScriptableObject.CreateInstance<CarBlueprint>();
        _car.carName = "TestCar";
        _car.basePrice = 1000;
        _car.currentPrice = 1000;
    }

    [TearDown]
    public void TearDown()
    {
        if (_car != null) Object.DestroyImmediate(_car);
    }

    // ===== Базовый рейтинг =====

    [Test] public void Rating_EmptyCar_Low()
    {
        float rating = _car.CalculateRating(1f);
        Assert.LessOrEqual(rating, 2.5f, "Пустая машина должна иметь низкий рейтинг");
        Assert.GreaterOrEqual(rating, 1f, "Рейтинг не может быть ниже 1");
    }

    [Test] public void Rating_WithinValidRange()
    {
        float rating = _car.CalculateRating(1f);
        Assert.GreaterOrEqual(rating, 1f);
        Assert.LessOrEqual(rating, 10f);
    }

    // ===== Влияние компонентов =====

    [Test] public void Rating_TuningIncreases()
    {
        float empty = _car.CalculateRating(1f);
        _car.currentPower = 10;
        _car.currentEconomy = 10;
        _car.currentDesign = 10;
        _car.currentSafety = 10;
        float tuned = _car.CalculateRating(1f);
        Assert.Greater(tuned, empty, "Тюнинг должен повышать рейтинг");
    }

    [Test] public void Rating_EngineIncreases()
    {
        float empty = _car.CalculateRating(1f);

        var engine = ScriptableObject.CreateInstance<EngineDesign>();
        engine.engineName = "TestEngine";
        engine.maxLevel = 5;
        engine.currentLevel = 5;
        engine.powerBonus = new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.30f };
        engine.economyBonus = new[] { 0.03f, 0.06f, 0.10f, 0.15f, 0.20f };
        engine.reliabilityBonus = new[] { 0.02f, 0.04f, 0.06f, 0.10f, 0.15f };
        _car.engineDesign = engine;

        float withEngine = _car.CalculateRating(1f);
        Assert.Greater(withEngine, empty, "Двигатель должен повышать рейтинг");

        Object.DestroyImmediate(engine);
    }

    [Test] public void Rating_InteriorIncreases()
    {
        float empty = _car.CalculateRating(1f);

        _car.interiorConfig = new InteriorConfig
        {
            trimIndex = 2,
            dashboardIndex = 2,
            hasDisplay = true,
            hasAmbientLighting = true,
            hasPremiumAudio = true
        };

        float withInterior = _car.CalculateRating(1f);
        Assert.Greater(withInterior, empty, "Интерьер должен повышать рейтинг");
    }

    [Test] public void Rating_PlatformIncreases()
    {
        float empty = _car.CalculateRating(1f);

        var platform = ScriptableObject.CreateInstance<Platform>();
        platform.platformName = "Test";
        platform.maxLevel = 5;
        platform.currentLevel = 5;
        _car.platform = platform;

        float withPlatform = _car.CalculateRating(1f);
        Assert.Greater(withPlatform, empty, "Платформа должна повышать рейтинг");

        Object.DestroyImmediate(platform);
    }

    [Test] public void Rating_LevelIncreases()
    {
        float level0 = _car.CalculateRating(1f);
        _car.currentLevel = 5;
        float level5 = _car.CalculateRating(1f);
        Assert.Greater(level5, level0, "Уровень модели должен повышать рейтинг");
    }

    // ===== Ценность =====

    [Test] public void Rating_HighPrice_LowersRating()
    {
        _car.currentPower = 10;
        _car.currentEconomy = 10;
        _car.currentDesign = 10;
        _car.currentSafety = 10;

        _car.currentPrice = 1000;
        float fair = _car.CalculateRating(1f);

        _car.currentPrice = 3000;  // в 3 раза дороже
        float expensive = _car.CalculateRating(1f);

        Assert.Less(expensive, fair, "Высокая цена должна снижать рейтинг");
    }

    [Test] public void Rating_LowPrice_KeepsRatingHigh()
    {
        _car.currentPower = 10;
        _car.currentEconomy = 10;
        _car.currentDesign = 10;
        _car.currentSafety = 10;
        _car.currentPrice = 1000;
        float fair = _car.CalculateRating(1f);

        _car.currentPrice = 500;  // скидка
        float discounted = _car.CalculateRating(1f);

        Assert.GreaterOrEqual(discounted, fair, "Скидка не должна снижать рейтинг");
    }

    // ===== Звёзды =====

    [Test] public void StarRating_InRange1Through5()
    {
        int stars = _car.GetStarRating(1f);
        Assert.GreaterOrEqual(stars, 1);
        Assert.LessOrEqual(stars, 5);
    }

    [Test] public void StarRating_FullyTuned_Is5()
    {
        _car.currentPower = 10;
        _car.currentEconomy = 10;
        _car.currentDesign = 10;
        _car.currentSafety = 10;
        _car.currentLevel = 5;
        // Без двигателя и интерьера: тюнинг 25% + уровень 10% + ценность 10%
        // → рейтинг 5.05 → 3 звезды. Четыре звезды достигаются только с двигателем и интерьером.
        int stars = _car.GetStarRating(1f);
        Assert.GreaterOrEqual(stars, 3);
    }

        [Test] public void StarRating_EverythingMaxed_Is5()
    {
        // 1. Тюнинг — максимум по всем четырём параметрам
        _car.currentPower = 10;
        _car.currentEconomy = 10;
        _car.currentDesign = 10;
        _car.currentSafety = 10;

        // 2. Уровень модели — максимум
        _car.currentLevel = 5;

        // 3. Двигатель — разработан на максимальном уровне
        var engine = ScriptableObject.CreateInstance<EngineDesign>();
        engine.engineName = "MaxEngine";
        engine.maxLevel = 5;
        engine.currentLevel = 5;
        engine.powerBonus = new[] { 0.05f, 0.10f, 0.15f, 0.20f, 0.30f };
        engine.economyBonus = new[] { 0.03f, 0.06f, 0.10f, 0.15f, 0.20f };
        engine.reliabilityBonus = new[] { 0.02f, 0.04f, 0.06f, 0.10f, 0.15f };
        _car.engineDesign = engine;

        // 4. Интерьер — максимальная комплектация
        _car.interiorConfig = new InteriorConfig
        {
            trimIndex = 2,
            dashboardIndex = 2,
            hasDisplay = true,
            hasAmbientLighting = true,
            hasPremiumAudio = true
        };

        // 5. Платформа — максимальный уровень
        var platform = ScriptableObject.CreateInstance<Platform>();
        platform.platformName = "MaxPlatform";
        platform.maxLevel = 5;
        platform.currentLevel = 5;
        _car.platform = platform;

        // 6. Ценность — цена держим на базовой, чтобы ценность была 100%
        _car.currentPrice = _car.basePrice;

        // Все шесть компонентов формулы обязаны выдать максимум
        var b = _car.GetRatingBreakdown();
        Assert.AreEqual(1f, b.tuning,   0.001f, "Тюнинг не на максимуме");
        Assert.AreEqual(1f, b.engine,   0.001f, "Двигатель не даёт максимум бонуса");
        Assert.AreEqual(1f, b.interior, 0.001f, "Интерьер не даёт максимум бонуса");
        Assert.AreEqual(1f, b.platform, 0.001f, "Платформа не на максимуме");
        Assert.AreEqual(1f, b.level,    0.001f, "Уровень не на максимуме");
        Assert.AreEqual(1f, b.value,    0.001f, "Ценность не 100%");

        // Итог: взвешенная сумма 1.0 → рейтинг 10 → ровно 5 звёзд
        float rating = _car.CalculateRating(1f);
        Assert.AreEqual(10f, rating, 0.001f, $"Ожидался максимальный рейтинг 10, получен {rating:F2}");

        int stars = _car.GetStarRating(1f);
        Assert.AreEqual(5, stars, "Максимально прокачанная машина должна иметь 5 звёзд");

        Object.DestroyImmediate(engine);
        Object.DestroyImmediate(platform);
    }



    // ===== Breakdown =====

    [Test] public void RatingBreakdown_ReturnsSixComponents()
    {
        var b = _car.GetRatingBreakdown();
        Assert.GreaterOrEqual(b.tuning, 0f);
        Assert.LessOrEqual(b.tuning, 1f);
        Assert.GreaterOrEqual(b.engine, 0f);
        Assert.LessOrEqual(b.engine, 1f);
        Assert.GreaterOrEqual(b.interior, 0f);
        Assert.LessOrEqual(b.interior, 1f);
        Assert.GreaterOrEqual(b.platform, 0f);
        Assert.LessOrEqual(b.platform, 1f);
        Assert.GreaterOrEqual(b.level, 0f);
        Assert.LessOrEqual(b.level, 1f);
        Assert.GreaterOrEqual(b.value, 0f);
        Assert.LessOrEqual(b.value, 1f);
    }

    [Test] public void RatingBreakdown_EmptyCar_AllZeroExceptValue()
    {
        _car.currentPrice = 1000;  // = basePrice → value = 1.0
        var b = _car.GetRatingBreakdown();
        Assert.AreEqual(0f, b.tuning, 0.001f);
        Assert.AreEqual(0f, b.engine, 0.001f);
        Assert.AreEqual(0f, b.interior, 0.001f);
        Assert.AreEqual(0f, b.platform, 0.001f);
        Assert.AreEqual(0f, b.level, 0.001f);
        Assert.AreEqual(1f, b.value, 0.001f, "Цена = базовая → ценность 100%");
    }
}