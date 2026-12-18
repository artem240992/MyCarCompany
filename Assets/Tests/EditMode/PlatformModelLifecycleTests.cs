using NUnit.Framework;
using UnityEngine;
using System.Reflection;

// ==================== АВТОТЕСТЫ: МОДЕЛИ НА ПЛАТФОРМАХ ====================
// EditMode-тесты (без сцены и UI). Проверяют:
//  - таблицу скидки масштаба (GetScaleDiscount);
//  - потолок комбинированной скидки (MbMaxCombinedDiscount = 0.35);
//  - жизненный цикл модели в TechManager: Register/Unregister,
//    защиту стартовых машин, повторное снятие, сброс привязки к платформе.
public class PlatformModelLifecycleTests
{
    private TechManager _tech;

    [SetUp]
    public void SetUp()
    {
        var go = new GameObject("TechManagerUnderTest");
        _tech = go.AddComponent<TechManager>();
    }

    [TearDown]
    public void TearDown()
    {
        if (_tech != null) Object.DestroyImmediate(_tech.gameObject);
    }

    // ---------- Хелперы ----------

    private static CarBlueprint MakeCar(string name, Platform platform = null)
    {
        var car = ScriptableObject.CreateInstance<CarBlueprint>();
        car.carName = name;
        car.basePrice = 1000;
        car.currentPrice = 1000;
        car.productionCost = 500;
        car.platform = platform;
        return car;
    }

        private static Platform MakePlatform(string name)
    {
        Platform p;
        try { p = (Platform)ScriptableObject.CreateInstance(typeof(Platform)); }
        catch (System.Exception) { p = new Platform(); } // если Platform — не ScriptableObject

        p.platformName = name;
        return p;
    }


    private static float ScaleDiscount(int modelsCount)
    {
        var m = typeof(UIManager).GetMethod("GetScaleDiscount",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.That(m, Is.Not.Null, "Метод GetScaleDiscount не найден в UIManager");
        return (float)m.Invoke(null, new object[] { modelsCount });
    }

    private static float MaxCombinedDiscount()
    {
        var f = typeof(UIManager).GetField("MbMaxCombinedDiscount",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.That(f, Is.Not.Null, "Константа MbMaxCombinedDiscount не найдена в UIManager");
        return (float)f.GetValue(null);
    }

    private static void InvokeBuildAvailableCars(TechManager tech)
    {
        var m = typeof(TechManager).GetMethod("BuildAvailableCars",
            BindingFlags.NonPublic | BindingFlags.Instance);
        m.Invoke(tech, null);
    }

    // ---------- 1. Скидка масштаба ----------

    [Test]
    public void ScaleDiscount_NoModels_IsZero()
    {
        Assert.AreEqual(0f, ScaleDiscount(0), 0.0001f);
    }

    [Test]
    public void ScaleDiscount_OneModel_IsZero()
    {
        Assert.AreEqual(0f, ScaleDiscount(1), 0.0001f);
    }

    [Test]
    public void ScaleDiscount_TwoToFourModels_GrowsByFivePercentPerModel()
    {
        Assert.AreEqual(0.05f, ScaleDiscount(2), 0.0001f);
        Assert.AreEqual(0.10f, ScaleDiscount(3), 0.0001f);
        Assert.AreEqual(0.15f, ScaleDiscount(4), 0.0001f);
    }

    [Test]
    public void ScaleDiscount_FiveOrMoreModels_CapsAtTwentyPercent()
    {
        Assert.AreEqual(0.20f, ScaleDiscount(5), 0.0001f);
        Assert.AreEqual(0.20f, ScaleDiscount(10), 0.0001f);
    }

    [Test]
    public void ScaleDiscount_NeverDecreases_WithMoreModels()
    {
        for (int i = 1; i <= 12; i++)
            Assert.GreaterOrEqual(ScaleDiscount(i), ScaleDiscount(i - 1),
                $"Скидка масштаба уменьшилась при {i} моделях");
    }

    // ---------- 2. Потолок комбинированной скидки ----------

    [Test]
    public void CombinedDiscount_LevelPlusScale_RespectsCap()
    {
        float cap = MaxCombinedDiscount();
        Assert.AreEqual(0.35f, cap, 0.0001f, "Лимит комбинированной скидки должен быть 35%");

        // Уровень 30% + максимум масштаба 20% = 50% → обрезается до 35%
        float capped = Mathf.Min(0.30f + ScaleDiscount(5), cap);
        Assert.AreEqual(0.35f, capped, 0.0001f);
    }

    [Test]
    public void CombinedDiscount_SmallLevel_NotCapped()
    {
        float cap = MaxCombinedDiscount();
        // Уровень 10% + 3 модели (10%) = 20% → без обрезки
        float combined = Mathf.Min(0.10f + ScaleDiscount(3), cap);
        Assert.AreEqual(0.20f, combined, 0.0001f);
    }

    // ---------- 3. Жизненный цикл модели в TechManager ----------

    [Test]
    public void RegisterCustomCar_AddsCarToAvailable()
    {
        var car = MakeCar("Тестовая модель");
        _tech.RegisterCustomCar(car);

        var cars = _tech.AvailableCars;
        Assert.IsNotNull(cars);
        Assert.IsTrue(System.Array.Exists(cars, c => c == car),
            "Зарегистрированная модель должна появиться в AvailableCars");
    }

    [Test]
    public void RegisterCustomCar_Duplicate_IsIgnored()
    {
        var car = MakeCar("Тестовая модель");
        _tech.RegisterCustomCar(car);
        _tech.RegisterCustomCar(car);

        var cars = _tech.AvailableCars;
        int count = 0;
        foreach (var c in cars) if (c == car) count++;
        Assert.AreEqual(1, count, "Дубль регистрации не должен создавать вторую запись");
    }

    [Test]
    public void UnregisterCustomCar_RemovesCarFromAvailable_AndClearsPlatform()
    {
        var platform = MakePlatform("Тестовая платформа");
        var car = MakeCar("Снимаемая модель", platform);

        _tech.RegisterCustomCar(car);
        Assert.IsTrue(System.Array.Exists(_tech.AvailableCars, c => c == car));

        _tech.UnregisterCustomCar(car);

        Assert.IsFalse(System.Array.Exists(_tech.AvailableCars, c => c == car),
            "После снятия модель должна исчезнуть из AvailableCars");
        Assert.IsNull(car.platform,
            "После снятия привязка car.platform должна сбрасываться");
    }

    [Test]
    public void UnregisterCustomCar_StartCar_IsNotRemoved()
    {
        // Стартовая машина: не регистрировалась через RegisterCustomCar,
        // но присутствует в списке как базовая.
        var startCar = MakeCar("Базовая машина");
        var startField = typeof(TechManager).GetField("startCars",
            BindingFlags.NonPublic | BindingFlags.Instance);
        startField.SetValue(_tech, new[] { startCar });
        InvokeBuildAvailableCars(_tech);

        Assert.IsTrue(System.Array.Exists(_tech.AvailableCars, c => c == startCar));

        _tech.UnregisterCustomCar(startCar);

        Assert.IsTrue(System.Array.Exists(_tech.AvailableCars, c => c == startCar),
            "Стартовую машину снимать нельзя — она должна остаться в списке");
    }

    [Test]
    public void UnregisterCustomCar_Twice_IsSafe()
    {
        var car = MakeCar("Одноразовая модель");
        _tech.RegisterCustomCar(car);
        _tech.UnregisterCustomCar(car);

        // Повторное снятие не должно бросать исключение и менять состояние
        Assert.DoesNotThrow(() => _tech.UnregisterCustomCar(car));
        Assert.IsFalse(System.Array.Exists(_tech.AvailableCars, c => c == car));
    }

    [Test]
    public void UnregisterCustomCar_Null_IsSafe()
    {
        Assert.DoesNotThrow(() => _tech.UnregisterCustomCar(null));
    }

    // ---------- 4. Счётчик платформы после снятия ----------

    [Test]
    public void PlatformCounter_DecrementedManually_MatchesLineupAfterSync()
    {
        // Контракт, который теперь держит RefreshProductionLine:
        // счётчик всегда приводится к фактическому числу моделей платформы.
        var platform = MakePlatform("Платформа со счётчиком");
        platform.usedModelsCount = 5; // «прилипшее» завышенное значение

        var car = MakeCar("Модель А", platform);
        _tech.RegisterCustomCar(car);

        // Эмуляция синхронизации из RefreshProductionLine: счётчик = число моделей
        int lineupCount = 0;
        foreach (var c in _tech.AvailableCars)
            if (c != null && c.platform == platform) lineupCount++;
        platform.usedModelsCount = lineupCount;

        Assert.AreEqual(1, platform.usedModelsCount,
            "Счётчик платформы должен синхронизироваться с реальным списком моделей");

        _tech.UnregisterCustomCar(car);
        lineupCount = 0;
        foreach (var c in _tech.AvailableCars)
            if (c != null && c.platform == platform) lineupCount++;
        platform.usedModelsCount = lineupCount;

        Assert.AreEqual(0, platform.usedModelsCount,
            "После снятия единственной модели счётчик платформы должен стать нулевым");
    }
}
